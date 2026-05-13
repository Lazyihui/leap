namespace WJ.Controllers {

    // 设置面板控制器：同步存档设置，绑定三个开关和关闭按钮
    public static class PanelController_Settings {

        public static void Open(GameContext ctx) {
            PanelOpenResult res = ctx.uiManager.P_TryOpen<Panel_Settings>(PanelType.Settings, UIRootLevel.SuperTop, out var panel);
            if (res == PanelOpenResult.FirstOpen) {
                panel.Ctor();
                panel.OnBgmToggle = (isOn) => {
                    ctx.userEntity.settingComponent.bgmOn = isOn;
                    // TODO: Phase 13 — AudioManager.SetBgmEnabled(isOn)
                };
                panel.OnSfxToggle = (isOn) => {
                    ctx.userEntity.settingComponent.sfxOn = isOn;
                    // TODO: Phase 13 — AudioManager.SetSfxEnabled(isOn)
                };
                panel.OnVibrateToggle = (isOn) => {
                    ctx.userEntity.settingComponent.vibrateOn = isOn;
                };
                panel.OnCloseHandle = () => {
                    // 关闭设置，重新显示主菜单
                    Close(ctx);
                };
            }
            var setting = ctx.userEntity.settingComponent;
            panel.Init();
            panel.Refresh(setting.bgmOn, setting.sfxOn, setting.vibrateOn);
            panel.Show();
        }

        public static void Close(GameContext ctx) {
            bool has = ctx.uiManager.P_TryGet<Panel_Settings>(PanelType.Settings, out var panel);
            if (has) {
                panel.Hide();
            }
        }
    }
}
