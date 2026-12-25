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
        /// まばたきと同じく左右へ分割して出す。ほかのUE専用キーは、対応する形を持つ慣用のシェイプキーが無い。
        ///
        /// 元にするシェイプキーは2種類ある。「瞳小」「瞳大」は虹彩ごと拡大縮小し、
        /// 「eye_pupil_small」などは黒目（瞳孔）だけを拡大縮小する。<paramref name="pupilSources"/> が
        /// 黒目のシェイプキーを使う設定なら、黒目のものを先に探し、無いときに虹彩ごと動かすものへ戻る
        /// </summary>
        public static List<ARKitMapping> GetMappings(PupilSourceSettings pupilSources = null)
        {
            var constrictSources = BuildPupilSourceNames(
                pupilSources,
                pupilSources?.ConstrictSource,
                PupilOnlyConstrictSources,
                PupilConstrictSources);
            var dilationSources = BuildPupilSourceNames(
                pupilSources,
                pupilSources?.DilationSource,
                PupilOnlyDilationSources,
                PupilDilationSources);

            return new List<ARKitMapping>
            {
                new ARKitMapping(PupilConstrictLeft, new List<SourceMapping> {
                    new SourceMapping(1.0f, constrictSources),
                }, BlendShapeSide.LeftOnly),
                new ARKitMapping(PupilConstrictRight, new List<SourceMapping> {
                    new SourceMapping(1.0f, constrictSources),
                }, BlendShapeSide.RightOnly),
                new ARKitMapping(PupilDilationLeft, new List<SourceMapping> {
                    new SourceMapping(1.0f, dilationSources),
                }, BlendShapeSide.LeftOnly),
                new ARKitMapping(PupilDilationRight, new List<SourceMapping> {
                    new SourceMapping(1.0f, dilationSources),
                }, BlendShapeSide.RightOnly),
            };
        }

        /// <summary>
        /// 黒目だけを動かすシェイプキーとして扱う名前か。
        /// 利用者が指定した名前と、慣用の名前の一覧にあるものが当たる。黒目のシェイプキーを使わない設定では常にfalse
        /// </summary>
        public static bool IsPupilOnlySourceName(string sourceName, PupilSourceSettings pupilSources)
        {
            if (pupilSources == null || !pupilSources.UsePupilOnlyShapes || string.IsNullOrEmpty(sourceName))
            {
                return false;
            }

            return sourceName == pupilSources.ConstrictSource
                || sourceName == pupilSources.DilationSource
                || Array.IndexOf(PupilOnlyConstrictSources, sourceName) >= 0
                || Array.IndexOf(PupilOnlyDilationSources, sourceName) >= 0;
        }

        /// <summary>
        /// メッシュのシェイプキー名から、瞳孔のキーの元に選ばれるシェイプキーを求める。
        /// 生成と同じ順に、綴りの完全一致で探す。インスペクタが、生成前に何が使われるかを見せるために使う
        /// </summary>
        /// <param name="constrict">trueなら縮小（EyeConstrict）、falseなら拡大（EyeDilation）の元を求める</param>
        public static PupilSourceResolution ResolvePupilSource(
            IEnumerable<string> shapeNames,
            PupilSourceSettings pupilSources,
            bool constrict)
        {
            var available = new HashSet<string>(StringComparer.Ordinal);
            if (shapeNames != null)
            {
                foreach (var shapeName in shapeNames)
                {
                    if (!string.IsNullOrEmpty(shapeName))
                    {
                        available.Add(shapeName);
                    }
                }
            }

            var candidates = constrict
                ? BuildPupilSourceNames(
                    pupilSources, pupilSources?.ConstrictSource, PupilOnlyConstrictSources, PupilConstrictSources)
                : BuildPupilSourceNames(
                    pupilSources, pupilSources?.DilationSource, PupilOnlyDilationSources, PupilDilationSources);

            foreach (var candidate in candidates)
            {
                if (available.Contains(candidate))
                {
                    return new PupilSourceResolution(
                        candidate,
                        IsPupilOnlySourceName(candidate, pupilSources)
                            ? PupilSourceKind.PupilOnly
                            : PupilSourceKind.WholeIris);
                }
            }

            return new PupilSourceResolution(null, PupilSourceKind.None);
        }

        /// <summary>
        /// 元にするシェイプキー名を、探す順に並べる。
        /// 利用者が指定した名前、黒目だけを動かす慣用の名前、虹彩ごと動かす慣用の名前の順。
        /// 黒目のシェイプキーを使わない設定では、虹彩ごと動かす名前だけを返す
        /// </summary>
        private static string[] BuildPupilSourceNames(
            PupilSourceSettings pupilSources,
            string specifiedSource,
            string[] pupilOnlySources,
            string[] wholeIrisSources)
        {
            if (pupilSources == null || !pupilSources.UsePupilOnlyShapes)
            {
                return wholeIrisSources;
            }

            var names = new List<string>();
            if (!string.IsNullOrEmpty(specifiedSource))
            {
                names.Add(specifiedSource);
            }

            foreach (var name in pupilOnlySources)
            {
                if (!names.Contains(name))
                {
                    names.Add(name);
                }
            }

            foreach (var name in wholeIrisSources)
            {
                if (!names.Contains(name))
                {
                    names.Add(name);
                }
            }

            return names.ToArray();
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
        public static List<ARKitMapping> GetAutoMappings(
            BlendShapeNaming naming,
            bool generateUnifiedExpressionsOnlyShapes,
            PupilSourceSettings pupilSources = null)
        {
            var mappings = ARKitMappingTable.GetMappings();
            if (IsGenerationEnabled(naming, generateUnifiedExpressionsOnlyShapes))
            {
                mappings.AddRange(GetMappings(pupilSources));
            }

            return mappings;
        }

        internal const string PupilConstrictLeft = "EyeConstrictLeft";
        internal const string PupilConstrictRight = "EyeConstrictRight";
        internal const string PupilDilationLeft = "EyeDilationLeft";
        internal const string PupilDilationRight = "EyeDilationRight";

        // 黒目のシェイプキーを使わない設定で探す名前。この設定が無かった版と同じ並びのまま保つ。
        // 「瞳小」「瞳大」は、調べた27体のうち持っていたアバターのすべてで、虹彩ごと拡大縮小する形だった
        private static readonly string[] PupilConstrictSources =
        {
            "瞳小", "瞳孔小", "瞳縮小", "pupil_small", "Pupil_Small", "PupilSmall",
        };

        private static readonly string[] PupilDilationSources =
        {
            "瞳大", "瞳孔大", "瞳拡大", "pupil_big", "pupil_large", "Pupil_Big", "PupilBig",
        };

        // 黒目（瞳孔）だけを拡大縮小するシェイプキーの慣用名。27体のアバターを調べ、採用の多い順に並べた。
        // 「pupul_small」は配布アバターにある綴りで、これを拾わないと縮小だけ虹彩ごと動く。
        // 「eye_pupil_cat」のような猫目や、瞳を隠すためのキーは、拡大縮小の形ではないので入れない
        private static readonly string[] PupilOnlyConstrictSources =
        {
            "eye_pupil_small", "pupil_small", "doukou_small", "eye_pupil_size_small",
            "EYEO_A_SMALL", "EYEO_CENTER_SMALL", "pupul_small", "Pupil_Small", "PupilSmall",
        };

        private static readonly string[] PupilOnlyDilationSources =
        {
            "eye_pupil_big", "pupil_big", "doukou_big", "eye_pupil_size_big",
            "EYEO_A_LARGE", "EYEO_CENTER_LARGE", "pupil_large", "Pupil_Big", "PupilBig",
        };
    }
}
