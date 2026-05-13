namespace WJ.Controllers {

    // HUD 面板控制器：控制游戏内 HUD 的显隐，绑定暂停按钮
    public static class PanelController_HUD {

        public static void Open(GameContext ctx) {
            PanelOpenResult res = ctx.uiManager.P_TryOpen<Panel_HUD>(PanelType.HUD, UIRootLevel.Middle, out var panel);
            if (res == PanelOpenResult.FirstOpen) {
                panel.Ctor();
                panel.OnPauseHandle = () => {
                    ctx.events_Game.OnPauseHandle?.Invoke();
                };
            }
            panel.Init();
            panel.Show();
        }

        public static void Close(GameContext ctx) {
            bool has = ctx.uiManager.P_TryGet<Panel_HUD>(PanelType.HUD, out var panel);
            if (has) {
                panel.Hide();
            }
        }

        // 刷新高度/最高分显示（由 HUDController.Tick 每帧调用）
        public static void Refresh(GameContext ctx, float currentHeight, int bestScore) {
            bool has = ctx.uiManager.P_TryGet<Panel_HUD>(PanelType.HUD, out var panel);
            if (has) {
                panel.Refresh(currentHeight, bestScore);
            }
        }
    }
}
