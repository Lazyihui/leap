using UnityEngine;

namespace WJ {

    // 摄像机控制器：Y 轴只升不降 Lerp 追随玩家，死亡时稍微下移展示死亡点
    public static class CameraController {

        // 每帧调用：根据游戏阶段平滑更新摄像机 Y 坐标
        public static void Tick(GameContext ctx, float dt) {
        }
    }
}
