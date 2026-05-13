using System;

namespace WJ {

    // Win 系统事件集合：通关结算面板的按钮操作事件
    public class WinSystemEvents {

        // 进入下一关
        public Action OnNextLevelHandle;
        public void OnNextLevelInvoke() { OnNextLevelHandle.Invoke(); }

        // 返回主菜单
        public Action OnHomeHandle;
        public void OnHomeInvoke() { OnHomeHandle.Invoke(); }

        public WinSystemEvents() { }
    }
}
