using System.Collections.Generic;
using UnityEngine;

namespace WJ {

    // 运行时活跃平台登记表
    public class PlatformRepository {

        List<PlatformEntity> list;
        PlatformEntity[] tempArray;

        public PlatformRepository() {
            list = new List<PlatformEntity>();
            tempArray = new PlatformEntity[100];
        }

        public void Add(PlatformEntity entity) {
            if (entity == null) {
                Debug.LogError("PlatformRepository.Add 失败: entity 为 null");
                return;
            }

            list.Add(entity);
        }

        public void Remove(PlatformEntity entity) {
            if (entity == null) {
                Debug.LogWarning("PlatformRepository.Remove 跳过: entity 为 null");
                return;
            }

            list.Remove(entity);
        }

        // 将当前所有活跃平台复制到 tempArray，返回数量
        public int TakeAll(out PlatformEntity[] entities) {
            int count = list.Count;
            if (count > tempArray.Length) {
                tempArray = new PlatformEntity[count];
            }
            list.CopyTo(tempArray, 0);
            entities = tempArray;
            return count;
        }

        // 返回 worldY 最高的平台，供生成系统计算下一个平台位置
        public PlatformEntity GetHighest() {
            if (list.Count == 0) {
                return null;
            }

            PlatformEntity highest = list[0];
            for (int i = 1; i < list.Count; i++) {
                if (list[i].worldY > highest.worldY) {
                    highest = list[i];
                }
            }

            return highest;
        }
    }
}
