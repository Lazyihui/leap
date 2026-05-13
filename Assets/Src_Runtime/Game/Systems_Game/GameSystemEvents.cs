using System;

namespace WJ {

    // Game 系统事件集合：承载游戏运行阶段的所有业务事件委托
    // 注：此为 Phase 7 前向引用桩，Phase 8 补全所有事件定义
    public class GameSystemEvents {

        public Action OnJumpHandle;  // 玩家触屏跳跃
        public Action OnLoseHandle;  // 玩家死亡
        public Action OnWinHandle;   // 关卡通关
        public Action OnPauseHandle; // 游戏暂停
    }
}
