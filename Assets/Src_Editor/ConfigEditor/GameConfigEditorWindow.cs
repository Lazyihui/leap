using UnityEditor;
using UnityEngine;

namespace WJ.Editor {

    // GameConfigSO 数值编辑工具：带分组标题的参数配置面板
    public class GameConfigEditorWindow : EditorWindow {

        GameConfigSO config;          // 当前编辑的配置资产
        SerializedObject serialized;  // 序列化对象（支持 Undo/Redo）
        Vector2 scroll;

        [MenuItem("WJ/数值配置")]
        static void Open() {
            GetWindow<GameConfigEditorWindow>("数值配置").minSize = new Vector2(360, 480);
        }

        void OnEnable() {
            AutoFindConfig();
        }

        // 扫描项目内第一个 GameConfigSO，通常只有一个
        void AutoFindConfig() {
            string[] guids = AssetDatabase.FindAssets("t:GameConfigSO");
            if (guids.Length == 0) {
                return;
            }
            string path = AssetDatabase.GUIDToAssetPath(guids[0]);
            config = AssetDatabase.LoadAssetAtPath<GameConfigSO>(path);
            if (config != null) {
                serialized = new SerializedObject(config);
            }
        }

        void OnGUI() {
            DrawHeader();
            EditorGUILayout.Space(4);

            if (config == null) {
                EditorGUILayout.HelpBox("未找到 GameConfigSO 资产，请手动拖入或在 Res_Runtime/Config/ 下创建。", MessageType.Warning);
                return;
            }

            scroll = EditorGUILayout.BeginScrollView(scroll);

            serialized.Update();

            DrawSection("玩家移动", new[] {
                ("walkSpeed",               "横向行走速度"),
                ("jumpVelocity",            "跳跃初速度"),
                ("gravity",                 "重力倍率"),
                ("wallSlideSpeed",          "贴墙下滑速度"),
                ("wallJumpHorizontalSpeed", "蹬墙跳水平速度"),
                ("wallTriggerDistance",     "触墙检测距离"),
            });

            DrawSection("关卡生成", new[] {
                ("platformSpacingY", "平台垂直间距"),
            });

            DrawSection("岩浆", new[] {
                ("lavaBaseSpeed", "岩浆基础上升速度"),
            });

            DrawSection("游戏流程", new[] {
                ("reviveInvincibleDuration", "复活无敌时长（秒）"),
                ("deathPauseDuration",       "死亡停顿时间（秒）"),
                ("cameraDeathBelowOffset",   "镜头底部死亡偏移量"),
            });

            serialized.ApplyModifiedProperties();

            EditorGUILayout.Space(8);

            // 快捷操作
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("定位资产")) {
                Selection.activeObject = config;
                EditorGUIUtility.PingObject(config);
            }
            if (GUILayout.Button("在 Inspector 打开")) {
                Selection.activeObject = config;
                EditorApplication.ExecuteMenuItem("Window/General/Inspector");
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.EndScrollView();
        }

        // 顶部：显示资产路径 + 手动替换拖入框
        void DrawHeader() {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            GUILayout.Label("GameConfigSO 数值配置", EditorStyles.boldLabel);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("重新扫描", EditorStyles.toolbarButton, GUILayout.Width(70))) {
                AutoFindConfig();
            }
            EditorGUILayout.EndHorizontal();

            // 允许手动拖入替换
            GameConfigSO dragged = (GameConfigSO)EditorGUILayout.ObjectField(
                "配置资产",
                config,
                typeof(GameConfigSO),
                false
            );
            if (dragged != config) {
                config = dragged;
                if (config != null) {
                    serialized = new SerializedObject(config);
                } else {
                    serialized = null;
                }
            }
        }

        // 绘制一个带标题的参数分组
        void DrawSection(string title, (string prop, string label)[] fields) {
            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
            EditorGUI.indentLevel++;
            foreach ((string prop, string label) in fields) {
                SerializedProperty sp = serialized.FindProperty(prop);
                if (sp != null) {
                    EditorGUILayout.PropertyField(sp, new GUIContent(label));
                }
            }
            EditorGUI.indentLevel--;
        }
    }
}
