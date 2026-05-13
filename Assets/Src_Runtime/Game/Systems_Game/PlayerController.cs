using UnityEngine;

namespace WJ {

    // 玩家控制器：驱动玩家物理模拟与 Walking/Airborne/WallSlide/Dead 状态机
    public static class PlayerController {

        // 每帧调用：施加重力、移动玩家、更新无敌计时、检测贴墙与离墙
        public static void Tick(GameContext ctx, float dt) {
            var player = ctx.playerEntity;
            var config = ctx.gameConfig;

            // 死亡后不再处理物理
            if (player.state == PlayerState.Dead) {
                return;
            }

            // 无敌计时倒计时，到期后取消无敌
            if (player.isInvincible) {
                player.invincibleTimer -= dt;
                if (player.invincibleTimer <= 0f) {
                    player.isInvincible = false;
                    player.invincibleTimer = 0f;
                }
            }

            // 施加重力
            player.velocity.y -= config.gravity * dt;

            // 贴墙滑行：限制最大下落速度
            if (player.state == PlayerState.WallSlide) {
                if (player.velocity.y < -config.wallSlideSpeed) {
                    player.velocity.y = -config.wallSlideSpeed;
                }
            }

            // 按速度移动玩家位置
            Vector3 pos = player.transform.position;
            pos.x += player.velocity.x * dt;
            pos.y += player.velocity.y * dt;
            player.transform.position = pos;
            player.worldY = pos.y;

            // 更新本局最高高度（只增不减）
            if (pos.y > ctx.gameEntity.state.currentHeight) {
                ctx.gameEntity.state.currentHeight = pos.y;
            }

            // 空中时检测是否触墙，进入贴墙滑行
            if (player.state == PlayerState.Airborne) {
                DetectWall(player, config);
            }

            // 贴墙时检测是否已滑离平台底部，回到空中
            if (player.state == PlayerState.WallSlide) {
                DetectLeaveWall(player);
            }
        }

        // 处理跳跃：贴墙状态横向弹出+上跳，地面状态直接上跳，空中忽略
        public static void HandleJump(GameContext ctx) {
            var player = ctx.playerEntity;
            var config = ctx.gameConfig;

            if (player.state == PlayerState.Dead) {
                return;
            }

            if (player.state == PlayerState.WallSlide) {
                // 贴左墙向右弹，贴右墙向左弹
                float dirX;
                if (player.wallSide == WallSide.Left) {
                    dirX = 1f;  // 向右
                } else {
                    dirX = -1f; // 向左
                }
                player.velocity.x = dirX * config.wallJumpHorizontalSpeed;
                player.velocity.y = config.jumpVelocity;
                player.isOnGround = false;
                player.state = PlayerState.Airborne;
                return;
            }

            if (player.state == PlayerState.Walking) {
                // 地面起跳
                player.velocity.y = config.jumpVelocity;
                player.isOnGround = false;
                player.state = PlayerState.Airborne;
                return;
            }
            // Airborne 状态不允许二段跳
        }

        // 开启无敌状态，duration 秒后由 Tick 自动关闭（复活后调用）
        public static void SetInvincible(GameContext ctx, float duration) {
            ctx.playerEntity.isInvincible = true;
            ctx.playerEntity.invincibleTimer = duration;
        }

        // 将玩家传送到指定位置，清空速度，进入空中状态（复活/重开关卡用）
        public static void ResetToPosition(GameContext ctx, Vector3 pos) {
            var player = ctx.playerEntity;
            player.transform.position = pos;
            player.worldY = pos.y;
            player.velocity = Vector2.zero;
            player.isOnGround = false;
            player.state = PlayerState.Airborne;
        }

        // 向运动方向射线检测 Platform 层，触墙时切换为贴墙滑行状态
        static void DetectWall(PlayerEntity player, GameConfigSO config) {
            float dirX;
            if (player.velocity.x >= 0f) {
                dirX = 1f;  // 向右移动
            } else {
                dirX = -1f; // 向左移动
            }

            int mask = LayerMask.GetMask("Platform");
            RaycastHit2D hit = Physics2D.Raycast(
                player.transform.position,
                Vector2.right * dirX,
                config.wallTriggerDistance,
                mask);

            if (hit.collider == null) {
                return;
            }

            // 贴上平台，进入滑行状态
            player.velocity.x = 0f;
            player.isOnGround = true;
            player.state = PlayerState.WallSlide;

            if (dirX > 0f) {
                player.wallSide = WallSide.Right;
            } else {
                player.wallSide = WallSide.Left;
            }
        }

        // 向当前贴墙方向射线检测，如果侧边已无平台则恢复空中状态
        static void DetectLeaveWall(PlayerEntity player) {
            float dirX;
            if (player.wallSide == WallSide.Left) {
                dirX = -1f; // 向左检测
            } else {
                dirX = 1f;  // 向右检测
            }

            int mask = LayerMask.GetMask("Platform");
            RaycastHit2D hit = Physics2D.Raycast(
                player.transform.position,
                Vector2.right * dirX,
                0.6f,
                mask);

            if (hit.collider == null) {
                // 侧边已无平台，脱离贴墙
                player.state = PlayerState.Airborne;
                player.isOnGround = false;
            }
        }
    }
}
