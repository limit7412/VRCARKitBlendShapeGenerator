using System.Collections.Generic;

namespace ARKitBlendShapeGenerator.Domain
{
    /// <summary>
    /// 設定で選ばれた版の自動マッピングを取り出す窓口。
    /// v1は名前の完全一致で探す固定の表、v2はメッシュのシェイプキー名に当てて解決する規則で、
    /// 取り出し方が違う。呼び出し側が版ごとに分岐を書かずに済むよう、ここへまとめる
    /// </summary>
    internal static class AutoMappingTables
    {
        /// <summary>
        /// 生成に使う定義。エンジンへそのまま渡せる
        /// </summary>
        public static List<ARKitMapping> ForGeneration(AutoMappingVersion version, IMeshRepository sourceMesh)
        {
            return version == AutoMappingVersion.V2
                ? ARKitMappingTableV2.Resolve(sourceMesh)
                : ARKitMappingTable.GetMappings();
        }

        /// <summary>
        /// シェイプキー名だけから、生成されるARKit名を見積もるための定義。
        /// 左右の入れ替え判定はしないので、どの名前が生成されるかの判定にだけ使う
        /// </summary>
        public static List<ARKitMapping> ForNames(AutoMappingVersion version, IReadOnlyList<string> shapeNames)
        {
            return version == AutoMappingVersion.V2
                ? ARKitMappingTableV2.Resolve(shapeNames)
                : ARKitMappingTable.GetMappings();
        }

        /// <summary>
        /// インスペクタの一覧表示に使う定義（候補名をすべて含む）
        /// </summary>
        public static List<ARKitMapping> ForDisplay(AutoMappingVersion version)
        {
            return version == AutoMappingVersion.V2
                ? ARKitMappingTableV2.GetMappingsForDisplay()
                : ARKitMappingTable.GetMappings();
        }
    

        /// <summary>
        /// 設定に応じて、UE専用キーの自動マッピングを後ろへ足す。
        /// UE専用キーはARKit名を持たないので、対応表の版によらず同じ定義を使う
        /// </summary>
        public static List<ARKitMapping> WithUnifiedExpressionsOnly(
            List<ARKitMapping> mappings,
            BlendShapeNaming naming,
            bool generateUnifiedExpressionsOnlyShapes,
            PupilSourceSettings pupilSources = null)
        {
            if (UnifiedExpressionsOnlyTable.IsGenerationEnabled(naming, generateUnifiedExpressionsOnlyShapes))
            {
                mappings.AddRange(UnifiedExpressionsOnlyTable.GetMappings(pupilSources));
            }

            return mappings;
        }
    }
}
