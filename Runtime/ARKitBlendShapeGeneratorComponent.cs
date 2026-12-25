using System;
using System.Collections.Generic;
using UnityEngine;
using VRC.SDKBase;

namespace ARKitBlendShapeGenerator
{
    /// <summary>
    /// VRChat/MMDのBlendShapeからARKit用BlendShapeを自動生成するコンポーネント
    /// Jerry's Templatesと組み合わせて使用することを想定
    ///
    /// 使用方法:
    /// 1. このコンポーネントをアバター内のオブジェクト（アバタールート、顔メッシュ、ヒエラルキーの右クリックで作るオブジェクトなど）に追加
    /// 2. Jerry's Templates (MA版) をアバターに追加
    /// 3. アップロード時に自動的にBlendShapeが生成される
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("KxVRCARKitBlendShapeGenerator/Kx VRC ARKit BlendShape Generator")]
    public class ARKitBlendShapeGeneratorComponent : MonoBehaviour, IEditorOnly
    {
        // インスペクタ表示用の文言はEditorアセンブリ側でローカライズされる
        // （以下の属性はカスタムエディタが無効な場合のフォールバック表示）
        [Header("Target")]
        [Tooltip("Target SkinnedMeshRenderer (when empty, a direct child named Body/Face/Head is preferred, otherwise the first SkinnedMeshRenderer on this object or its descendants; when this object has none, the avatar root is searched the same way)")]
        public SkinnedMeshRenderer targetRenderer;

        [Header("Generation")]
        [Tooltip("Intensity multiplier for generation (0.5-1.5 recommended)")]
        [Range(0.1f, 2.0f)]
        public float intensityMultiplier = 1.0f;

        [Tooltip("Split by the vertex X coordinate to generate left/right variants separately (e.g. blink). When off, the Side setting of custom mappings is ignored as well and every source is applied to both sides")]
        public bool enableLeftRightSplit = true;

        [Tooltip("Width of the gradient around the center where left and right are blended when splitting (the distance from the center to one side in mesh local X, so the whole gradient spans twice this value)")]
        [Range(0.001f, 0.1f)]
        public float blendWidth = 0.02f;

        [Tooltip("Overwrite existing ARKit blend shapes")]
        public bool overwriteExisting = false;

        [Header("Auto Mapping")]
        [Tooltip("Version of the auto mapping table. v1 is the original table. v2 assigns a single movement to each ARKit blend shape so that eyes do not over-close and the mouth does not over-open when several tracker values come in at once")]
        public AutoMappingVersion mappingVersion = AutoMappingVersion.V1;

        [Tooltip("Upper limit of the mouth opening. The jawOpen blend shape made by auto mapping is generated at this ratio of the source shape (0.8 = 80%), so the mouth does not open too far when the tracker value reaches its maximum. Custom mappings and existing blend shapes are not affected")]
        [Range(0.1f, 1.0f)]
        public float mouthOpenLimit = 1.0f;

        [Header("Output Naming")]
        [Tooltip("Naming of the generated blend shapes. ARKit is the current standard for Jerry's Templates. Unified Expressions and Both are for VRChat's native face tracking (High Fidelity Face Tracking)")]
        public BlendShapeNaming outputNaming = BlendShapeNaming.ARKit;

        [Tooltip("Additionally generate blend shapes for the Unified Expressions keys that have no ARKit counterpart (pupil, cheek suck, tongue, etc.), by name matching, auto mapping and procedural generation. Only takes effect while Output Naming is Unified Expressions or Both. Custom mappings that target these names are generated regardless of this setting")]
        public bool generateUnifiedExpressionsOnlyShapes = false;

        [Tooltip("Use shape keys that move only the pupils (eye_pupil_small, pupil_big and so on) as the source of EyeConstrict / EyeDilation when the mesh has them, in preference to the ones that scale the whole iris (瞳小, 瞳大). Avatars without such shape keys fall back to the whole-iris ones")]
        // 初期値は新しい既定にしてある。mappingVersionやmouthOpenLimitと違ってResetで入れていないのは、
        // 瞳孔の項目を持たずに保存された既存のコンポーネントにも、更新するだけで新しい既定を入れるため。
        // 既存のアバターで動きが大きすぎるという報告から入れた既定なので、既存のものに届かなければ意味が薄い。
        // 保存されている値は読み込みで上書きされるので、利用者が保存した設定は変わらない
        public bool usePupilOnlyShapes = true;

        [Tooltip("Shape key that shrinks only the pupils. Leave empty to search the common names")]
        public string pupilOnlyConstrictSource = "";

        [Tooltip("Shape key that enlarges only the pupils. Leave empty to search the common names")]
        public string pupilOnlyDilationSource = "";

        [Tooltip("Intensity of the pupil constriction when it is made from a pupil-only shape key (0.5 = 50% of the source shape)")]
        [Range(0f, 1f)]
        public float pupilOnlyConstrictIntensity = DefaultPupilOnlyIntensity;

        [Tooltip("Intensity of the pupil dilation when it is made from a pupil-only shape key (0.5 = 50% of the source shape)")]
        [Range(0f, 1f)]
        public float pupilOnlyDilationIntensity = DefaultPupilOnlyIntensity;

        [Tooltip("Intensity of the pupil constriction when it is made from a shape key that scales the whole iris (瞳小 and so on). EyeConstrictLeft/Right made by auto mapping are generated at this ratio of the source shape (0.3 = 30%), so the eyes do not shrink too far when the tracker value reaches its maximum. Custom mappings and existing blend shapes are not affected")]
        [Range(0f, 1f)]
        public float pupilConstrictIntensity = DefaultPupilIntensity;

        [Tooltip("Intensity of the pupil dilation when it is made from a shape key that scales the whole iris (瞳大 and so on). EyeDilationLeft/Right made by auto mapping are generated at this ratio of the source shape (0.3 = 30%), so the eyes do not grow too far when the tracker value reaches its maximum. Custom mappings and existing blend shapes are not affected")]
        [Range(0f, 1f)]
        public float pupilDilationIntensity = DefaultPupilIntensity;

        [Tooltip("Write a Blendshapes Set for VRChat's native face tracking into the Avatar Descriptor at build time, mapping each tracking key to the generated blend shapes, and register the target mesh as a face tracking mesh. Requires a VRChat SDK with native face tracking; on older SDKs nothing is written")]
        public bool writeFaceTrackingBlendshapesSet = false;

        [Header("Procedural Mouth Generation")]
        [Tooltip("Procedurally generate mouth-related blend shapes (mouthLeft/Right, jaw*, etc.) that cannot be derived from existing blend shapes, by moving vertices in the mouth region")]
        public bool enableProceduralMouthShapes = false;

        [Tooltip("Deformation intensity for procedural generation")]
        [Range(0.1f, 2.0f)]
        public float proceduralMouthIntensity = 1.0f;

        [Header("Mouth Cancellation")]
        [Tooltip("Bake a cancelling deformation (inverted delta) of the specified blend shapes into the generated mouth blend shapes")]
        public bool enableMouthCancellation = false;

        [Tooltip("Blend shapes to cancel out. Weight represents how strongly each one is applied on the avatar (1.0 = 100)")]
        public List<BlendShapeSource> mouthCancellationSources = new List<BlendShapeSource>();

        [Tooltip("Overall multiplier for the cancellation (1.0 cancels exactly the specified amount)")]
        [Range(0f, 1f)]
        public float mouthCancellationStrength = 1.0f;

        [Tooltip("ARKit mouth blend shapes the cancellation is baked into")]
        public List<string> mouthCancellationTargets = new List<string> { "jawOpen" };

        [Header("Custom Mappings")]
        [Tooltip("Manually specify blend shapes that cannot be mapped automatically")]
        public List<CustomBlendShapeMapping> customMappings = new List<CustomBlendShapeMapping>();

        [Header("Debug")]
        [Tooltip("Output debug logs")]
        public bool debugMode = false;

        /// <summary>新しく追加したコンポーネントの口の開きの上限</summary>
        public const float DefaultMouthOpenLimit = 0.8f;

        /// <summary>
        /// 虹彩ごと動かすシェイプキー（瞳小・瞳大）から作る瞳孔の強さの既定値。
        /// 虹彩ごと縮むと白目が増えて表情まで変わって見えるので、元のシェイプキーの3割に抑える。
        /// 3割は、瞳の大きさがわずかにしか変わらないアバターの見え方に合わせて決めた
        /// </summary>
        public const float DefaultPupilIntensity = 0.3f;

        /// <summary>
        /// 黒目だけを動かすシェイプキーから作る瞳孔の強さの既定値。
        /// 黒目のシェイプキーは動き幅が大きいアバターが多く、そのままでは黒目が虹彩からはみ出したり点になったりするので、半分に抑える
        /// </summary>
        public const float DefaultPupilOnlyIntensity = 0.5f;

#if UNITY_EDITOR
        /// <summary>
        /// Editorアセンブリ側から差し込まれるOnValidateフック
        /// （同一アバター内の重複コンポーネントの警告に使用）
        /// </summary>
        internal static Action<ARKitBlendShapeGeneratorComponent> EditorOnValidateHook;
#endif

        private void Reset()
        {
            // 自動でBodyメッシュを検索
            targetRenderer = TargetRendererResolver.Resolve(this);

            // 新しく追加したコンポーネントはv2で始める。
            // フィールドの初期値をv1にしてあるのは、このフィールドを持たない既存のプレハブや
            // シーンを読み込んだときに、これまでと同じ生成結果を保つため
            mappingVersion = AutoMappingVersion.V2;

            // 新しく追加したコンポーネントは、口の開きの上限を80%で始める。
            // フィールドの初期値を100%にしてあるのは、mappingVersionと同じく、このフィールドを持たない
            // 既存のプレハブやシーンを読み込んだときに、これまでと同じ生成結果を保つため
            mouthOpenLimit = DefaultMouthOpenLimit;

            // デフォルトのカスタムマッピングを追加（視線系）
            InitializeDefaultCustomMappings();
        }

        private void OnValidate()
        {
#if UNITY_EDITOR
            EditorOnValidateHook?.Invoke(this);
#endif
        }

        private void InitializeDefaultCustomMappings()
        {
            customMappings = new List<CustomBlendShapeMapping>
            {
                // 視線系（MMDには通常存在しない）
                new CustomBlendShapeMapping { arkitName = "eyeLookUpLeft", enabled = false },
                new CustomBlendShapeMapping { arkitName = "eyeLookUpRight", enabled = false },
                new CustomBlendShapeMapping { arkitName = "eyeLookDownLeft", enabled = false },
                new CustomBlendShapeMapping { arkitName = "eyeLookDownRight", enabled = false },
                new CustomBlendShapeMapping { arkitName = "eyeLookInLeft", enabled = false },
                new CustomBlendShapeMapping { arkitName = "eyeLookInRight", enabled = false },
                new CustomBlendShapeMapping { arkitName = "eyeLookOutLeft", enabled = false },
                new CustomBlendShapeMapping { arkitName = "eyeLookOutRight", enabled = false },
            };
        }

        /// <summary>
        /// 利用可能なBlendShape名のリストを取得
        /// </summary>
        public List<string> GetAvailableBlendShapes()
        {
            var result = new List<string>();
            var renderer = TargetRendererResolver.Resolve(this);

            if (renderer != null && renderer.sharedMesh != null)
            {
                var mesh = renderer.sharedMesh;
                for (int i = 0; i < mesh.blendShapeCount; i++)
                {
                    result.Add(mesh.GetBlendShapeName(i));
                }
            }

            return result;
        }
    }

    /// <summary>
    /// カスタムBlendShapeマッピング定義
    /// </summary>
    [Serializable]
    public class CustomBlendShapeMapping
    {
        [Tooltip("ARKit blend shape name to generate")]
        public string arkitName;

        [Tooltip("Enable this mapping")]
        public bool enabled = true;

        [Tooltip("List of source blend shapes")]
        public List<BlendShapeSource> sources = new List<BlendShapeSource>();
    }

    /// <summary>
    /// ソースBlendShape定義
    /// </summary>
    [Serializable]
    public class BlendShapeSource
    {
        [Tooltip("Source blend shape name")]
        public string blendShapeName;

        [Tooltip("Weight to apply (-2.0 to 2.0)")]
        [Range(-2f, 2f)]
        public float weight = 1.0f;

        [Tooltip("Side to apply (for using one side of a non-split blend shape). In custom mappings it is ignored while Left/Right Split is off; on cancellation sources it applies regardless of that setting")]
        public BlendShapeSide side = BlendShapeSide.Both;
    }

    /// <summary>
    /// BlendShape適用範囲
    /// </summary>
    public enum BlendShapeSide
    {
        [Tooltip("Apply to both sides")]
        Both,
        [Tooltip("Apply to the avatar's left half (mesh local X < 0) only")]
        LeftOnly,
        [Tooltip("Apply to the avatar's right half (mesh local X > 0) only")]
        RightOnly
    }

    /// <summary>
    /// 生成するBlendShapeの出力名の種別
    ///
    /// 生成の計画と合成は常にARKit名で行い、出力名はメッシュへ書く直前に変換する。
    /// Unified Expressionsと両方は、VRChatのネイティブフェイストラッキング向けの選択肢
    /// </summary>
    public enum BlendShapeNaming
    {
        [Tooltip("ARKit names (for Jerry's Templates ARKit)")]
        ARKit,
        [Tooltip("Unified Expressions names")]
        UnifiedExpressions,
        [Tooltip("Both ARKit and Unified Expressions names (the unused set is left for tools such as AAO: Avatar Optimizer to remove)")]
        Both
    }

    /// <summary>
    /// 自動マッピングの対応表の版。
    /// 値はシリアライズされるので、並びを変えたり番号を振り直したりしないこと
    /// </summary>
    public enum AutoMappingVersion
    {
        [Tooltip("Original mapping table")]
        V1 = 0,
        [Tooltip("Mapping table that assigns a single movement to each ARKit blend shape")]
        V2 = 1
    }

    /// <summary>
    /// ARKitに対応する形が無く、Unified Expressionsにだけあるトラッキングキーの名前の定義。
    ///
    /// VRChatのネイティブフェイストラッキングが受け取るキーのうち、ARKit名の候補を持たないもの。
    /// 名前はキー名（VRCAvatarDescriptor.FaceTrackingKey の名前）そのもので、ARKit名と違い先頭が大文字。
    /// カスタムマッピングの生成先と、「UE専用シェイプキーを追加で生成する」の対象になる
    /// </summary>
    public static class UnifiedExpressionsOnlyBlendShapeNames
    {
        // 瞳孔
        public static readonly string[] Pupil = {
            "EyeDilationLeft", "EyeDilationRight",
            "EyeConstrictLeft", "EyeConstrictRight"
        };

        // 鼻
        public static readonly string[] Nose = {
            "NasalDilationLeft", "NasalDilationRight",
            "NasalConstrictLeft", "NasalConstrictRight"
        };

        // 頬
        public static readonly string[] Cheek = {
            "CheekSuckLeft", "CheekSuckRight"
        };

        // 顎
        public static readonly string[] Jaw = {
            "JawBackward", "JawClench", "JawMandibleRaise"
        };

        // 口
        public static readonly string[] Mouth = {
            "LipSuckCornerLeft", "LipSuckCornerRight",
            "MouthUpperDeepenLeft", "MouthUpperDeepenRight",
            "MouthTightenerLeft", "MouthTightenerRight"
        };

        // 舌
        public static readonly string[] Tongue = {
            "TongueUp", "TongueDown", "TongueLeft", "TongueRight",
            "TongueRoll", "TongueBendDown", "TongueCurlUp", "TongueSquish", "TongueFlat",
            "TongueTwistLeft", "TongueTwistRight"
        };

        // 喉・首
        public static readonly string[] Throat = {
            "SoftPalateClose", "ThroatSwallow",
            "NeckFlexLeft", "NeckFlexRight"
        };

        /// <summary>
        /// 全ての名前を取得
        /// </summary>
        public static string[] GetAll()
        {
            var all = new List<string>();
            all.AddRange(Pupil);
            all.AddRange(Nose);
            all.AddRange(Cheek);
            all.AddRange(Jaw);
            all.AddRange(Mouth);
            all.AddRange(Tongue);
            all.AddRange(Throat);
            return all.ToArray();
        }
    }

    /// <summary>
    /// ARKit BlendShape名の定義
    /// </summary>
    public static class ARKitBlendShapeNames
    {
        // 目
        public static readonly string[] Eye = {
            "eyeBlinkLeft", "eyeBlinkRight",
            "eyeSquintLeft", "eyeSquintRight",
            "eyeWideLeft", "eyeWideRight"
        };

        // 視線
        public static readonly string[] EyeLook = {
            "eyeLookUpLeft", "eyeLookUpRight",
            "eyeLookDownLeft", "eyeLookDownRight",
            "eyeLookInLeft", "eyeLookInRight",
            "eyeLookOutLeft", "eyeLookOutRight"
        };

        // 眉毛
        public static readonly string[] Brow = {
            "browDownLeft", "browDownRight",
            "browInnerUp",
            "browOuterUpLeft", "browOuterUpRight"
        };

        // 口
        public static readonly string[] Mouth = {
            "jawOpen", "jawForward", "jawLeft", "jawRight",
            "mouthFunnel", "mouthPucker",
            "mouthSmileLeft", "mouthSmileRight",
            "mouthFrownLeft", "mouthFrownRight",
            "mouthLeft", "mouthRight",
            "mouthUpperUpLeft", "mouthUpperUpRight",
            "mouthLowerDownLeft", "mouthLowerDownRight",
            "mouthClose",
            "mouthShrugUpper", "mouthShrugLower",
            "mouthPress",
            "mouthStretchLeft", "mouthStretchRight",
            "mouthDimpleLeft", "mouthDimpleRight",
            "mouthRollUpper", "mouthRollLower"
        };

        // 頬
        public static readonly string[] Cheek = {
            "cheekPuff",
            "cheekSquintLeft", "cheekSquintRight"
        };

        // 鼻
        public static readonly string[] Nose = {
            "noseSneerLeft", "noseSneerRight"
        };

        // 舌
        public static readonly string[] Tongue = {
            "tongueOut"
        };

        /// <summary>
        /// 全てのARKit BlendShape名を取得
        /// </summary>
        public static string[] GetAll()
        {
            var all = new List<string>();
            all.AddRange(Eye);
            all.AddRange(EyeLook);
            all.AddRange(Brow);
            all.AddRange(Mouth);
            all.AddRange(Cheek);
            all.AddRange(Nose);
            all.AddRange(Tongue);
            return all.ToArray();
        }
    }
}
