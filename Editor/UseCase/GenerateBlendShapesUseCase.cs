using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ARKitBlendShapeGenerator.Domain;
using ARKitBlendShapeGenerator.Infra;
using static ARKitBlendShapeGenerator.Localization;

namespace ARKitBlendShapeGenerator.UseCase
{
    /// <summary>
    /// ARKit BlendShape生成のユースケース
    /// NDMFビルド・プレビュー・エディタ拡張の各エントリポイントから共通で使用する
    /// </summary>
    internal static class GenerateBlendShapesUseCase
    {
        /// <summary>
        /// アバター内の処理対象コンポーネントを選定する（アバタールート直付けを優先）
        /// </summary>
        public static ARKitBlendShapeGeneratorComponent SelectPrimaryComponent(
            Transform avatarRoot,
            IReadOnlyList<ARKitBlendShapeGeneratorComponent> components)
        {
            if (components == null || components.Count == 0)
            {
                return null;
            }

            if (avatarRoot != null)
            {
                var onRoot = components.FirstOrDefault(c => c != null && c.transform == avatarRoot);
                if (onRoot != null)
                {
                    return onRoot;
                }
            }

            return components[0];
        }

        public static ARKitBlendShapeGeneratorComponent SelectPrimaryComponent(
            GameObject avatarRoot,
            IReadOnlyList<ARKitBlendShapeGeneratorComponent> components)
        {
            return SelectPrimaryComponent(avatarRoot != null ? avatarRoot.transform : null, components);
        }

        /// <summary>
        /// 生成対象のSkinnedMeshRendererを解決する（未設定時は子要素から検索）
        /// 解決順序の実体はTargetRendererResolverにあり、全経路でこれを共有する
        /// </summary>
        public static SkinnedMeshRenderer ResolveTargetRenderer(ARKitBlendShapeGeneratorComponent component)
        {
            return TargetRendererResolver.Resolve(component);
        }

        /// <summary>
        /// NDMFビルド時の生成処理
        /// 対象レンダラーのメッシュを複製してBlendShapeを生成し、レンダラーへ差し替える
        /// </summary>
        public static BuildOutcome ExecuteForBuild(ARKitBlendShapeGeneratorComponent component)
        {
            if (component == null)
            {
                return null;
            }

            if (CustomMappingValidation.HasDuplicateArkitNames(component.customMappings, out var duplicateArkitNames))
            {
                Debug.LogError(
                    "[ARKitGenerator] " + S("log.duplicate_abort", string.Join(", ", duplicateArkitNames)),
                    component);
                return null;
            }

            var renderer = ResolveTargetRenderer(component);
            if (renderer == null || renderer.sharedMesh == null)
            {
                Debug.LogWarning("[ARKitGenerator] " + S("log.renderer_not_found"));
                return null;
            }

            var sourceMesh = renderer.sharedMesh;
            var generatedMesh = Object.Instantiate(sourceMesh);
            var options = BlendShapeGenerationOptions.FromComponent(component);

            if (options.Debug)
            {
                Debug.Log($"[ARKitGenerator] Processing mesh: {generatedMesh.name}, existing shapes: {generatedMesh.blendShapeCount}");
                Debug.Log($"[ARKitGenerator] Original mesh: {sourceMesh.name}, blendShapeCount: {sourceMesh.blendShapeCount}, isReadable: {sourceMesh.isReadable}");
            }

            var result = GenerateInto(sourceMesh, generatedMesh, component.customMappings, options);

            // メッシュを適用
            renderer.sharedMesh = generatedMesh;

            if (options.Debug)
            {
                Debug.Log($"[ARKitGenerator] Generated {result.GeneratedShapes.Count} BlendShapes: {string.Join(", ", result.GeneratedShapes)}");
            }

            return new BuildOutcome(renderer, result);
        }

        /// <summary>
        /// NDMFビルドでの生成結果。差し替え後のレンダラーと、そのメッシュのシェイプキー一覧を持つ
        /// </summary>
        internal sealed class BuildOutcome
        {
            public readonly SkinnedMeshRenderer Renderer;
            public readonly BlendShapeGenerationResult Result;

