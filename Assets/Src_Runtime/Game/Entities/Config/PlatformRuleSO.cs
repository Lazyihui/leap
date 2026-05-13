using UnityEngine;

namespace WJ {

    [CreateAssetMenu(fileName = "So_PlatformRule_", menuName = "WJ/PlatformRuleSO")]
    public class PlatformRuleSO : ScriptableObject {

        public PlatformType platformType; // 平台类型
        public float spawnWeight;         // 生成权重（越大越容易出现）
        public float minY;                // 相对上一平台的最小垂直间距
        public float maxY;                // 相对上一平台的最大垂直间距
        public bool canHaveObstacle;      // 是否允许在此平台上生成障碍物
    }
}
