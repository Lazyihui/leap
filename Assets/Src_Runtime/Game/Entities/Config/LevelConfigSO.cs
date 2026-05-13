using UnityEngine;

namespace WJ {

    [CreateAssetMenu(fileName = "So_Level_", menuName = "WJ/LevelConfigSO")]
    public class LevelConfigSO : ScriptableObject {

        public int chapter;                     // 章节编号（从1开始）
        public int levelIndex;                  // 关内编号（从1开始）
        public PlatformRuleSO[] platformRules;  // 本关平台生成规则
        public ObstacleRuleSO[] obstacleRules;  // 本关障碍物生成规则
        public float lavaSpeedMultiplier;       // 岩浆速度倍率（叠加到 lavaBaseSpeed）
        public int totalPlatformCount;          // 通关所需总平台数
    }
}
