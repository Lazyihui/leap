using UnityEngine;

namespace WJ.Controllers {

    // 通关面板控制器：展示本局分数，绑定下一关/返回主菜单
    public static class PanelController_Win {

        public static void Open(GameContext ctx) {
            PanelOpenResult res = ctx.uiManager.P_TryOpen<Panel_Win>(PanelType.Win, UIRootLevel.SuperTop, out var panel);
            if (res == PanelOpenResult.FirstOpen) {
                panel.Ctor();
                panel.OnNextLevelHandle = () => {
                    ctx.events_Win.OnNextLevelHandle?.Invoke();
                };
                panel.OnHomeHandle = () => {
                    ctx.events_Win.OnHomeHandle?.Invoke();
                };
            }
            int score = Mathf.RoundToInt(ctx.gameEntity.state.currentHeight);
            panel.Init();
            panel.Refresh(score);
            panel.Show();
        }

        public static void Close(GameContext ctx) {
            bool has = ctx.uiManager.P_TryGet<Panel_Win>(PanelType.Win, out var panel);
            if (has) {
                panel.Hide();
            }
        }
    }
}
