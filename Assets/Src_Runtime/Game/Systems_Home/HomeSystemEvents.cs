using System;

namespace WJ {

    // Home 系统事件集合：主菜单界面的跨系统跳转事件
    public class HomeSystemEvents {

        // 开始游戏（进入当前关卡）
        public Action OnStartHandle;
        public void OnStartInvoke() { OnStartHandle.Invoke(); }

        // 打开关卡选择界面
        public Action OnLevelSelectHandle;
        public void OnLevelSelectInvoke() { OnLevelSelectHandle.Invoke(); }

        public HomeSystemEvents() { }
    }
}
