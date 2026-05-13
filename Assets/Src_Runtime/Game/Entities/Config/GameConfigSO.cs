using UnityEngine;

namespace WJ {

    [CreateAssetMenu(fileName = "So_GameConfig", menuName = "WJ/GameConfigSO")]
    public class GameConfigSO : ScriptableObject {

        [Header("玩家移动")]
        public float walkSpeed;               // 横向行走速度
        public float jumpVelocity;            // 起跳初速度
        public float gravity;                 // 重力倍率
        public float wallSlideSpeed;          // 贴墙下滑速度
        public float wallJumpHorizontalSpeed; // 蹬墙跳水平速度
        public float wallTriggerDistance;     // 触墙检测距离

        [Header("关卡生成")]
        public float platformSpacingY;        // 平台垂直间距

        [Header("岩浆")]
        public float lavaBaseSpeed;           // 岩浆基础上升速度

        [Header("游戏流程")]
        public float reviveInvincibleDuration; // 复活后无敌持续时间（秒）
        public float deathPauseDuration;       // 死亡后定格时间（秒）
        public float cameraDeathBelowOffset;   // 死亡时摄像机向下偏移量
    }
}
