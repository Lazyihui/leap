namespace WJ {

    // 游戏状态实体，聚合运行时状态与当前关卡信息
    public class GameEntity {

        public GameSystemState state; // 游戏运行时状态

        public int currentChapter;   // 当前章节编号
        public int currentLevel;     // 当前关卡编号

        public GameEntity() {
            state = new GameSystemState();
        }
    }
}
