using System.Collections.Generic;

namespace ARKitBlendShapeGenerator.Domain
{
    /// <summary>
    /// プレビューで試すための表情1件。複数のキーへ同時に値を入れる
    /// </summary>
    internal sealed class PreviewTestExpression
    {
        /// <summary>表示名の翻訳キーに使う識別子（preview.expression.{Key}）</summary>
        public readonly string Key;

        /// <summary>
        /// ARKit名ごとの値（0〜1）。左右のあるキーは左右とも展開済み。
        /// ARKitに対応する形が無いUnified Expressionsのキーは、キー名そのもので持つ
        /// </summary>
        public readonly IReadOnlyList<KeyValuePair<string, float>> Weights;

        public PreviewTestExpression(string key, IReadOnlyList<KeyValuePair<string, float>> weights)
        {
            Key = key;
            Weights = weights;
        }
    }

    /// <summary>
    /// テスト用の表情の定義。
    ///
    /// フェイストラッキングは1つのキーだけを動かすことがほとんど無く、笑えば口角、頬、目が同時に動く。
    /// スライダーを1本ずつ動かして形を確かめても、同時に入ったときの破綻（目が閉じすぎる、
    /// 口が開きすぎる、眉が傾く）は見つからない。実際に出やすい組み合わせを1本のスライダーで入れられるようにする。
    ///
    /// 値はトラッカーの実測ではなく、表情ごとに同時に動くキーを想定して決めたもの。
    /// 「口まわりすべて」のような項目は、ありえない入力でどこまで崩れるかを見るための上限の確認用
    /// </summary>
    internal static class PreviewTestExpressions
    {
        private static readonly HashSet<string> KnownArkitNames = new HashSet<string>(ARKitBlendShapeNames.GetAll());

