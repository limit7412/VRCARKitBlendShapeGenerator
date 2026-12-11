using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace ARKitBlendShapeGenerator.Domain
{
    /// <summary>
    /// 自動マッピングの対応表 v2。
    ///
    /// v1は「笑い」や母音を複数のARKit名へ重ねて使うため、トラッカーの値が同時に入ると
    /// 目が閉じすぎ、口が開きすぎる。v2は1つのARKit名に1つの動きだけを割り当てる。
    /// 専用のシェイプキー（下まぶた上げ、口角上げなど）があればそれを使い、無いものは生成しない。
    ///
    /// v1との違いは照合のしかたにもある。v1は名前の完全一致で探すが、v2は大文字小文字と
    /// 区切り文字の違いを無視し、左右別のシェイプキー（mouth_smile_L / mouth_smile_R など）を
    /// 対で探す。このため定義は規則として持ち、メッシュのシェイプキー名に当てて
    /// 実名のARKitMappingへ解決してからエンジンへ渡す
    /// </summary>
    internal static class ARKitMappingTableV2
    {
        /// <summary>
        /// 規則がシェイプキーをどう左右へ割り当てるか
        /// </summary>
        internal enum RuleKind
        {
            /// <summary>左右に分けないARKit名（jawOpenなど）</summary>
            Single,

            /// <summary>左右別の対があればそれを使い、無ければ両側用を左右分割する</summary>
            PairThenSplit,

            /// <summary>両側用を左右分割するのを優先し、無いときだけ左右別の対を使う</summary>
            SplitThenPair,

            /// <summary>常に両側用を左右分割する（左右別の対は探さない）</summary>
            SplitOnly,
        }

        /// <summary>
        /// v2の規則1件。左右のあるARKit名は Left / Right を除いた名前で持つ
        /// </summary>
        internal sealed class Rule
        {
            public readonly string ArkitName;
            public readonly RuleKind Kind;
            public readonly float Weight;
            public readonly string[] Names;

            /// <summary>Namesが1つも見つからないときに使う代替（無ければnull）</summary>
            public readonly string[] FallbackNames;
            public readonly float FallbackWeight;

            public Rule(
                string arkitName,
                RuleKind kind,
                float weight,
                string[] names,
                float fallbackWeight = 0f,
                string[] fallbackNames = null)
            {
                ArkitName = arkitName;
                Kind = kind;
                Weight = weight;
                Names = names;
                FallbackWeight = fallbackWeight;
                FallbackNames = fallbackNames;
            }
        }

        private static string[] N(params string[] names)
        {
            return names;
        }

        /// <summary>
        /// 重みと候補名は、7体のアバターで想定表情を撮影して決めた値（docs/mapping.md を参照）
        /// </summary>
        internal static readonly Rule[] Rules =
        {
            // === 目 ===
            new Rule("eyeBlink", RuleKind.PairThenSplit, 1.0f, N("vrc.blink", "まばたき", "blink")),
            // 目を細める動きは下まぶた上げから作る。「笑い」は目を閉じる成分が大きく、
            // まばたきと重なると閉じすぎるので、下まぶた上げが無いときだけ弱く使う
            new Rule("eyeSquint", RuleKind.PairThenSplit, 1.0f,
                N("lower_eyelid_up", "eye_under_up", "underlid_up", "eye_cheek_up"),
                0.3f, N("笑い")),
            new Rule("eyeWide", RuleKind.PairThenSplit, 1.0f, N("びっくり", "見開き", "驚き")),

            // === 眉 ===
            // 「困る」は眉の外側を下げるので、眉下げにも内側上げにも使わない
            // （笑顔と同時に入ると八の字に傾く）
            new Rule("browDown", RuleKind.PairThenSplit, 1.0f, N("怒り", "真面目")),
            new Rule("browInnerUp", RuleKind.Single, 0.7f,
                N("にこり", "eyebrow_smile", "eyebrow_happy", "brow_happy", "brow_joy", "eyebrow_joy")),
            // 左右別の眉上げは「上」より大きく作られていることがあるため、「上」の分割を優先する
            new Rule("browOuterUp", RuleKind.SplitThenPair, 1.0f, N("上", "eyebrow_up", "brow_up")),

            // === 口 ===
            new Rule("jawOpen", RuleKind.Single, 1.0f, N("vrc.v_aa", "あ")),
            // mouthCloseはjawOpenの逆向きとして解決時に作る（規則には持たない）
            new Rule("mouthFunnel", RuleKind.Single, 0.6f, N("vrc.v_ou", "う")),
            new Rule("mouthPucker", RuleKind.Single, 1.0f, N("mouth_narrow")),
            new Rule("mouthSmile", RuleKind.PairThenSplit, 1.0f, N("口角上げ", "mouth_corner_up", "mouth_smile")),
            new Rule("mouthFrown", RuleKind.PairThenSplit, 1.0f, N("口角下げ", "mouth_corner_down")),
            new Rule("mouthStretch", RuleKind.PairThenSplit, 1.0f, N("口角広げ", "口横広げ", "mouth_wide")),
            // 唇の上下は母音を弱めて使う。手続き的生成だけでは動きが小さく、発話で口が開かない
            new Rule("mouthUpperUp", RuleKind.SplitOnly, 0.75f, N("vrc.v_ih", "い")),
            new Rule("mouthLowerDown", RuleKind.SplitOnly, 0.45f, N("vrc.v_aa", "あ")),

            // === 頬・舌 ===
            new Rule("cheekSquint", RuleKind.PairThenSplit, 1.0f, N("face_cheek_up", "cheek_up")),
            new Rule("cheekPuff", RuleKind.Single, 1.0f,
                N("cheek_puku", "face_cheek_puku", "cheek_inflate", "face_cheek_inflate", "option_pout")),
            new Rule("tongueOut", RuleKind.Single, 1.0f, N("mouth_tongue", "tongue_front", "tongue_out", "ぺろっ")),
        };

        /// <summary>mouthCloseの元にするARKit名。解決結果のソースを逆向きにして使う</summary>
        internal const string MouthCloseName = "mouthClose";
        internal const string MouthCloseSourceName = "jawOpen";

        /// <summary>
        /// v1から引き継ぐ定義。ARKit名とほぼ同じ名前のシェイプキー（Smile_L、JawForwardなど）と
        /// 視線は、v2で見直す対象ではないのでv1の定義をそのまま先頭に置く
        /// </summary>
        private static readonly HashSet<string> InheritedSourceNames = new HashSet<string>
        {
            "vrc.blink_left", "blink_left", "Blink_L", "vrc.blink_right", "blink_right", "Blink_R",
            "Squint_L", "squint_left", "Squint_R", "squint_right",
            "Wide_L", "wide_left", "Wide_R", "wide_right",
            "BrowDown_L", "BrowDown_R", "BrowInnerUp", "BrowOuterUp_L", "BrowOuterUp_R",
            "Smile_L", "Smile_R", "Frown_L", "Frown_R",
            "口左", "MouthLeft", "口右", "MouthRight",
            "むっ", "MouthPress",
            "CheekSquint_L", "CheekSquint_R", "NoseSneer_L", "NoseSneer_R",
            "JawForward", "JawLeft", "JawRight",
            "TongueOut", "CheekPuff",
        };

        internal static List<ARKitMapping> GetInheritedMappings()
        {
            var result = new List<ARKitMapping>();
            foreach (var mapping in ARKitMappingTable.GetMappings())
            {
                if (mapping.arkitName.StartsWith("eyeLook", StringComparison.Ordinal))
                {
                    result.Add(mapping);
                    continue;
                }

                var sources = new List<SourceMapping>();
                foreach (var source in mapping.sources)
                {
                    var names = new List<string>();
                    foreach (var name in source.names)
                    {
                        if (InheritedSourceNames.Contains(name))
                        {
                            names.Add(name);
                        }
                    }

                    if (names.Count > 0)
                    {
                        sources.Add(new SourceMapping(source.weight, names.ToArray()));
                    }
                }

                if (sources.Count > 0)
                {
                    result.Add(new ARKitMapping(mapping.arkitName, sources, mapping.side));
                }
            }

            return result;
        }

        /// <summary>
        /// メッシュのシェイプキー名に規則を当て、実名のARKitMappingへ解決する。
        /// 返す並びはエンジンの「同じARKit名は最初に見つかった定義を使う」に合わせてある
        /// </summary>
        /// <param name="shapeNames">メッシュのシェイプキー名（インデックス順）</param>
        /// <param name="centroidX">
        /// シェイプキーが動かす頂点の重心X（メッシュのローカル座標）を返す関数。
        /// 左右別の対の名前と実際の側が逆のときに入れ替えるために使う。nullなら名前を信じる
        /// </param>
        public static List<ARKitMapping> Resolve(IReadOnlyList<string> shapeNames, Func<int, float> centroidX = null)
        {
            var result = GetInheritedMappings();
            if (shapeNames == null)
            {
                return result;
            }

            var index = BuildNameIndex(shapeNames);
            foreach (var rule in Rules)
            {
                if (TryResolveRule(rule, rule.Names, rule.Weight, shapeNames, index, centroidX, result))
                {
                    continue;
                }

                if (rule.FallbackNames != null)
                {
                    TryResolveRule(rule, rule.FallbackNames, rule.FallbackWeight, shapeNames, index, centroidX, result);
                }
            }

            AppendMouthClose(result);
            return result;
        }

        /// <summary>
        /// デルタを読んで重心を求めながら解決する
        /// </summary>
        public static List<ARKitMapping> Resolve(IMeshRepository mesh)
        {
            if (mesh == null)
            {
                return GetInheritedMappings();
            }

            var names = new string[mesh.BlendShapeCount];
            for (int i = 0; i < names.Length; i++)
            {
                names[i] = mesh.GetBlendShapeName(i);
            }

            Vector3[] vertices = null;
            Vector3[] deltas = null;
            return Resolve(names, shapeIndex =>
            {
                int frameCount = mesh.GetBlendShapeFrameCount(shapeIndex);
                if (frameCount <= 0)
                {
                    return 0f;
                }

                vertices ??= mesh.GetVertices();
                deltas ??= new Vector3[mesh.VertexCount];
                if (vertices == null || vertices.Length != deltas.Length)
                {
                    return 0f;
                }

                mesh.GetBlendShapeFrameVertices(shapeIndex, frameCount - 1, deltas, null, null);
                double weighted = 0;
                double total = 0;
                for (int i = 0; i < deltas.Length; i++)
                {
                    float magnitude = deltas[i].magnitude;
                    weighted += vertices[i].x * magnitude;
                    total += magnitude;
                }

                return total > 0 ? (float)(weighted / total) : 0f;
            });
        }

        private static bool TryResolveRule(
            Rule rule,
            string[] names,
            float weight,
            IReadOnlyList<string> shapeNames,
            Dictionary<string, int> index,
            Func<int, float> centroidX,
            List<ARKitMapping> result)
        {
            switch (rule.Kind)
            {
                case RuleKind.Single:
                {
                    int found = Find(names, index);
                    if (found < 0)
                    {
                        return false;
                    }

                    result.Add(Mapping(rule.ArkitName, weight, shapeNames[found], BlendShapeSide.Both));
                    return true;
                }

                case RuleKind.SplitOnly:
                    return TryAddSplit(rule, names, weight, shapeNames, index, result);

                case RuleKind.SplitThenPair:
                    return TryAddSplit(rule, names, weight, shapeNames, index, result) ||
                           TryAddPair(rule, names, weight, shapeNames, index, centroidX, result);

                default:
                    return TryAddPair(rule, names, weight, shapeNames, index, centroidX, result) ||
                           TryAddSplit(rule, names, weight, shapeNames, index, result);
            }
        }

        private static bool TryAddSplit(
            Rule rule,
            string[] names,
            float weight,
            IReadOnlyList<string> shapeNames,
            Dictionary<string, int> index,
            List<ARKitMapping> result)
        {
            int found = Find(names, index);
            if (found < 0)
            {
                return false;
            }

            result.Add(Mapping(rule.ArkitName + "Left", weight, shapeNames[found], BlendShapeSide.LeftOnly));
            result.Add(Mapping(rule.ArkitName + "Right", weight, shapeNames[found], BlendShapeSide.RightOnly));
            return true;
        }

        private static bool TryAddPair(
            Rule rule,
            string[] names,
            float weight,
            IReadOnlyList<string> shapeNames,
            Dictionary<string, int> index,
            Func<int, float> centroidX,
            List<ARKitMapping> result)
        {
            if (!TryFindPair(names, index, out int left, out int right))
            {
                return false;
            }

            // メッシュのローカル座標ではXが負の側がアバターの左（CalculateSideMultiplierと同じ向き）。
            // 名前と実際の側が逆に付いているアバターでは入れ替える
            if (centroidX != null && centroidX(left) > centroidX(right))
            {
                (left, right) = (right, left);
            }

            result.Add(Mapping(rule.ArkitName + "Left", weight, shapeNames[left], BlendShapeSide.Both));
            result.Add(Mapping(rule.ArkitName + "Right", weight, shapeNames[right], BlendShapeSide.Both));
            return true;
        }

        /// <summary>
        /// 自動マッピングのjawOpenを逆にしたmouthCloseを足す。
        /// 生成時は、カスタムマッピングや既存のjawOpenが使われる場合にエンジンが作り直す
        /// （BlendShapeGenerationEngine.AlignMouthCloseWithJawOpen）
        /// </summary>
        private static void AppendMouthClose(List<ARKitMapping> result)
        {
            foreach (var mapping in result)
            {
                if (mapping.arkitName != MouthCloseSourceName)
                {
                    continue;
                }

                var sources = new List<SourceMapping>();
                foreach (var source in mapping.sources)
                {
                    sources.Add(new SourceMapping(-source.weight, source.names));
                }

                result.Add(new ARKitMapping(MouthCloseName, sources, mapping.side));
                return;
            }
        }

        private static ARKitMapping Mapping(string arkitName, float weight, string shapeName, BlendShapeSide side)
        {
            return new ARKitMapping(
                arkitName,
                new List<SourceMapping> { new SourceMapping(weight, shapeName) },
                side);
        }

        /// <summary>
        /// 照合用に名前を正規化する。大文字小文字と、区切りに使われる . _ - 空白を無視する
        /// </summary>
        internal static string Normalize(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return string.Empty;
            }

            var builder = new StringBuilder(name.Length);
            foreach (char c in name)
            {
                if (c == '.' || c == '_' || c == '-' || c == ' ' || c == '　')
                {
                    continue;
                }

                builder.Append(char.ToLowerInvariant(c));
            }

            return builder.ToString();
        }

        /// <summary>
        /// 正規化した名前からインデックスを引く表を作る。
        /// 末尾の「1」を除いた名前でも引けるようにする（mouth_tongue1 のような連番の先頭を拾うため）。
        /// 正規化で同じ名前になるものは、インデックスの小さいほうを使う
        /// </summary>
        private static Dictionary<string, int> BuildNameIndex(IReadOnlyList<string> shapeNames)
        {
            var index = new Dictionary<string, int>();
            for (int i = 0; i < shapeNames.Count; i++)
            {
                string normalized = Normalize(shapeNames[i]);
                if (normalized.Length == 0)
                {
                    continue;
                }

                if (!index.ContainsKey(normalized))
                {
                    index[normalized] = i;
                }
            }

            // 連番を除いた名前は、同じ名前の本体があるときにそれを上書きしないよう後から足す
            for (int i = 0; i < shapeNames.Count; i++)
            {
                string normalized = Normalize(shapeNames[i]);
                if (normalized.Length > 1 && normalized[normalized.Length - 1] == '1')
                {
                    string trimmed = normalized.Substring(0, normalized.Length - 1);
                    if (!index.ContainsKey(trimmed))
                    {
                        index[trimmed] = i;
                    }
                }
            }

            return index;
        }

        private static int Find(string[] names, Dictionary<string, int> index)
        {
            foreach (var name in names)
            {
                if (index.TryGetValue(Normalize(name), out int found))
                {
                    return found;
                }
            }

            return -1;
        }

        private static readonly (string Left, string Right)[] SideSuffixes =
        {
            ("l", "r"),
            ("left", "right"),
        };

        /// <summary>
        /// 左右別の対を探す。接尾辞は連番の前後どちらに付く命名にも対応する
        /// （mouth_smile_L と mouth_smile1_L と mouth_smile_L1）
        /// </summary>
        private static bool TryFindPair(string[] names, Dictionary<string, int> index, out int left, out int right)
        {
            foreach (var name in names)
            {
                string baseName = Normalize(name);
                foreach (var suffix in SideSuffixes)
                {
                    if (TryGetPair(index, baseName + suffix.Left, baseName + suffix.Right, out left, out right) ||
                        TryGetPair(index, baseName + "1" + suffix.Left, baseName + "1" + suffix.Right, out left, out right) ||
                        TryGetPair(index, baseName + suffix.Left + "1", baseName + suffix.Right + "1", out left, out right))
                    {
                        return true;
                    }
                }
            }

            left = -1;
            right = -1;
            return false;
        }

        private static bool TryGetPair(
            Dictionary<string, int> index,
            string leftName,
            string rightName,
            out int left,
            out int right)
        {
            right = -1;
            return index.TryGetValue(leftName, out left) && index.TryGetValue(rightName, out right) && left != right;
        }

        /// <summary>
        /// インスペクタの一覧表示用に、規則を候補名のままARKitMappingへ展開する。
        /// 生成には使わない（生成はResolveの結果を使う）
        /// </summary>
        public static List<ARKitMapping> GetMappingsForDisplay()
        {
            var result = GetInheritedMappings();
            foreach (var rule in Rules)
            {
                AppendForDisplay(rule, rule.Names, rule.Weight, result);
                if (rule.FallbackNames != null)
                {
                    AppendForDisplay(rule, rule.FallbackNames, rule.FallbackWeight, result);
                }
            }

            foreach (var rule in Rules)
            {
                if (rule.ArkitName == MouthCloseSourceName)
                {
                    result.Add(new ARKitMapping(
                        MouthCloseName,
                        new List<SourceMapping> { new SourceMapping(-rule.Weight, rule.Names) }));
                }
            }

            return result;
        }

        private static void AppendForDisplay(Rule rule, string[] names, float weight, List<ARKitMapping> result)
        {
            if (rule.Kind == RuleKind.Single)
            {
                result.Add(new ARKitMapping(rule.ArkitName, new List<SourceMapping> { new SourceMapping(weight, names) }));
                return;
            }

            void AddPair()
            {
                result.Add(new ARKitMapping(rule.ArkitName + "Left", new List<SourceMapping> { new SourceMapping(weight, WithSuffix(names, "_L")) }));
                result.Add(new ARKitMapping(rule.ArkitName + "Right", new List<SourceMapping> { new SourceMapping(weight, WithSuffix(names, "_R")) }));
            }

            void AddSplit()
            {
                result.Add(new ARKitMapping(rule.ArkitName + "Left", new List<SourceMapping> { new SourceMapping(weight, names) }, BlendShapeSide.LeftOnly));
                result.Add(new ARKitMapping(rule.ArkitName + "Right", new List<SourceMapping> { new SourceMapping(weight, names) }, BlendShapeSide.RightOnly));
            }

            switch (rule.Kind)
            {
                case RuleKind.SplitOnly:
                    AddSplit();
                    break;
                case RuleKind.SplitThenPair:
                    AddSplit();
                    AddPair();
                    break;
                default:
                    AddPair();
                    AddSplit();
                    break;
            }
        }

        private static string[] WithSuffix(string[] names, string suffix)
        {
            var result = new string[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                result[i] = names[i] + suffix;
            }

            return result;
        }
    }
}
