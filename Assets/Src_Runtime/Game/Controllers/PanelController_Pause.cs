namespace WJ.Controllers {

    // 暂停面板控制器：显示/隐藏暂停菜单，绑定继续/退出按钮
    public static class PanelController_Pause {

        public static void Open(GameContext ctx) {
            PanelOpenResult res = ctx.uiManager.P_TryOpen<Panel_Pause>(PanelType.Pause, UIRootLevel.SuperTop, out var panel);
            if (res == PanelOpenResult.FirstOpen) {
                panel.Ctor();
                panel.OnResumeHandle = () => {
                    ctx.events_Pause.OnResumeHandle?.Invoke();
                };
                panel.OnExitHandle = () => {
                    ctx.events_Pause.OnExitHandle?.Invoke();
                };
            }
            panel.Init();
            panel.Show();
        }

        public static void Close(GameContext ctx) {
            bool has = ctx.uiManager.P_TryGet<Panel_Pause>(PanelType.Pause, out var panel);
            if (has) {
                panel.Hide();
            }
        }
    }
}
