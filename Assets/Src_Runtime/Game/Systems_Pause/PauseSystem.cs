using UnityEngine;

namespace WJ.Systems_Pause {

    // 暂停系统：冻结游戏 Tick，显示/隐藏暂停面板
    public static class PauseSystem {

        // 暂停游戏并打开暂停菜单
        public static void Open(GameContext ctx) {
            ctx.gameEntity.state.isPaused = true;
            ctx.gameEntity.state.isPlaying = false;
            ctx.gameEntity.state.phase = GamePhase.Paused;
            // TODO: Phase 12 — PanelController_Pause.Open(ctx)
        }

        // 关闭暂停菜单（恢复由 GameSystem.Resume 负责，此处只关面板）
        public static void Close(GameContext ctx) {
            // TODO: Phase 12 — PanelController_Pause.Close(ctx)
        }
    }
}
