using UnityEngine;

namespace WJ {

    // 岩浆控制器：驱动岩浆持续上升，以及复活时将岩浆下移到屏幕外
    public static class LavaController {

        // 每帧调用：按 speed 匀速上升岩浆
        public static void Tick(GameContext ctx, float dt) {
            // 未在游戏中或已暂停时不移动岩浆
            if (!ctx.gameEntity.state.isPlaying || ctx.gameEntity.state.isPaused) {
                return;
            }

            ctx.lavaEntity.worldY += ctx.lavaEntity.speed * dt;

            Vector3 pos = ctx.lavaEntity.transform.position;
            pos.y = ctx.lavaEntity.worldY;
            ctx.lavaEntity.transform.position = pos;
        }

        // 复活后将岩浆重置到屏幕下方，给玩家一段安全时间
        public static void ResetBelowScreen(GameContext ctx) {
            float camHalfHeight = ctx.mainCamera.orthographicSize;
            // 屏幕底部再往下 2 个单位，确保岩浆完全不可见
            float belowY = ctx.mainCamera.transform.position.y - camHalfHeight - 2f;

            Vector3 pos = ctx.lavaEntity.transform.position;
            pos.y = belowY;
            ctx.lavaEntity.transform.position = pos;
            ctx.lavaEntity.worldY = belowY;
        }
    }
}
