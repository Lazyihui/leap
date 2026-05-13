using System.Collections;
using UnityEngine;
using WJ.Controllers;

namespace WJ.Systems_Win {

    // 通关系统：停止游戏循环，结算得分，打开通关面板
    public static class WinSystem {

        // 由 events_Game.OnWinHandle 触发，启动通关结算协程
        public static void OpenCo(GameContext ctx) {
            ctx.gameEntity.state.isPlaying = false;
            ctx.gameEntity.state.phase = GamePhase.Win;
            ctx.runner.StartCoroutine(OpenWin_IE(ctx));
        }

        // 结算本局最高分并打开通关面板
        static IEnumerator OpenWin_IE(GameContext ctx) {
            // 更新用户最高分记录
            UpdateBestScore(ctx);

            // 保存存档
            SaveController.Save(ctx);

            yield return null; // 留一帧给动效

            // TODO: Phase 12 — PanelController_Win.Open(ctx)
        }

        // 用本局 currentHeight 更新全局最高分和当前关卡最高分
        static void UpdateBestScore(GameContext ctx) {
            float height = ctx.gameEntity.state.currentHeight;
            int score = Mathf.RoundToInt(height);
            var scoreComp = ctx.userEntity.scoreComponent;

            // 刷新全局最高分
            if (score > scoreComp.bestScoreGlobal) {
                scoreComp.bestScoreGlobal = score;
            }

            // 刷新当前关卡最高分
            string levelKey = $"{ctx.gameEntity.currentChapter}-{ctx.gameEntity.currentLevel}";
            if (!scoreComp.bestScores.ContainsKey(levelKey) || score > scoreComp.bestScores[levelKey]) {
                scoreComp.bestScores[levelKey] = score;
            }
        }
    }
}
