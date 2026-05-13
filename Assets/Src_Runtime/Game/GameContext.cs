using UnityEngine;

namespace WJ {

    // 游戏全局上下文：纯数据容器，无任何逻辑，所有层通过 ctx 参数访问一切依赖
    public class GameContext {

        // ==== Module ====
        public InputModule inputModule;         // 触屏输入采样（MonoBehaviour）
        public AssetModule assetModule;         // 资源加载（同步/异步）

        // ==== Manager ====
        public AudioManager audioManager;       // BGM / SFX 播放
        public VFXManager vfxManager;           // 粒子特效生命周期
        public AdsManager adsManager;           // 激励广告（MonoBehaviour）
        public VibrateManager vibrateManager;   // 震动反馈
        public UIManager uiManager;               // UI 面板显示/隐藏，模态控制


        // ==== Entity ====
        public PlayerEntity playerEntity;       // 玩家实体（场景唯一 MonoBehaviour）
        public LavaEntity lavaEntity;           // 岩浆实体（场景唯一 MonoBehaviour）
        public GameEntity gameEntity;           // 游戏运行状态
        public UserEntity userEntity;           // 用户数据（存档来源）

        // ==== Config ====
        public GameConfigSO gameConfig;             // 全局数值配置（Inspector 拖入）
        public LevelConfigSO currentLevelConfig;    // 当前关卡配置，每次 NewLevelIE 更新

        // ==== Repository ====
        public PlatformRepository platformRepository;
        public ObstacleRepository obstacleRepository;

        // ==== Pool ====
        public PlatformPool platformPool;
        public ObstaclePool obstaclePool;

        // ==== SystemEvents ====
        public GameSystemEvents events_Game;               // 游戏运行期（跳跃/死亡/通关/暂停）
        public HomeSystemEvents events_Home;               // 主菜单（开始/关卡选择）
        public LoseSystemEvents events_Lose;               // 死亡面板（重试/复活/返回）
        public WinSystemEvents events_Win;                 // 通关面板（下一关/返回）
        public PauseSystemEvents events_Pause;             // 暂停菜单（继续/退出）
        public LevelSelectSystemEvents events_LevelSelect; // 关卡选择（选中关卡）

        // ==== Panel ====
        public Panel_MainMenu panel_MainMenu;
        public Panel_HUD panel_HUD;
        public Panel_Lose panel_Lose;
        public Panel_Win panel_Win;
        public Panel_Pause panel_Pause;
        public Panel_LevelSelect panel_LevelSelect;
        public Panel_Settings panel_Settings;
        public Panel_Busy panel_Busy;

        // ==== Unity Engine ====
        public Camera mainCamera;          // 主摄像机
        public MonoBehaviour runner;       // 协程宿主（ClientMain 本身）

        public GameContext() {
            // 所有 SystemEvents 必须在构造时创建，否则 BindingEvents 会 NullRef
            events_Game        = new GameSystemEvents();
            events_Home        = new HomeSystemEvents();
            events_Lose        = new LoseSystemEvents();
            events_Win         = new WinSystemEvents();
            events_Pause       = new PauseSystemEvents();
            events_LevelSelect = new LevelSelectSystemEvents();
        }
    }
}
