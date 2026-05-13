using System.Collections.Generic;
using UnityEngine;

namespace WJ {

    // 运行时活跃障碍物登记表
    public class ObstacleRepository {

        List<ObstacleEntity> _list = new List<ObstacleEntity>();

        public void Add(ObstacleEntity entity) {
            if (entity == null) {
                Debug.LogError("ObstacleRepository.Add 失败: entity 为 null");
                return;
            }

            _list.Add(entity);
        }

        public void Remove(ObstacleEntity entity) {
            if (entity == null) {
                Debug.LogWarning("ObstacleRepository.Remove 跳过: entity 为 null");
                return;
            }

            _list.Remove(entity);
        }

        // 返回当前所有活跃障碍物（调用方不要修改此列表）
        public List<ObstacleEntity> GetAll() {
            return _list;
        }
    }
}
