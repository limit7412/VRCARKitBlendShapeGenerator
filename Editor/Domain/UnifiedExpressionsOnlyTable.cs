using System;
using System.Collections.Generic;

namespace ARKitBlendShapeGenerator.Domain
{
    /// <summary>
    /// ARKitに対応する形が無いUnified Expressionsのキー（UE専用キー）の生成に関する定義。
    ///
    /// UE専用キーの正準名はキー名そのもの（CheekSuckLeft など）にする。ARKit名ではないので、
    /// 出力名の変換表は変換せずにそのまま出力し、Setの対応表はキー名の完全一致で割り当てる。
    /// 生成の後段は元から通るので、ここでは前段（どの既存シェイプキーから作るか）だけを持つ
    /// </summary>
    internal static class UnifiedExpressionsOnlyTable
    {
        private static readonly HashSet<string> Names =
            new HashSet<string>(UnifiedExpressionsOnlyBlendShapeNames.GetAll(), StringComparer.Ordinal);

        /// <summary>
        /// UE専用キーの名前か（綴りの完全一致）
        /// </summary>
        public static bool Contains(string name)
        {
            return !string.IsNullOrEmpty(name) && Names.Contains(name);
        }

        /// <summary>
        /// UE専用キーの自動生成を行う設定か。
        /// 出力名がARKitのときはトラッキングに使われない名前を増やすだけなので、設定がオンでも行わない
        /// </summary>
        public static bool IsGenerationEnabled(BlendShapeNaming naming, bool generateUnifiedExpressionsOnlyShapes)
        {
            return generateUnifiedExpressionsOnlyShapes && naming != BlendShapeNaming.ARKit;
        }

        /// <summary>
        /// 既存のVRChat/MMDのシェイプキーからUE専用キーを作る自動マッピング。
        ///
        /// 対象は瞳孔の4キー。MMD系のアバターが持つ瞳の縮小・拡大のシェイプキーは両目をまとめて動かすので、
        /// まばたきと同じく左右へ分割して出す。ほかのUE専用キーは、対応する形を持つ慣用のシェイプキーが無い
        /// </summary>
        public static List<ARKitMapping> GetMappings()
        {
            return new List<ARKitMapping>
            {
                new ARKitMapping(PupilConstrictLeft, new List<SourceMapping> {
                    new SourceMapping(1.0f, PupilConstrictSources),
                }, BlendShapeSide.LeftOnly),
                new ARKitMapping(PupilConstrictRight, new List<SourceMapping> {
                    new SourceMapping(1.0f, PupilConstrictSources),
                }, BlendShapeSide.RightOnly),
                new ARKitMapping(PupilDilationLeft, new List<SourceMapping> {
                    new SourceMapping(1.0f, PupilDilationSources),
                }, BlendShapeSide.LeftOnly),
                new ARKitMapping(PupilDilationRight, new List<SourceMapping> {
                    new SourceMapping(1.0f, PupilDilationSources),
                }, BlendShapeSide.RightOnly),
            };
        }

        /// <summary>瞳孔の縮小のキー名か（綴りの完全一致）</summary>
        public static bool IsPupilConstrictName(string name)
        {
            return name == PupilConstrictLeft || name == PupilConstrictRight;
        }

        /// <summary>瞳孔の拡大のキー名か（綴りの完全一致）</summary>
        public static bool IsPupilDilationName(string name)
        {
            return name == PupilDilationLeft || name == PupilDilationRight;
        }

        /// <summary>
        /// ARKit名の自動マッピングに、設定に応じてUE専用キーの自動マッピングを足したもの。
        /// ビルド、プレビュー、インスペクタの表示が同じ一覧を使うための入口
        /// </summary>
        public static List<ARKitMapping> GetAutoMappings(BlendShapeNaming naming, bool generateUnifiedExpressionsOnlyShapes)
        {
            var mappings = ARKitMappingTable.GetMappings();
            if (IsGenerationEnabled(naming, generateUnifiedExpressionsOnlyShapes))
            {
                mappings.AddRange(GetMappings());
            }

            return mappings;
        }

        internal const string PupilConstrictLeft = "EyeConstrictLeft";
        internal const string PupilConstrictRight = "EyeConstrictRight";
        internal const string PupilDilationLeft = "EyeDilationLeft";
        internal const string PupilDilationRight = "EyeDilationRight";

        private static readonly string[] PupilConstrictSources =
        {
            "瞳小", "瞳孔小", "瞳縮小", "pupil_small", "Pupil_Small", "PupilSmall",
        };

        private static readonly string[] PupilDilationSources =
        {
            "瞳大", "瞳孔大", "瞳拡大", "pupil_big", "pupil_large", "Pupil_Big", "PupilBig",
        };
    }
}
