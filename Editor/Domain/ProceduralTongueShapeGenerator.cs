using UnityEngine;

namespace ARKitBlendShapeGenerator.Domain
{
    /// <summary>
    /// 舌を出すシェイプキーの変形から舌の頂点を検出し、舌を動かすUnified Expressions専用キーを生成する。
    ///
    /// 口領域の検出では舌の頂点を特定できないので、舌を出すシェイプキーで前方へ動く頂点を舌とみなす。
    /// このシェイプキーが無いメッシュでは生成しない。
    /// 生成する形は、いずれも舌を出すキーへ足して使う差分として作る。
    /// トラッキングは舌を出す量と舌の向きを別々のキーで送るので、舌を出した姿勢を基準にして動かす
    /// </summary>
    internal static class ProceduralTongueShapeGenerator
    {
        /// <summary>手続き的生成の対象となる、舌のUnified Expressions専用キー名</summary>
        public static readonly string[] TargetShapeNames =
        {
            "TongueUp",
            "TongueDown",
            "TongueLeft",
            "TongueRight",
            "TongueRoll",
            "TongueBendDown",
            "TongueCurlUp",
            "TongueSquish",
            "TongueFlat",
            "TongueTwistLeft",
            "TongueTwistRight",
        };

        // 舌を検出できるとみなす前方成分の下限（前方成分の最大値 / 移動量の最大値）。
        // 下回る変形は前へ出る頂点を持たず、舌と一緒に動く顎や唇を舌から区別できないので生成を見送る
        private const float MinForwardRatio = 0.1f;

        // 舌のウェイトの立ち上がり範囲（舌を出す変形の最大量に対する比率）。
        // 舌を出すシェイプキーは口も少し開けることがあるので、小さく動くだけの唇や顎を拾わない高さにする
        private const float RegionWeightLowRatio = 0.15f;
        private const float RegionWeightHighRatio = 0.4f;

        // 舌の寸法（長さ、幅、中心線）を測る頂点とみなすウェイト閾値
        private const float CoreWeightThreshold = 0.5f;

        // 曲げる範囲とみなす、口から出た部分の長さの下限（舌の長さに対する比率）。
        // 下回るメッシュは舌を出す量が小さいか、元から舌が出ているので、口の位置を静止姿勢から決められない
        private const float MinBendLengthRatio = 0.25f;

        // 口の位置を決められないときに曲げる範囲（舌の長さに対する比率、舌先側）
        private const float FallbackBendLengthRatio = 0.5f;

        // 舌先の移動量（曲げる範囲の長さに対する比率、ウェイト100適用時）
        private const float DirectionRatio = 0.5f;
        private const float BendTipRatio = 0.5f;
        private const float BendArchRatio = 0.15f;
        private const float BendPullBackRatio = 0.15f;

        // 舌の縁の移動量（舌の幅に対する比率）
        private const float RollLiftRatio = 0.35f;
        private const float RollInwardRatio = 0.15f;

        // 幅と厚みの変化率（Squishは幅を減らして厚みを増やし、Flatはその逆）
        private const float WidthChangeRatio = 0.25f;
        private const float ThicknessChangeRatio = 0.4f;

        // 舌先のひねり角
        private const float TwistDegrees = 30f;

        internal sealed class TongueContext
        {
            /// <summary>舌とみなす度合い（0〜1）。舌以外の頂点は0</summary>
            public readonly float[] Weights;

            /// <summary>
            /// 曲げる範囲の付け根（0）から舌先（1）までの位置。
            /// 曲げる範囲は舌を出したときに口から出る部分で、口の中に残る部分は0になる
            /// </summary>
            public readonly float[] TipRatios;

            /// <summary>舌の中心から左右の縁までの位置（-1〜1、+Xが正）</summary>
            public readonly float[] LateralRatios;

            /// <summary>舌の中心線から上下に離れた距離（上が正）</summary>
            public readonly float[] Heights;

            public readonly float Length;
            public readonly float Width;

            /// <summary>曲げる範囲（口から出る部分）の長さ</summary>
            public readonly float BendLength;

            public TongueContext(
                float[] weights,
                float[] tipRatios,
                float[] lateralRatios,
                float[] heights,
                float length,
                float width,
                float bendLength)
            {
                Weights = weights;
                TipRatios = tipRatios;
                LateralRatios = lateralRatios;
                Heights = heights;
                Length = length;
                Width = width;
                BendLength = bendLength;
            }
        }