            public BuildOutcome(SkinnedMeshRenderer renderer, BlendShapeGenerationResult result)
            {
                Renderer = renderer;
                Result = result;
            }
        }

        /// <summary>
        /// メッシュに既にあるARKit名のシェイプキーを、Unified Expressions名のシェイプキーとして書き足す（ビルド用）。
        ///
        /// コンポーネントを介さず、変換だけを行う。VRChat/MMDのシェイプキーからの自動マッピング、
        /// カスタムマッピング、口の手続き的生成、打ち消しは使わず、オプションは既定値（左右分割あり）にする。
        /// 既にあるUE名は上書きしない。書き足すものが1つも無ければメッシュを差し替えずに空の一覧を返す。
        /// 書き足したときはメッシュを複製してレンダラーへ差し替える。元のメッシュアセットは変えない
        /// </summary>
        public static List<string> ConvertArkitToUnifiedExpressions(SkinnedMeshRenderer renderer)
        {
            if (renderer == null || renderer.sharedMesh == null)
            {
                return new List<string>();
            }

            var sourceMesh = renderer.sharedMesh;
            var convertedMesh = Object.Instantiate(sourceMesh);
            convertedMesh.name = sourceMesh.name;
            var options = new BlendShapeGenerationOptions
            {
                OutputNaming = BlendShapeNaming.UnifiedExpressions,
            };

            var result = BlendShapeGenerationEngine.Generate(
                new UnityMeshRepository(sourceMesh),
                new UnityMeshRepository(convertedMesh),
                new List<CustomBlendShapeMapping>(),
                new List<ARKitMapping>(),
                options,
                UnityDebugLogger.Instance,
                targetIsSourceCopy: true);

            if (result.GeneratedShapes.Count == 0)
            {
                Object.DestroyImmediate(convertedMesh);
                return result.GeneratedShapes;
            }

            renderer.sharedMesh = convertedMesh;
            return result.GeneratedShapes;
        }

        /// <summary>
        /// ARKitに対応する形が無いUnified Expressionsのキー（UE専用キー）のシェイプキーを書き足す（ビルド用）。
        ///
        /// コンポーネントを介さず、UE専用キーの自動マッピングと手続き的生成だけを行う。
        /// ARKit名のシェイプキーの生成と、既存ARKitシェイプキーのUE名への変換は行わない
        /// （後者は<see cref="ConvertArkitToUnifiedExpressions"/>の役割）。
        /// コンポーネントの設定が無いので、オプションは既定値（左右分割あり、強度1.0）にする。
        /// 既にある名前は上書きせず、大文字小文字だけが違う名前で既にあるキーも生成しない。
        /// 書き足すものが1つも無ければメッシュを差し替えずに空の一覧を返す。
        /// 書き足したときはメッシュを複製してレンダラーへ差し替える。元のメッシュアセットは変えない
        /// </summary>
        public static List<string> GenerateUnifiedExpressionsOnlyShapes(SkinnedMeshRenderer renderer)
        {
            if (renderer == null || renderer.sharedMesh == null)
            {
                return new List<string>();
            }

            var sourceMesh = renderer.sharedMesh;
            var generatedMesh = Object.Instantiate(sourceMesh);
            generatedMesh.name = sourceMesh.name;
            var pupilSources = new PupilSourceSettings { UsePupilOnlyShapes = true };
            var options = new BlendShapeGenerationOptions
            {
                OutputNaming = BlendShapeNaming.UnifiedExpressions,
                GenerateUnifiedExpressionsOnlyShapes = true,
                EnableProceduralUnifiedExpressionsOnlyShapes = true,
                ConvertExistingArkitShapes = false,
                // コンポーネントを持たない経路なので、新しく追加したコンポーネントと同じ設定にする
                PupilSources = pupilSources,
                PupilConstrictIntensity = ARKitBlendShapeGeneratorComponent.DefaultPupilIntensity,
                PupilDilationIntensity = ARKitBlendShapeGeneratorComponent.DefaultPupilIntensity,
                PupilOnlyConstrictIntensity = ARKitBlendShapeGeneratorComponent.DefaultPupilOnlyIntensity,
                PupilOnlyDilationIntensity = ARKitBlendShapeGeneratorComponent.DefaultPupilOnlyIntensity,
            };

            var result = BlendShapeGenerationEngine.Generate(
                new UnityMeshRepository(sourceMesh),
                new UnityMeshRepository(generatedMesh),
                new List<CustomBlendShapeMapping>(),
                UnifiedExpressionsOnlyTable.GetMappings(pupilSources),
                options,
                UnityDebugLogger.Instance,
                targetIsSourceCopy: true);

            if (result.GeneratedShapes.Count == 0)
            {
                Object.DestroyImmediate(generatedMesh);
                return result.GeneratedShapes;
            }

            renderer.sharedMesh = generatedMesh;
            return result.GeneratedShapes;
        }

