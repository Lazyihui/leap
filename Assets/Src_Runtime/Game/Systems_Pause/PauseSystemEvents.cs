using System;

namespace WJ {

    // Pause 系统事件集合：暂停菜单的按钮操作事件
    public class PauseSystemEvents {

        // 继续游戏（从暂停恢复）
        public Action OnResumeHandle;
        public void OnResumeInvoke() { OnResumeHandle.Invoke(); }

        // 退出关卡，返回主菜单
        public Action OnExitHandle;
        public void OnExitInvoke() { OnExitHandle.Invoke(); }

        public PauseSystemEvents() { }
    }
}
