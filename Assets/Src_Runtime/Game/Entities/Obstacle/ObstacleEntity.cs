using UnityEngine;

namespace WJ {

    // 障碍物实体，走 Pool，需要完整生命周期
    public class ObstacleEntity : MonoBehaviour {

        public ObstacleType obstacleType;    // 障碍物类型
        public PlatformEntity ownerPlatform; // 所属平台引用（Unspawn 时需要解引用）

        // 构造期初始化，Instantiate 后立刻调用一次
        public void Ctor() {
            Release();
        }

        // 每次从 Pool 取出后调用
        public void Reuse() {
            gameObject.SetActive(true);
        }

        // 赋值业务字段后调用，重置运行时状态
        public void Init() {
            ownerPlatform = null;
        }

        // 归还 Pool 前调用
        public void Release() {
            StopAllCoroutines();
            ownerPlatform = null;
            gameObject.SetActive(false);
        }
    }
}
