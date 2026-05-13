using System.Collections.Generic;
using UnityEngine;

namespace WJ {

    // 平台对象池，按类型分桶，减少频繁创建销毁的 GC 压力
    public class PlatformPool {

        // 4 种平台类型的预制体，索引与 (int)PlatformType 对齐
        readonly PlatformEntity[] prefabs;
        readonly Dictionary<PlatformType, Queue<PlatformEntity>> buckets = new Dictionary<PlatformType, Queue<PlatformEntity>>();

        public PlatformPool(PlatformEntity[] prefabs) {
            this.prefabs = prefabs;
        }

        // 从对应类型的桶取出实体；池空时实例化新对象
        public PlatformEntity Get(PlatformType type) {
            if (!buckets.TryGetValue(type, out Queue<PlatformEntity> bucket)) {
                bucket = new Queue<PlatformEntity>();
                buckets[type] = bucket;
            }

            if (bucket.Count > 0) {
                return bucket.Dequeue();
            }

            // 池中无空闲，按类型实例化新预制体
            int index = (int)type;
            if (index < 0 || index >= prefabs.Length || prefabs[index] == null) {
                Debug.LogError($"PlatformPool.Get 失败: 未配置 PlatformType={type} 的预制体");
                return null;
            }

            PlatformEntity entity = GameObject.Instantiate(prefabs[index]);
            entity.Ctor();
            return entity;
        }

        // 将实体归还到对应类型的桶（归还前 Domain 已调用 Release）
        public void Return(PlatformEntity entity) {
            if (entity == null) {
                Debug.LogWarning("PlatformPool.Return 跳过: entity 为 null");
                return;
            }

            if (!buckets.TryGetValue(entity.platformType, out Queue<PlatformEntity> bucket)) {
                bucket = new Queue<PlatformEntity>();
                buckets[entity.platformType] = bucket;
            }

            bucket.Enqueue(entity);
        }
    }
}
