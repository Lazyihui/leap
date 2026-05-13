using UnityEngine;
using UnityEngine.InputSystem;

namespace WJ {

    // 输入模块：仅采样触控状态，不处理任何游戏业务逻辑
    // 每帧由 ClientMain.Update 调用 Process()，其他系统只读取属性
    public class InputModule : MonoBehaviour {

        // 本帧是否为触摸起始帧（手指刚按下，仅保持一帧）
        public bool IsTouchDown { get; private set; }
        // 触摸是否持续按住（按下期间每帧为 true，含起始帧）
        public bool IsTouchHeld { get; private set; }
        // 当前触摸的屏幕坐标（像素）
        public Vector2 TouchPosition { get; private set; }

        // 刷新输入状态，由 ClientMain.Update 每帧调用
        public void Process() {
            var pointer = Pointer.current;
            if (pointer == null) {
                // 没有输入设备时，清空所有状态
                IsTouchDown = false;
                IsTouchHeld = false;
                return;
            }

            TouchPosition = pointer.position.ReadValue();
            IsTouchDown = pointer.press.wasPressedThisFrame;
            IsTouchHeld = pointer.press.isPressed;
        }
    }
}
