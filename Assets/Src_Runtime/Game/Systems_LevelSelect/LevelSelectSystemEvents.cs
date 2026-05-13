using System;

namespace WJ {

    // LevelSelect 系统事件集合：关卡选择界面的操作事件
    public class LevelSelectSystemEvents {

        // 选中某个关卡并开始游戏，携带关卡配置引用
        public Action<LevelConfigSO> OnSelectHandle;
        public void OnSelectInvoke(LevelConfigSO levelConfig) { OnSelectHandle.Invoke(levelConfig); }

        public LevelSelectSystemEvents() { }
    }
}
