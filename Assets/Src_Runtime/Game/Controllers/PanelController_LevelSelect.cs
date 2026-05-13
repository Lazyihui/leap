namespace WJ.Controllers {

    // 关卡选择面板控制器：显示关卡列表，处理选中和关闭逻辑
    public static class PanelController_LevelSelect {

        public static void Open(GameContext ctx) {
            // TODO: Phase 14 — 将解锁的关卡列表传给 panel 动态生成按钮
            ctx.panel_LevelSelect.Show();
        }

        public static void Close(GameContext ctx) {
            ctx.panel_LevelSelect.Hide();
        }

        // 将面板回调接入事件系统（由 ClientMain.BindingEvents 调用一次）
        public static void Binding(GameContext ctx) {
            var panel = ctx.panel_LevelSelect;

            panel.OnSelectHandle = (config) => {
                ctx.events_LevelSelect.OnSelectHandle?.Invoke(config);
            };
            panel.OnCloseHandle = () => {
                // 关闭关卡选择，重新显示主菜单
                Close(ctx);
                PanelController_MainMenu.Open(ctx);
            };
        }
    }
}
