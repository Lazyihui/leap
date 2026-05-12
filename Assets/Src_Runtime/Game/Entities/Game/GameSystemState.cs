namespace WJ {

    // 游戏运行时状态（纯数据，放根命名空间）
    public class GameSystemState {

        public bool isPlaying;      // 是否正在游戏中（Update Tick 开关）
        public bool isPaused;       // 是否暂停
        public GamePhase phase;     // 当前游戏整体阶段
        public float currentHeight; // 本局玩家到达的最高世界 Y（用于计分）
        public bool hasRevived;     // 本局是否已使用过复活
    }
}
