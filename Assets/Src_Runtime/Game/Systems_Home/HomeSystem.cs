using UnityEngine;

namespace WJ.Systems_Home {

    // 主菜单系统：控制主菜单面板的打开/关闭及 BGM
    public static class HomeSystem {

        // 打开主菜单（停止游戏 BGM，显示主菜单面板）
        public static void Open(GameContext ctx) {
            ctx.gameEntity.state.phase = GamePhase.Home;
            // TODO: Phase 12 — PanelController_MainMenu.Open(ctx)
            // TODO: Phase 12 — AudioManager 播放主菜单 BGM
        }

        // 关闭主菜单（进入游戏前调用）
        public static void Close(GameContext ctx) {
            // TODO: Phase 12 — PanelController_MainMenu.Close(ctx)
        }
    }
}
