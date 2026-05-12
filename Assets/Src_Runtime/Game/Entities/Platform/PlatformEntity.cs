using UnityEngine;

namespace WJ {

    // 平台实体，走 Pool，需要完整生命周期
    public class PlatformEntity : MonoBehaviour {

        public PlatformType platformType; // 平台类型（实心/单向/弹跳/消失）
        public WallSide side;             // 贴边方向（左墙/右墙）
        public float worldY;              // 平台世界 Y 坐标

        // 构造期初始化，Instantiate 后立刻调用一次
        public void Ctor() {
            Release();
        }

        // 每次从 Pool 取出后，赋值业务字段前调用
        public void Reuse() {
            gameObject.SetActive(true);
        }

        // 赋值完业务字段后调用，重置运行时状态
        public void Init() {
        }

        // 归还 Pool 前调用
        public void Release() {
            StopAllCoroutines();
            gameObject.SetActive(false);
        }
    }
}
