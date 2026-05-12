namespace WJ {

    // 玩家状态机状态
    public enum PlayerState {
        Walking,   // 在平台上行走
        Airborne,  // 空中（上升或下落）
        WallSlide, // 贴墙下滑
        Dead,      // 死亡
    }

    // 障碍物类型
    public enum ObstacleType {
        Spike,   // 尖刺（静止）
        Moving,  // 移动障碍物
        Flying,  // 飞行障碍物
    }

    // UI 面板类型
    public enum PanelType {
        MainMenu,    // 主菜单
        HUD,         // 游戏内 HUD
        Lose,        // 死亡面板
        Win,         // 通关面板
        Pause,       // 暂停菜单
        LevelSelect, // 关卡选择
        Settings,    // 设置
        Busy,        // 全屏加载遮罩
    }

    // 玩家贴墙方向
    public enum WallSide {
        Left,  // 贴左墙
        Right, // 贴右墙
    }

    // 游戏整体阶段
    public enum GamePhase {
        Home,    // 主菜单阶段
        Playing, // 游戏进行中
        Paused,  // 暂停
        Lose,    // 死亡结算
        Win,     // 通关结算
    }
}
