namespace WJ.Controllers {

    // HUD 控制器：每帧把当前高度和历史最高分推送到 Panel_HUD
    public static class HUDController {

        // 每帧调用：读取本局最高 Y 和历史最高分，刷新 HUD 文本
        public static void Tick(GameContext ctx) {
            float currentHeight = ctx.gameEntity.state.currentHeight;
            int bestScore = ctx.userEntity.scoreComponent.bestScoreGlobal;

            // TODO: Phase 12 — PanelController_HUD.Refresh(ctx, currentHeight, bestScore)
        }
    }
}
