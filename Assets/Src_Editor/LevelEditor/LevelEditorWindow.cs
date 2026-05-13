using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace WJ.Editor {

    // 关卡配置可视化编辑窗口：左侧列表选关卡，右侧编辑字段
    public class LevelEditorWindow : EditorWindow {

        List<LevelConfigSO> levels;     // 所有已找到的 LevelConfigSO
        int selectedIndex;              // 当前选中的列表下标（-1 表示未选中）
        SerializedObject serializedLevel; // 当前选中关卡的序列化对象（支持 Undo/Redo）
        Vector2 leftScroll;
        Vector2 rightScroll;

        [MenuItem("WJ/关卡编辑器")]
        static void Open() {
            GetWindow<LevelEditorWindow>("关卡编辑器").minSize = new Vector2(520, 400);
        }

        void OnEnable() {
            selectedIndex = -1;
            ReloadLevels();
        }

        // 扫描项目内所有 LevelConfigSO，按章节/关卡升序排列
        void ReloadLevels() {
            levels = new List<LevelConfigSO>();
            string[] guids = AssetDatabase.FindAssets("t:LevelConfigSO");
            foreach (string guid in guids) {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                LevelConfigSO so = AssetDatabase.LoadAssetAtPath<LevelConfigSO>(path);
                if (so != null) {
                    levels.Add(so);
                }
            }
            levels.Sort((a, b) => {
                if (a.chapter != b.chapter) {
                    return a.chapter.CompareTo(b.chapter);
                }
                return a.levelIndex.CompareTo(b.levelIndex);
            });
        }

        void OnGUI() {
            if (levels == null) {
                ReloadLevels();
            }

            DrawToolbar();

            EditorGUILayout.BeginHorizontal();
            DrawLeftPanel();
            // 分隔线
            GUILayout.Box(string.Empty, GUILayout.Width(1), GUILayout.ExpandHeight(true));
            DrawRightPanel();
            EditorGUILayout.EndHorizontal();
        }

        // 顶部工具栏：刷新 + 新建 + 关卡数量提示
        void DrawToolbar() {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            if (GUILayout.Button("刷新列表", EditorStyles.toolbarButton, GUILayout.Width(70))) {
                ReloadLevels();
                selectedIndex = -1;
                serializedLevel = null;
            }
            if (GUILayout.Button("新建关卡", EditorStyles.toolbarButton, GUILayout.Width(70))) {
                CreateNewLevel();
            }
            GUILayout.FlexibleSpace();
            GUILayout.Label($"共 {levels.Count} 个关卡", EditorStyles.toolbarButton);
            EditorGUILayout.EndHorizontal();
        }

        // 左侧：可滚动的关卡列表
        void DrawLeftPanel() {
            leftScroll = EditorGUILayout.BeginScrollView(leftScroll, GUILayout.Width(160));

            for (int i = 0; i < levels.Count; i++) {
                LevelConfigSO level = levels[i];
                string label = $"{level.chapter}-{level.levelIndex}  {level.name}";

                GUIStyle style;
                if (i == selectedIndex) {
                    style = EditorStyles.boldLabel;
                } else {
                    style = EditorStyles.label;
                }

                Rect rect = GUILayoutUtility.GetRect(new GUIContent(label), style);
                if (i == selectedIndex) {
                    EditorGUI.DrawRect(rect, new Color(0.2f, 0.4f, 0.8f, 0.25f));
                }

                if (GUI.Button(rect, label, style)) {
                    selectedIndex = i;
                    serializedLevel = new SerializedObject(level);
                    // 在 Project 视图高亮该资产
                    EditorGUIUtility.PingObject(level);
                }
            }

            EditorGUILayout.EndScrollView();
        }

        // 右侧：被选中关卡的可编辑详情
        void DrawRightPanel() {
            rightScroll = EditorGUILayout.BeginScrollView(rightScroll);

            if (serializedLevel == null || selectedIndex < 0 || selectedIndex >= levels.Count) {
                EditorGUILayout.HelpBox("从左侧选择一个关卡进行编辑", MessageType.Info);
                EditorGUILayout.EndScrollView();
                return;
            }

            serializedLevel.Update();

            LevelConfigSO level = levels[selectedIndex];

            // 标题行：资产名 + 跳转按钮
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(level.name, EditorStyles.boldLabel);
            if (GUILayout.Button("定位资产", GUILayout.Width(70))) {
                Selection.activeObject = level;
                EditorGUIUtility.PingObject(level);
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(6);

            // 基础配置
            EditorGUILayout.LabelField("基础配置", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(serializedLevel.FindProperty("chapter"),   new GUIContent("章节编号"));
            EditorGUILayout.PropertyField(serializedLevel.FindProperty("levelIndex"), new GUIContent("关卡编号"));
            EditorGUILayout.PropertyField(serializedLevel.FindProperty("lavaSpeedMultiplier"), new GUIContent("岩浆速度倍率"));
            EditorGUILayout.PropertyField(serializedLevel.FindProperty("totalPlatformCount"),  new GUIContent("通关所需平台数"));

            EditorGUILayout.Space(8);

            // 平台规则
            EditorGUILayout.LabelField("平台生成规则", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(
                serializedLevel.FindProperty("platformRules"),
                new GUIContent("规则列表"),
                true
            );

            EditorGUILayout.Space(8);

            // 障碍物规则
            EditorGUILayout.LabelField("障碍物生成规则", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(
                serializedLevel.FindProperty("obstacleRules"),
                new GUIContent("规则列表"),
                true
            );

            serializedLevel.ApplyModifiedProperties();

            EditorGUILayout.EndScrollView();
        }

        // 在 Assets/Res_Runtime/Config/ 下创建新的 LevelConfigSO 资产
        void CreateNewLevel() {
            string path = EditorUtility.SaveFilePanelInProject(
                "新建关卡配置",
                "So_Level_New",
                "asset",
                "请选择保存位置",
                "Assets/Res_Runtime/Config"
            );
            if (string.IsNullOrEmpty(path)) {
                return;
            }

            LevelConfigSO newLevel = ScriptableObject.CreateInstance<LevelConfigSO>();
            AssetDatabase.CreateAsset(newLevel, path);
            AssetDatabase.SaveAssets();

            ReloadLevels();

            // 自动选中新建的关卡
            selectedIndex = levels.IndexOf(newLevel);
            if (selectedIndex >= 0) {
                serializedLevel = new SerializedObject(levels[selectedIndex]);
                EditorGUIUtility.PingObject(newLevel);
            }
        }
    }
}
