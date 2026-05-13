using System.Collections;
using UnityEngine;
using WJ.Controllers;

namespace WJ.Systems_Game {

    // 游戏主系统：管理关卡生命周期（开始/重试/通关/退出/暂停/恢复）
    public static class GameSystem {

        // 启动新关卡：暂停 Tick → 协程内初始化完成后再开启
        public static void NewLevelIE(GameContext ctx, LevelConfigSO config) {
            ctx.gameEntity.state.isPlaying = false;
            ctx.gameEntity.state.phase = GamePhase.Playing;
            ctx.runner.StartCoroutine(StartNewLevel_IE(ctx, config));
        }

        // 重试当前关卡：使用已有 config，重置复活标记
        public static void RetryLevel(GameContext ctx) {
            ctx.gameEntity.state.hasRevived = false;
            PanelController_Lose.Close(ctx);
            NewLevelIE(ctx, ctx.currentLevelConfig);
        }

        // 进入下一关（Phase 10 补全 config 异步加载后替换此处逻辑）
        public static void NextLevelIE(GameContext ctx) {
            ctx.gameEntity.currentLevel += 1;
            PanelController_Win.Close(ctx);
            // TODO: Phase 10 — 按 currentChapter/currentLevel 从 Addressables 加载 LevelConfigSO，再调 NewLevelIE
        }

        // 退出关卡：停止 Tick，清理场内所有实体，关闭 HUD，切回主菜单阶段
        public static void ExitLevel(GameContext ctx) {
            ctx.gameEntity.state.isPlaying = false;
            ctx.gameEntity.state.phase = GamePhase.Home;
            LevelController.ClearLevel(ctx);
            PanelController_HUD.Close(ctx);
            PanelController_Lose.Close(ctx);
            PanelController_Win.Close(ctx);
        }

        // 从暂停状态恢复游戏
        public static void Resume(GameContext ctx) {
            ctx.gameEntity.state.isPaused = false;
            ctx.gameEntity.state.isPlaying = true;
            ctx.gameEntity.state.phase = GamePhase.Playing;
        }

        // 暂停游戏（保留场景状态，停止 Tick）
        public static void Pause(GameContext ctx) {
            ctx.gameEntity.state.isPaused = true;
            ctx.gameEntity.state.isPlaying = false;
            ctx.gameEntity.state.phase = GamePhase.Paused;
        }

        // 关卡初始化协程：等 LevelController 完成后开启 HUD 并启动 Tick
        static IEnumerator StartNewLevel_IE(GameContext ctx, LevelConfigSO config) {
            yield return LevelController.NewLevelIE(ctx, config);
            PanelController_HUD.Open(ctx);
            ctx.gameEntity.state.isPlaying = true;
        }
    }
}
