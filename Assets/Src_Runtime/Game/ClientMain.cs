using System.Collections;
using UnityEngine;
using WJ.Controllers;
using WJ.Systems_Game;
using WJ.Systems_Home;
using WJ.Systems_Lose;
using WJ.Systems_Win;
using WJ.Systems_Pause;
using WJ.Systems_Revive;
using WJ.Systems_LevelSelect;

namespace WJ {

    // 游戏主入口：MonoBehaviour，负责构造依赖、绑定事件、驱动主循环
    public class ClientMain : MonoBehaviour {

        // ==== Inspector 序列化引用（在 Scene_Game 中拖入）====
        [SerializeField] InputModule inputModule;
        [SerializeField] AdsManager adsManager;
        [SerializeField] PlayerEntity playerEntity;
        [SerializeField] LavaEntity lavaEntity;
        [SerializeField] GameConfigSO gameConfig;

        // 各类型平台预制体（索引与 PlatformType 枚举对齐：Solid/OneWay/Bouncy/Fade）
        [SerializeField] PlatformEntity[] platformPrefabs;
        // 各类型障碍物预制体（索引与 ObstacleType 枚举对齐：Spike/Moving/Flying）
        [SerializeField] ObstacleEntity[] obstaclePrefabs;

        // 所有 UI 面板（在 Scene_Game 中拖入）
        [SerializeField] Panel_MainMenu panel_MainMenu;
        [SerializeField] Panel_HUD panel_HUD;
        [SerializeField] Panel_Lose panel_Lose;
        [SerializeField] Panel_Win panel_Win;
        [SerializeField] Panel_Pause panel_Pause;
        [SerializeField] Panel_LevelSelect panel_LevelSelect;
        [SerializeField] Panel_Settings panel_Settings;
        [SerializeField] Panel_Busy panel_Busy;

        GameContext ctx;
        bool isInit;

        // ==== 生命周期 ====

        void Start() {
            ctx = new GameContext();

            // Step 1：实例化所有依赖
            AudioManager audioManager = new AudioManager(transform);
            VFXManager vfxManager = new VFXManager(transform);
            VibrateManager vibrateManager = new VibrateManager();
            GameEntity gameEntity = new GameEntity();
            UserEntity userEntity = new UserEntity();
            PlatformRepository platformRepository = new PlatformRepository();
            ObstacleRepository obstacleRepository = new ObstacleRepository();
            PlatformPool platformPool = new PlatformPool(platformPrefabs);
            ObstaclePool obstaclePool = new ObstaclePool(obstaclePrefabs);
            GameSystemEvents events_Game = new GameSystemEvents();
            HomeSystemEvents events_Home = new HomeSystemEvents();
            LoseSystemEvents events_Lose = new LoseSystemEvents();
            WinSystemEvents events_Win = new WinSystemEvents();
            PauseSystemEvents events_Pause = new PauseSystemEvents();
            LevelSelectSystemEvents events_LevelSelect = new LevelSelectSystemEvents();

            // Step 2：注入 ctx
            ctx.runner = this;
            ctx.mainCamera = Camera.main;
            ctx.inputModule = inputModule;
            ctx.audioManager = audioManager;
            ctx.vfxManager = vfxManager;
            ctx.adsManager = adsManager;
            ctx.vibrateManager = vibrateManager;
            ctx.playerEntity = playerEntity;
            ctx.lavaEntity = lavaEntity;
            ctx.gameEntity = gameEntity;
            ctx.userEntity = userEntity;
            ctx.gameConfig = gameConfig;
            ctx.platformRepository = platformRepository;
            ctx.obstacleRepository = obstacleRepository;
            ctx.platformPool = platformPool;
            ctx.obstaclePool = obstaclePool;
            ctx.events_Game = events_Game;
            ctx.events_Home = events_Home;
            ctx.events_Lose = events_Lose;
            ctx.events_Win = events_Win;
            ctx.events_Pause = events_Pause;
            ctx.events_LevelSelect = events_LevelSelect;

            // Step 3：注入面板引用，初始化各面板（Ctor 只调一次）
            ctx.panel_MainMenu = panel_MainMenu;
            ctx.panel_HUD = panel_HUD;
            ctx.panel_Lose = panel_Lose;
            ctx.panel_Win = panel_Win;
            ctx.panel_Pause = panel_Pause;
            ctx.panel_LevelSelect = panel_LevelSelect;
            ctx.panel_Settings = panel_Settings;
            ctx.panel_Busy = panel_Busy;

            panel_MainMenu.Ctor();
            panel_HUD.Ctor();
            panel_Lose.Ctor();
            panel_Win.Ctor();
            panel_Pause.Ctor();
            panel_LevelSelect.Ctor();
            panel_Settings.Ctor();
            panel_Busy.Ctor();

            // Step 4：绑定事件链路，启动初始化协程
            BindingEvents();
            StartCoroutine(InitIE());
        }

