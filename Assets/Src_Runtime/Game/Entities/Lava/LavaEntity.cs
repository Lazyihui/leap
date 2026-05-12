using UnityEngine;

namespace WJ {

    // 岩浆实体，场景唯一，不走 Pool
    public class LavaEntity : MonoBehaviour {

        public float speed;   // 当前上升速度（unit/s）
        public float worldY;  // 岩浆顶端世界 Y 坐标
    }
}
