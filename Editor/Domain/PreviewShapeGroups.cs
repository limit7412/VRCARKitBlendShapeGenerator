using System.Collections.Generic;

namespace ARKitBlendShapeGenerator.Domain
{
    /// <summary>
    /// プレビューの一覧でシェイプキーを置く区分
    /// </summary>
    internal enum PreviewShapeGroup
    {
        /// <summary>ARKit名（jawOpen など）</summary>
        ARKit,

        /// <summary>Unified Expressions名（JawOpen など。UE専用キーを含む）</summary>
        UnifiedExpressions,

        /// <summary>どちらの名前でもない</summary>
        Other,
    }

    /// <summary>
    /// シェイプキー名を、プレビューの一覧の区分へ振り分ける。
    ///
    /// 出力名を「両方」にするとARKit名とUnified Expressions名が同じ形で並ぶ。
    /// 名前の体系ごとに分けておかないと、同じ動きのスライダーが隣り合って見分けにくい
    /// </summary>
    internal static class PreviewShapeGroups
    {
        private static readonly Dictionary<string, int> ArkitOrder = BuildArkitOrder();
        private static readonly Dictionary<string, int> UnifiedExpressionsOrder = BuildUnifiedExpressionsOrder();

        public static PreviewShapeGroup Classify(string shapeName)
        {
            if (string.IsNullOrEmpty(shapeName))
            {
                return PreviewShapeGroup.Other;
            }

            if (ArkitOrder.ContainsKey(shapeName))
            {
                return PreviewShapeGroup.ARKit;
            }

            return UnifiedExpressionsOrder.ContainsKey(shapeName)
                ? PreviewShapeGroup.UnifiedExpressions
                : PreviewShapeGroup.Other;
        }

        /// <summary>
        /// 区分の中での並び順。目、眉、口といった部位の順に並べ、同じ動きの左右が隣り合うようにする。
        /// どちらの名前でもないものは、呼び出し側が名前順に並べる
        /// </summary>
        public static int GetOrder(string shapeName)
        {
            if (string.IsNullOrEmpty(shapeName))
            {
                return int.MaxValue;
            }

            if (ArkitOrder.TryGetValue(shapeName, out int arkitOrder))
            {
                return arkitOrder;
            }

            return UnifiedExpressionsOrder.TryGetValue(shapeName, out int unifiedOrder)
                ? unifiedOrder
                : int.MaxValue;
        }

        private static Dictionary<string, int> BuildArkitOrder()
        {
            var order = new Dictionary<string, int>();
            foreach (var name in ARKitBlendShapeNames.GetAll())
            {
                if (!order.ContainsKey(name))
                {
                    order[name] = order.Count;
                }
            }

            return order;
        }

        private static Dictionary<string, int> BuildUnifiedExpressionsOrder()
        {
            // ARKit名から変換される名前をARKit名の順に並べ、UE専用キーをその後ろへ置く
            var order = new Dictionary<string, int>();
            foreach (var arkitName in ARKitBlendShapeNames.GetAll())
            {
                foreach (var output in OutputBlendShapeNameTable.Resolve(arkitName, BlendShapeNaming.UnifiedExpressions))
                {
                    if (!order.ContainsKey(output.Name))
                    {
                        order[output.Name] = order.Count;
                    }
                }
            }

            foreach (var name in UnifiedExpressionsOnlyBlendShapeNames.GetAll())
            {
                if (!order.ContainsKey(name))
                {
                    order[name] = order.Count;
                }
            }

            return order;
        }
    }
}
