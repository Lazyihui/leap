using System;
using UnityEngine;

namespace WJ {

    // 存档控制器：PlayerPrefs + JsonUtility 序列化用户数据
    public static class SaveController {

        const string SaveKey = "WJ_SaveData";

        // 用于 JsonUtility 序列化的存档模型（Dictionary 拆成两个并行数组）
        [Serializable]
        class SaveModel {
            public int unlockedChapter;
            public int unlockedLevel;
            public int bestScoreGlobal;
            public string[] bestScoreKeys;   // 各关卡 key: "chapter-level"
            public int[] bestScoreValues;    // 与 bestScoreKeys 下标对齐的分数
            public bool bgmOn;
            public bool sfxOn;
            public bool vibrateOn;
        }

        // 从 PlayerPrefs 加载存档并写入 UserEntity；首次启动时保持默认值
        public static void Load(GameContext ctx) {
        }

        // 将 UserEntity 当前数据序列化并写入 PlayerPrefs
        public static void Save(GameContext ctx) {
            // 存档未加载完成时不允许覆盖写入，防止丢失数据
        }
    }
}
