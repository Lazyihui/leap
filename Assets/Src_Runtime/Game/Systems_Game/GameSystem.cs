using System.Collections;
using UnityEngine;
using WJ.Controllers;

namespace WJ.Systems_Game {

    // 游戏主系统：管理关卡生命周期（开始/重试/通关/退出/暂停/恢复）
    public static class GameSystem {

        public static void Tick(GameContext ctx, float dt) {

        }

        #region NewLevel
        // 启动新关卡：暂停 Tick → 协程内初始化完成后再开启
        public static void NewLevelIE(GameContext ctx, LevelConfigSO config) {

            // 初始化资源
            // 1.生成角色
            PlayerEntity player = PlayerDomain.Spawn(ctx, new Vector2(0f, 0f));
            ctx.playerEntity = player;

            // 2.生成平台（Phase 10 补全）

        }
        #endregion

        #region Retry
        // 重试当前关卡：使用已有 config，重置复活标记
        public static void RetryLevel(GameContext ctx) {

        }
        #endregion

        #region NextLevel
        // 进入下一关（Phase 10 补全 config 异步加载后替换此处逻辑）
        public static void NextLevelIE(GameContext ctx) {
        }
        #endregion

        #region ExitLevel
        // 退出关卡：停止 Tick，清理场内所有实体，关闭 HUD，切回主菜单阶段
        public static void ExitLevel(GameContext ctx) {
        }
        #endregion

        #region Resume
        // 从暂停状态恢复游戏
        public static void Resume(GameContext ctx) {
        }
        #endregion

        #region Pause
        // 暂停游戏（保留场景状态，停止 Tick）
        public static void Pause(GameContext ctx) {
        }
        #endregion

    }
}
