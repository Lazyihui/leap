using System;

namespace WJ {

    // Lose 系统事件集合：死亡面板的按钮操作事件
    public class LoseSystemEvents {

        // 重试当前关卡
        public Action OnRetryHandle;
        public void OnRetryInvoke() { OnRetryHandle.Invoke(); }

        // 观看激励广告复活
        public Action OnReviveHandle;
        public void OnReviveInvoke() { OnReviveHandle.Invoke(); }

        // 返回主菜单
        public Action OnHomeHandle;
        public void OnHomeInvoke() { OnHomeHandle.Invoke(); }

        public LoseSystemEvents() { }
    }
}
