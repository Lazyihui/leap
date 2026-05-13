using UnityEngine;

namespace WJ {

    // 平台实体生命周期管理：生成、回收
    // 流程: Get → Reuse → 赋字段 → Init → Add
    //       Remove → Release → Return
    public static class PlatformDomain {

        // 从 Pool 取出平台，赋值业务字段，注册到 Repository
        public static PlatformEntity Spawn(
            PlatformPool pool,
            PlatformRepository repository,
            PlatformType type,
            WallSide side,
            float worldY) {

            if (pool == null) {
                Debug.LogError("PlatformDomain.Spawn 失败: pool 为 null");
                return null;
            }

            if (repository == null) {
                Debug.LogError("PlatformDomain.Spawn 失败: repository 为 null");
                return null;
            }

            PlatformEntity entity = pool.Get(type);
            if (entity == null) {
                Debug.LogError($"PlatformDomain.Spawn 失败: pool.Get 返回 null，type={type}");
                return null;
            }

            // 先激活，再赋字段，再 Init
            entity.Reuse();
            entity.platformType = type;
            entity.side = side;
            entity.worldY = worldY;
            entity.Init();

            repository.Add(entity);
            return entity;
        }

        // 从 Repository 移除，归还 Pool（调用方负责在此之前清理对该 entity 的引用）
        public static void Unspawn(
            PlatformPool pool,
            PlatformRepository repository,
            PlatformEntity entity) {

            if (entity == null) {
                Debug.LogWarning("PlatformDomain.Unspawn 跳过: entity 为 null");
                return;
            }

            if (repository == null || pool == null) {
                Debug.LogError("PlatformDomain.Unspawn 失败: repository 或 pool 为 null");
                return;
            }

            // 先移除可见性，防止回收期间被其他系统查到
            repository.Remove(entity);
            entity.Release();
            pool.Return(entity);
        }
    }
}
