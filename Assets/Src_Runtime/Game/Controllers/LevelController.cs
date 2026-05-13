using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WJ {

    // 关卡控制器：管理平台/障碍物的生成与回收，驱动关卡生命周期
    public static class LevelController {

        // 防止生成循环死循环的最大单帧生成数量
        const int MaxSpawnPerFrame = 20;

        // 新关卡启动协程：清理旧数据 → 重置实体 → 生成初始平台
        public static IEnumerator NewLevelIE(GameContext ctx, LevelConfigSO config) {
            // 回收所有旧平台和障碍物
            ClearLevel(ctx);

            yield return null; // 等一帧确保回收完成

            // 写入当前关卡配置
            ctx.currentLevelConfig = config;

            // 重置游戏状态
            ctx.gameEntity.state.currentHeight = 0f;
            ctx.gameEntity.state.hasRevived = false;

            // 重置玩家到原点，初始为空中状态等待落地
            PlayerController.ResetToPosition(ctx, Vector3.zero);

            // 岩浆重置到屏幕下方
            LavaController.ResetBelowScreen(ctx);

            // 设置岩浆速度（基础速度 × 关卡倍率）
            ctx.lavaEntity.speed = ctx.gameConfig.lavaBaseSpeed * config.lavaSpeedMultiplier;

            // 生成初始屏幕内及屏幕上方的平台
            GenerateInitialPlatforms(ctx);

            yield return null;
        }

        // 每帧调用：回收超出屏幕下方的平台，在屏幕上方补充新平台
        public static void Tick(GameContext ctx) {
            var config = ctx.gameConfig;
            var cam = ctx.mainCamera;

            float camHalfH = cam.orthographicSize;
            float camBottom = cam.transform.position.y - camHalfH;
            float camTop = cam.transform.position.y + camHalfH;

            // 回收距相机底部超过一个间距的平台（含其上障碍物）
            float despawnY = camBottom - config.platformSpacingY;
            List<PlatformEntity> toUnspawn = new List<PlatformEntity>();
            int allPlatformCount = ctx.platformRepository.TakeAll(out PlatformEntity[] allPlatformArr);
            for (int i = 0; i < allPlatformCount; i++) {
                if (allPlatformArr[i].worldY < despawnY) {
                    toUnspawn.Add(allPlatformArr[i]);
                }
            }
            foreach (PlatformEntity platform in toUnspawn) {
                RecyclePlatformObstacles(ctx, platform);
                PlatformDomain.Unspawn(ctx.platformPool, ctx.platformRepository, platform);
            }

            // 在相机顶部上方维持足够的平台缓冲区
            float spawnThreshold = camTop + config.platformSpacingY * 2f;
            PlatformEntity highest = ctx.platformRepository.GetHighest();
            int spawnCount = 0;
            while (spawnCount < MaxSpawnPerFrame) {
                // 最高平台已超过生成阈值，无需继续
                if (highest != null && highest.worldY >= spawnThreshold) {
                    break;
                }

                float newY;
                if (highest == null) {
                    newY = config.platformSpacingY; // 没有任何平台时从间距处开始
                } else {
                    newY = highest.worldY + config.platformSpacingY;
                }
                SpawnNextPlatform(ctx, newY);

                highest = ctx.platformRepository.GetHighest();
                spawnCount++;
            }
        }

        // 回收场上所有平台和障碍物（关卡结束/重开时调用）
        public static void ClearLevel(GameContext ctx) {
            // 先回收所有障碍物（防止 Platform 先回收后障碍物悬空引用）
            int obstacleCount = ctx.obstacleRepository.TakeAll(out ObstacleEntity[] allObstacles);
            for (int i = 0; i < obstacleCount; i++) {
                ObstacleDomain.Unspawn(ctx.obstaclePool, ctx.obstacleRepository, allObstacles[i]);
            }

            // 再回收所有平台
            int platformCount = ctx.platformRepository.TakeAll(out PlatformEntity[] allPlatforms);
            for (int i = 0; i < platformCount; i++) {
                PlatformDomain.Unspawn(ctx.platformPool, ctx.platformRepository, allPlatforms[i]);
            }
        }

        // 生成足够填充初始屏幕及上方缓冲区的平台
        static void GenerateInitialPlatforms(GameContext ctx) {
            var config = ctx.gameConfig;
            var cam = ctx.mainCamera;
            float camHalfH = cam.orthographicSize;
            // 生成到相机上方 3 倍视野高度，给玩家足够的起步空间
            float topLimit = cam.transform.position.y + camHalfH * 3f;

            float currentY = config.platformSpacingY;
            int count = 0;
            while (currentY <= topLimit && count < MaxSpawnPerFrame) {
                SpawnNextPlatform(ctx, currentY);
                currentY += config.platformSpacingY;
                count++;
            }
        }

        // 在指定 Y 位置生成一个平台（类型按权重随机，侧边交替），并尝试生成障碍物
        static void SpawnNextPlatform(GameContext ctx, float worldY) {
            PlatformType type = SelectPlatformType(ctx);
            WallSide side = GetNextSide(ctx);

            PlatformEntity platform = PlatformDomain.Spawn(
                ctx.platformPool, ctx.platformRepository, type, side, worldY);

            if (platform == null) {
                return;
            }

            TrySpawnObstacle(ctx, platform, type);
        }

        // 按 LevelConfigSO 中平台规则的权重随机选择平台类型
        static PlatformType SelectPlatformType(GameContext ctx) {
            var levelConfig = ctx.currentLevelConfig;
            if (levelConfig == null || levelConfig.platformRules == null || levelConfig.platformRules.Length == 0) {
                return PlatformType.Solid; // 无配置时默认实心平台
            }

            float totalWeight = 0f;
            foreach (PlatformRuleSO rule in levelConfig.platformRules) {
                totalWeight += rule.spawnWeight;
            }

            float rand = Random.Range(0f, totalWeight);
            float accumulated = 0f;
            foreach (PlatformRuleSO rule in levelConfig.platformRules) {
                accumulated += rule.spawnWeight;
                if (rand <= accumulated) {
                    return rule.platformType;
                }
            }

            // 兜底返回第一个规则的类型（理论上不会走到这里）
            return levelConfig.platformRules[0].platformType;
        }

        // 根据最高平台的侧边取反，实现左右交替生成
        static WallSide GetNextSide(GameContext ctx) {
            PlatformEntity highest = ctx.platformRepository.GetHighest();
            if (highest == null) {
                return WallSide.Left; // 第一个平台放左边
            }

            if (highest.side == WallSide.Left) {
                return WallSide.Right;
            } else {
                return WallSide.Left;
            }
        }

        // 按障碍物规则权重随机，决定是否在平台上生成障碍物
        static void TrySpawnObstacle(GameContext ctx, PlatformEntity platform, PlatformType platformType) {
            var levelConfig = ctx.currentLevelConfig;
            if (levelConfig == null) {
                return;
            }

            // 找到对应平台类型的规则，检查是否允许障碍物
            PlatformRuleSO platformRule = null;
            foreach (PlatformRuleSO rule in levelConfig.platformRules) {
                if (rule.platformType == platformType) {
                    platformRule = rule;
                    break;
                }
            }

            if (platformRule == null || !platformRule.canHaveObstacle) {
                return; // 该平台类型不允许生成障碍物
            }

            if (levelConfig.obstacleRules == null || levelConfig.obstacleRules.Length == 0) {
                return;
            }

            ObstacleType type = SelectObstacleType(levelConfig);
            ObstacleDomain.Spawn(ctx.obstaclePool, ctx.obstacleRepository, type, platform);
        }

        // 按障碍物规则权重随机选择障碍物类型
        static ObstacleType SelectObstacleType(LevelConfigSO levelConfig) {
            float totalWeight = 0f;
            foreach (ObstacleRuleSO rule in levelConfig.obstacleRules) {
                totalWeight += rule.spawnWeight;
            }

            float rand = Random.Range(0f, totalWeight);
            float accumulated = 0f;
            foreach (ObstacleRuleSO rule in levelConfig.obstacleRules) {
                accumulated += rule.spawnWeight;
                if (rand <= accumulated) {
                    return rule.obstacleType;
                }
            }

            return levelConfig.obstacleRules[0].obstacleType;
        }

        // 回收指定平台上绑定的所有障碍物
        static void RecyclePlatformObstacles(GameContext ctx, PlatformEntity platform) {
            List<ObstacleEntity> toUnspawn = new List<ObstacleEntity>();
            int obstacleCount = ctx.obstacleRepository.TakeAll(out ObstacleEntity[] allObstacles);
            for (int i = 0; i < obstacleCount; i++) {
                if (allObstacles[i].ownerPlatform == platform) {
                    toUnspawn.Add(allObstacles[i]);
                }
            }

            foreach (ObstacleEntity obstacle in toUnspawn) {
                ObstacleDomain.Unspawn(ctx.obstaclePool, ctx.obstacleRepository, obstacle);
            }
        }
    }
}