        /// <summary>
        /// ネイティブフェイストラッキングのBlendshapes Setへ書く内容を決める。書き込まないときはnullを返す。
        ///
        /// 生成後のメッシュにあるシェイプキー名から、トラッキングキーごとの割り当てを決める。
        /// 生成物だけでなくメッシュにもとからあるシェイプキーも候補に含めるのは、
        /// SDKの自動入力をビルド時に行うのと同じ結果にするため。
        ///
        /// Descriptorへの書き込み（<see cref="WriteFaceTrackingBlendshapesSet"/>）と分けているのは、
        /// 書き込みをModular Avatarの後で行うため。その時点ではコンポーネントが取り除かれているので、
        /// コンポーネントの設定に依る判断はここで済ませる
        /// </summary>
        public static FaceTrackingSetRequest PlanFaceTrackingBlendshapesSet(
            ARKitBlendShapeGeneratorComponent component,
            BuildOutcome outcome)
        {
            if (component == null || !component.writeFaceTrackingBlendshapesSet || outcome == null)
            {
                return null;
            }

            if (!FaceTrackingDescriptorWriter.IsSupported)
            {
                Debug.LogWarning("[ARKitGenerator] " + S("log.face_tracking_set.unsupported"), component);
                return null;
            }

            // UE専用キーを生成する設定では、大文字小文字だけが違う名前で元からあるシェイプキーもそのキーへ割り当てる。
            // 生成側は、そのシェイプキーがあるキーを重ねて生成しない
            var plan = FaceTrackingBlendshapesSetTable.Build(
                outcome.Result.ShapeIndices.Keys,
                ignoreCase: false,
                ignoreCaseForUnifiedExpressionsOnly: UnifiedExpressionsOnlyTable.IsGenerationEnabled(
                    component.outputNaming,
                    component.generateUnifiedExpressionsOnlyShapes));

            return new FaceTrackingSetRequest(
                outcome.Renderer,
                outcome.Renderer != null ? outcome.Renderer.name : string.Empty,
                plan);
        }

        /// <summary>
        /// <see cref="PlanFaceTrackingBlendshapesSet"/>が決めた、Setの書き込み内容
        /// </summary>
        internal sealed class FaceTrackingSetRequest
        {
            /// <summary>
            /// Setを適用するレンダラー。決めてから書き込むまでの間に他のツールが破棄することがある
            /// </summary>
            public readonly SkinnedMeshRenderer Renderer;

            /// <summary>レンダラーの名前。破棄された後もログに出せるように控えておく</summary>
            public readonly string RendererName;

            public readonly FaceTrackingBlendshapesSetPlan Plan;

            public FaceTrackingSetRequest(
                SkinnedMeshRenderer renderer,
                string rendererName,
                FaceTrackingBlendshapesSetPlan plan)
            {
                Renderer = renderer;
                RendererName = rendererName;
                Plan = plan;
            }
        }

