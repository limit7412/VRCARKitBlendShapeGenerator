using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using nadena.dev.ndmf.ui;
using ARKitBlendShapeGenerator.Domain;
using ARKitBlendShapeGenerator.Handler;
using ARKitBlendShapeGenerator.Infra;
using ARKitBlendShapeGenerator.UseCase;
using static ARKitBlendShapeGenerator.Localization;

namespace ARKitBlendShapeGenerator.Presentation
{
    [CustomEditor(typeof(ARKitBlendShapeGeneratorComponent))]
    public class ARKitBlendShapeGeneratorEditor : Editor
    {
        private ARKitBlendShapeGeneratorComponent _component;
        private List<string> _availableBlendShapes = new List<string>();
        private bool _showCustomMappings = true;
        private bool _showAutoMappings = false;
        private bool _showPreview = false;
        private bool _showNdmfOffWarning;
        private bool _showPreviewCategoryArkit = true;
        private bool _showPreviewCategoryUnifiedExpressions = true;
        private bool _showPreviewCategoryOther = true;
        private bool _showPreviewCategoryOriginal = true;
        private bool _showPreviewExpressions = true;

        // テスト用の表情を入れる先。ARKit名とUnified Expressions名の両方があるときだけ選べる
        private PreviewShapeGroup _previewExpressionTarget = PreviewShapeGroup.ARKit;

        // テスト用の表情ごとのスライダーの値（キーはPreviewTestExpression.Key）。
        // 個別のシェイプキーの値は共有状態が持つが、表情の強さはこのインスペクタだけが知っている
        private readonly Dictionary<string, float> _previewExpressionStrengths = new Dictionary<string, float>();
        private Vector2 _scrollPosition;
        private Vector2 _previewScrollPosition;
        private Vector2 _mouthCancellationTargetScrollPosition;
        private int _cachedPreviewConfigRevision = -1;
        private int _cachedPreviewRendererInstanceId;
        private int _cachedPreviewMeshInstanceId;
        private PreviewShapeCategories _cachedPreviewCategories;

        // 自動マッピング一覧は対応表から組み立てる。表は実行中変化しないため、版ごとに使い回す
        private static readonly Dictionary<AutoMappingVersion, IReadOnlyList<AutoMappingCategory>> _autoMappingCategories =
            new Dictionary<AutoMappingVersion, IReadOnlyList<AutoMappingCategory>>();

        // 自動マッピング一覧のカテゴリごとの折りたたみ状態（キーはAutoMappingCategory.Key）
        private readonly Dictionary<string, bool> _autoMappingFolds = new Dictionary<string, bool>
        {
            { "eye", true },
            { "eye_look", true },
            { "brow", true },
        };

        // 検索
        private string _searchFilter = "";

        // マッピング行チェックボックスの幅
        private const float MappingToggleWidth = 20f;

        // インデントレベル
        private const float IndentWidth = 15f;

        // 設定欄のラベル幅。最長のラベルに合わせて広げるが、入力欄にはこの幅を残す
        private const float MinFieldWidth = 160f;

        // 見出しの前に空ける余白。直前のHelpBoxと見出しがくっつかないようにする
        private const float SectionSpacing = 10f;

        // HelpBoxとその次の項目のあいだの余白
        private const float HelpBoxSpacing = 2f;

        // ラベル幅の計算対象。ラベルを持つ設定項目をすべて並べる
        private static readonly string[] SettingLabelKeys =
        {
            "prop.target_renderer",
            "prop.intensity_multiplier",
            "prop.enable_left_right_split",
            "prop.blend_width",
            "prop.overwrite_existing",
            "prop.mapping_version",
            "prop.mouth_open_limit",
            "prop.output_naming",
            "prop.generate_ue_only",
            "prop.write_face_tracking_set",
            "prop.enable_procedural_mouth",
            "prop.procedural_mouth_intensity",
            "prop.enable_mouth_cancellation",
            "prop.mouth_cancellation_strength",
        };

        private string _pendingSelectionPropertyPath;
        private string _pendingSelectionValue;

        private void OnEnable()
        {
            _component = (ARKitBlendShapeGeneratorComponent)target;
            Undo.undoRedoPerformed += OnUndoRedoPerformed;
            UpdateCheck.ResultChanged += Repaint;
            InvalidatePreviewCategoryCache();
            RefreshBlendShapeList();
        }

        private void OnDisable()
        {
            Undo.undoRedoPerformed -= OnUndoRedoPerformed;
            UpdateCheck.ResultChanged -= Repaint;
            int componentId = _component != null ? _component.GetInstanceID() : 0;
            ARKitBlendShapeGeneratorPreviewState.ReleaseIfActive(componentId);
            InvalidatePreviewCategoryCache();
        }

        private void OnUndoRedoPerformed()
        {
            // Undo/Redoはインスペクタの描画を経由せずコンポーネントへ反映されるため、
            // ApplyModifiedPropertiesの変更検出では設定変更を拾えない
            InvalidatePreviewCategoryCache();
            ARKitBlendShapeGeneratorPreviewState.NotifyComponentConfigurationChanged();
            Repaint();
        }

        private void RefreshBlendShapeList()
        {
            _availableBlendShapes = _component.GetAvailableBlendShapes();
            InvalidatePreviewCategoryCache();
        }

        /// <summary>
        /// アバターにGeneratorが複数あるとき、ビルドで処理されるのがどれかを示す。
        /// 重複は自動では消さないので、どちらを残すかを利用者が決められるようにする
        /// </summary>
        private void DrawDuplicateWarning()
        {
            if (serializedObject.isEditingMultipleObjects)
            {
                return;
            }

            var component = (ARKitBlendShapeGeneratorComponent)target;
            var primary = DuplicateComponentGuard.FindPrimaryOfDuplicates(component);
            if (primary == null)
            {
                return;
            }

            EditorGUILayout.HelpBox(
                primary == component
                    ? S("guard.inspector.duplicate_used")
                    : S("guard.inspector.duplicate_ignored", primary.name),
                MessageType.Warning);
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            ApplyPendingDropdownSelection();

            // 言語切替 + ヘッダー
            LanguageSwitcher.DrawImmediate();
            EditorGUILayout.LabelField("ARKit BlendShape Generator", EditorStyles.boldLabel);

            // 更新の案内はヘッダーの直下へ置く。読み飛ばされない位置で、設定の並びは崩さない
            UpdateNotice.Draw();

            EditorGUILayout.HelpBox(S("inspector.description"), MessageType.Info);
            DrawDuplicateWarning();

            // 設定欄のラベルは言語によって長さが大きく変わるため、最長のラベルに幅を合わせる。
            // 0を入れると既定の幅へ戻るので、描画が途中で打ち切られても後続のエディタへ幅を持ち越さない
            EditorGUIUtility.labelWidth = CalcSettingLabelWidth();
            try
            {
                DrawSettings();
            }
            finally
            {
                EditorGUIUtility.labelWidth = 0f;
            }

            EditorGUILayout.Space(SectionSpacing);
            EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);

            // カスタムマッピング
            _showCustomMappings = EditorGUILayout.Foldout(_showCustomMappings, S("inspector.section.custom_mappings"), true);
            if (_showCustomMappings)
            {
                EditorGUI.indentLevel++;
                DrawCustomMappingsUI();
                EditorGUI.indentLevel--;
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);

            // プレビュー
            _showPreview = EditorGUILayout.Foldout(_showPreview, S("inspector.section.preview"), true);
            if (_showPreview)
            {
                EditorGUI.indentLevel++;
                DrawPreviewUI();
                EditorGUI.indentLevel--;
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);

            // 自動マッピング情報
            _showAutoMappings = EditorGUILayout.Foldout(_showAutoMappings, S("inspector.section.auto_mappings"), true);
            if (_showAutoMappings)
            {
                EditorGUI.indentLevel++;
                DrawAutoMappingsInfo();
                EditorGUI.indentLevel--;
            }

            EditorGUILayout.Space();
            EditorGUILayout.PropertyField(serializedObject.FindProperty("debugMode"), G("prop.debug_mode"));

            // デバッグ: 全SkinnedMeshRendererを表示
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button(S("debug.show_all_meshes"), EditorStyles.miniButton))
            {
                var allRenderers = _component.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                Debug.Log($"=== 全SkinnedMeshRenderer ({allRenderers.Length}個) ===");
                foreach (var smr in allRenderers)
                {
                    int count = smr.sharedMesh != null ? smr.sharedMesh.blendShapeCount : 0;
                    Debug.Log($"  {smr.gameObject.name}: {count} BlendShapes");
                }
            }
            if (GUILayout.Button(S("debug.show_target_shapes"), EditorStyles.miniButton))
            {
                if (_component.targetRenderer != null && _component.targetRenderer.sharedMesh != null)
                {
                    var mesh = _component.targetRenderer.sharedMesh;
                    Debug.Log($"=== {_component.targetRenderer.gameObject.name} BlendShapes ({mesh.blendShapeCount}個) ===");
                    for (int i = 0; i < mesh.blendShapeCount; i++)
                    {
                        Debug.Log($"  [{i}] {mesh.GetBlendShapeName(i)}");
                    }
                }
                else
                {
                    Debug.LogWarning("[ARKitGenerator] " + S("log.target_renderer_not_set"));
                }
            }
            EditorGUILayout.EndHorizontal();

