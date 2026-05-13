using System.Collections.Generic;
using UnityEngine;

namespace WJ {

    // 运行时活跃平台登记表
    public class PlatformRepository {

        List<PlatformEntity> _list = new List<PlatformEntity>();

        public void Add(PlatformEntity entity) {
            if (entity == null) {
                Debug.LogError("PlatformRepository.Add 失败: entity 为 null");
                return;
            }

            _list.Add(entity);
        }

        public void Remove(PlatformEntity entity) {
            if (entity == null) {
                Debug.LogWarning("PlatformRepository.Remove 跳过: entity 为 null");
                return;
            }

            _list.Remove(entity);
        }

        // 返回当前所有活跃平台（直接暴露内部列表，调用方不要修改）
        public List<PlatformEntity> GetAll() {
            return _list;
        }

        // 返回 worldY 最高的平台，供生成系统计算下一个平台位置
        public PlatformEntity GetHighest() {
            if (_list.Count == 0) {
                return null;
            }

            PlatformEntity highest = _list[0];
            for (int i = 1; i < _list.Count; i++) {
                if (_list[i].worldY > highest.worldY) {
                    highest = _list[i];
                }
            }

            return highest;
        }
    }
}
