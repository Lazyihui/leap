using System.Collections;
using UnityEngine;
using WJ.Controllers;

namespace WJ.Systems_Lose {

    // 死亡系统：停止游戏循环，播放死亡停顿，打开死亡面板
    public static class LoseSystem {

        // 由 events_Game.OnLoseHandle 触发，启动死亡结算协程
        public static void OpenCo(GameContext ctx) {
            ctx.gameEntity.state.isPlaying = false;
            ctx.gameEntity.state.phase = GamePhase.Lose;
            ctx.runner.StartCoroutine(OpenLose_IE(ctx));
        }

        // 停顿 deathPauseDuration 后打开死亡面板，并保存最高分
        static IEnumerator OpenLose_IE(GameContext ctx) {
            // 等待死亡停顿时间，给死亡动效留时间
            yield return new WaitForSeconds(ctx.gameConfig.deathPauseDuration);

            // 更新存档（本局分数可能刷新历史最高）
            SaveController.Save(ctx);

            // TODO: Phase 12 — PanelController_Lose.Open(ctx)
        }
    }
}