        private static readonly PreviewTestExpression[] Expressions =
        {
            // === 目 ===
            Define("blink", ("eyeBlink", 1.0f)),
            Define("half_blink", ("eyeBlink", 0.5f)),
            Define("wink_left",
                ("eyeBlinkLeft", 1.0f), ("mouthSmileLeft", 0.6f), ("cheekSquintLeft", 0.6f), ("eyeSquintRight", 0.2f)),

            // === 瞳孔 ===
            // 瞳孔のキーはARKit名を持たず、Unified Expressionsのキー名でだけ生成される。
            // 縮小と拡大は逆向きの動きなので、強さを別々に確かめられるよう表情を分ける
            Define("pupil_constrict",
                (UnifiedExpressionsOnlyTable.PupilConstrictLeft, 1.0f),
                (UnifiedExpressionsOnlyTable.PupilConstrictRight, 1.0f)),
            Define("pupil_dilation",
                (UnifiedExpressionsOnlyTable.PupilDilationLeft, 1.0f),
                (UnifiedExpressionsOnlyTable.PupilDilationRight, 1.0f)),

            // 瞳孔は単独では動かず、明るさに応じたまぶたの動きと重なって見える。
            // 明るい場所では目を細め、暗い場所ではわずかに見開く想定で、まぶたのキーを同時に入れる。
            // 瞳孔を最大にしていないのは、上の2つが上限の確認用で、こちらは普段の見え方の確認用だから
            Define("bright_place",
                (UnifiedExpressionsOnlyTable.PupilConstrictLeft, 0.8f),
                (UnifiedExpressionsOnlyTable.PupilConstrictRight, 0.8f),
                ("eyeSquint", 0.3f)),
            Define("dark_place",
                (UnifiedExpressionsOnlyTable.PupilDilationLeft, 0.8f),
                (UnifiedExpressionsOnlyTable.PupilDilationRight, 0.8f),
                ("eyeWide", 0.2f)),

            // === 笑顔 ===
            Define("smile", ("mouthSmile", 0.5f), ("cheekSquint", 0.3f), ("eyeSquint", 0.3f)),
            Define("big_smile",
                ("mouthSmile", 0.9f), ("cheekSquint", 0.7f), ("eyeSquint", 0.6f),
                ("jawOpen", 0.25f), ("mouthUpperUp", 0.3f), ("mouthStretch", 0.2f)),
            Define("big_smile_brow",
                ("mouthSmile", 0.9f), ("cheekSquint", 0.7f), ("eyeSquint", 0.6f),
                ("jawOpen", 0.25f), ("mouthUpperUp", 0.3f), ("mouthStretch", 0.2f),
                ("browInnerUp", 0.5f), ("browOuterUp", 0.3f)),
            Define("smile_blink",
                ("mouthSmile", 0.9f), ("cheekSquint", 0.7f), ("eyeSquint", 0.6f),
                ("jawOpen", 0.25f), ("mouthUpperUp", 0.3f), ("mouthStretch", 0.2f),
                ("eyeBlink", 1.0f)),

            // === 発話 ===
            Define("talk_a", ("jawOpen", 0.6f), ("mouthLowerDown", 0.4f), ("mouthUpperUp", 0.2f)),
            Define("talk_i",
                ("jawOpen", 0.1f), ("mouthStretch", 0.5f), ("mouthSmile", 0.3f),
                ("mouthUpperUp", 0.3f), ("mouthLowerDown", 0.3f)),
            Define("talk_u", ("jawOpen", 0.15f), ("mouthPucker", 0.7f), ("mouthFunnel", 0.4f)),
            Define("talk_e",
                ("jawOpen", 0.3f), ("mouthStretch", 0.3f), ("mouthLowerDown", 0.4f), ("mouthUpperUp", 0.2f)),
            Define("talk_o", ("jawOpen", 0.4f), ("mouthFunnel", 0.7f), ("mouthPucker", 0.3f)),

            // === 感情 ===
            Define("surprise",
                ("eyeWide", 0.8f), ("browInnerUp", 0.8f), ("browOuterUp", 0.8f), ("jawOpen", 0.5f)),
            Define("angry",
                ("browDown", 0.9f), ("noseSneer", 0.5f), ("eyeSquint", 0.4f),
                ("mouthFrown", 0.5f), ("mouthPress", 0.3f)),
            Define("sad",
                ("browInnerUp", 0.8f), ("mouthFrown", 0.7f), ("eyeSquint", 0.2f), ("mouthShrugLower", 0.3f)),

            // === 口と頬 ===
            Define("jaw_open_mouth_closed", ("jawOpen", 0.4f), ("mouthClose", 0.4f)),
            Define("cheek_puff", ("cheekPuff", 1.0f), ("mouthPucker", 0.2f)),
            Define("kiss", ("mouthPucker", 1.0f), ("mouthFunnel", 0.3f)),
            Define("tongue_out", ("tongueOut", 1.0f), ("jawOpen", 0.4f)),
            Define("mouth_left", ("mouthLeft", 0.8f), ("jawLeft", 0.4f)),

            // === 上限の確認 ===
            Define("brow_up_max", ("browInnerUp", 1.0f), ("browOuterUp", 1.0f)),
            Define("mouth_all_half",
                ("jawOpen", 0.5f), ("mouthSmile", 0.5f), ("mouthStretch", 0.5f),
                ("mouthUpperUp", 0.5f), ("mouthLowerDown", 0.5f), ("mouthFunnel", 0.25f)),
            Define("mouth_all_max",
                ("jawOpen", 1.0f), ("mouthSmile", 1.0f), ("mouthStretch", 1.0f),
                ("mouthUpperUp", 1.0f), ("mouthLowerDown", 1.0f), ("mouthFunnel", 0.5f)),
        };

        public static IReadOnlyList<PreviewTestExpression> GetAll() => Expressions;

        /// <summary>
        /// 入れる先の体系で、表情が値を入れられるシェイプキー名を選ぶ。
        ///
        /// ARKitに対応する形が無いUnified Expressionsのキー（瞳孔など）は、一覧ではUnified Expressionsの
        /// 区分に入るが、名前が1つしか無い。入れる先がARKitでも二重に掛かることは無いので、対象に含める。
        /// 含めないと、出力名が「両方」で入れる先がARKitのときに、瞳孔の表情だけ動かなくなる
        /// </summary>
        public static HashSet<string> SelectAvailableNames(
            PreviewShapeGroup group,
            ICollection<string> arkitNames,
            ICollection<string> unifiedExpressionsNames)
        {
            if (group == PreviewShapeGroup.UnifiedExpressions)
            {
                return unifiedExpressionsNames != null
                    ? new HashSet<string>(unifiedExpressionsNames)
                    : new HashSet<string>();
            }

            var result = arkitNames != null ? new HashSet<string>(arkitNames) : new HashSet<string>();
            if (unifiedExpressionsNames != null)
            {
                foreach (var name in unifiedExpressionsNames)
                {
                    if (UnifiedExpressionsOnlyTable.Contains(name))
                    {
                        result.Add(name);
                    }
                }
            }

            return result;
        }

