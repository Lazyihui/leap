using UnityEngine;

namespace WJ {

    // 摄像机控制器：Y 轴只升不降 Lerp 追随玩家，死亡时稍微下移展示死亡点
    public static class CameraController {

        // 每帧调用：根据游戏阶段平滑更新摄像机 Y 坐标
        public static void Tick(GameContext ctx, float dt) {
            var cam = ctx.mainCamera;
            var player = ctx.playerEntity;
            var config = ctx.gameConfig;

            Vector3 camPos = cam.transform.position;

            if (ctx.gameEntity.state.phase == GamePhase.Lose) {
                // 死亡阶段：镜头缓慢下移到玩家死亡点，让玩家看清死亡原因
                float deathTargetY = player.worldY - config.cameraDeathBelowOffset;
                camPos.y = Mathf.Lerp(camPos.y, deathTargetY, dt * 3f);
            } else {
                // 正常阶段：仅当玩家高于镜头中心时才向上追随（不下降）
                if (player.worldY > camPos.y) {
                    camPos.y = Mathf.Lerp(camPos.y, player.worldY, dt * 5f);
                }
            }

            cam.transform.position = camPos;
        }
    }
}
