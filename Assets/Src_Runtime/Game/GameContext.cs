using UnityEngine;

namespace WJ {

    // 游戏上下文：所有运行时依赖的容器，由 ClientMain 创建并持有
    // 注：此为 Phase 7 前向引用桩，Phase 10 补全构造与事件绑定
    public class GameContext {

        // ---- 基础设施 ----
        public InputModule inputModule;       // 触屏输入模块
        public AudioManager audioManager;     // 音频管理器
        public VFXManager vfxManager;         // 特效管理器
        public AdsManager adsManager;         // 广告管理器
        public VibrateManager vibrateManager; // 震动管理器

        // ---- 实体 ----
        public PlayerEntity playerEntity;     // 玩家实体（场景唯一）
        public LavaEntity lavaEntity;         // 岩浆实体（场景唯一）
        public GameEntity gameEntity;         // 游戏运行状态
        public UserEntity userEntity;         // 用户数据

        // ---- 配置 ----
        public GameConfigSO gameConfig;             // 全局数值配置
        public LevelConfigSO currentLevelConfig;    // 当前关卡配置（每次 NewLevelIE 更新）

        // ---- 对象池 & 仓库 ----
        public PlatformPool platformPool;
        public PlatformRepository platformRepository;
        public ObstaclePool obstaclePool;
        public ObstacleRepository obstacleRepository;

        // ---- 系统事件 ----
        public GameSystemEvents gameSystemEvents;

        // ---- Unity 组件 ----
        public Camera mainCamera; // 主摄像机
    }
}
