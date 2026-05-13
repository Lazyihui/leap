namespace WJ.Controllers {

    // 暂停面板控制器：显示/隐藏暂停菜单，绑定继续/退出按钮
    public static class PanelController_Pause {

        public static void Open(GameContext ctx) {
            ctx.panel_Pause.Show();
        }

        public static void Close(GameContext ctx) {
            ctx.panel_Pause.Hide();
        }

        // 将面板按钮回调接入事件系统（由 ClientMain.BindingEvents 调用一次）
        public static void Binding(GameContext ctx) {
            var panel = ctx.panel_Pause;

            panel.OnResumeHandle = () => {
                ctx.events_Pause.OnResumeHandle?.Invoke();
            };
            panel.OnExitHandle = () => {
                ctx.events_Pause.OnExitHandle?.Invoke();
            };
        }
    }
}
