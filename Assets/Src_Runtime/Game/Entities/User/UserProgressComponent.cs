namespace WJ {

    // 关卡进度数据
    public class UserProgressComponent {

        public int unlockedChapter; // 已解锁最高章节
        public int unlockedLevel;   // 已解锁最高关卡

        public UserProgressComponent() {
            unlockedChapter = 1; // 默认解锁第一章第一关
            unlockedLevel = 1;
        }
    }
}
