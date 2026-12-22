using System.Linq;
using UnityEngine;
using nadena.dev.ndmf;
using ARKitBlendShapeGenerator.UseCase;
using static ARKitBlendShapeGenerator.Localization;

[assembly: ExportsPlugin(typeof(ARKitBlendShapeGenerator.Handler.ARKitBlendShapeGeneratorPlugin))]

namespace ARKitBlendShapeGenerator.Handler
{
    /// <summary>
    /// NDMFビルドのエントリポイント
    /// コンポーネントの収集と選定を行い、生成処理はUseCase層へ委譲する
    /// </summary>
    public class ARKitBlendShapeGeneratorPlugin : Plugin<ARKitBlendShapeGeneratorPlugin>
    {
        public override string QualifiedName => "com.qazx7412.kx-vrc-arkit-blendshape-generator";
        public override string DisplayName => "Kx VRC ARKit BlendShape Generator";

        protected override void Configure()
        {
            // Transforming Phaseで、表情改変で崩れたシェイプキーを直すツールの後に実行する。
            // 生成は既存シェイプキーの変形を写し取るため、修正前のまばたきや口から生成すると
            // 崩れたままのARKit BlendShapeになる。
            // Avatar Blink Fixは打ち消し修正をTransformingで、ベイク修正をGeneratingで行う
            // （Fermata併用時はベイクもTransformingへ遅延する）ため、両方の後ろへ置く。
            // Face BlendShape FixはGeneratingで動くので、フェーズの順序だけで先行が決まる。
            // NDMFの制約はプラグインごとの仮想アンカーへ結び付くため、相手が未導入でも
            // 別フェーズでも指定できる。
            // Modular Avatarより前に置くのは、Jerry's Templates（MAプレハブ）を含む
            // アニメーションの統合より先にシェイプキーを揃えておくため。
            InPhase(BuildPhase.Transforming)
                .AfterPlugin("dev.lemoneru.avatar-blink-fix")
                .AfterPlugin("dev.lemoneru.avatar-blink-fix.redefine")
                .BeforePlugin("nadena.dev.modular-avatar")
                .Run("Generate ARKit BlendShapes", ctx =>
                {
                    var components = ctx.AvatarRootObject
                        .GetComponentsInChildren<ARKitBlendShapeGeneratorComponent>(true)
                        .Where(c => c != null)
                        .ToArray();
                    var primaryComponent = GenerateBlendShapesUseCase.SelectPrimaryComponent(
                        ctx.AvatarRootObject, components);

                    if (components.Length > 1 && primaryComponent != null)
                    {
                        Debug.LogWarning(
                            "[ARKitGenerator] " + S("log.multiple_components", primaryComponent.name),
                            primaryComponent);
                    }

                    if (primaryComponent != null)
                    {
                        var outcome = GenerateBlendShapesUseCase.ExecuteForBuild(primaryComponent);

                        // ネイティブフェイストラッキングのSetは、ここでは割り当てを決めるだけにして、
                        // Descriptorへの書き込みはModular Avatarの後のパスへ回す。
                        // 割り当てをここで決めるのは、このパスの終わりでコンポーネントを取り除くため
                        ctx.GetState<PendingFaceTrackingSet>().Request =
                            GenerateBlendShapesUseCase.PlanFaceTrackingBlendshapesSet(primaryComponent, outcome);
                    }

                    // ビルド時にのみ意味を持つコンポーネントなので、生成の成否にかかわらず取り除く。
                    // ビルド終盤で動作するAvatar Optimizer等から「未知のコンポーネント」として
                    // 検出されないようにするため、Optimizing Phaseより前のここで削除する。
                    RemoveComponents(components);
                })
                .PreviewingWith(new ARKitBlendShapeGeneratorPreview())
                // Modular Avatarが入っていないと、下のシーケンスとの前後を決める制約が無くなる。
                // 生成が必ず先になるように、パス同士の順序も直接指定する
                .BeforePass(WriteFaceTrackingBlendshapesSetPass.Instance);

            // ネイティブフェイストラッキングのSetは、Modular Avatarの後でDescriptorへ書く。
            // MA Native Facial Trackingは「Clear base avatar configuration」が有効だと、
            // DescriptorのFace Tracking Meshes・Blendshapes Sets・Parameter Behaviorsを空にしてから
            // 自分の設定を追記する。Modular Avatarより前に書いたSetはそこで消えるので、後から書き足す。
            // NDMFの順序制約はシーケンスごとに付くため、同じプラグインの中で
            // 生成はModular Avatarの前、書き込みは後、と分けて置ける。
            // 他のプラグインのAfterPluginは本プラグインの最後のパスより後を指すので、
            // 本ツールの後に動くツール（Kx VRC NativeFT Manager）はSetが書かれたDescriptorを見る
            InPhase(BuildPhase.Transforming)
                .AfterPlugin("nadena.dev.modular-avatar")
                .Run(WriteFaceTrackingBlendshapesSetPass.Instance);
        }

        private static void RemoveComponents(ARKitBlendShapeGeneratorComponent[] components)
        {
            if (components == null)
            {
                return;
            }

            foreach (var component in components)
            {
                if (component == null)
                {
                    continue;
                }

                Object.DestroyImmediate(component);
            }
        }
    }

    /// <summary>
    /// 生成のパスが決めたSetの書き込み内容を、書き込みのパスへ渡すための入れ物
    /// </summary>
    internal sealed class PendingFaceTrackingSet
    {
        /// <summary>書き込む内容。書き込まないときはnull</summary>
        public GenerateBlendShapesUseCase.FaceTrackingSetRequest Request;
    }

    /// <summary>
    /// ネイティブフェイストラッキングのBlendshapes SetをDescriptorへ書き込むパス。
    /// 生成のパスから順序を指定できるように、名前を持つパスにしている
    /// </summary>
    internal sealed class WriteFaceTrackingBlendshapesSetPass : Pass<WriteFaceTrackingBlendshapesSetPass>
    {
        public override string DisplayName => "Write Native FT Blendshapes Set";

        protected override void Execute(BuildContext context)
        {
            var pending = context.GetState<PendingFaceTrackingSet>();
            var request = pending.Request;
            pending.Request = null;

            // Descriptorへの変更はビルドの成果物に残り、SDKのビルド後の検証と
            // パフォーマンスランクの計算はその成果物を見る
            GenerateBlendShapesUseCase.WriteFaceTrackingBlendshapesSet(context.AvatarRootObject, request);
        }
    }
}
