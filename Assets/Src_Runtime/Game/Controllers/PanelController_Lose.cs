using UnityEngine;

namespace WJ.Controllers {

    // 死亡面板控制器：显示本局分数，绑定重试/复活/返回三个出口
    public static class PanelController_Lose {

        public static void Open(GameContext ctx) {
            int score = Mathf.RoundToInt(ctx.gameEntity.state.currentHeight);
            bool canRevive = !ctx.gameEntity.state.hasRevived;

            ctx.panel_Lose.Refresh(score);
            ctx.panel_Lose.SetReviveInteractable(canRevive);
            ctx.panel_Lose.Show();
        }

        public static void Close(GameContext ctx) {
            ctx.panel_Lose.Hide();
        }

        // 将面板按钮回调接入事件系统（由 ClientMain.BindingEvents 调用一次）
        public static void Binding(GameContext ctx) {
            var panel = ctx.panel_Lose;

            panel.OnRetryHandle = () => {
                ctx.events_Lose.OnRetryHandle?.Invoke();
            };
            panel.OnReviveHandle = () => {
                ctx.events_Lose.OnReviveHandle?.Invoke();
            };
            panel.OnHomeHandle = () => {
                ctx.events_Lose.OnHomeHandle?.Invoke();
            };
        }
    }
}
