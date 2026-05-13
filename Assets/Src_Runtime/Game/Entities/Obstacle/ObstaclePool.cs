using System.Collections.Generic;
using UnityEngine;

namespace WJ {

    // 障碍物对象池，按类型分桶，减少频繁创建销毁的 GC 压力
    public class ObstaclePool {

        // 3 种障碍物类型的预制体，索引与 (int)ObstacleType 对齐
        ObstacleEntity[] _prefabs;
        Dictionary<ObstacleType, Queue<ObstacleEntity>> _buckets;

        public ObstaclePool(ObstacleEntity[] prefabs) {
            _prefabs = prefabs;
            _buckets = new Dictionary<ObstacleType, Queue<ObstacleEntity>>();
        }

        // 从对应类型的桶取出实体；池空时实例化新对象
        public ObstacleEntity Get(ObstacleType type) {
            if (!_buckets.TryGetValue(type, out Queue<ObstacleEntity> bucket)) {
                bucket = new Queue<ObstacleEntity>();
                _buckets[type] = bucket;
            }

            if (bucket.Count > 0) {
                return bucket.Dequeue();
            }

            // 池中无空闲，按类型实例化新预制体
            int index = (int)type;
            if (index < 0 || index >= _prefabs.Length || _prefabs[index] == null) {
                Debug.LogError($"ObstaclePool.Get 失败: 未配置 ObstacleType={type} 的预制体");
                return null;
            }

            ObstacleEntity entity = GameObject.Instantiate(_prefabs[index]);
            entity.Ctor();
            return entity;
        }

        // 将实体归还到对应类型的桶（归还前 Domain 已调用 Release）
        public void Return(ObstacleEntity entity) {
            if (entity == null) {
                Debug.LogWarning("ObstaclePool.Return 跳过: entity 为 null");
                return;
            }

            if (!_buckets.TryGetValue(entity.obstacleType, out Queue<ObstacleEntity> bucket)) {
                bucket = new Queue<ObstacleEntity>();
                _buckets[entity.obstacleType] = bucket;
            }

            bucket.Enqueue(entity);
        }
    }
}
