using System.Collections;
using UnityEngine;


namespace WJ.Controllers {

    // 主菜单面板控制器：显示/隐藏面板，绑定三个按钮回调
    public static class PanelController_MainMenu {

        public static void Open(GameContext ctx) {
            PanelOpenResult res = ctx.uiManager.P_TryOpen<Panel_MainMenu>(PanelType.MainMenu, UIRootLevel.SuperTop, out var panel);
            if (res == PanelOpenResult.FirstOpen) {
                panel.Ctor();
                panel.OnStartHandle = () => {
                    ctx.events_Home.OnStartHandle?.Invoke();
                };
                panel.OnLevelSelectHandle = () => {
                    ctx.events_Home.OnLevelSelectHandle?.Invoke();
                };
                panel.OnSettingsHandle = () => {
                    DebugUntil.Log("Settings Clicked");
                };
            }
            panel.Init();
            panel.Show();
        }

        public static void Close(GameContext ctx) {
            bool has = ctx.uiManager.P_TryGet<Panel_MainMenu>(PanelType.MainMenu, out var panel);
            if (has) {
                panel.Hide();
            }
            ;
        }
    }
}
