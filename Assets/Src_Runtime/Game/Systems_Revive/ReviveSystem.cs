using System.Collections;
using UnityEngine;
using WJ.Controllers;
using WJ.Systems_Game;

namespace WJ.Systems_Revive {

    // 复活系统：播放激励广告 → 重置玩家/岩浆 → 给予无敌帧 → 恢复游戏
    public static class ReviveSystem {

        // 由 events_Lose.OnReviveHandle 触发，尝试复活（每局限 1 次）
        public static void TryReviveIE(GameContext ctx) {
            if (ctx.gameEntity.state.hasRevived) {
                // 本局已复活过，不允许再次复活
                return;
            }

            // 显示激励广告，完成后执行复活逻辑
            ctx.adsManager.ShowRewardedAd(
                onComplete: () => {
                    ctx.runner.StartCoroutine(DoRevive_IE(ctx));
                },
                onFail: () => {
                    // 广告失败，不做任何处理，玩家留在死亡面板
                }
            );
        }

        // 复活协程：重置场景 → 开启无敌 → 恢复游戏循环
        static IEnumerator DoRevive_IE(GameContext ctx) {
            // 标记本局已使用复活（不可再次复活）
            ctx.gameEntity.state.hasRevived = true;
            ctx.userEntity.reviveComponent.hasRevived = true;

            // 重置玩家到死亡前位置（当前实现用原点，后续可传死亡坐标）
            PlayerController.ResetToPosition(ctx, ctx.playerEntity.transform.position);

            // 岩浆下移到屏幕以外，给玩家喘息空间
            LavaController.ResetBelowScreen(ctx);

            // 等一帧让位置生效
            yield return null;

            // 给予无敌帧（时长来自配置）
            PlayerController.SetInvincible(ctx, ctx.gameConfig.reviveInvincibleDuration);

            // 关闭死亡面板，恢复游戏 Tick
            PanelController_Lose.Close(ctx);
            GameSystem.Resume(ctx);
        }
    }
}
