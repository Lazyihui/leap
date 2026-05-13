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
            string json = PlayerPrefs.GetString(SaveKey, "");

            if (string.IsNullOrEmpty(json)) {
                // 首次启动，使用 UserEntity 构造器里的默认值即可
                ctx.userEntity.isSaveLoaded = true;
                return;
            }

            SaveModel model = JsonUtility.FromJson<SaveModel>(json);
            if (model == null) {
                Debug.LogWarning("SaveController.Load: 反序列化失败，使用默认值");
                ctx.userEntity.isSaveLoaded = true;
                return;
            }

            // 写入进度数据
            ctx.userEntity.progressComponent.unlockedChapter = model.unlockedChapter;
            ctx.userEntity.progressComponent.unlockedLevel = model.unlockedLevel;

            // 写入分数数据（全局最高分 + 各关卡最高分）
            ctx.userEntity.scoreComponent.bestScoreGlobal = model.bestScoreGlobal;
            if (model.bestScoreKeys != null && model.bestScoreValues != null) {
                int len = Mathf.Min(model.bestScoreKeys.Length, model.bestScoreValues.Length);
                for (int i = 0; i < len; i++) {
                    ctx.userEntity.scoreComponent.bestScores[model.bestScoreKeys[i]] = model.bestScoreValues[i];
                }
            }

            // 写入设置数据
            ctx.userEntity.settingComponent.bgmOn = model.bgmOn;
            ctx.userEntity.settingComponent.sfxOn = model.sfxOn;
            ctx.userEntity.settingComponent.vibrateOn = model.vibrateOn;

            ctx.userEntity.isSaveLoaded = true;
        }

        // 将 UserEntity 当前数据序列化并写入 PlayerPrefs
        public static void Save(GameContext ctx) {
            // 存档未加载完成时不允许覆盖写入，防止丢失数据
            if (!ctx.userEntity.isSaveLoaded) {
                Debug.LogWarning("SaveController.Save: 存档尚未加载，跳过保存");
                return;
            }

            var scores = ctx.userEntity.scoreComponent.bestScores;
            string[] keys = new string[scores.Count];
            int[] values = new int[scores.Count];
            int idx = 0;
            foreach (var pair in scores) {
                keys[idx] = pair.Key;
                values[idx] = pair.Value;
                idx++;
            }

            SaveModel model = new SaveModel {
                unlockedChapter = ctx.userEntity.progressComponent.unlockedChapter,
                unlockedLevel = ctx.userEntity.progressComponent.unlockedLevel,
                bestScoreGlobal = ctx.userEntity.scoreComponent.bestScoreGlobal,
                bestScoreKeys = keys,
                bestScoreValues = values,
                bgmOn = ctx.userEntity.settingComponent.bgmOn,
                sfxOn = ctx.userEntity.settingComponent.sfxOn,
                vibrateOn = ctx.userEntity.settingComponent.vibrateOn,
            };

            string json = JsonUtility.ToJson(model);
            PlayerPrefs.SetString(SaveKey, json);
            PlayerPrefs.Save();
        }
    }
}