        /// <summary>
        /// 舌を出す変形から舌を検出してコンテキストを作成する。検出できない場合はfalse。
        /// </summary>
        /// <param name="vertices">メッシュの頂点座標</param>
        /// <param name="tongueOutDeltas">舌を出すシェイプキーの頂点デルタ</param>
        public static bool TryCreateContext(
            Vector3[] vertices,
            Vector3[] tongueOutDeltas,
            out TongueContext context)
        {
            context = null;
            if (vertices == null ||
                tongueOutDeltas == null ||
                vertices.Length == 0 ||
                vertices.Length != tongueOutDeltas.Length)
            {
                return false;
            }

            int vertexCount = vertices.Length;

            // アバターは+Zを向いている前提のため、前方は+Z
            float maxForward = 0f;
            float maxMagnitude = 0f;
            for (int i = 0; i < vertexCount; i++)
            {
                maxForward = Mathf.Max(maxForward, tongueOutDeltas[i].z);
                maxMagnitude = Mathf.Max(maxMagnitude, tongueOutDeltas[i].magnitude);
            }

            if (maxMagnitude <= Mathf.Epsilon || maxForward < maxMagnitude * MinForwardRatio)
            {
                return false;
            }

            // 前方成分で測れば、同じシェイプキーが口を開けていても下へ動くだけの顎を舌と取り違えない。
            // 移動量では測らない。舌が斜め下へ出る形で、同じ向きに動く顎を舌に含めてしまう
            float low = maxForward * RegionWeightLowRatio;
            float range = Mathf.Max(maxForward * (RegionWeightHighRatio - RegionWeightLowRatio), Mathf.Epsilon);

            var weights = new float[vertexCount];
            for (int i = 0; i < vertexCount; i++)
            {
                float t = Mathf.Clamp01((tongueOutDeltas[i].z - low) / range);
                weights[i] = t * t * (3f - 2f * t);
            }

            // 寸法は舌を出した姿勢で測る。口の中に畳まれた姿勢では、根元から舌先への並びが前後に揃わない
            var min = Vector3.positiveInfinity;
            var max = Vector3.negativeInfinity;
            float restTipZ = float.NegativeInfinity;
            double weightSum = 0d;
            double sumX = 0d;
            double sumY = 0d;
            double sumZ = 0d;
            bool hasCore = false;
            for (int i = 0; i < vertexCount; i++)
            {
                if (weights[i] < CoreWeightThreshold)
                {
                    continue;
                }

                var extended = vertices[i] + tongueOutDeltas[i];
                min = Vector3.Min(min, extended);
                max = Vector3.Max(max, extended);
                restTipZ = Mathf.Max(restTipZ, vertices[i].z);
                weightSum += weights[i];
                sumX += weights[i] * extended.x;
                sumY += weights[i] * extended.y;
                sumZ += weights[i] * extended.z;
                hasCore = true;
            }

            if (!hasCore || weightSum <= Mathf.Epsilon)
            {
                return false;
            }

            float length = max.z - min.z;
            float width = max.x - min.x;
            if (length <= Mathf.Epsilon || width <= Mathf.Epsilon)
            {
                return false;
            }

            // 曲げるのは口から出た部分だけにする。口の中に残る部分まで動かすと、舌が根元から振れて唇や歯を突き抜ける。
            // 静止姿勢の舌は口の中に収まっているので、静止姿勢の舌先の前後位置を口の位置とみなす
            float bendLength = Mathf.Min(max.z - restTipZ, length);
            if (bendLength < length * MinBendLengthRatio)
            {
                bendLength = length * FallbackBendLengthRatio;
            }

            float bendStartZ = max.z - bendLength;

            float centerX = (float)(sumX / weightSum);
            float centerY = (float)(sumY / weightSum);
            float centerZ = (float)(sumZ / weightSum);

            // 舌は前下がりに出ることが多いので、中心線の高さを前後位置の一次式で近似する。
            // 水平な中心線で厚みを変えると、傾いた舌は厚みではなく傾きが変わってしまう
            double covarianceZY = 0d;
            double varianceZ = 0d;
            for (int i = 0; i < vertexCount; i++)
            {
                if (weights[i] < CoreWeightThreshold)
                {
                    continue;
                }

                var extended = vertices[i] + tongueOutDeltas[i];
                double offsetZ = extended.z - centerZ;
                covarianceZY += weights[i] * offsetZ * (extended.y - centerY);
                varianceZ += weights[i] * offsetZ * offsetZ;
            }

            float slope = varianceZ > Mathf.Epsilon ? (float)(covarianceZY / varianceZ) : 0f;

            var tipRatios = new float[vertexCount];
            var lateralRatios = new float[vertexCount];
            var heights = new float[vertexCount];
            float halfWidth = width * 0.5f;
            for (int i = 0; i < vertexCount; i++)
            {
                if (weights[i] <= 0f)
                {
                    continue;
                }

                var extended = vertices[i] + tongueOutDeltas[i];
                tipRatios[i] = Mathf.Clamp01((extended.z - bendStartZ) / bendLength);
                lateralRatios[i] = Mathf.Clamp((extended.x - centerX) / halfWidth, -1f, 1f);
                heights[i] = extended.y - (centerY + (slope * (extended.z - centerZ)));
            }

            context = new TongueContext(weights, tipRatios, lateralRatios, heights, length, width, bendLength);
            return true;
        }

