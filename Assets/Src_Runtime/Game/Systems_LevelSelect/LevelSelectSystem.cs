using WJ.Controllers;

namespace WJ.Systems_LevelSelect {

    // 关卡选择系统：显示章节/关卡列表，玩家选中后触发新游戏
    public static class LevelSelectSystem {

        // 打开关卡选择面板
        public static void Open(GameContext ctx) {
            PanelController_LevelSelect.Open(ctx);
        }

        // 关闭关卡选择面板（返回主菜单）
        public static void Close(GameContext ctx) {
            PanelController_LevelSelect.Close(ctx);
        }
    }
}
