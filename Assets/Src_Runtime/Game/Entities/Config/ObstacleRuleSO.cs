using UnityEngine;

namespace WJ {

    [CreateAssetMenu(fileName = "So_ObstacleRule_", menuName = "WJ/ObstacleRuleSO")]
    public class ObstacleRuleSO : ScriptableObject {

        public ObstacleType obstacleType; // 障碍物类型
        public float spawnWeight;         // 生成权重（越大越容易出现）
    }
}
