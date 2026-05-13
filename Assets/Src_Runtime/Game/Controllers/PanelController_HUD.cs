namespace WJ.Controllers {

    // HUD 面板控制器：控制游戏内 HUD 的显隐，绑定暂停按钮
    public static class PanelController_HUD {

        public static void Open(GameContext ctx) {
            ctx.panel_HUD.Show();
        }

        public static void Close(GameContext ctx) {
            ctx.panel_HUD.Hide();
        }

        // 刷新高度/最高分显示（由 HUDController.Tick 每帧调用）
        public static void Refresh(GameContext ctx, float currentHeight, int bestScore) {
            ctx.panel_HUD.Refresh(currentHeight, bestScore);
        }

        // 将面板按钮回调接入事件系统（由 ClientMain.BindingEvents 调用一次）
        public static void Binding(GameContext ctx) {
            ctx.panel_HUD.OnPauseHandle = () => {
                ctx.events_Game.OnPauseHandle?.Invoke();
            };
        }
    }
}
