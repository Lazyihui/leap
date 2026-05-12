namespace WJ {

    // 用户数据实体，纯数据类，不继承 MonoBehaviour
    public class UserEntity {

        public bool isSaveLoaded; // 存档是否已成功加载

        public UserProgressComponent progressComponent;
        public UserScoreComponent     scoreComponent;
        public UserSettingComponent   settingComponent;
        public UserReviveComponent    reviveComponent;

        public UserEntity() {
            progressComponent = new UserProgressComponent();
            scoreComponent    = new UserScoreComponent();
            settingComponent  = new UserSettingComponent();
            reviveComponent   = new UserReviveComponent();
        }
    }
}
