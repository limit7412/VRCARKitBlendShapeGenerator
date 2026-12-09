using System;
using System.Collections.Generic;
using UnityEditor.IMGUI.Controls;
using static ARKitBlendShapeGenerator.Localization;

namespace ARKitBlendShapeGenerator.Presentation
{
    /// <summary>
    /// カスタムマッピングの生成先の名前（ARKit名と、Unified Expressions専用のキー名）を検索して選択するドロップダウン
    /// 有効なマッピングどうしで同一ARKit名は設定できないため、選ぶと重複になる名前は
    /// 一覧から隠さずグレーアウトして選択不可にする
    /// </summary>
    internal sealed class ArkitNameSearchDropdown : SearchableNameDropdown
    {
        private readonly IReadOnlyList<string> _arkitNames;
        private readonly IReadOnlyList<string> _unifiedExpressionsOnlyNames;
        private readonly ICollection<string> _blockedNames;

        public ArkitNameSearchDropdown(
            AdvancedDropdownState state,
            IReadOnlyList<string> arkitNames,
            ICollection<string> blockedNames,
            string currentValue,
            Action<string> onSelected,
            IReadOnlyList<string> unifiedExpressionsOnlyNames = null) : base(state, currentValue, onSelected)
        {
            _arkitNames = arkitNames ?? new List<string>();
            _unifiedExpressionsOnlyNames = unifiedExpressionsOnlyNames ?? new List<string>();
            _blockedNames = blockedNames ?? new HashSet<string>();
        }

        internal static string BuildButtonLabel(string current)
        {
            // 設定値は加工せずそのまま見せる（Trimして表示すると、実際に生成される名前と食い違う）
            return string.IsNullOrWhiteSpace(current) ? S("arkit_name.placeholder") : current;
        }

        protected override AdvancedDropdownItem BuildRoot()
        {
            var root = new AdvancedDropdownItem(S("arkit_name.dropdown.title"));
            int nextId = 0;

            AddNames(root, _arkitNames, ref nextId);

            // ARKitに対応する形が無いUnified Expressionsのキーは、区切り線の下にまとめて並べる。
            // 階層にしないのは、現在の値の選択と検索が一覧の直下の項目を前提にしているため
            if (_unifiedExpressionsOnlyNames.Count > 0)
            {
                root.AddSeparator();
                AddNames(root, _unifiedExpressionsOnlyNames, ref nextId);
            }

            return root;
        }

        private void AddNames(AdvancedDropdownItem root, IReadOnlyList<string> names, ref int nextId)
        {
            foreach (var name in names)
            {
                if (string.IsNullOrEmpty(name))
                {
                    continue;
                }

                bool isUsed = _blockedNames.Contains(name);
                root.AddChild(new ValueItem(isUsed ? name + S("arkit_name.used_suffix") : name, name)
                {
                    id = nextId++,
                    enabled = !isUsed
                });
            }
        }
    }
}
