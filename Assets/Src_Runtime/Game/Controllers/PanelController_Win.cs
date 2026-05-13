using UnityEngine;

namespace WJ.Controllers {

    // 通关面板控制器：展示本局分数，绑定下一关/返回主菜单
    public static class PanelController_Win {

        public static void Open(GameContext ctx) {
            int score = Mathf.RoundToInt(ctx.gameEntity.state.currentHeight);
            ctx.panel_Win.Refresh(score);
            ctx.panel_Win.Show();
        }

        public static void Close(GameContext ctx) {
            ctx.panel_Win.Hide();
        }

        // 将面板按钮回调接入事件系统（由 ClientMain.BindingEvents 调用一次）
        public static void Binding(GameContext ctx) {
            var panel = ctx.panel_Win;

            panel.OnNextLevelHandle = () => {
                ctx.events_Win.OnNextLevelHandle?.Invoke();
            };
            panel.OnHomeHandle = () => {
                ctx.events_Win.OnHomeHandle?.Invoke();
            };
        }
    }
}
