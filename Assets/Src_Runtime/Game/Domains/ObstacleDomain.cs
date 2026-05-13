using UnityEngine;

namespace WJ {

    // 障碍物实体生命周期管理：生成、回收
    // 流程: Get → Reuse → 赋字段 → Init → Add
    //       Remove → Release → Return
    public static class ObstacleDomain {

        // 从 Pool 取出障碍物，绑定到所属平台，注册到 Repository
        public static ObstacleEntity Spawn(
            ObstaclePool pool,
            ObstacleRepository repository,
            ObstacleType type,
            PlatformEntity platform) {

            if (pool == null) {
                Debug.LogError("ObstacleDomain.Spawn 失败: pool 为 null");
                return null;
            }

            if (repository == null) {
                Debug.LogError("ObstacleDomain.Spawn 失败: repository 为 null");
                return null;
            }

            if (platform == null) {
                Debug.LogError("ObstacleDomain.Spawn 失败: platform 为 null");
                return null;
            }

            ObstacleEntity entity = pool.Get(type);
            if (entity == null) {
                Debug.LogError($"ObstacleDomain.Spawn 失败: pool.Get 返回 null，type={type}");
                return null;
            }

            // 先激活，再赋字段（ownerPlatform 必须在 Init 之前赋值）
            entity.Reuse();
            entity.obstacleType = type;
            entity.ownerPlatform = platform;
            entity.Init();

            repository.Add(entity);
            return entity;
        }

        // 从 Repository 移除，解绑平台引用，归还 Pool
        public static void Unspawn(
            ObstaclePool pool,
            ObstacleRepository repository,
            ObstacleEntity entity) {

            if (entity == null) {
                Debug.LogWarning("ObstacleDomain.Unspawn 跳过: entity 为 null");
                return;
            }

            if (repository == null || pool == null) {
                Debug.LogError("ObstacleDomain.Unspawn 失败: repository 或 pool 为 null");
                return;
            }

            // 先从查询表移除，再清理状态，最后归还池
            repository.Remove(entity);
            entity.Release();
            pool.Return(entity);
        }
    }
}