        void Update() {
            if (!isInit) {
                return;
            }

            float dt = Time.deltaTime;

            // 采集输入（游戏运行时派发跳跃事件）
            InputController.Tick(ctx);

            // 仅在游戏进行中驱动物理与角色
            if (ctx.gameEntity.state.isPlaying) {
                PlayerController.Tick(ctx, dt);
                LavaController.Tick(ctx, dt);
                CameraController.Tick(ctx, dt);
                LevelController.Tick(ctx);
                CollisionSystem.Tick(ctx);
                HUDController.Tick(ctx);
            }

            // 音频/特效每帧都要 Tick，与游戏状态无关
            // lavaProximity: 岩浆 Y 与玩家 Y 的接近程度（0=很远, 1=紧贴），用于 BGM 渐强
            float lavaProximity = CalcLavaProximity();
            ctx.audioManager.Tick(dt, lavaProximity);
            ctx.vfxManager.Tick(dt);
        }

        // ==== 初始化协程 ====

        IEnumerator InitIE() {
            // 读取本地存档，恢复用户进度和设置
            SaveController.Load(ctx);

            // TODO: Phase 14 — 通过 Addressables 异步加载 GameConfigSO 和首关 LevelConfigSO
            // 当前阶段 gameConfig 通过 Inspector 直接赋入

            yield return null; // 留一帧给其他初始化

            // 打开主菜单
            HomeSystem.Open(ctx);

            isInit = true;
        }

        // ==== 事件绑定 ====

        void BindingEvents() {

            // ---- Game ----
            ctx.events_Game.OnJumpHandle = () => {
                PlayerController.HandleJump(ctx);
            };

            ctx.events_Game.OnLoseHandle = () => {
                LoseSystem.OpenCo(ctx);
            };

            ctx.events_Game.OnWinHandle = () => {
                WinSystem.OpenCo(ctx);
            };

            ctx.events_Game.OnPauseHandle = () => {
                PauseSystem.Open(ctx);
            };

            // ---- Home ----
            ctx.events_Home.OnStartHandle = () => {
                // 关闭主菜单，用当前 config 开始游戏
                HomeSystem.Close(ctx);
                GameSystem.NewLevelIE(ctx, ctx.currentLevelConfig);
            };

            ctx.events_Home.OnLevelSelectHandle = () => {
                LevelSelectSystem.Open(ctx);
            };

            // ---- Lose ----
            ctx.events_Lose.OnRetryHandle = () => {
                GameSystem.RetryLevel(ctx);
            };

            ctx.events_Lose.OnReviveHandle = () => {
                ReviveSystem.TryReviveIE(ctx);
            };

            ctx.events_Lose.OnHomeHandle = () => {
                GameSystem.ExitLevel(ctx);
                HomeSystem.Open(ctx);
            };

            // ---- Win ----
            ctx.events_Win.OnNextLevelHandle = () => {
                GameSystem.NextLevelIE(ctx);
            };

            ctx.events_Win.OnHomeHandle = () => {
                GameSystem.ExitLevel(ctx);
                HomeSystem.Open(ctx);
            };

            // ---- Pause ----
            ctx.events_Pause.OnResumeHandle = () => {
                PauseSystem.Close(ctx);
                GameSystem.Resume(ctx);
            };

            ctx.events_Pause.OnExitHandle = () => {
                PauseSystem.Close(ctx);
                GameSystem.ExitLevel(ctx);
                HomeSystem.Open(ctx);
            };

            // ---- LevelSelect ----
            ctx.events_LevelSelect.OnSelectHandle = (config) => {
                LevelSelectSystem.Close(ctx);
                ctx.currentLevelConfig = config;
                GameSystem.NewLevelIE(ctx, config);
            };

            // ---- Panel Binding（将面板按钮接入各事件） ----
            PanelController_MainMenu.Binding(ctx);
            PanelController_HUD.Binding(ctx);
            PanelController_Lose.Binding(ctx);
            PanelController_Win.Binding(ctx);
            PanelController_Pause.Binding(ctx);
            PanelController_LevelSelect.Binding(ctx);
            PanelController_Settings.Binding(ctx);
        }

        // ==== 应用焦点 / 退出 ====

        void OnApplicationFocus(bool hasFocus) {
            if (!isInit) {
                return;
            }

            if (!hasFocus) {
                // 失去焦点时保存，防止数据丢失
                SaveController.Save(ctx);
            }
        }

        void OnApplicationQuit() {
            if (isInit) {
                SaveController.Save(ctx);
            }
        }

        // ==== 私有工具 ====

        // 计算岩浆与玩家的接近度（0=很远，1=紧贴），用于 AudioManager 的 BGM 渐强
        float CalcLavaProximity() {
            if (!isInit) {
                return 0f;
            }

            float playerY = ctx.playerEntity.worldY;
            float lavaY = ctx.lavaEntity.worldY;
            float diff = playerY - lavaY; // 玩家在岩浆上方时为正值

            // 以 20 个单位为"很安全"基准，接近 0 时接近度趋近 1
            float safeDistance = 20f;
            return Mathf.Clamp01(1f - diff / safeDistance);
        }
    }
}

