using UnityEngine;

namespace WJ {

    // 玩家实体，场景唯一，不走 Pool
    public class PlayerEntity : MonoBehaviour {

        public PlayerState state;    // 当前状态机状态
        public Vector2 velocity;     // 当前速度（x: 水平, y: 垂直）
        public bool isOnGround;      // 是否站在平台上
        public WallSide wallSide;    // 贴墙方向
        public bool isInvincible;       // 是否处于无敌状态（复活后）
        public float invincibleTimer;   // 无敌剩余时长（秒），由 PlayerController.Tick 倒计时
        public float worldY;            // 当前世界 Y 坐标（实时同步 transform.position.y）
    }
}
