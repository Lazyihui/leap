using System;

namespace WJ {

    // Game 系统事件集合：承载游戏运行阶段的所有业务事件委托
    public class GameSystemEvents {

        // 玩家触屏跳跃
        public Action OnJumpHandle;
        public void OnJumpInvoke() { OnJumpHandle.Invoke(); }

        // 玩家死亡
        public Action OnLoseHandle;
        public void OnLoseInvoke() { OnLoseHandle.Invoke(); }

        // 关卡通关
        public Action OnWinHandle;
        public void OnWinInvoke() { OnWinHandle.Invoke(); }

        // 游戏暂停
        public Action OnPauseHandle;
        public void OnPauseInvoke() { OnPauseHandle.Invoke(); }

        public GameSystemEvents() { }
    }
}
