namespace WJ {

    // 震动管理器：统一震动开关，按平台宏分发实际调用
    public class VibrateManager {

        // 震动总开关，由 SettingController 根据用户设置控制
        bool isOn = true;

        // 开关震动功能
        public void SetOn(bool enabled) {
            isOn = enabled;
        }

        // 短震动：用于跳跃、落地等轻反馈
        public void VibrateShort() {
            if (!isOn) {
                return;
            }

#if UNITY_WXGAME
            // 微信小游戏短震动（WX-WASM-SDK-V2）
            WX.VibrateShort(new VibrateShortOption { type = "heavy" });
#endif
            // 其他平台（编辑器/PC）不做震动，静默降级
        }

        // 长震动：用于死亡等强反馈
        public void VibrateLong() {
            if (!isOn) {
                return;
            }

#if UNITY_WXGAME
            // 微信小游戏长震动（WX-WASM-SDK-V2）
            WX.VibrateLong(new VibrateLongOption { });
#endif
            // 其他平台静默降级
        }
    }
}
