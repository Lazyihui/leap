namespace WJ.Controllers {

    // 设置面板控制器：同步存档设置，绑定三个开关和关闭按钮
    public static class PanelController_Settings {

        public static void Open(GameContext ctx) {
            var setting = ctx.userEntity.settingComponent;
            ctx.panel_Settings.Refresh(setting.bgmOn, setting.sfxOn, setting.vibrateOn);
            ctx.panel_Settings.Show();
        }

        public static void Close(GameContext ctx) {
            ctx.panel_Settings.Hide();
        }

        // 将面板控件回调接入业务逻辑（由 ClientMain.BindingEvents 调用一次）
        public static void Binding(GameContext ctx) {
            var panel = ctx.panel_Settings;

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
                PanelController_MainMenu.Open(ctx);
            };
        }
    }
}