        /// <summary>
        /// 表情を、指定した名前の体系のシェイプキー名ごとの値へ展開する。
        ///
        /// ARKit名とUnified Expressions名の両方へ同時に入れると同じ形が二重に掛かるので、
        /// 入れる先は片方の体系だけにする。Unified Expressionsで左右や上下に分かれるキーは、
        /// 分かれた先すべてへ同じ値を入れる（足し合わせると元の形に戻る）。
        /// メッシュに無いシェイプキーは結果に含めず、missingへARKit名を返す
        /// </summary>
        /// <param name="group">入れる先の名前の体系。ARKitかUnifiedExpressions</param>
        /// <param name="availableShapeNames">プレビューで操作できるシェイプキー名</param>
        /// <param name="missing">操作できるシェイプキーが1つも無かったキーのARKit名</param>
        public static Dictionary<string, float> Resolve(
            PreviewTestExpression expression,
            PreviewShapeGroup group,
            ICollection<string> availableShapeNames,
            List<string> missing = null)
        {
            var result = new Dictionary<string, float>();
            if (expression == null || availableShapeNames == null)
            {
                return result;
            }

            var naming = group == PreviewShapeGroup.UnifiedExpressions
                ? BlendShapeNaming.UnifiedExpressions
                : BlendShapeNaming.ARKit;

            foreach (var pair in expression.Weights)
            {
                bool found = false;
                foreach (var output in OutputBlendShapeNameTable.Resolve(pair.Key, naming))
                {
                    if (availableShapeNames.Contains(output.Name))
                    {
                        result[output.Name] = pair.Value;
                        found = true;
                    }
                }

                if (!found)
                {
                    missing?.Add(pair.Key);
                }
            }

            return result;
        }

        /// <summary>
        /// 表情ごとの強さ（0〜1）から、シェイプキー名ごとの値を求める。
        ///
        /// 表情の値に強さを掛け、複数の表情が同じシェイプキーを動かすときは足し合わせて1で頭打ちにする。
        /// 強さが0の表情は結果に関わらない
        /// </summary>
        /// <param name="strengths">表情のKeyごとの強さ</param>
        public static Dictionary<string, float> Combine(
            IReadOnlyDictionary<string, float> strengths,
            PreviewShapeGroup group,
            ICollection<string> availableShapeNames)
        {
            var result = new Dictionary<string, float>();
            if (strengths == null)
            {
                return result;
            }

            foreach (var expression in Expressions)
            {
                if (!strengths.TryGetValue(expression.Key, out float strength) || strength <= 0f)
                {
                    continue;
                }

                foreach (var pair in Resolve(expression, group, availableShapeNames))
                {
                    result.TryGetValue(pair.Key, out float current);
                    float next = current + pair.Value * strength;
                    result[pair.Key] = next > 1f ? 1f : next;
                }
            }

            return result;
        }

        private static PreviewTestExpression Define(string key, params (string name, float weight)[] weights)
        {
            var expanded = new List<KeyValuePair<string, float>>();
            foreach (var (name, weight) in weights)
            {
                // 左右のあるキーは、左右を省いた名前で両側をまとめて指定できる
                if (!KnownArkitNames.Contains(name) && KnownArkitNames.Contains(name + "Left"))
                {
                    expanded.Add(new KeyValuePair<string, float>(name + "Left", weight));
                    expanded.Add(new KeyValuePair<string, float>(name + "Right", weight));
                }
                else
                {
                    expanded.Add(new KeyValuePair<string, float>(name, weight));
                }
            }

            return new PreviewTestExpression(key, expanded);
        }
    }
}
