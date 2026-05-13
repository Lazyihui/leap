using UnityEngine;

namespace WJ.Systems_Game {

    // 碰撞检测系统：每帧检测岩浆触碰与镜头底部跌落，触发死亡事件
    public static class CollisionSystem {

        // 每帧调用：岩浆碰触、镜头底部跌落 → OnLoseInvoke
        public static void Tick(GameContext ctx) {
            var player = ctx.playerEntity;

            // 无敌状态下跳过所有死亡检测（复活后短暂无敌期）
            if (player.isInvincible) {
                return;
            }

            // 检测岩浆：玩家 Y ≤ 岩浆顶端 Y
            if (player.worldY <= ctx.lavaEntity.worldY) {
                ctx.events_Game.OnLoseInvoke();
                return;
            }

            // 检测跌出镜头底部：玩家 Y 低于摄像机底边超过偏移量
            float cameraBottomY = ctx.mainCamera.transform.position.y - ctx.mainCamera.orthographicSize;
            if (player.worldY < cameraBottomY - ctx.gameConfig.cameraDeathBelowOffset) {
                ctx.events_Game.OnLoseInvoke();
            }
        }
    }
}