        /// <summary>
        /// ネイティブフェイストラッキングのBlendshapes SetをAvatar Descriptorへ書き込む。
        /// requestがnullのときは何もしない
        /// </summary>
        public static void WriteFaceTrackingBlendshapesSet(GameObject avatarRoot, FaceTrackingSetRequest request)
        {
            if (request == null)
            {
                return;
            }

            // 生成からここまでの間にModular Avatarのパスが挟まる。
            // MA Replace Objectなどで対象のオブジェクトが差し替えられると、控えていたレンダラーは破棄されている。
            // 差し替え後のメッシュが割り当てのシェイプキーを持つとは限らないので、Setは書かない
            if (request.Renderer == null)
            {
                Debug.LogWarning(
                    "[ARKitGenerator] " + S("log.face_tracking_set.renderer_lost", request.RendererName),
                    avatarRoot);
                return;
            }

            var plan = request.Plan;
            var written = FaceTrackingDescriptorWriter.Write(avatarRoot, request.Renderer, plan);

            switch (written.Status)
            {
                case FaceTrackingWriteStatus.Written:
                    Debug.Log(
                        "[ARKitGenerator] " + S(
                            "log.face_tracking_set.written",
                            FaceTrackingBlendshapesSetTable.SetName,
                            plan.AssignedCount,
                            plan.BlendShapeNames.Length),
                        request.Renderer);

                    if (written.ReplacedSetCount > 0)
                    {
                        Debug.LogWarning(
                            "[ARKitGenerator] " + S(
                                "log.face_tracking_set.replaced",
                                FaceTrackingBlendshapesSetTable.SetName),
                            request.Renderer);
                    }

                    if (written.MeshLimitReached)
                    {
                        Debug.LogWarning(
                            "[ARKitGenerator] " + S("log.face_tracking_set.mesh_limit", request.RendererName),
                            request.Renderer);
                    }
                    break;
                case FaceTrackingWriteStatus.DescriptorNotFound:
                    Debug.LogWarning(
                        "[ARKitGenerator] " + S("log.face_tracking_set.descriptor_not_found"),
                        request.Renderer);
                    break;
                case FaceTrackingWriteStatus.KeyMismatch:
                    Debug.LogError(
                        "[ARKitGenerator] " + S("log.face_tracking_set.key_mismatch", written.MismatchDetail),
                        request.Renderer);
                    break;
                case FaceTrackingWriteStatus.Unsupported:
                    Debug.LogWarning(
                        "[ARKitGenerator] " + S("log.face_tracking_set.unsupported"),
                        request.Renderer);
                    break;
            }
        }

        /// <summary>
        /// sourceMeshのBlendShapeを元に、targetMeshへARKit BlendShapeを生成する
        /// （プレビューはこのメソッドを直接使用してプロキシメッシュへ生成する）
        /// Infra実装（UnityMeshRepository / UnityDebugLogger）の組み立てはここで行う
        ///
        /// targetMeshにはsourceMeshの複製（Object.Instantiate）を渡すこと。
        /// 上書き生成時の再構築をsourceMeshからの読み直しで済ませられるようになり、
        /// 対象メッシュの全BlendShapeをメモリへ展開せずに済む
        /// </summary>
        public static BlendShapeGenerationResult GenerateInto(
            Mesh sourceMesh,
            Mesh targetMesh,
            List<CustomBlendShapeMapping> customMappings,
            BlendShapeGenerationOptions options)
        {
            if (sourceMesh == null || targetMesh == null)
            {
                return new BlendShapeGenerationResult(
                    new List<string>(),
                    new Dictionary<string, int>());
            }

            var sourceRepository = new UnityMeshRepository(sourceMesh);
            var version = options != null ? options.MappingVersion : AutoMappingVersion.V1;
            return BlendShapeGenerationEngine.Generate(
                sourceRepository,
                new UnityMeshRepository(targetMesh),
                customMappings,
                AutoMappingTables.WithUnifiedExpressionsOnly(
                    AutoMappingTables.ForGeneration(version, sourceRepository),
                    options != null ? options.OutputNaming : BlendShapeNaming.ARKit,
                    options != null && options.GenerateUnifiedExpressionsOnlyShapes,
                    options?.PupilSources),
                options,
                UnityDebugLogger.Instance,
                targetIsSourceCopy: true);
        }
    }
}
