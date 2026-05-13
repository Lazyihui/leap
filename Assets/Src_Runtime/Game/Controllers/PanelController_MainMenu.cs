namespace WJ.Controllers {

    // 主菜单面板控制器：显示/隐藏面板，绑定三个按钮回调
    public static class PanelController_MainMenu {

        public static void Open(GameContext ctx) {
            ctx.panel_MainMenu.Show();
        }

        public static void Close(GameContext ctx) {
            ctx.panel_MainMenu.Hide();
        }

        // 将面板按钮回调接入事件系统（由 ClientMain.BindingEvents 调用一次）
        public static void Binding(GameContext ctx) {
            var panel = ctx.panel_MainMenu;

            panel.OnStartHandle = () => {
                ctx.events_Home.OnStartHandle?.Invoke();
            };
            panel.OnLevelSelectHandle = () => {
                ctx.events_Home.OnLevelSelectHandle?.Invoke();
            };
            panel.OnSettingsHandle = () => {
                // 关闭主菜单，打开设置
                Close(ctx);
                PanelController_Settings.Open(ctx);
            };
        }
    }
}