            bool didApply = serializedObject.ApplyModifiedProperties();
            if (didApply)
            {
                ARKitBlendShapeGeneratorPreviewState.NotifyComponentConfigurationChanged();
            }
        }

        /// <summary>
        /// 基本設定から口の打ち消しまでの設定欄を描く
        /// </summary>
        private void DrawSettings()
        {
            // 基本設定
            DrawSectionHeader(S("inspector.section.basic"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("targetRenderer"), G("prop.target_renderer"));

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button(S("inspector.refresh_list")))
            {
                RefreshBlendShapeList();
            }
            var detectedCount = new GUIContent(S("inspector.detected_count", _availableBlendShapes.Count));
            EditorGUILayout.LabelField(
                detectedCount,
                GUILayout.Width(EditorStyles.label.CalcSize(detectedCount).x + 4f));
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space();
            EditorGUILayout.PropertyField(serializedObject.FindProperty("intensityMultiplier"), G("prop.intensity_multiplier"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("enableLeftRightSplit"), G("prop.enable_left_right_split"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("blendWidth"), G("prop.blend_width"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("overwriteExisting"), G("prop.overwrite_existing"));

            DrawSectionHeader(S("inspector.section.auto_mapping"));
            DrawMappingVersion();
            EditorGUILayout.PropertyField(serializedObject.FindProperty("mouthOpenLimit"), G("prop.mouth_open_limit"));

            DrawSectionHeader(S("inspector.section.output_naming"));
            DrawOutputNaming();

            DrawSectionHeader(S("inspector.section.procedural_mouth"));
            DrawHelpBox(S("inspector.procedural_mouth.description"), MessageType.Info);
            var enableProceduralProperty = serializedObject.FindProperty("enableProceduralMouthShapes");
            EditorGUILayout.PropertyField(enableProceduralProperty, G("prop.enable_procedural_mouth"));
            using (new EditorGUI.DisabledScope(!enableProceduralProperty.boolValue))
            {
                EditorGUILayout.PropertyField(serializedObject.FindProperty("proceduralMouthIntensity"), G("prop.procedural_mouth_intensity"));
            }

            DrawSectionHeader(S("inspector.section.mouth_cancellation"));
            DrawHelpBox(S("inspector.mouth_cancellation.description"), MessageType.Info);
            var enableCancellationProperty = serializedObject.FindProperty("enableMouthCancellation");
            EditorGUILayout.PropertyField(enableCancellationProperty, G("prop.enable_mouth_cancellation"));
            if (enableCancellationProperty.boolValue)
            {
                EditorGUI.indentLevel++;
                DrawMouthCancellationUI();
                EditorGUI.indentLevel--;
            }
        }

        private void DrawNdmfPreviewToggle()
        {
            var isEnabled = ARKitBlendShapeGeneratorPreview.EnableNode.IsEnabled.Value;

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("NDMF Preview", EditorStyles.boldLabel);
            GUILayout.FlexibleSpace();

            // プレビュー状態に応じてボタンの色を変更
            var originalColor = GUI.backgroundColor;
            GUI.backgroundColor = isEnabled ? new Color(0.6f, 1.0f, 0.6f) : new Color(1.0f, 0.6f, 0.6f);

            string buttonText = isEnabled ? "ON" : "OFF";
            if (GUILayout.Button(buttonText, GUILayout.MinWidth(50), GUILayout.MaxWidth(70)))
            {
                ARKitBlendShapeGeneratorPreview.EnableNode.IsEnabled.Value = !isEnabled;
                SceneView.RepaintAll();
            }

            GUI.backgroundColor = originalColor;
            EditorGUILayout.EndHorizontal();
        }

        private void DrawCustomMappingsUI()
        {
            EditorGUILayout.HelpBox(S("custom_mappings.description"), MessageType.Info);

            var customMappingsProperty = serializedObject.FindProperty("customMappings");

            var duplicateArkitNames = CustomMappingValidation.GetDuplicateArkitNames(
                EnumerateArkitNames(customMappingsProperty, enabledOnly: true));
            if (duplicateArkitNames.Count > 0)
            {
                EditorGUILayout.HelpBox(
                    CustomMappingValidation.BuildDuplicateMessage(duplicateArkitNames) +
                    "\n" + S("custom_mappings.duplicate_blocked"),
                    MessageType.Error);
            }

            // VRChat標準表情のみを使用したプリセット
            EditorGUILayout.LabelField(S("presets.label"), EditorStyles.miniBoldLabel);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button(S("presets.vrchat_standard")))
            {
                if (EditorUtility.DisplayDialog(
                    S("dialog.title"),
                    S("dialog.vrchat_preset.message"),
                    S("dialog.vrchat_preset.apply"),
                    S("common.cancel")))
                {
                    ApplyVRChatStandardPreset();
                }
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(5);

            // カテゴリ別クイック追加ボタン
            EditorGUILayout.LabelField(S("category_add.label"), EditorStyles.miniBoldLabel);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button(S("category.eye_look"), EditorStyles.miniButton))
            {
                AddCategoryMappings(customMappingsProperty, ARKitBlendShapeNames.EyeLook);
            }
            if (GUILayout.Button(S("category.eye"), EditorStyles.miniButton))
            {
                AddCategoryMappings(customMappingsProperty, ARKitBlendShapeNames.Eye);
            }
            if (GUILayout.Button(S("category.brow"), EditorStyles.miniButton))
            {
                AddCategoryMappings(customMappingsProperty, ARKitBlendShapeNames.Brow);
            }
            if (GUILayout.Button(S("category.mouth"), EditorStyles.miniButton))
            {
                AddCategoryMappings(customMappingsProperty, ARKitBlendShapeNames.Mouth);
            }
            if (GUILayout.Button(S("category.cheek"), EditorStyles.miniButton))
            {
                AddCategoryMappings(customMappingsProperty, ARKitBlendShapeNames.Cheek);
            }
            if (GUILayout.Button(S("category.nose"), EditorStyles.miniButton))
            {
                AddCategoryMappings(customMappingsProperty, ARKitBlendShapeNames.Nose);
            }
            if (GUILayout.Button(S("category.tongue"), EditorStyles.miniButton))
            {
                AddCategoryMappings(customMappingsProperty, ARKitBlendShapeNames.Tongue);
            }
            EditorGUILayout.EndHorizontal();

            // UE専用キーは数が多く、ARKit名のカテゴリと名前の体系も違うので、行を分けて置く
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button(
                    new GUIContent(S("category.ue_only"), S("category.ue_only.tooltip")),
                    EditorStyles.miniButton))
            {
                AddCategoryMappings(customMappingsProperty, UnifiedExpressionsOnlyBlendShapeNames.GetAll());
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(5);

            // 検索フィルタ
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(S("inspector.search"), GUILayout.Width(60));
            _searchFilter = EditorGUILayout.TextField(_searchFilter);
            if (GUILayout.Button("×", GUILayout.Width(20)))
            {
                _searchFilter = "";
                GUI.FocusControl(null);
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button(S("custom_mappings.add_new")))
            {
                AddNewMapping(customMappingsProperty);
            }
            if (GUILayout.Button(S("custom_mappings.delete_all"), GUILayout.Width(80)))
            {
                if (EditorUtility.DisplayDialog(S("dialog.title"), S("dialog.delete_all.message"), S("common.yes"), S("common.no")))
                {
                    customMappingsProperty.ClearArray();
                }
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space();

            // マッピング数表示
            int mappingCount = customMappingsProperty.arraySize;
            int enabledCount = 0;
            for (int i = 0; i < mappingCount; i++)
            {
                if (customMappingsProperty.GetArrayElementAtIndex(i).FindPropertyRelative("enabled").boolValue)
                {
                    enabledCount++;
                }
            }
            EditorGUILayout.LabelField(S("custom_mappings.count", enabledCount, mappingCount));

            if (_component.outputNaming == BlendShapeNaming.ARKit &&
                HasEnabledUnifiedExpressionsOnlyMapping(customMappingsProperty))
            {
                DrawHelpBox(S("custom_mappings.ue_only_with_arkit_note"), MessageType.Info);
            }

            // マッピングリスト表示
            string normalizedFilter = string.IsNullOrWhiteSpace(_searchFilter)
                ? string.Empty
                : _searchFilter.Trim().ToLowerInvariant();

            int visibleCount = 0;
            float estimatedContentHeight = 0f;
            for (int i = 0; i < mappingCount; i++)
            {
                var mappingProperty = customMappingsProperty.GetArrayElementAtIndex(i);
                if (!IsMappingVisible(mappingProperty, normalizedFilter))
                {
                    continue;
                }

                visibleCount++;
                estimatedContentHeight += EstimateCustomMappingItemHeight(mappingProperty);
            }

            if (visibleCount == 0)
            {
                EditorGUILayout.LabelField(S("custom_mappings.none_matching"), EditorStyles.miniLabel);
                return;
            }

            bool useScrollView = estimatedContentHeight > 400f;
            if (useScrollView)
            {
                _scrollPosition = EditorGUILayout.BeginScrollView(_scrollPosition, GUILayout.Height(400f));
            }
            else
            {
                _scrollPosition = Vector2.zero;
            }

            for (int i = 0; i < customMappingsProperty.arraySize; i++)
            {
                var mappingProperty = customMappingsProperty.GetArrayElementAtIndex(i);
                if (!IsMappingVisible(mappingProperty, normalizedFilter))
                {
                    continue;
                }

                if (!DrawMappingItem(customMappingsProperty, i))
                {
                    // 要素を削除したため、以降のインデックスがずれる。この描画パスは打ち切る
                    break;
                }
            }

            if (useScrollView)
            {
                EditorGUILayout.EndScrollView();
            }
        }

        private bool IsMappingVisible(SerializedProperty mappingProperty, string normalizedFilter)
        {
            if (mappingProperty == null)
            {
                return false;
            }

            if (string.IsNullOrEmpty(normalizedFilter))
            {
                return true;
            }

            var arkitName = mappingProperty.FindPropertyRelative("arkitName").stringValue;
            if (!string.IsNullOrEmpty(arkitName) && arkitName.ToLowerInvariant().Contains(normalizedFilter))
            {
                return true;
            }

            var sourcesProperty = mappingProperty.FindPropertyRelative("sources");
            for (int i = 0; i < sourcesProperty.arraySize; i++)
            {
                var sourceName = sourcesProperty.GetArrayElementAtIndex(i)
                    .FindPropertyRelative("blendShapeName").stringValue;
                if (!string.IsNullOrEmpty(sourceName) && sourceName.ToLowerInvariant().Contains(normalizedFilter))
                {
                    return true;
                }
            }

            return false;
        }

        private float EstimateCustomMappingItemHeight(SerializedProperty mappingProperty)
        {
            int sourceCount = mappingProperty.FindPropertyRelative("sources").arraySize;
            // helpBoxのヘッダー1行 + source行 + 余白の概算
            return 46f + (sourceCount * 22f);
        }

        /// <summary>
        /// カスタムマッピングに設定済みのARKit名を列挙する（空白のみの要素は除外）。
        /// 名前は加工しない。生成側と同じ規則で扱わないと、重複判定や使用済み判定が実挙動とずれる
        /// </summary>
        /// <param name="enabledOnly">
        /// 有効なマッピングだけを対象にするか。
        /// 重複判定は生成側と同じく無効なマッピングを読み飛ばすためtrueを渡す。
        /// 一方、既存の行と同名の行を作らないための使用済み判定は、無効な行も一覧に見えている以上は対象に含める
        /// </param>
        private static IEnumerable<string> EnumerateArkitNames(
            SerializedProperty customMappingsProperty,
            bool enabledOnly = false)
        {
            for (int i = 0; i < customMappingsProperty.arraySize; i++)
            {
                var mappingProperty = customMappingsProperty.GetArrayElementAtIndex(i);
                if (enabledOnly && !mappingProperty.FindPropertyRelative("enabled").boolValue)
                {
                    continue;
                }

                var arkitName = mappingProperty.FindPropertyRelative("arkitName").stringValue;
                if (!string.IsNullOrWhiteSpace(arkitName))
                {
                    yield return arkitName;
                }
            }
        }

        /// <summary>
        /// 指定のマッピングでは選べないARKit名を集める。
        /// 選ぶと重複エラーになる名前だけを対象にするため、有効な他のマッピングが使っている名前を返す。
        /// 編集中のマッピング自体が無効なら、どの名前を選んでも重複にならないので何も制限しない
        /// （同じARKit名の差し替え候補を、無効のまま用意できる）
        /// </summary>
        private static HashSet<string> GetArkitNamesBlockedForMapping(
            SerializedProperty customMappingsProperty,
            int mappingIndex)
        {
            var blocked = new HashSet<string>();

            var targetProperty = customMappingsProperty.GetArrayElementAtIndex(mappingIndex);
            if (!targetProperty.FindPropertyRelative("enabled").boolValue)
            {
                return blocked;
            }

            for (int i = 0; i < customMappingsProperty.arraySize; i++)
            {
                if (i == mappingIndex)
                {
                    continue;
                }

                var mappingProperty = customMappingsProperty.GetArrayElementAtIndex(i);
                if (!mappingProperty.FindPropertyRelative("enabled").boolValue)
                {
                    continue;
                }

                var arkitName = mappingProperty.FindPropertyRelative("arkitName").stringValue;
                if (!string.IsNullOrWhiteSpace(arkitName))
                {
                    blocked.Add(arkitName);
                }
            }

            return blocked;
        }

        /// <summary>
        /// 有効なカスタムマッピングに、UE専用キーを生成先にしたものがあるか
        /// </summary>
        private static bool HasEnabledUnifiedExpressionsOnlyMapping(SerializedProperty customMappingsProperty)
        {
            foreach (var name in EnumerateArkitNames(customMappingsProperty, enabledOnly: true))
            {
                if (UnifiedExpressionsOnlyTable.Contains(name))
                {
                    return true;
                }
            }

            return false;
        }

        private string GetFirstUnusedArkitName(SerializedProperty customMappingsProperty)
        {
            var usedNames = new HashSet<string>(EnumerateArkitNames(customMappingsProperty));

            foreach (var arkitName in ARKitBlendShapeNames.GetAll())
            {
                if (!usedNames.Contains(arkitName))
                {
                    return arkitName;
                }
            }

            return null;
        }

        private void AddCategoryMappings(SerializedProperty customMappingsProperty, string[] arkitNames)
        {
            var usedNames = new HashSet<string>(EnumerateArkitNames(customMappingsProperty));

            foreach (var name in arkitNames)
            {
                if (!usedNames.Add(name))
                {
                    continue;
                }

                AppendMappingElement(customMappingsProperty, name);
            }
        }

        private static void AppendMappingElement(SerializedProperty customMappingsProperty, string arkitName)
        {
            int index = customMappingsProperty.arraySize;
            customMappingsProperty.InsertArrayElementAtIndex(index);

            // InsertArrayElementAtIndexは直前の要素を複製するため、明示的に初期化する
            var mappingProperty = customMappingsProperty.GetArrayElementAtIndex(index);
            mappingProperty.FindPropertyRelative("arkitName").stringValue = arkitName;
            mappingProperty.FindPropertyRelative("enabled").boolValue = true;
            mappingProperty.FindPropertyRelative("sources").ClearArray();
        }

        /// <summary>
        /// マッピング1件を描画する。要素を削除した場合はfalse（呼び出し元は列挙を打ち切る）
        /// </summary>
        private bool DrawMappingItem(SerializedProperty customMappingsProperty, int index)
        {
            var mappingProperty = customMappingsProperty.GetArrayElementAtIndex(index);
            var enabledProperty = mappingProperty.FindPropertyRelative("enabled");
            var arkitNameProperty = mappingProperty.FindPropertyRelative("arkitName");
            var sourcesProperty = mappingProperty.FindPropertyRelative("sources");

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            // ヘッダー行
            EditorGUILayout.BeginHorizontal();

            int outerIndentLevel = EditorGUI.indentLevel;
            EditorGUI.indentLevel = 0;

            bool newEnabled = EditorGUILayout.Toggle(
                enabledProperty.boolValue, GUILayout.Width(MappingToggleWidth));
            if (newEnabled != enabledProperty.boolValue)
            {
                enabledProperty.boolValue = newEnabled;
            }

            // ARKit名の選択
            string arkitNameLabel = ArkitNameSearchDropdown.BuildButtonLabel(arkitNameProperty.stringValue);
            if (DrawDropdownButton(arkitNameLabel, out var arkitNameRect))
            {
                ShowArkitNameDropdown(arkitNameRect, customMappingsProperty, index, arkitNameProperty);
            }

            if (GUILayout.Button("+", GUILayout.Width(25)))
            {
                AppendSourceElement(sourcesProperty);
            }

            bool removed = false;
            if (GUILayout.Button("×", GUILayout.Width(25)))
            {
                customMappingsProperty.DeleteArrayElementAtIndex(index);
                removed = true;
            }

            EditorGUI.indentLevel = outerIndentLevel;
            EditorGUILayout.EndHorizontal();

            if (removed)
            {
                EditorGUILayout.EndVertical();
                return false;
            }

            // ソースBlendShape（ドロップダウンの左端をヘッダー行のARKit名に揃える）
            for (int j = 0; j < sourcesProperty.arraySize; j++)
            {
                // カスタムマッピングのSideは左右分割がOFFのとき生成側で無視される
                if (!DrawSourceItem(
                        sourcesProperty,
                        j,
                        MappingToggleWidth,
                        sideAppliesNow: IsLeftRightSplitEnabled()))
                {
                    break;
                }
            }

            EditorGUILayout.EndVertical();
            return true;
        }

        /// <summary>
        /// 自動マッピングの版を描画する。
        /// 既存のコンポーネントは更新後もv1のままなので、v1のあいだだけv2があることを知らせる
        /// </summary>
        private void DrawMappingVersion()
        {
            var versionProperty = serializedObject.FindProperty("mappingVersion");
            var tooltip = S("prop.mapping_version.tooltip");
            var labels = new[]
            {
                new GUIContent(S("enum.mapping_version.v1"), tooltip),
                new GUIContent(S("enum.mapping_version.v2"), tooltip),
            };

            int newIndex = EditorGUILayout.Popup(G("prop.mapping_version"), versionProperty.enumValueIndex, labels);
            if (newIndex != versionProperty.enumValueIndex)
            {
                versionProperty.enumValueIndex = newIndex;
            }

            if (versionProperty.enumValueIndex == (int)AutoMappingVersion.V1)
            {
                DrawHelpBox(S("inspector.mapping_version.v2_available"), MessageType.Info);
            }
        }

        /// <summary>
        /// 編集途中の値を見るためserializedObject側から取る
        /// </summary>
        private AutoMappingVersion CurrentMappingVersion()
        {
            var property = serializedObject.FindProperty("mappingVersion");
            return property != null && property.enumValueIndex == (int)AutoMappingVersion.V2
                ? AutoMappingVersion.V2
                : AutoMappingVersion.V1;
        }

        /// <summary>
        /// 出力名の種別を描画する。
        /// ARKit以外を選んでいるあいだは、Unified Expressions名の変換元についての説明を出す
        /// </summary>
        private void DrawOutputNaming()
        {
            var namingProperty = serializedObject.FindProperty("outputNaming");
            var tooltip = S("prop.output_naming.tooltip");
            var labels = new[]
            {
                new GUIContent(S("enum.naming.arkit"), tooltip),
                new GUIContent(S("enum.naming.unified_expressions"), tooltip),
                new GUIContent(S("enum.naming.both"), tooltip),
            };

            int newIndex = EditorGUILayout.Popup(G("prop.output_naming"), namingProperty.enumValueIndex, labels);
            if (newIndex != namingProperty.enumValueIndex)
            {
                namingProperty.enumValueIndex = newIndex;
            }

            if (namingProperty.enumValueIndex != (int)BlendShapeNaming.ARKit)
            {
                DrawHelpBox(S("inspector.output_naming.source_note"), MessageType.Info);
            }
            if (namingProperty.enumValueIndex == (int)BlendShapeNaming.Both)
            {
                DrawHelpBox(S("inspector.output_naming.both_note"), MessageType.Info);
            }

            // UE専用キーの自動生成は、UE名を出すときだけ働く。ARKitのあいだは値を保ったままグレーアウトする
            var generateUeOnlyProperty = serializedObject.FindProperty("generateUnifiedExpressionsOnlyShapes");
            using (new EditorGUI.DisabledScope(namingProperty.enumValueIndex == (int)BlendShapeNaming.ARKit))
            {
                EditorGUILayout.PropertyField(generateUeOnlyProperty, G("prop.generate_ue_only"));
            }
            bool generatesUeOnly = generateUeOnlyProperty.boolValue
                && namingProperty.enumValueIndex != (int)BlendShapeNaming.ARKit;
            if (generatesUeOnly)
            {
                DrawHelpBox(S("inspector.generate_ue_only.note"), MessageType.Info);
            }

            // 瞳孔の設定は、瞳孔のキーを自動マッピングで生成するときだけ働く。口の手続き的生成の強度と同じく、
            // 働かないあいだも値を保ったままグレーアウトして、設定があることは見えるようにする
            using (new EditorGUI.DisabledScope(!generatesUeOnly))
            {
                EditorGUI.indentLevel++;

                // 黒目だけを動かすシェイプキーの設定は、チェックボックスの下にまとめる。
                // 元にするシェイプキーと強さは、チェックを外しているあいだは使われない
                var usePupilOnlyProperty = serializedObject.FindProperty("usePupilOnlyShapes");
                EditorGUILayout.PropertyField(usePupilOnlyProperty, G("prop.use_pupil_only_shapes"));
                using (new EditorGUI.DisabledScope(!usePupilOnlyProperty.boolValue))
                {
                    EditorGUI.indentLevel++;
                    DrawPupilOnlySourceField(
                        serializedObject.FindProperty("pupilOnlyConstrictSource"),
                        G("prop.pupil_only_constrict_source"),
                        constrict: true);
                    DrawPupilOnlySourceField(
                        serializedObject.FindProperty("pupilOnlyDilationSource"),
                        G("prop.pupil_only_dilation_source"),
                        constrict: false);
                    EditorGUILayout.PropertyField(
                        serializedObject.FindProperty("pupilOnlyConstrictIntensity"),
                        G("prop.pupil_only_constrict_intensity"));
                    EditorGUILayout.PropertyField(
                        serializedObject.FindProperty("pupilOnlyDilationIntensity"),
                        G("prop.pupil_only_dilation_intensity"));
                    EditorGUI.indentLevel--;
                }

                EditorGUILayout.PropertyField(
                    serializedObject.FindProperty("pupilConstrictIntensity"),
                    G("prop.pupil_constrict_intensity"));
                EditorGUILayout.PropertyField(
                    serializedObject.FindProperty("pupilDilationIntensity"),
                    G("prop.pupil_dilation_intensity"));
                EditorGUI.indentLevel--;
            }

            var writeSetProperty = serializedObject.FindProperty("writeFaceTrackingBlendshapesSet");
            EditorGUILayout.PropertyField(writeSetProperty, G("prop.write_face_tracking_set"));
            if (writeSetProperty.boolValue)
            {
                DrawHelpBox(S("inspector.face_tracking_set.note"), MessageType.Info);
            }
        }

        /// <summary>
        /// 設定欄のラベル幅を求める。既定の幅より狭くはせず、入力欄にMinFieldWidthを残せる範囲で最長のラベルに合わせる
        /// </summary>
        private static float CalcSettingLabelWidth()
        {
            // インスペクターが既定で使う幅と同じ式
            float defaultWidth = Mathf.Max(EditorGUIUtility.currentViewWidth * 0.45f - 40f, 120f);

            float longest = 0f;
            foreach (var key in SettingLabelKeys)
            {
                longest = Mathf.Max(longest, EditorStyles.label.CalcSize(G(key)).x);
            }

            // 打ち消し強度は1段インデントされるため、その分とラベル右の余白を足す
            float wanted = longest + IndentWidth + 8f;
            float max = EditorGUIUtility.currentViewWidth - MinFieldWidth;
            return Mathf.Max(defaultWidth, Mathf.Min(wanted, max));
        }

        /// <summary>
        /// 有効なカスタムマッピングのうち、指定したARKit名のソースがメッシュに1つでもあるか
        /// </summary>
        private bool HasCustomSourceInMesh(string arkitName, HashSet<string> sourceShapeNames)
        {
            foreach (var mapping in _component.customMappings)
            {
                if (mapping == null || !mapping.enabled || mapping.arkitName != arkitName || mapping.sources == null)
                {
                    continue;
                }

                foreach (var source in mapping.sources)
                {
                    if (source != null && !string.IsNullOrEmpty(source.blendShapeName) &&
                        sourceShapeNames.Contains(source.blendShapeName))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static void DrawSectionHeader(string text)
        {
            EditorGUILayout.Space(SectionSpacing);
            EditorGUILayout.LabelField(text, EditorStyles.boldLabel);
        }

        private static void DrawHelpBox(string message, MessageType type)
        {
            EditorGUILayout.HelpBox(message, type);
            EditorGUILayout.Space(HelpBoxSpacing);
        }

        /// <summary>
        /// 左右分割が有効か。編集途中の値を見るためserializedObject側から取る
        /// </summary>
        private bool IsLeftRightSplitEnabled()
        {
            var property = serializedObject.FindProperty("enableLeftRightSplit");
            return property == null || property.boolValue;
        }

        /// <summary>
        /// ソースBlendShape1件を描画する。要素を削除した場合はfalse（呼び出し元は列挙を打ち切る）
        /// </summary>
        /// <param name="sideAppliesNow">
        /// 現在の設定でSideが生成に効くか。効かない場合はドロップダウンを非活性にして無視されることを示す
        /// </param>
        private bool DrawSourceItem(
            SerializedProperty sourcesProperty,
            int sourceIndex,
            float leadingSpace = 0f,
            string sideTooltipKey = "enum.side.tooltip",
            bool sideAppliesNow = true)
        {
            var sourceProperty = sourcesProperty.GetArrayElementAtIndex(sourceIndex);
            var blendShapeNameProperty = sourceProperty.FindPropertyRelative("blendShapeName");
            var weightProperty = sourceProperty.FindPropertyRelative("weight");
            var sideProperty = sourceProperty.FindPropertyRelative("side");

            EditorGUILayout.BeginHorizontal();

            int outerIndentLevel = EditorGUI.indentLevel;
            EditorGUI.indentLevel = 0;

            if (leadingSpace > 0f)
            {
                GUILayout.Space(leadingSpace);
            }

            // BlendShape名の選択
            if (_availableBlendShapes.Count > 0)
            {
                string label = BlendShapeSearchDropdown.BuildButtonLabel(
                    blendShapeNameProperty.stringValue, _availableBlendShapes);
                if (DrawDropdownButton(label, out var buttonRect))
                {
                    ShowBlendShapeDropdown(buttonRect, blendShapeNameProperty);
                }
            }
            else
            {
                string newName = EditorGUILayout.TextField(blendShapeNameProperty.stringValue);
                if (newName != blendShapeNameProperty.stringValue)
                {
                    blendShapeNameProperty.stringValue = newName;
                }
            }

            // 重み
            EditorGUILayout.LabelField("×", GUILayout.Width(15));
            float newWeight = EditorGUILayout.Slider(weightProperty.floatValue, -2f, 2f, GUILayout.Width(100));
            if (Mathf.Abs(newWeight - weightProperty.floatValue) > 0.0001f)
            {
                weightProperty.floatValue = newWeight;
            }

            // 左右適用範囲
            var sideTooltip = S(sideAppliesNow ? sideTooltipKey : "enum.side.split_off.tooltip");
            var sideLabels = new[]
            {
                new GUIContent(S("enum.side.both"), sideTooltip),
                new GUIContent(S("enum.side.left_only"), sideTooltip),
                new GUIContent(S("enum.side.right_only"), sideTooltip),
            };
            // 値そのものは保持したまま、効いていないことを非活性表示で示す
            using (new EditorGUI.DisabledScope(!sideAppliesNow))
            {
                int newSide = EditorGUILayout.Popup(sideProperty.enumValueIndex, sideLabels, GUILayout.Width(70));
                if (newSide != sideProperty.enumValueIndex)
                {
                    sideProperty.enumValueIndex = newSide;
                }
            }

            bool removed = false;

            // 削除ボタン
            if (GUILayout.Button("－", GUILayout.Width(25)))
            {
                sourcesProperty.DeleteArrayElementAtIndex(sourceIndex);
                removed = true;
            }

            EditorGUI.indentLevel = outerIndentLevel;

            EditorGUILayout.EndHorizontal();
            return !removed;
        }

        /// <summary>
        /// ドロップダウンを開くボタンを描画する。押された場合はtrue（buttonRectは表示位置として使う）
        /// </summary>
        private static bool DrawDropdownButton(string label, out Rect buttonRect)
        {
            var content = new GUIContent(label, label);

            // BlendShape名のラベルによって右側のコントロールが範囲外に押し出されるのを防ぐ
            buttonRect = GUILayoutUtility.GetRect(
                content,
                EditorStyles.popup,
                GUILayout.ExpandWidth(true),
                GUILayout.MinWidth(EditorGUIUtility.fieldWidth));

            return EditorGUI.DropdownButton(buttonRect, content, FocusType.Keyboard, EditorStyles.popup);
        }

        /// <summary>
        /// 黒目のシェイプキーを1つ選ぶ欄。空のままなら慣用の名前から探すので、空のときは探した結果を表示する。
        /// 見つかったかどうかが生成前に分からないと、名前の違うアバターで指定が要ることに気付けない。
        /// メッシュが未設定でシェイプキーの一覧が無いときは、名前を直接入力できるようにする
        /// </summary>
        private void DrawPupilOnlySourceField(SerializedProperty property, GUIContent label, bool constrict)
        {
            var rect = EditorGUI.PrefixLabel(EditorGUILayout.GetControlRect(), label);

            int outerIndentLevel = EditorGUI.indentLevel;
            EditorGUI.indentLevel = 0;

            if (_availableBlendShapes.Count > 0)
            {
                string text = BuildPupilOnlySourceLabel(property.stringValue, constrict);
                if (EditorGUI.DropdownButton(rect, new GUIContent(text, text), FocusType.Keyboard, EditorStyles.popup))
                {
                    ShowBlendShapeDropdown(rect, property);
                }
            }
            else
            {
                property.stringValue = EditorGUI.TextField(rect, property.stringValue);
            }

            EditorGUI.indentLevel = outerIndentLevel;
        }

        /// <summary>
        /// 黒目のシェイプキーの欄に出す文字列。指定があればその名前、空なら自動で探した結果を返す。
        /// 黒目のシェイプキーが無く虹彩ごと動かすものへ戻る場合は、戻った先の名前も出す
        /// </summary>
        private string BuildPupilOnlySourceLabel(string specified, bool constrict)
        {
            if (!string.IsNullOrEmpty(specified))
            {
                return BlendShapeSearchDropdown.BuildButtonLabel(specified, _availableBlendShapes);
            }

            var resolution = UnifiedExpressionsOnlyTable.ResolvePupilSource(
                _availableBlendShapes,
                PupilSourceSettings.AllCandidates,
                constrict);
            switch (resolution.Kind)
            {
                case PupilSourceKind.PupilOnly:
                    return string.Format(S("pupil_only_source.auto_found"), resolution.Name);
                case PupilSourceKind.WholeIris:
                    return string.Format(S("pupil_only_source.auto_whole_iris"), resolution.Name);
                default:
                    return S("pupil_only_source.auto_not_found");
            }
        }

        private void ShowBlendShapeDropdown(Rect buttonRect, SerializedProperty blendShapeNameProperty)
        {
            RefreshBlendShapeList();

            var dropdown = new BlendShapeSearchDropdown(
                new AdvancedDropdownState(),
                _availableBlendShapes,
                blendShapeNameProperty.stringValue,
                CreateSelectionCallback(blendShapeNameProperty));

            dropdown.Open(buttonRect);
        }

        private void ShowArkitNameDropdown(
            Rect buttonRect,
            SerializedProperty customMappingsProperty,
            int mappingIndex,
            SerializedProperty arkitNameProperty)
        {
            var dropdown = new ArkitNameSearchDropdown(
                new AdvancedDropdownState(),
                ARKitBlendShapeNames.GetAll(),
                GetArkitNamesBlockedForMapping(customMappingsProperty, mappingIndex),
                arkitNameProperty.stringValue,
                CreateSelectionCallback(arkitNameProperty),
                UnifiedExpressionsOnlyBlendShapeNames.GetAll());

            dropdown.Open(buttonRect);
        }

        private Action<string> CreateSelectionCallback(SerializedProperty property)
        {
            string propertyPath = property.propertyPath;

            return selectedValue =>
            {
                if (this == null)
                {
                    return;
                }

                _pendingSelectionPropertyPath = propertyPath;
                _pendingSelectionValue = selectedValue;
                Repaint();
            };
        }

        private void ApplyPendingDropdownSelection()
        {
            if (_pendingSelectionPropertyPath == null)
            {
                return;
            }

            var property = serializedObject.FindProperty(_pendingSelectionPropertyPath);
            if (property != null && property.propertyType == SerializedPropertyType.String)
            {
                property.stringValue = _pendingSelectionValue;
            }

            _pendingSelectionPropertyPath = null;
            _pendingSelectionValue = null;
        }

        private static void AppendSourceElement(SerializedProperty sourcesProperty)
        {
            int index = sourcesProperty.arraySize;
            sourcesProperty.InsertArrayElementAtIndex(index);

            // InsertArrayElementAtIndexは直前の要素を複製するため、明示的に初期化する
            var sourceProperty = sourcesProperty.GetArrayElementAtIndex(index);
            sourceProperty.FindPropertyRelative("blendShapeName").stringValue = string.Empty;
            sourceProperty.FindPropertyRelative("weight").floatValue = 1.0f;
            sourceProperty.FindPropertyRelative("side").enumValueIndex = (int)BlendShapeSide.Both;
        }

        private void DrawMouthCancellationUI()
        {
            EditorGUILayout.PropertyField(
                serializedObject.FindProperty("mouthCancellationStrength"),
                G("prop.mouth_cancellation_strength"));

            // 打ち消し対象（アバター側で常時適用しているBlendShape）
            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField(S("mouth_cancellation.sources.label"), EditorStyles.miniBoldLabel);
            EditorGUILayout.LabelField(S("mouth_cancellation.sources.hint"), EditorStyles.miniLabel);

            var sourcesProperty = serializedObject.FindProperty("mouthCancellationSources");
            if (sourcesProperty.arraySize == 0)
            {
                EditorGUILayout.LabelField(S("mouth_cancellation.sources.empty"), EditorStyles.miniLabel);
            }

            // DrawSourceItemは行内のインデントを無効にするため周囲の要素と揃うようにインデントさせる
            float indentSpace = EditorGUI.indentLevel * IndentWidth;

            for (int i = 0; i < sourcesProperty.arraySize; i++)
            {
                // 打ち消し元のSideは左右分割の設定と独立に適用されるため、別の説明を出す
                if (!DrawSourceItem(sourcesProperty, i, indentSpace, "enum.side.cancellation.tooltip"))
                {
                    // 要素を削除したため、以降のインデックスがずれる。この描画パスは打ち切る
                    break;
                }
            }

            if (GUILayout.Button(S("mouth_cancellation.sources.add")))
            {
                AppendSourceElement(sourcesProperty);
            }

            // 焼き込み先のARKit BlendShape
            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField(S("mouth_cancellation.targets.label"), EditorStyles.miniBoldLabel);
            DrawMouthCancellationTargets();
        }

        private void DrawMouthCancellationTargets()
        {
            var targetsProperty = serializedObject.FindProperty("mouthCancellationTargets");
            var selectableNames = ARKitBlendShapeNames.Mouth;

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button(S("mouth_cancellation.targets.select_all"), EditorStyles.miniButton))
            {
                targetsProperty.ClearArray();
                foreach (var arkitName in selectableNames)
                {
                    AppendStringElement(targetsProperty, arkitName);
                }
            }
            if (GUILayout.Button(S("mouth_cancellation.targets.clear"), EditorStyles.miniButton))
            {
                targetsProperty.ClearArray();
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.LabelField(
                S("mouth_cancellation.targets.count", targetsProperty.arraySize, selectableNames.Length),
                EditorStyles.miniLabel);

            if (targetsProperty.arraySize == 0)
            {
                DrawHelpBox(S("mouth_cancellation.targets.none_warning"), MessageType.Warning);
            }
            else if (targetsProperty.arraySize > 1)
            {
                // 同時適用時は打ち消しが重なって過剰になるため、対象は絞ることを推奨する
                DrawHelpBox(S("mouth_cancellation.targets.overshoot_warning"), MessageType.Warning);
            }

            _mouthCancellationTargetScrollPosition = EditorGUILayout.BeginScrollView(
                _mouthCancellationTargetScrollPosition,
                GUILayout.Height(150f));

            foreach (var arkitName in selectableNames)
            {
                int existingIndex = IndexOfStringElement(targetsProperty, arkitName);
                bool isSelected = existingIndex >= 0;
                bool newSelected = EditorGUILayout.ToggleLeft(arkitName, isSelected);
                if (newSelected == isSelected)
                {
                    continue;
                }

                if (newSelected)
                {
                    AppendStringElement(targetsProperty, arkitName);
                }
                else
                {
                    targetsProperty.DeleteArrayElementAtIndex(existingIndex);
                }
            }

            EditorGUILayout.EndScrollView();
        }

        private static int IndexOfStringElement(SerializedProperty arrayProperty, string value)
        {
            for (int i = 0; i < arrayProperty.arraySize; i++)
            {
                if (string.Equals(arrayProperty.GetArrayElementAtIndex(i).stringValue, value))
                {
                    return i;
                }
            }

            return -1;
        }

        private static void AppendStringElement(SerializedProperty arrayProperty, string value)
        {
            int index = arrayProperty.arraySize;
            arrayProperty.InsertArrayElementAtIndex(index);
            arrayProperty.GetArrayElementAtIndex(index).stringValue = value;
        }

        private void AddNewMapping(SerializedProperty customMappingsProperty)
        {
            string firstUnusedArkitName = GetFirstUnusedArkitName(customMappingsProperty);
            if (string.IsNullOrEmpty(firstUnusedArkitName))
            {
                EditorUtility.DisplayDialog(
                    S("dialog.title"),
                    S("dialog.no_available_name.message"),
                    S("common.ok"));
                return;
            }

            AppendMappingElement(customMappingsProperty, firstUnusedArkitName);
        }

        /// <summary>
        /// VRChat標準の表情のみを使用したカスタムマッピングを設定
        /// MMD用シェイプキーが存在しないアバター向け
        /// </summary>
        private void ApplyVRChatStandardPreset()
        {
            // BlendShapeリストを先に更新
            RefreshBlendShapeList();

            // 変更はOnInspectorGUI末尾のApplyModifiedPropertiesでまとめて適用される
            var customMappingsProperty = serializedObject.FindProperty("customMappings");
            customMappingsProperty.ClearArray();

            // === 目 (Eye) ===
            // vrc.blink または vrc_blink を自動検出
            string blinkName = FindVrcBlendShape("vrc.blink", "vrc_blink");
            AddPresetMappingSerialized(customMappingsProperty, "eyeBlinkLeft", blinkName, 1.0f, BlendShapeSide.LeftOnly);
            AddPresetMappingSerialized(customMappingsProperty, "eyeBlinkRight", blinkName, 1.0f, BlendShapeSide.RightOnly);

            // === 口 - 母音系 (Mouth Vowels) ===
            string vAa = FindVrcBlendShape("vrc.v_aa", "vrc_v_aa");
            string vOu = FindVrcBlendShape("vrc.v_ou", "vrc_v_ou");
            string vIh = FindVrcBlendShape("vrc.v_ih", "vrc_v_ih");
            string vNn = FindVrcBlendShape("vrc.v_nn", "vrc_v_nn");
            string vCh = FindVrcBlendShape("vrc.v_ch", "vrc_v_ch");
            string vOh = FindVrcBlendShape("vrc.v_oh", "vrc_v_oh");

            AddPresetMappingSerialized(customMappingsProperty, "jawOpen", vAa, 0.7f, BlendShapeSide.Both);
            AddPresetMappingSerialized(customMappingsProperty, "mouthFunnel", vOu, 1.0f, BlendShapeSide.Both);
            // mouthPuckerは「う」から生成すると口元が破綻しやすいためプリセットには含めない
            AddPresetMappingSerialized(customMappingsProperty, "mouthUpperUpLeft", vIh, 1.0f, BlendShapeSide.LeftOnly);
            AddPresetMappingSerialized(customMappingsProperty, "mouthUpperUpRight", vIh, 1.0f, BlendShapeSide.RightOnly);
            AddPresetMappingSerialized(customMappingsProperty, "mouthLowerDownLeft", vAa, 0.6f, BlendShapeSide.LeftOnly);
            AddPresetMappingSerialized(customMappingsProperty, "mouthLowerDownRight", vAa, 0.6f, BlendShapeSide.RightOnly);
            AddPresetMappingSerialized(customMappingsProperty, "mouthClose", vNn, 1.0f, BlendShapeSide.Both);
            AddPresetMappingSerialized(customMappingsProperty, "mouthShrugUpper", vCh, 1.0f, BlendShapeSide.Both);
            AddPresetMappingSerialized(customMappingsProperty, "mouthShrugLower", vOh, 0.5f, BlendShapeSide.Both);
            AddPresetMappingSerialized(customMappingsProperty, "mouthStretchLeft", vIh, 1.0f, BlendShapeSide.LeftOnly);
            AddPresetMappingSerialized(customMappingsProperty, "mouthStretchRight", vIh, 1.0f, BlendShapeSide.RightOnly);
            AddPresetMappingSerialized(customMappingsProperty, "mouthSmileLeft", vIh, 0.7f, BlendShapeSide.LeftOnly);
            AddPresetMappingSerialized(customMappingsProperty, "mouthSmileRight", vIh, 0.7f, BlendShapeSide.RightOnly);

            // === 視線系 (Eye Look) - 無効で追加（通常は手動設定が必要） ===
            foreach (var eyeLookName in ARKitBlendShapeNames.EyeLook)
            {
                AddPresetMappingSerialized(customMappingsProperty, eyeLookName, null, 0f, BlendShapeSide.Both, false);
            }

            if (_component.debugMode)
            {
                Debug.Log("[ARKitGenerator] " + S("log.preset_applied"));
            }
        }

        /// <summary>
        /// 複数の候補名からメッシュに存在するBlendShape名を検索
        /// </summary>
        private string FindVrcBlendShape(params string[] candidates)
        {
            foreach (var name in candidates)
            {
                if (_availableBlendShapes.Contains(name))
                {
                    return name;
                }
            }
            // 見つからない場合は最初の候補を返す
            return candidates.Length > 0 ? candidates[0] : null;
        }

        /// <summary>
        /// SerializedPropertyを使用してプリセットマッピングを追加
        /// </summary>
        private void AddPresetMappingSerialized(SerializedProperty customMappingsProperty, string arkitName, string sourceName, float weight, BlendShapeSide side, bool enabled = true)
        {
            int index = customMappingsProperty.arraySize;
            customMappingsProperty.InsertArrayElementAtIndex(index);
            var mappingProperty = customMappingsProperty.GetArrayElementAtIndex(index);

            var arkitNameProp = mappingProperty.FindPropertyRelative("arkitName");
            var enabledProp = mappingProperty.FindPropertyRelative("enabled");
            var sourcesProperty = mappingProperty.FindPropertyRelative("sources");

            arkitNameProp.stringValue = arkitName;
            enabledProp.boolValue = enabled;
            sourcesProperty.ClearArray();

            if (!string.IsNullOrEmpty(sourceName))
            {
                sourcesProperty.InsertArrayElementAtIndex(0);
                var sourceProperty = sourcesProperty.GetArrayElementAtIndex(0);

                var blendShapeNameProp = sourceProperty.FindPropertyRelative("blendShapeName");
                var weightProp = sourceProperty.FindPropertyRelative("weight");
                var sideProp = sourceProperty.FindPropertyRelative("side");

                blendShapeNameProp.stringValue = sourceName;
                weightProp.floatValue = weight;
                sideProp.enumValueIndex = (int)side;
            }
        }

        private void DrawPreviewUI()
        {
            // NDMFプレビュー ON/OFF ボタン
            DrawNdmfPreviewToggle();
            EditorGUILayout.Space(5);
            var targetRenderer = GetPreviewTargetRenderer();
            var isNdmfPreviewEnabled = ARKitBlendShapeGeneratorPreview.EnableNode.IsEnabled.Value;

            EditorGUILayout.Space(5);
            EditorGUILayout.LabelField(S("preview.realtime"), EditorStyles.boldLabel);

            int componentId = _component.GetInstanceID();
            ARKitBlendShapeGeneratorPreviewState.BeginEdit(componentId);
            var previewState = ARKitBlendShapeGeneratorPreviewState.Current;
            bool isActive = previewState.InteractiveEnabled && previewState.ActiveComponentInstanceId == componentId;

            if (!isActive)
            {
                return;
            }

            EditorGUILayout.BeginHorizontal();
            GUI.enabled = isActive;
            if (GUILayout.Button(S("preview.reset")))
            {
                ARKitBlendShapeGeneratorPreviewState.SetAllWeights(componentId, new string[0], 0f);
                previewState = ARKitBlendShapeGeneratorPreviewState.Current;
                _previewExpressionStrengths.Clear();
                SceneView.RepaintAll();
            }
            if (GUILayout.Button(S("preview.categories"), GUILayout.Width(90)))
            {
                ShowPreviewCategoryDropdown();
            }
            GUI.enabled = true;
            EditorGUILayout.EndHorizontal();

            var previewCategories = GetPreviewCategoriesWithCache(targetRenderer);
            if (previewCategories.TotalCount == 0)
            {
                return;
            }

            if (_showNdmfOffWarning && !isNdmfPreviewEnabled)
            {
                EditorGUILayout.HelpBox(S("preview.ndmf_off_warning"), MessageType.Warning);
            }

            _previewScrollPosition = EditorGUILayout.BeginScrollView(_previewScrollPosition, GUILayout.MaxHeight(260));
            if (_showPreviewExpressions)
            {
                DrawPreviewExpressions(previewCategories, componentId, ref previewState, isNdmfPreviewEnabled);
            }
            if (_showPreviewCategoryArkit)
            {
                DrawPreviewCategory(
                    S("preview.category.arkit"),
                    previewCategories.Arkit,
                    componentId,
                    ref previewState,
                    isNdmfPreviewEnabled);
            }
            if (_showPreviewCategoryUnifiedExpressions)
            {
                DrawPreviewCategory(
                    S("preview.category.unified_expressions"),
                    previewCategories.UnifiedExpressions,
                    componentId,
                    ref previewState,
                    isNdmfPreviewEnabled);
            }
            if (_showPreviewCategoryOther)
            {
                DrawPreviewCategory(
                    S("preview.category.other"),
                    previewCategories.Other,
                    componentId,
                    ref previewState,
                    isNdmfPreviewEnabled);
            }
            if (_showPreviewCategoryOriginal)
            {
                DrawPreviewCategory(
                    S("preview.category.original"),
                    previewCategories.Original,
                    componentId,
                    ref previewState,
                    isNdmfPreviewEnabled);
            }
            EditorGUILayout.EndScrollView();
        }

        /// <summary>
        /// テスト用の表情を、ほかの区分と同じスライダーの並びで描画する。
        /// スライダーは表情の強さで、その表情が動かすシェイプキーへ「表情の値 × 強さ」を入れる
        /// </summary>
        private void DrawPreviewExpressions(
            PreviewShapeCategories previewCategories,
            int componentId,
            ref ARKitBlendShapeGeneratorPreviewState.Snapshot previewState,
            bool isNdmfPreviewEnabled)
        {
            bool hasArkit = previewCategories.Arkit.Count > 0;
            bool hasUnifiedExpressions = previewCategories.UnifiedExpressions.Count > 0;
            if (!hasArkit && !hasUnifiedExpressions)
            {
                return;
            }

            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField(G("preview.expressions"), EditorStyles.miniBoldLabel);

            // 両方へ同時に入れると同じ形が二重に掛かるので、入れる先は片方だけにする
            var target = hasArkit ? PreviewShapeGroup.ARKit : PreviewShapeGroup.UnifiedExpressions;
            if (hasArkit && hasUnifiedExpressions)
            {
                var labels = new[]
                {
                    new GUIContent(S("preview.category.arkit")),
                    new GUIContent(S("preview.category.unified_expressions")),
                };
                int current = _previewExpressionTarget == PreviewShapeGroup.UnifiedExpressions ? 1 : 0;
                int selected = EditorGUILayout.Popup(G("preview.expressions.target"), current, labels);
                target = selected == 1 ? PreviewShapeGroup.UnifiedExpressions : PreviewShapeGroup.ARKit;
                if (selected != current)
                {
                    // 入れる先を替えたら、前の体系へ入れていた値を抜いてから入れ直す
                    var previous = _previewExpressionTarget;
                    _previewExpressionTarget = target;
                    ApplyPreviewExpressions(
                        previewCategories,
                        componentId,
                        ref previewState,
                        PreviewTestExpressions.Combine(
                            _previewExpressionStrengths, previous, AvailableNames(previewCategories, previous)).Keys);
                    SceneView.RepaintAll();
                }
            }

            _previewExpressionTarget = target;
            var available = AvailableNames(previewCategories, target);

            foreach (var expression in PreviewTestExpressions.GetAll())
            {
                var missing = new List<string>();
                var weights = PreviewTestExpressions.Resolve(expression, target, available, missing);
                _previewExpressionStrengths.TryGetValue(expression.Key, out float current);

                // 1つも入れられない表情は動かせないようにし、足りないキーはツールチップで知らせる
                var label = new GUIContent(
                    S("preview.expression." + expression.Key),
                    BuildPreviewExpressionTooltip(weights, missing));
                float next;
                using (new EditorGUI.DisabledScope(weights.Count == 0))
                {
                    EditorGUILayout.BeginHorizontal();
                    EditorGUILayout.LabelField(label, GUILayout.Width(180));
                    next = EditorGUILayout.Slider(current, 0f, 1f);
                    EditorGUILayout.EndHorizontal();
                }

                if (Mathf.Abs(next - current) <= 0.0001f)
                {
                    continue;
                }

                if (next <= 0.0001f)
                {
                    _previewExpressionStrengths.Remove(expression.Key);
                }
                else
                {
                    _previewExpressionStrengths[expression.Key] = next;
                }

                ApplyPreviewExpressions(previewCategories, componentId, ref previewState, weights.Keys);
                _showNdmfOffWarning = !isNdmfPreviewEnabled;
                SceneView.RepaintAll();
            }
        }

        private static HashSet<string> AvailableNames(PreviewShapeCategories previewCategories, PreviewShapeGroup group)
        {
            return PreviewTestExpressions.SelectAvailableNames(
                group,
                previewCategories.ArkitSet,
                previewCategories.UnifiedExpressionsSet);
        }

        /// <summary>
        /// 表情のスライダーの値を、シェイプキーごとの値へ反映する。
        ///
        /// 書き換えるのは、動かした表情が触るシェイプキー（touchedNames）と、いずれかの表情が
        /// 値を入れているシェイプキーだけ。それ以外の、個別のスライダーで入れた値は残す
        /// </summary>
        private void ApplyPreviewExpressions(
            PreviewShapeCategories previewCategories,
            int componentId,
            ref ARKitBlendShapeGeneratorPreviewState.Snapshot previewState,
            IEnumerable<string> touchedNames)
        {
            var combined = PreviewTestExpressions.Combine(
                _previewExpressionStrengths,
                _previewExpressionTarget,
                AvailableNames(previewCategories, _previewExpressionTarget));

            var weights = previewState.ActiveComponentInstanceId == componentId
                ? new Dictionary<string, float>(previewState.WeightsByArkitName)
                : new Dictionary<string, float>();
            foreach (var name in touchedNames)
            {
                weights.Remove(name);
            }
            foreach (var pair in combined)
            {
                weights[pair.Key] = pair.Value;
            }

            ARKitBlendShapeGeneratorPreviewState.ReplaceWeights(componentId, weights);
            previewState = ARKitBlendShapeGeneratorPreviewState.Current;
        }

        private static string BuildPreviewExpressionTooltip(Dictionary<string, float> weights, List<string> missing)
        {
            var lines = new List<string>();
            foreach (var pair in weights.OrderBy(pair => PreviewShapeGroups.GetOrder(pair.Key)))
            {
                lines.Add($"{pair.Key}: {pair.Value:0.##}");
            }

            if (missing.Count > 0)
            {
                lines.Add(S("preview.expressions.missing", string.Join(", ", missing)));
            }

            return string.Join("\n", lines);
        }

        private void ShowPreviewCategoryDropdown()
        {
            var menu = new GenericMenu();

            menu.AddItem(new GUIContent(S("preview.expressions")), _showPreviewExpressions, () =>
            {
                _showPreviewExpressions = !_showPreviewExpressions;
                Repaint();
            });
            menu.AddItem(new GUIContent(S("preview.category.arkit")), _showPreviewCategoryArkit, () =>
            {
                _showPreviewCategoryArkit = !_showPreviewCategoryArkit;
                Repaint();
            });
            menu.AddItem(
                new GUIContent(S("preview.category.unified_expressions")),
                _showPreviewCategoryUnifiedExpressions,
                () =>
                {
                    _showPreviewCategoryUnifiedExpressions = !_showPreviewCategoryUnifiedExpressions;
                    Repaint();
                });
            menu.AddItem(new GUIContent(S("preview.category.other")), _showPreviewCategoryOther, () =>
            {
                _showPreviewCategoryOther = !_showPreviewCategoryOther;
                Repaint();
            });
            menu.AddItem(new GUIContent(S("preview.category.original")), _showPreviewCategoryOriginal, () =>
            {
                _showPreviewCategoryOriginal = !_showPreviewCategoryOriginal;
                Repaint();
            });
            menu.ShowAsContext();
        }

        private SkinnedMeshRenderer GetPreviewTargetRenderer()
        {
            return GenerateBlendShapesUseCase.ResolveTargetRenderer(_component);
        }

        /// <summary>
        /// プレビューの一覧。名前の体系で分け、生成するものとメッシュに元からあるものを同じ区分に並べる
        /// （出力名が「両方」のときに、同じ形のARKit名とUnified Expressions名が混ざらないようにする）
        /// </summary>
        private sealed class PreviewShapeCategories
        {
            public readonly List<string> Arkit = new List<string>();
            public readonly List<string> UnifiedExpressions = new List<string>();

            /// <summary>どちらの名前でもない、カスタムマッピングで生成するもの</summary>
            public readonly List<string> Other = new List<string>();

            /// <summary>どちらの名前でもない、メッシュに元からあるもの</summary>
            public readonly List<string> Original = new List<string>();

            public readonly HashSet<string> ArkitSet = new HashSet<string>();
            public readonly HashSet<string> UnifiedExpressionsSet = new HashSet<string>();

            public int TotalCount => Arkit.Count + UnifiedExpressions.Count + Other.Count + Original.Count;

            /// <summary>
            /// 生成する名前とメッシュにある名前を区分へ振り分ける
            /// </summary>
            public void Fill(IEnumerable<string> generatedNames, IEnumerable<string> existingNames)
            {
                var generated = new HashSet<string>(generatedNames);
                var all = new HashSet<string>(generated);
                all.UnionWith(existingNames);

                foreach (var name in all)
                {
                    switch (PreviewShapeGroups.Classify(name))
                    {
                        case PreviewShapeGroup.ARKit:
                            Arkit.Add(name);
                            ArkitSet.Add(name);
                            break;
                        case PreviewShapeGroup.UnifiedExpressions:
                            UnifiedExpressions.Add(name);
                            UnifiedExpressionsSet.Add(name);
                            break;
                        default:
                            (generated.Contains(name) ? Other : Original).Add(name);
                            break;
                    }
                }

                // ARKit名とUnified Expressions名は部位の順、それ以外は名前の順
                Arkit.Sort((a, b) => PreviewShapeGroups.GetOrder(a).CompareTo(PreviewShapeGroups.GetOrder(b)));
                UnifiedExpressions.Sort(
                    (a, b) => PreviewShapeGroups.GetOrder(a).CompareTo(PreviewShapeGroups.GetOrder(b)));
                Other.Sort(string.CompareOrdinal);
                Original.Sort(string.CompareOrdinal);
            }
        }

        private void InvalidatePreviewCategoryCache()
        {
            _cachedPreviewCategories = null;
            _cachedPreviewConfigRevision = -1;
            _cachedPreviewRendererInstanceId = 0;
            _cachedPreviewMeshInstanceId = 0;
        }

        private PreviewShapeCategories GetPreviewCategoriesWithCache(SkinnedMeshRenderer targetRenderer)
        {
            int configRevision = ARKitBlendShapeGeneratorPreviewState.ComponentConfigRevision.Value;
            int rendererId = targetRenderer != null ? targetRenderer.GetInstanceID() : 0;
            int meshId = targetRenderer != null && targetRenderer.sharedMesh != null
                ? targetRenderer.sharedMesh.GetInstanceID()
                : 0;

            bool isCacheValid = _cachedPreviewCategories != null &&
                                _cachedPreviewConfigRevision == configRevision &&
                                _cachedPreviewRendererInstanceId == rendererId &&
                                _cachedPreviewMeshInstanceId == meshId;

            if (!isCacheValid)
            {
                _cachedPreviewCategories = BuildRealtimePreviewCategories(targetRenderer);
                _cachedPreviewConfigRevision = configRevision;
                _cachedPreviewRendererInstanceId = rendererId;
                _cachedPreviewMeshInstanceId = meshId;
            }

            return _cachedPreviewCategories;
        }

        private void DrawPreviewCategory(
            string title,
            List<string> shapeNames,
            int componentId,
            ref ARKitBlendShapeGeneratorPreviewState.Snapshot previewState,
            bool isNdmfPreviewEnabled)
        {
            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField(title, EditorStyles.miniBoldLabel);

            if (shapeNames == null || shapeNames.Count == 0)
            {
                EditorGUILayout.LabelField(S("preview.category.empty"), EditorStyles.miniLabel);
                return;
            }

            foreach (var shapeName in shapeNames)
            {
                float current = previewState.GetWeight(shapeName);

                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField(shapeName, GUILayout.Width(180));
                float next = EditorGUILayout.Slider(current, 0f, 1f);
                EditorGUILayout.EndHorizontal();

                if (Mathf.Abs(next - current) <= 0.0001f)
                {
                    continue;
                }

                ARKitBlendShapeGeneratorPreviewState.SetWeight(componentId, shapeName, next);
                previewState = ARKitBlendShapeGeneratorPreviewState.Current;
                if (!isNdmfPreviewEnabled)
                {
                    _showNdmfOffWarning = true;
                }
                else
                {
                    _showNdmfOffWarning = false;
                }
                SceneView.RepaintAll();
            }
        }

        private PreviewShapeCategories BuildRealtimePreviewCategories(SkinnedMeshRenderer targetRenderer)
        {
            var categories = new PreviewShapeCategories();
            var customSet = new HashSet<string>();
            var autoSet = new HashSet<string>();
            var customMappedNames = new HashSet<string>();
            var customMappings = _component.customMappings ?? new List<CustomBlendShapeMapping>();

            foreach (var mapping in customMappings)
            {
                // 生成側（CollectCustomMappings）と同じ空判定にする。
                // ここだけIsNullOrEmptyだと、生成されない空白のみの名前が
                // 空欄のスライダーとしてプレビューに並んでしまう
                if (mapping == null || !mapping.enabled || string.IsNullOrWhiteSpace(mapping.arkitName))
                {
                    continue;
                }

                if (mapping.sources == null || mapping.sources.Count == 0)
                {
                    continue;
                }

                customSet.Add(mapping.arkitName);
                customMappedNames.Add(mapping.arkitName);
            }

            if (targetRenderer == null || targetRenderer.sharedMesh == null)
            {
                categories.Fill(customSet, new string[0]);
                return categories;
            }

            // 空名シェイプは名前で指定できずウェイト操作も効かないため、プレビュー対象から除外する
            // （メッシュ上のデータとしてはそのまま保持される）
            var sourceShapeNames = new HashSet<string>();
            var allShapeNames = new string[targetRenderer.sharedMesh.blendShapeCount];
            for (int i = 0; i < allShapeNames.Length; i++)
            {
                var shapeName = targetRenderer.sharedMesh.GetBlendShapeName(i);
                allShapeNames[i] = shapeName;
                if (!string.IsNullOrEmpty(shapeName))
                {
                    sourceShapeNames.Add(shapeName);
                }
            }

            var processedAutoNames = new HashSet<string>();
            bool generatesUeOnly = UnifiedExpressionsOnlyTable.IsGenerationEnabled(
                _component.outputNaming,
                _component.generateUnifiedExpressionsOnlyShapes);
            foreach (var mapping in AutoMappingTables.WithUnifiedExpressionsOnly(
                         AutoMappingTables.ForNames(_component.mappingVersion, allShapeNames),
                         _component.outputNaming,
                         _component.generateUnifiedExpressionsOnlyShapes,
                         BlendShapeGenerationOptions.FromComponent(_component).PupilSources))
            {
                if (mapping == null || string.IsNullOrEmpty(mapping.arkitName) || mapping.sources == null)
                {
                    continue;
                }

                if (customMappedNames.Contains(mapping.arkitName))
                {
                    continue;
                }

                if (processedAutoNames.Contains(mapping.arkitName))
                {
                    continue;
                }

                bool hasAnySource = false;
                foreach (var source in mapping.sources)
                {
                    if (source == null || source.names == null)
                    {
                        continue;
                    }

                    foreach (var sourceName in source.names)
                    {
                        if (!string.IsNullOrEmpty(sourceName) && sourceShapeNames.Contains(sourceName))
                        {
                            hasAnySource = true;
                            break;
                        }
                    }

                    if (hasAnySource)
                    {
                        break;
                    }
                }

                if (!hasAnySource)
                {
                    continue;
                }

                autoSet.Add(mapping.arkitName);
                processedAutoNames.Add(mapping.arkitName);
            }

            // v2のmouthCloseは実際に使われるjawOpenの逆向きなので、自動マッピングの有無ではなく
            // jawOpenが作られるか、メッシュに既にあるかで決まる
            if (_component.mappingVersion == AutoMappingVersion.V2 &&
                !customMappedNames.Contains(ARKitMappingTableV2.MouthCloseName))
            {
                const string jawOpen = ARKitMappingTableV2.MouthCloseSourceName;
                bool hasJawOpen = customMappedNames.Contains(jawOpen)
                    ? HasCustomSourceInMesh(jawOpen, sourceShapeNames)
                    : autoSet.Contains(jawOpen);

                // 生成側は出力名ごとに相手を探すので、UE名を出すときは既存のJawOpenも相手になる。
                // 既存のjawOpenはUE名へ変換されて書き込まれるので、それも相手になる
                bool hasExistingJawOpen =
                    OutputBlendShapeNameTable
                        .Resolve(jawOpen, _component.outputNaming)
                        .Any(output => sourceShapeNames.Contains(output.Name)) ||
                    (_component.outputNaming != BlendShapeNaming.ARKit && sourceShapeNames.Contains(jawOpen));
                if (hasJawOpen || hasExistingJawOpen)
                {
                    autoSet.Add(ARKitMappingTableV2.MouthCloseName);
                }
                else
                {
                    autoSet.Remove(ARKitMappingTableV2.MouthCloseName);
                }
            }

            if (_component.enableProceduralMouthShapes &&
                ProceduralMouthShapeGenerator.HasMouthSource(sourceShapeNames))
            {
                var proceduralNames = new List<string>(ProceduralMouthShapeGenerator.TargetShapeNames);
                if (generatesUeOnly)
                {
                    proceduralNames.AddRange(ProceduralMouthShapeGenerator.UnifiedExpressionsOnlyTargetShapeNames);
                }

                foreach (var arkitName in proceduralNames)
                {
                    if (customMappedNames.Contains(arkitName) || autoSet.Contains(arkitName))
                    {
                        continue;
                    }

                    autoSet.Add(arkitName);
                }
            }

            // 出力名の種別で正準名から変換した名前でプレビューに並べる。
            // UE名を出すときは、メッシュに既にあるARKitシェイプキーも変換元になる
            var naming = _component.outputNaming;
            if (naming != BlendShapeNaming.ARKit)
            {
                foreach (var arkitName in ARKitBlendShapeNames.GetAll())
                {
                    if (sourceShapeNames.Contains(arkitName) && !customSet.Contains(arkitName))
                    {
                        autoSet.Add(arkitName);
                    }
                }
            }

            var customOutputs = ExpandOutputNames(customSet, naming, sourceShapeNames);
            var autoOutputs = ExpandOutputNames(autoSet, naming, sourceShapeNames);

            categories.Fill(customOutputs.Concat(autoOutputs), sourceShapeNames);

            return categories;
        }

        /// <summary>
        /// 正準名の集合を出力名へ展開する。
        /// 既存ARKitシェイプキーの変換ではARKit名の出力先が元のシェイプキーそのものになるため、
        /// 生成側と同じく、メッシュに既にあるARKit名は生成物として数えない
        /// </summary>
        private static HashSet<string> ExpandOutputNames(
            HashSet<string> arkitNames,
            BlendShapeNaming naming,
            HashSet<string> sourceShapeNames)
        {
            var result = new HashSet<string>();
            foreach (var arkitName in arkitNames)
            {
                foreach (var output in OutputBlendShapeNameTable.Resolve(arkitName, naming))
                {
                    if (output.Name == arkitName && naming != BlendShapeNaming.ARKit && sourceShapeNames.Contains(arkitName))
                    {
                        continue;
                    }

                    result.Add(output.Name);
                }
            }

            return result;
        }

        /// <summary>
        /// 自動マッピング一覧の1行を描画する。
        /// 対応シェイプキー名は通常のインスペクタ幅に収まらず右端で省略されるため、
        /// 全文をツールチップからも読めるようにする
        /// </summary>
        private static void DrawAutoMappingRow(string arkitName, string sources)
        {
            EditorGUILayout.LabelField(
                new GUIContent(arkitName, sources),
                new GUIContent(sources, sources));
        }

        /// <summary>
        /// ARKit名1件分の説明文を組み立てる。
        /// 候補はARKitMappingTableから生成し、手続き的生成で補える場合はその旨を後ろに付ける
        /// </summary>
        private static string DescribeAutoMappingEntry(AutoMappingEntry entry)
        {
            var sources = AutoMappingSummary.DescribeCandidates(entry, SideLabel);
            var description = string.IsNullOrEmpty(sources) ? string.Empty : "\u2190 " + sources;

            if (!entry.HasProceduralFallback)
            {
                return description;
            }

            return description + S(entry.ProceduralUsesTongueOut
                ? "auto_mappings.row.procedural_tongue"
                : "auto_mappings.row.procedural_fallback");
        }

        private static string SideLabel(BlendShapeSide side)
        {
            switch (side)
            {
                case BlendShapeSide.LeftOnly:
                    return S("enum.side.left_only");
                case BlendShapeSide.RightOnly:
                    return S("enum.side.right_only");
                default:
                    return S("enum.side.both");
            }
        }

        private void DrawAutoMappingsInfo()
        {
            EditorGUILayout.HelpBox(S("auto_mappings.description"), MessageType.Info);

            // 表示は対応表から生成する（手書きすると実装とずれるため）
            var version = CurrentMappingVersion();
            if (version == AutoMappingVersion.V2)
            {
                EditorGUILayout.HelpBox(S("auto_mappings.description.v2"), MessageType.Info);
            }

            if (!_autoMappingCategories.TryGetValue(version, out var categories))
            {
                categories = AutoMappingSummary.Build(version);
                _autoMappingCategories[version] = categories;
            }

            foreach (var category in categories)
            {
                if (!_autoMappingFolds.TryGetValue(category.Key, out bool expanded))
                {
                    expanded = false;
                }

                expanded = EditorGUILayout.Foldout(expanded, S("auto_mappings.fold." + category.Key));
                _autoMappingFolds[category.Key] = expanded;

                if (!expanded)
                {
                    continue;
                }

                EditorGUI.indentLevel++;
                foreach (var entry in category.Entries)
                {
                    DrawAutoMappingRow(entry.ArkitName, DescribeAutoMappingEntry(entry));
                }
                EditorGUI.indentLevel--;
            }
        }
    }
}
