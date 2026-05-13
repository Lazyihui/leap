using UnityEngine;

namespace WJ.Controllers {

    // 死亡面板控制器：显示本局分数，绑定重试/复活/返回三个出口
    public static class PanelController_Lose {

        public static void Open(GameContext ctx) {
            PanelOpenResult res = ctx.uiManager.P_TryOpen<Panel_Lose>(PanelType.Lose, UIRootLevel.SuperTop, out var panel);
            if (res == PanelOpenResult.FirstOpen) {
                panel.Ctor();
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
            int score = Mathf.RoundToInt(ctx.gameEntity.state.currentHeight);
            bool canRevive = !ctx.gameEntity.state.hasRevived;
            panel.Init();
            panel.Refresh(score);
            panel.SetReviveInteractable(canRevive);
            panel.Show();
        }

        public static void Close(GameContext ctx) {
            bool has = ctx.uiManager.P_TryGet<Panel_Lose>(PanelType.Lose, out var panel);
            if (has) {
                panel.Hide();
            }
        }
    }
}
