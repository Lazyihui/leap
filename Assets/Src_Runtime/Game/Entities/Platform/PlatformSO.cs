using System.IO;
using UnityEngine;

namespace WJ {

    // 单种平台类型的配置数据：持有预制体与精灵引用，供 PlatformPool 按类型实例化
    [CreateAssetMenu(fileName = "So_Platform_", menuName = "WJ/PlatformSO")]
    public class PlatformSO : ScriptableObject {

        public PlatformType platformType; // 平台类型
        public PlatformEntity prefab;     // 平台预制体（PlatformPool 按索引取用）
        public Sprite spr;                // 平台精灵（编辑器预览 / UI 展示用）

#if UNITY_EDITOR
        // 从同目录自动拾取 Prefab 与 Sprite，并按 platformType 重命名 SO 文件
        [Sirenix.OdinInspector.Button]
        void Bake() {
            string assetPath = UnityEditor.AssetDatabase.GetAssetPath(this);
            string directory = Path.GetDirectoryName(assetPath)?.Replace("\\", "/");
            if (string.IsNullOrEmpty(directory)) {
                Debug.LogError("PlatformSO Bake: 无法获取资源目录");
                return;
            }

            // 查找同目录下含 PlatformEntity 组件的预制体
            string[] prefabGuids = UnityEditor.AssetDatabase.FindAssets("t:Prefab", new string[] { directory });
            PlatformEntity prefab_target = null;
            foreach (var guid in prefabGuids) {
                string prefabPath = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                GameObject go = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                if (go == null) {
                    continue;
                }
                PlatformEntity pe = go.GetComponent<PlatformEntity>();
                if (pe != null) {
                    prefab_target = pe;
                    break;
                }
            }

            if (prefab_target == null) {
                Debug.LogError("PlatformSO Bake: 同目录下未找到含 PlatformEntity 的预制体");
            } else {
                prefab = prefab_target;
            }

            // 查找同目录下的精灵
            string[] spriteGuids = UnityEditor.AssetDatabase.FindAssets("t:Sprite", new string[] { directory });
            if (spriteGuids.Length > 0) {
                string spritePath = UnityEditor.AssetDatabase.GUIDToAssetPath(spriteGuids[0]);
                Sprite sprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
                if (sprite != null) {
                    spr = sprite;
                } else {
                    Debug.LogError("PlatformSO Bake: Sprite 资源为 null");
                }
            } else {
                Debug.LogWarning("PlatformSO Bake: 同目录下未找到 Sprite，跳过精灵赋值");
            }

            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.AssetDatabase.SaveAssets();

            Rename();
        }

        void Rename() {
            string soPath = UnityEditor.AssetDatabase.GetAssetPath(this);
            string newName = $"So_Platform_{platformType}";
            string err = UnityEditor.AssetDatabase.RenameAsset(soPath, newName);
            if (!string.IsNullOrEmpty(err)) {
                Debug.LogError($"PlatformSO Rename 失败: {err}");
            }
        }
#endif
    }
}
