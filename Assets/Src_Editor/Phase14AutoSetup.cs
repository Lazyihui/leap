using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using WJ;

namespace WJ.Editor {

    // Phase14 一键建资产：SO 配置表 / 游戏预制体 / UI 面板预制体 / 场景挂载
    // 菜单：WJ → Phase14 一键建资产
    public static class Phase14AutoSetup {

        const string RES = "Assets/Res_Runtime";
        const string CFG = "Assets/Res_Runtime/Config";
        const string PFB_PLAYER = "Assets/Res_Runtime/Prefabs/Player";
        const string PFB_PLATFORM = "Assets/Res_Runtime/Prefabs/Platform";
        const string PFB_OBSTACLE = "Assets/Res_Runtime/Prefabs/Obstacle";
        const string PFB_LAVA = "Assets/Res_Runtime/Prefabs/Lava";
        const string UI_PANELS = "Assets/Res_Runtime/UI_Panels";
        const string SCENE_PATH = "Assets/Res_Runtime/Sence_Game.unity";

        [MenuItem("WJ/Phase14 一键建资产")]
        public static void Run() {
            // 确保配置目录存在
            EnsureFolder(CFG);
            EnsureFolder(UI_PANELS);

            CreateSOs();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            CreatePrefabs();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            SetupScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[Phase14] All assets created!");
        }

        // ================================================================
        // SO 资产
        // ================================================================

        static void CreateSOs() {
            CreateGameConfig();
            CreatePlatformRules();
            CreateObstacleRules();
            CreateLevelConfig();
        }

        static void CreateGameConfig() {
            string path = $"{CFG}/So_GameConfig.asset";
            if (AssetDatabase.LoadAssetAtPath<GameConfigSO>(path) != null) {
                return;
            }

            var cfg = ScriptableObject.CreateInstance<GameConfigSO>();
            cfg.walkSpeed = 3.5f;                    // 平台横向行走速度
            cfg.jumpVelocity = 13f;                  // 起跳初速度
            cfg.gravity = 0.45f;                     // 每帧重力累加量
            cfg.wallSlideSpeed = 1.2f;               // 贴墙下滑速度
            cfg.wallJumpHorizontalSpeed = 7f;        // 蹬墙跳水平速度
            cfg.wallTriggerDistance = 0.4f;          // 距屏幕边缘触墙距离
            cfg.platformSpacingY = 2.5f;             // 平台垂直间距
            cfg.lavaBaseSpeed = 1f;                  // 岩浆基础上升速度
            cfg.reviveInvincibleDuration = 2f;       // 复活后无敌时长（秒）
            cfg.deathPauseDuration = 0.7f;           // 死亡到弹出面板停顿时长
            cfg.cameraDeathBelowOffset = 3f;         // 玩家低于镜头底部多少触发死亡
            AssetDatabase.CreateAsset(cfg, path);
        }

        static void CreatePlatformRules() {
            CreatePlatformRule("So_PlatformRule_Solid", PlatformType.Solid, 0.5f, 2f, 3f, true);
            CreatePlatformRule("So_PlatformRule_OneWay", PlatformType.OneWay, 0.3f, 2f, 3f, true);
            CreatePlatformRule("So_PlatformRule_Bouncy", PlatformType.Bouncy, 0.1f, 2.5f, 3.5f, false);
            CreatePlatformRule("So_PlatformRule_Fade", PlatformType.Fade, 0.1f, 2f, 3f, false);
        }

        static void CreatePlatformRule(string name, PlatformType type, float weight, float minY, float maxY, bool canHaveObstacle) {
            string path = $"{CFG}/{name}.asset";
            if (AssetDatabase.LoadAssetAtPath<PlatformRuleSO>(path) != null) {
                return;
            }

            var r = ScriptableObject.CreateInstance<PlatformRuleSO>();
            r.platformType = type;
            r.spawnWeight = weight;
            r.minY = minY;
            r.maxY = maxY;
            r.canHaveObstacle = canHaveObstacle;
            AssetDatabase.CreateAsset(r, path);
        }

