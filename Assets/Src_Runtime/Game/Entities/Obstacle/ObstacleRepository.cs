using System.Collections.Generic;
using UnityEngine;

namespace WJ {

    // 运行时活跃障碍物登记表
    public class ObstacleRepository {

        List<ObstacleEntity> list;
        ObstacleEntity[] tempArray;

        public ObstacleRepository() {
            list = new List<ObstacleEntity>();
            tempArray = new ObstacleEntity[100];
        }

        public void Add(ObstacleEntity entity) {
            if (entity == null) {
                Debug.LogError("ObstacleRepository.Add 失败: entity 为 null");
                return;
            }

            list.Add(entity);
        }

        public void Remove(ObstacleEntity entity) {
            if (entity == null) {
                Debug.LogWarning("ObstacleRepository.Remove 跳过: entity 为 null");
                return;
            }

            list.Remove(entity);
        }

        // 将当前所有活跃障碍物复制到 tempArray，返回数量
        public int TakeAll(out ObstacleEntity[] entities) {
            int count = list.Count;
            if (count > tempArray.Length) {
                tempArray = new ObstacleEntity[count];
            }
            list.CopyTo(tempArray, 0);
            entities = tempArray;
            return count;
        }
    }
}
