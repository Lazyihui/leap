namespace WJ {

    // 用户设置数据，默认全开
    public class UserSettingComponent {

        public bool bgmOn;      // BGM 开关
        public bool sfxOn;      // 音效开关
        public bool vibrateOn;  // 振动开关

        public UserSettingComponent() {
            bgmOn = true;
            sfxOn = true;
            vibrateOn = true;
        }
    }
}