        static void CreateObstacleRules() {
            CreateObstacleRule("So_ObstacleRule_Spike", ObstacleType.Spike, 0.6f);
            CreateObstacleRule("So_ObstacleRule_Moving", ObstacleType.Moving, 0.3f);
            CreateObstacleRule("So_ObstacleRule_Flying", ObstacleType.Flying, 0.1f);
        }

        static void CreateObstacleRule(string name, ObstacleType type, float weight) {
            string path = $"{CFG}/{name}.asset";
            if (AssetDatabase.LoadAssetAtPath<ObstacleRuleSO>(path) != null) {
                return;
            }

            var r = ScriptableObject.CreateInstance<ObstacleRuleSO>();
            r.obstacleType = type;
            r.spawnWeight = weight;
            AssetDatabase.CreateAsset(r, path);
        }

        static void CreateLevelConfig() {
            string path = $"{CFG}/So_Level_1-1_Tutorial.asset";
            if (AssetDatabase.LoadAssetAtPath<LevelConfigSO>(path) != null) {
                return;
            }

            // 保证 PlatformRule 资产已存在
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            var lv = ScriptableObject.CreateInstance<LevelConfigSO>();
            lv.chapter = 1;
            lv.levelIndex = 1;
            lv.lavaSpeedMultiplier = 0f;             // 第一章无岩浆
            lv.totalPlatformCount = 20;              // 通关需踩 20 个平台
            lv.platformRules = new PlatformRuleSO[] {
                AssetDatabase.LoadAssetAtPath<PlatformRuleSO>($"{CFG}/So_PlatformRule_Solid.asset"),
                AssetDatabase.LoadAssetAtPath<PlatformRuleSO>($"{CFG}/So_PlatformRule_OneWay.asset"),
            };
            lv.obstacleRules = new ObstacleRuleSO[0]; // 教学关无障碍物
            AssetDatabase.CreateAsset(lv, path);
        }

        // ================================================================
        // 游戏预制体
        // ================================================================

        static void CreatePrefabs() {
            CreatePlayerPrefab();
            CreatePlatformPrefabs();
            CreateObstaclePrefabs();
            CreateLavaPrefab();
            CreatePanelPrefabs();
        }

        static void CreatePlayerPrefab() {
            string path = $"{PFB_PLAYER}/Pfb_Player.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) {
                return;
            }

            var go = new GameObject("Pfb_Player");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.color = new Color(0.2f, 0.8f, 1f);   // 占位色（天蓝色）

            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.8f, 0.8f);

            go.AddComponent<PlayerEntity>();

            PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
        }

        static void CreatePlatformPrefabs() {
            // 顺序必须与 PlatformType 枚举对齐：Solid=0, OneWay=1, Bouncy=2, Fade=3
            CreatePlatformPrefab("Pfb_Platform_Solid", PlatformType.Solid, new Color(0.5f, 0.5f, 0.5f), false);
            CreatePlatformPrefab("Pfb_Platform_OneWay", PlatformType.OneWay, new Color(0.3f, 0.8f, 0.3f), false);
            CreatePlatformPrefab("Pfb_Platform_Bouncy", PlatformType.Bouncy, new Color(1f, 0.9f, 0.2f), false);
            CreatePlatformPrefab("Pfb_Platform_Fade", PlatformType.Fade, new Color(0.9f, 0.9f, 0.9f), false);
        }

        static void CreatePlatformPrefab(string name, PlatformType type, Color color, bool isTrigger) {
            string path = $"{PFB_PLATFORM}/{name}.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) {
                return;
            }

            var go = new GameObject(name);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.color = color;

            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(2f, 0.3f);
            col.isTrigger = isTrigger;

            var entity = go.AddComponent<PlatformEntity>();
            entity.platformType = type;

            PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
        }

        static void CreateObstaclePrefabs() {
            // 顺序必须与 ObstacleType 枚举对齐：Spike=0, Moving=1, Flying=2
            CreateObstaclePrefab("Pfb_Obstacle_Spike", ObstacleType.Spike, new Color(1f, 0.2f, 0.2f), new Vector2(0.4f, 0.4f));
            CreateObstaclePrefab("Pfb_Obstacle_Moving", ObstacleType.Moving, new Color(1f, 0.5f, 0f), new Vector2(0.5f, 0.5f));
            CreateObstaclePrefab("Pfb_Obstacle_Flying", ObstacleType.Flying, new Color(0.8f, 0.2f, 0.8f), new Vector2(0.5f, 0.5f));
        }

        static void CreateObstaclePrefab(string name, ObstacleType type, Color color, Vector2 size) {
            string path = $"{PFB_OBSTACLE}/{name}.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) {
                return;
            }

            var go = new GameObject(name);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.color = color;

            var col = go.AddComponent<BoxCollider2D>();
            col.size = size;
            col.isTrigger = true; // 障碍物用 Trigger

            var entity = go.AddComponent<ObstacleEntity>();
            entity.obstacleType = type;

            PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
        }

        static void CreateLavaPrefab() {
            string path = $"{PFB_LAVA}/Pfb_Lava.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) {
                return;
            }

            var go = new GameObject("Pfb_Lava");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.color = new Color(1f, 0.3f, 0f);     // 岩浆橙红色占位

            go.AddComponent<LavaEntity>();

            PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
        }

        // ================================================================
        // UI 面板预制体
        // ================================================================

        static void CreatePanelPrefabs() {
            CreatePanelMainMenu();
            CreatePanelHUD();
            CreatePanelLose();
            CreatePanelWin();
            CreatePanelPause();
            CreatePanelLevelSelect();
            CreatePanelSettings();
            CreatePanelBusy();
        }

        // 创建面板根节点（全屏 RectTransform + CanvasGroup）
        static GameObject CreatePanelRoot(string name) {
            var go = new GameObject(name);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            go.AddComponent<CanvasGroup>();
            return go;
        }

        // 创建 Button 子节点（Image + Button，名称须与 Panel 类的 [SerializeField] 字段名对应）
        static Button CreateButton(GameObject parent, string fieldName, string labelText) {
            var go = new GameObject(fieldName);
            go.transform.SetParent(parent.transform, false);
            var rect = go.AddComponent<RectTransform>();
            rect.sizeDelta = new Vector2(220, 60);
            var img = go.AddComponent<Image>();
            img.color = new Color(0.85f, 0.85f, 0.85f);
            var btn = go.AddComponent<Button>();

            // 按钮文本子节点
            var txtGo = new GameObject("Label");
            txtGo.transform.SetParent(go.transform, false);
            var txtRect = txtGo.AddComponent<RectTransform>();
            txtRect.anchorMin = Vector2.zero;
            txtRect.anchorMax = Vector2.one;
            txtRect.offsetMin = Vector2.zero;
            txtRect.offsetMax = Vector2.zero;
            var tmp = txtGo.AddComponent<TextMeshProUGUI>();
            tmp.text = labelText;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontSize = 26;
            tmp.color = Color.black;

            return btn;
        }

        // 创建 TextMeshProUGUI 子节点
        static TextMeshProUGUI CreateTMP(GameObject parent, string fieldName, string defaultText) {
            var go = new GameObject(fieldName);
            go.transform.SetParent(parent.transform, false);
            var rect = go.AddComponent<RectTransform>();
            rect.sizeDelta = new Vector2(300, 60);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = defaultText;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontSize = 36;
            tmp.color = Color.white;
            return tmp;
        }

        // 创建 Toggle 子节点（Background + Checkmark）
        static Toggle CreateToggle(GameObject parent, string fieldName, string labelText) {
            var go = new GameObject(fieldName);
            go.transform.SetParent(parent.transform, false);
            var rect = go.AddComponent<RectTransform>();
            rect.sizeDelta = new Vector2(240, 44);

            // Toggle 本体需要一个 targetGraphic
            var bgGo = new GameObject("Background");
            bgGo.transform.SetParent(go.transform, false);
            var bgRect = bgGo.AddComponent<RectTransform>();
            bgRect.anchorMin = new Vector2(0f, 0.5f);
            bgRect.anchorMax = new Vector2(0f, 0.5f);
            bgRect.pivot = new Vector2(0f, 0.5f);
            bgRect.sizeDelta = new Vector2(36, 36);
            bgRect.anchoredPosition = new Vector2(4, 0);
            var bgImg = bgGo.AddComponent<Image>();
            bgImg.color = new Color(0.7f, 0.7f, 0.7f);

            // 勾选图标
            var ckGo = new GameObject("Checkmark");
            ckGo.transform.SetParent(bgGo.transform, false);
            var ckRect = ckGo.AddComponent<RectTransform>();
            ckRect.anchorMin = Vector2.zero;
            ckRect.anchorMax = Vector2.one;
            ckRect.offsetMin = new Vector2(4, 4);
            ckRect.offsetMax = new Vector2(-4, -4);
            var ckImg = ckGo.AddComponent<Image>();
            ckImg.color = new Color(0.2f, 0.8f, 0.2f);

            // 标签文本
            var lblGo = new GameObject("Label");
            lblGo.transform.SetParent(go.transform, false);
            var lblRect = lblGo.AddComponent<RectTransform>();
            lblRect.anchorMin = new Vector2(0f, 0.5f);
            lblRect.anchorMax = new Vector2(1f, 0.5f);
            lblRect.offsetMin = new Vector2(48, -18);
            lblRect.offsetMax = new Vector2(0, 18);
            var lblTmp = lblGo.AddComponent<TextMeshProUGUI>();
            lblTmp.text = labelText;
            lblTmp.fontSize = 26;
            lblTmp.color = Color.white;

            var toggle = go.AddComponent<Toggle>();
            toggle.targetGraphic = bgImg;
            toggle.graphic = ckImg;
            toggle.isOn = true;

            return toggle;
        }

        // 使用 SerializedObject 设置私有 [SerializeField] 字段
        static void SetSerializedRef(SerializedObject so, string fieldName, Object value) {
            var prop = so.FindProperty(fieldName);
            if (prop != null) {
                prop.objectReferenceValue = value;
            } else {
                Debug.LogWarning($"[Phase14] Field not found: {fieldName}");
            }
        }

        static void CreatePanelMainMenu() {
            string path = $"{UI_PANELS}/Panel_MainMenu.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) {
                return;
            }

            var root = CreatePanelRoot("Panel_MainMenu");
            var panel = root.AddComponent<Panel_MainMenu>();

            var btnStart = CreateButton(root, "btn_start", "Start");
            var btnLevel = CreateButton(root, "btn_levelSelect", "Levels");
            var btnSettings = CreateButton(root, "btn_settings", "Settings");

            // 错开按钮位置
            btnStart.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 80);
            btnLevel.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 0);
            btnSettings.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -80);

            var so = new SerializedObject(panel);
            so.Update();
            SetSerializedRef(so, "btn_start", btnStart);
            SetSerializedRef(so, "btn_levelSelect", btnLevel);
            SetSerializedRef(so, "btn_settings", btnSettings);
            so.ApplyModifiedProperties();

            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        static void CreatePanelHUD() {
            string path = $"{UI_PANELS}/Panel_HUD.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) {
                return;
            }

            var root = CreatePanelRoot("Panel_HUD");
            var panel = root.AddComponent<Panel_HUD>();

            var txtCurrent = CreateTMP(root, "txt_currentHeight", "0 m");
            var txtBest = CreateTMP(root, "txt_bestScore", "Best: 0");
            var btnPause = CreateButton(root, "btn_pause", "Pause");

            txtCurrent.GetComponent<RectTransform>().anchoredPosition = new Vector2(-120, 0);
            txtBest.GetComponent<RectTransform>().anchoredPosition = new Vector2(120, 0);
            btnPause.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -200);

            var so = new SerializedObject(panel);
            so.Update();
            SetSerializedRef(so, "txt_currentHeight", txtCurrent);
            SetSerializedRef(so, "txt_bestScore", txtBest);
            SetSerializedRef(so, "btn_pause", btnPause);
            so.ApplyModifiedProperties();

            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        static void CreatePanelLose() {
            string path = $"{UI_PANELS}/Panel_Lose.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) {
                return;
            }

            var root = CreatePanelRoot("Panel_Lose");
            var panel = root.AddComponent<Panel_Lose>();

            var txtScore = CreateTMP(root, "txt_score", "0 m");
            var btnRetry = CreateButton(root, "btn_retry", "Retry");
            var btnRevive = CreateButton(root, "btn_revive", "Revive");
            var btnHome = CreateButton(root, "btn_home", "Home");

            txtScore.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 120);
            btnRetry.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 40);
            btnRevive.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -40);
            btnHome.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -120);

            var so = new SerializedObject(panel);
            so.Update();
            SetSerializedRef(so, "txt_score", txtScore);
            SetSerializedRef(so, "btn_retry", btnRetry);
            SetSerializedRef(so, "btn_revive", btnRevive);
            SetSerializedRef(so, "btn_home", btnHome);
            so.ApplyModifiedProperties();

            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        static void CreatePanelWin() {
            string path = $"{UI_PANELS}/Panel_Win.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) {
                return;
            }

            var root = CreatePanelRoot("Panel_Win");
            var panel = root.AddComponent<Panel_Win>();

            var txtScore = CreateTMP(root, "txt_score", "0 m");
            var btnNext = CreateButton(root, "btn_nextLevel", "Next");
            var btnHome = CreateButton(root, "btn_home", "Home");

            txtScore.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 80);
            btnNext.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -20);
            btnHome.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -100);

            var so = new SerializedObject(panel);
            so.Update();
            SetSerializedRef(so, "txt_score", txtScore);
            SetSerializedRef(so, "btn_nextLevel", btnNext);
            SetSerializedRef(so, "btn_home", btnHome);
            so.ApplyModifiedProperties();

            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        static void CreatePanelPause() {
            string path = $"{UI_PANELS}/Panel_Pause.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) {
                return;
            }

            var root = CreatePanelRoot("Panel_Pause");
            var panel = root.AddComponent<Panel_Pause>();

            var btnResume = CreateButton(root, "btn_resume", "Resume");
            var btnExit = CreateButton(root, "btn_exit", "Exit");

            btnResume.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 40);
            btnExit.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -40);

            var so = new SerializedObject(panel);
            so.Update();
            SetSerializedRef(so, "btn_resume", btnResume);
            SetSerializedRef(so, "btn_exit", btnExit);
            so.ApplyModifiedProperties();

            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        static void CreatePanelLevelSelect() {
            string path = $"{UI_PANELS}/Panel_LevelSelect.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) {
                return;
            }

            var root = CreatePanelRoot("Panel_LevelSelect");
            var panel = root.AddComponent<Panel_LevelSelect>();

            var btnClose = CreateButton(root, "btn_close", "Close");
            btnClose.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -200);

            // 关卡网格容器（空节点，Runtime 动态生成按钮）
            var gridGo = new GameObject("content_levelGrid");
            gridGo.transform.SetParent(root.transform, false);
            var gridRect = gridGo.AddComponent<RectTransform>();
            gridRect.anchorMin = new Vector2(0.1f, 0.2f);
            gridRect.anchorMax = new Vector2(0.9f, 0.85f);
            gridRect.offsetMin = Vector2.zero;
            gridRect.offsetMax = Vector2.zero;

            var so = new SerializedObject(panel);
            so.Update();
            SetSerializedRef(so, "btn_close", btnClose);
            SetSerializedRef(so, "content_levelGrid", gridRect);
            so.ApplyModifiedProperties();

            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        static void CreatePanelSettings() {
            string path = $"{UI_PANELS}/Panel_Settings.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) {
                return;
            }

            var root = CreatePanelRoot("Panel_Settings");
            var panel = root.AddComponent<Panel_Settings>();

            var togBgm = CreateToggle(root, "toggle_bgm", "BGM");
            var togSfx = CreateToggle(root, "toggle_sfx", "SFX");
            var togVibrate = CreateToggle(root, "toggle_vibrate", "Vibrate");
            var btnClose = CreateButton(root, "btn_close", "Close");

            togBgm.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 80);
            togSfx.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 20);
            togVibrate.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -40);
            btnClose.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -130);

            var so = new SerializedObject(panel);
            so.Update();
            SetSerializedRef(so, "toggle_bgm", togBgm);
            SetSerializedRef(so, "toggle_sfx", togSfx);
            SetSerializedRef(so, "toggle_vibrate", togVibrate);
            SetSerializedRef(so, "btn_close", btnClose);
            so.ApplyModifiedProperties();

            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        static void CreatePanelBusy() {
            string path = $"{UI_PANELS}/Panel_Busy.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) {
                return;
            }

            var root = CreatePanelRoot("Panel_Busy");
            root.AddComponent<Panel_Busy>();

            // 全屏遮罩背景（半透明黑色）
            var bg = new GameObject("Background");
            bg.transform.SetParent(root.transform, false);
            var bgRect = bg.AddComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;
            var bgImg = bg.AddComponent<Image>();
            bgImg.color = new Color(0, 0, 0, 0.6f);

            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        // ================================================================
        // 场景搭建
        // ================================================================

        static void SetupScene() {
            // 打开已有场景（Sence_Game.unity，注意拼写）
            var scene = EditorSceneManager.OpenScene(SCENE_PATH, OpenSceneMode.Single);

            // 查找或创建各 GameObject
            var cameraGo = FindOrCreate("Main Camera");
            var clientMainGo = FindOrCreate("ClientMain");
            var playerGo = FindOrCreate("Player");
            var lavaGo = FindOrCreate("Lava");
            var canvasGo = FindOrCreate("Canvas");

            // ---- Main Camera ----
            SetupMainCamera(cameraGo);

            // ---- Canvas ----
            SetupCanvas(canvasGo);

            // ---- UI Panels (作为 Canvas 子节点) ----
            var panels = SetupPanels(canvasGo);

            // ---- Player ----
            var playerEntity = EnsureComponent<PlayerEntity>(playerGo);
            EnsureComponent<SpriteRenderer>(playerGo).color = new Color(0.2f, 0.8f, 1f);
            var playerCol = EnsureComponent<BoxCollider2D>(playerGo);
            playerCol.size = new Vector2(0.8f, 0.8f);

            // ---- Lava ----
            var lavaEntity = EnsureComponent<LavaEntity>(lavaGo);
            lavaGo.GetComponent<LavaEntity>().worldY = -10f; // 初始在屏幕外下方
            EnsureComponent<SpriteRenderer>(lavaGo).color = new Color(1f, 0.3f, 0f);

            // ---- ClientMain（挂载 InputModule / AdsManager / ClientMain）----
            var inputModule = EnsureComponent<InputModule>(clientMainGo);
            var adsManager = EnsureComponent<AdsManager>(clientMainGo);
            var clientMain = EnsureComponent<ClientMain>(clientMainGo);

            // ---- 加载预制体引用 ----
            var gameConfig = AssetDatabase.LoadAssetAtPath<GameConfigSO>($"{CFG}/So_GameConfig.asset");

            PlatformEntity[] platformPrefabs = new PlatformEntity[4];
            platformPrefabs[0] = AssetDatabase.LoadAssetAtPath<GameObject>($"{PFB_PLATFORM}/Pfb_Platform_Solid.prefab")?.GetComponent<PlatformEntity>();
            platformPrefabs[1] = AssetDatabase.LoadAssetAtPath<GameObject>($"{PFB_PLATFORM}/Pfb_Platform_OneWay.prefab")?.GetComponent<PlatformEntity>();
            platformPrefabs[2] = AssetDatabase.LoadAssetAtPath<GameObject>($"{PFB_PLATFORM}/Pfb_Platform_Bouncy.prefab")?.GetComponent<PlatformEntity>();
            platformPrefabs[3] = AssetDatabase.LoadAssetAtPath<GameObject>($"{PFB_PLATFORM}/Pfb_Platform_Fade.prefab")?.GetComponent<PlatformEntity>();

            ObstacleEntity[] obstaclePrefabs = new ObstacleEntity[3];
            obstaclePrefabs[0] = AssetDatabase.LoadAssetAtPath<GameObject>($"{PFB_OBSTACLE}/Pfb_Obstacle_Spike.prefab")?.GetComponent<ObstacleEntity>();
            obstaclePrefabs[1] = AssetDatabase.LoadAssetAtPath<GameObject>($"{PFB_OBSTACLE}/Pfb_Obstacle_Moving.prefab")?.GetComponent<ObstacleEntity>();
            obstaclePrefabs[2] = AssetDatabase.LoadAssetAtPath<GameObject>($"{PFB_OBSTACLE}/Pfb_Obstacle_Flying.prefab")?.GetComponent<ObstacleEntity>();

            // ---- 通过 SerializedObject 给 ClientMain 赋引用 ----
            var cmSo = new SerializedObject(clientMain);
            cmSo.Update();

            SetSerializedRef(cmSo, "inputModule", inputModule);
            SetSerializedRef(cmSo, "adsManager", adsManager);
            SetSerializedRef(cmSo, "playerEntity", playerEntity);
            SetSerializedRef(cmSo, "lavaEntity", lavaEntity);
            SetSerializedRef(cmSo, "gameConfig", gameConfig);

            // 写入预制体数组（platformPrefabs / obstaclePrefabs）
            var platformProp = cmSo.FindProperty("platformPrefabs");
            platformProp.arraySize = 4;
            for (int i = 0; i < 4; i++) {
                platformProp.GetArrayElementAtIndex(i).objectReferenceValue = platformPrefabs[i];
            }

            var obstacleProp = cmSo.FindProperty("obstaclePrefabs");
            obstacleProp.arraySize = 3;
            for (int i = 0; i < 3; i++) {
                obstacleProp.GetArrayElementAtIndex(i).objectReferenceValue = obstaclePrefabs[i];
            }

            // 写入面板引用（面板已作为场景 GameObject 实例挂在 Canvas 下）
            SetSerializedRef(cmSo, "panel_MainMenu", panels.mainMenu);
            SetSerializedRef(cmSo, "panel_HUD", panels.hud);
            SetSerializedRef(cmSo, "panel_Lose", panels.lose);
            SetSerializedRef(cmSo, "panel_Win", panels.win);
            SetSerializedRef(cmSo, "panel_Pause", panels.pause);
            SetSerializedRef(cmSo, "panel_LevelSelect", panels.levelSelect);
            SetSerializedRef(cmSo, "panel_Settings", panels.settings);
            SetSerializedRef(cmSo, "panel_Busy", panels.busy);

            cmSo.ApplyModifiedProperties();

            // ---- 保存场景 ----
            EditorSceneManager.SaveScene(scene);
        }

        static void SetupMainCamera(GameObject go) {
            go.tag = "MainCamera";
            var cam = EnsureComponent<Camera>(go);
            cam.orthographic = true;
            cam.orthographicSize = 9f;                // 750x1334 竖屏，宽度约 5 unit
            cam.backgroundColor = new Color(0.1f, 0.1f, 0.15f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            EnsureComponent<AudioListener>(go);
        }

        static void SetupCanvas(GameObject go) {
            var canvas = EnsureComponent<Canvas>(go);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = EnsureComponent<CanvasScaler>(go);
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(750, 1334);
            scaler.matchWidthOrHeight = 0f; // 优先匹配宽度

            EnsureComponent<GraphicRaycaster>(go);
        }

        // 面板引用集合（避免方法参数过多）
        struct PanelRefs {
            public Panel_MainMenu mainMenu;
            public Panel_HUD hud;
            public Panel_Lose lose;
            public Panel_Win win;
            public Panel_Pause pause;
            public Panel_LevelSelect levelSelect;
            public Panel_Settings settings;
            public Panel_Busy busy;
        }

        static PanelRefs SetupPanels(GameObject canvas) {
            var refs = new PanelRefs();
            refs.mainMenu = InstantiateOrFindPanel<Panel_MainMenu>(canvas, "Panel_MainMenu", $"{UI_PANELS}/Panel_MainMenu.prefab");
            refs.hud = InstantiateOrFindPanel<Panel_HUD>(canvas, "Panel_HUD", $"{UI_PANELS}/Panel_HUD.prefab");
            refs.lose = InstantiateOrFindPanel<Panel_Lose>(canvas, "Panel_Lose", $"{UI_PANELS}/Panel_Lose.prefab");
            refs.win = InstantiateOrFindPanel<Panel_Win>(canvas, "Panel_Win", $"{UI_PANELS}/Panel_Win.prefab");
            refs.pause = InstantiateOrFindPanel<Panel_Pause>(canvas, "Panel_Pause", $"{UI_PANELS}/Panel_Pause.prefab");
            refs.levelSelect = InstantiateOrFindPanel<Panel_LevelSelect>(canvas, "Panel_LevelSelect", $"{UI_PANELS}/Panel_LevelSelect.prefab");
            refs.settings = InstantiateOrFindPanel<Panel_Settings>(canvas, "Panel_Settings", $"{UI_PANELS}/Panel_Settings.prefab");
            refs.busy = InstantiateOrFindPanel<Panel_Busy>(canvas, "Panel_Busy", $"{UI_PANELS}/Panel_Busy.prefab");
            return refs;
        }

        // 在 Canvas 下查找已有同名节点；否则从预制体实例化
        static T InstantiateOrFindPanel<T>(GameObject canvas, string goName, string prefabPath) where T : Component {
            var existing = canvas.transform.Find(goName);
            if (existing != null) {
                return existing.GetComponent<T>();
            }

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null) {
                Debug.LogWarning($"[Phase14] Panel prefab not found: {prefabPath}");
                return null;
            }

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, canvas.transform);
            instance.name = goName;
            var rectTransform = instance.GetComponent<RectTransform>();
            if (rectTransform != null) {
                rectTransform.anchoredPosition = Vector2.zero;
            }

            return instance.GetComponent<T>();
        }

        // ================================================================
        // 通用工具
        // ================================================================

        // 在场景中查找 GameObject，不存在则创建
        static GameObject FindOrCreate(string name) {
            var go = GameObject.Find(name);
            if (go == null) {
                go = new GameObject(name);
            }

            return go;
        }

        // 确保 GameObject 上存在指定组件，不存在则 AddComponent
        static T EnsureComponent<T>(GameObject go) where T : Component {
            var comp = go.GetComponent<T>();
            if (comp == null) {
                comp = go.AddComponent<T>();
            }

            return comp;
        }

        // 确保文件夹存在（逐级创建）
        static void EnsureFolder(string path) {
            if (AssetDatabase.IsValidFolder(path)) {
                return;
            }

            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            string folderName = Path.GetFileName(path);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folderName);
        }
    }
}