        /// <summary>
        /// 指定した舌のキーのデルタ頂点を生成する。
        /// 対象外の名前や変形が発生しない場合はfalse。
        /// </summary>
        public static bool TryBuildDeltaVertices(
            TongueContext context,
            string keyName,
            BlendShapeGenerationOptions options,
            out Vector3[] deltaVertices)
        {
            deltaVertices = null;
            if (context == null || options == null || !IsTarget(keyName))
            {
                return false;
            }

            float intensity = options.IntensityMultiplier * options.ProceduralMouthIntensity;
            if (intensity <= Mathf.Epsilon)
            {
                return false;
            }

            int vertexCount = context.Weights.Length;
            var deltas = new Vector3[vertexCount];
            bool hasDelta = false;

            for (int i = 0; i < vertexCount; i++)
            {
                float weight = context.Weights[i];
                if (weight <= 0.0001f)
                {
                    continue;
                }

                var delta = CalculateDelta(context, keyName, i) * (weight * intensity);
                if (delta.sqrMagnitude <= 1e-14f)
                {
                    continue;
                }

                deltas[i] = delta;
                hasDelta = true;
            }

            if (!hasDelta)
            {
                return false;
            }

            deltaVertices = deltas;
            return true;
        }

        private static bool IsTarget(string keyName)
        {
            return !string.IsNullOrEmpty(keyName) && System.Array.IndexOf(TargetShapeNames, keyName) >= 0;
        }

        // 左右の向きは口の手続き的生成に合わせる（アバターの左は X < 0 側）。
        // 曲げる範囲の付け根を動かさず舌先ほど大きく動かすため、移動量には付け根からの位置の累乗を掛ける
        private static Vector3 CalculateDelta(TongueContext context, string keyName, int index)
        {
            float tip = context.TipRatios[index];
            float lateral = context.LateralRatios[index];
            float height = context.Heights[index];
            float halfWidth = context.Width * 0.5f;

            // 幅、厚み、ひねりは曲げる範囲の前半分で一定にし、付け根へ向けて弱める
            float front = Mathf.Clamp01(tip * 2f);

            switch (keyName)
            {
                case "TongueUp":
                    return Vector3.up * (context.BendLength * DirectionRatio * tip * tip);
                case "TongueDown":
                    return Vector3.down * (context.BendLength * DirectionRatio * tip * tip);
                case "TongueLeft":
                    return Vector3.left * (context.BendLength * DirectionRatio * tip * tip);
                case "TongueRight":
                    return Vector3.right * (context.BendLength * DirectionRatio * tip * tip);
                case "TongueRoll":
                    // 左右の縁を持ち上げて中心へ寄せ、舌を筒状に丸める
                    return new Vector3(
                        -lateral * Mathf.Abs(lateral) * context.Width * RollInwardRatio * front,
                        lateral * lateral * context.Width * RollLiftRatio * front,
                        0f);
                case "TongueBendDown":
                    // 中ほどを持ち上げ、舌先を下へ巻き込む
                    return BendDelta(context.BendLength, tip, 1f);
                case "TongueCurlUp":
                    // 中ほどを下げ、舌先を上へ巻き上げる
                    return BendDelta(context.BendLength, tip, -1f);
                case "TongueSquish":
                    return new Vector3(
                        -lateral * halfWidth * WidthChangeRatio * front,
                        height * ThicknessChangeRatio * front,
                        0f);
                case "TongueFlat":
                    return new Vector3(
                        lateral * halfWidth * WidthChangeRatio * front,
                        -height * ThicknessChangeRatio * front,
                        0f);
                case "TongueTwistLeft":
                    return TwistDelta(lateral * halfWidth, height, TwistDegrees * front);
                case "TongueTwistRight":
                    return TwistDelta(lateral * halfWidth, height, -TwistDegrees * front);
                default:
                    return Vector3.zero;
            }
        }

        private static Vector3 BendDelta(float length, float tip, float archSign)
        {
            float arch = 4f * tip * (1f - tip);
            float curl = tip * tip * tip;
            return new Vector3(
                0f,
                archSign * length * ((BendArchRatio * arch) - (BendTipRatio * curl)),
                -length * BendPullBackRatio * curl);
        }

        // 舌の中心線を軸にした回転。アバターの後ろから前（+Z）を見て、正の角度が反時計回り
        private static Vector3 TwistDelta(float x, float y, float degrees)
        {
            float radians = degrees * Mathf.Deg2Rad;
            float cos = Mathf.Cos(radians);
            float sin = Mathf.Sin(radians);
            return new Vector3(
                (x * cos) - (y * sin) - x,
                (x * sin) + (y * cos) - y,
                0f);
        }
    }
}
