namespace WJ.Controllers {

    // 关卡选择面板控制器：显示关卡列表，处理选中和关闭逻辑
    public static class PanelController_LevelSelect {

        public static void Open(GameContext ctx) {
            PanelOpenResult res = ctx.uiManager.P_TryOpen<Panel_LevelSelect>(PanelType.LevelSelect, UIRootLevel.SuperTop, out var panel);
            if (res == PanelOpenResult.FirstOpen) {
                panel.Ctor();
                panel.OnSelectHandle = (config) => {
                    ctx.events_LevelSelect.OnSelectHandle?.Invoke(config);
                };
                panel.OnCloseHandle = () => {
                    // 关闭关卡选择，重新显示主菜单
                    Close(ctx);
                    PanelController_MainMenu.Open(ctx);
                };
            }
            // TODO: Phase 14 — 将解锁的关卡列表传给 panel 动态生成按钮
            panel.Init();
            panel.Show();
        }

        public static void Close(GameContext ctx) {
            bool has = ctx.uiManager.P_TryGet<Panel_LevelSelect>(PanelType.LevelSelect, out var panel);
            if (has) {
                panel.Hide();
            }
        }
    }
}
