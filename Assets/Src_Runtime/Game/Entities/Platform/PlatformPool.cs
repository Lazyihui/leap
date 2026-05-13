using System.Collections.Generic;
using UnityEngine;

namespace WJ {

    // 平台对象池，按类型分桶，减少频繁创建销毁的 GC 压力
    public class PlatformPool {

        // 4 种平台类型的预制体，索引与 (int)PlatformType 对齐
        PlatformEntity[] _prefabs;
        Dictionary<PlatformType, Queue<PlatformEntity>> _buckets;

        public PlatformPool(PlatformEntity[] prefabs) {
            _prefabs = prefabs;
            _buckets = new Dictionary<PlatformType, Queue<PlatformEntity>>();
        }

        // 从对应类型的桶取出实体；池空时实例化新对象
        public PlatformEntity Get(PlatformType type) {
            if (!_buckets.TryGetValue(type, out Queue<PlatformEntity> bucket)) {
                bucket = new Queue<PlatformEntity>();
                _buckets[type] = bucket;
            }

            if (bucket.Count > 0) {
                return bucket.Dequeue();
            }

            // 池中无空闲，按类型实例化新预制体
            int index = (int)type;
            if (index < 0 || index >= _prefabs.Length || _prefabs[index] == null) {
                Debug.LogError($"PlatformPool.Get 失败: 未配置 PlatformType={type} 的预制体");
                return null;
            }

            PlatformEntity entity = GameObject.Instantiate(_prefabs[index]);
            entity.Ctor();
            return entity;
        }

        // 将实体归还到对应类型的桶（归还前 Domain 已调用 Release）
        public void Return(PlatformEntity entity) {
            if (entity == null) {
                Debug.LogWarning("PlatformPool.Return 跳过: entity 为 null");
                return;
            }

            if (!_buckets.TryGetValue(entity.platformType, out Queue<PlatformEntity> bucket)) {
                bucket = new Queue<PlatformEntity>();
                _buckets[entity.platformType] = bucket;
            }

            bucket.Enqueue(entity);
        }
    }
}
