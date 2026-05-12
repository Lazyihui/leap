using System.Collections.Generic;

namespace WJ {

    // 分数数据
    public class UserScoreComponent {

        public int bestScoreGlobal;                // 全局历史最高分
        public Dictionary<string, int> bestScores; // 各关卡历史最高分（key: "chapter-level"）

        public UserScoreComponent() {
            bestScoreGlobal = 0;
            bestScores = new Dictionary<string, int>();
        }
    }
}
