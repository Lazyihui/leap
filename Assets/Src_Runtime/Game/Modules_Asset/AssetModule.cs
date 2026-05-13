using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using TMPro;

namespace WJ {

    public class AssetModule {

        Dictionary<PanelType, GameObject> panels;
        AsyncOperationHandle panelHandle;

        Dictionary<EntityType, GameObject> entity;
        AsyncOperationHandle entityHandle;


        public void Ctor() {
            panels = new Dictionary<PanelType, GameObject>();
            entity = new Dictionary<EntityType, GameObject>();
        }

        public IEnumerator LoadAllIE() {
            yield return Panel_Load();
            yield return Entity_Load();
        }

        public void UnloadAll() {
            Panel_Release();
            Entity_Release();
        }

        #region Panel
        
        IEnumerator Panel_Load() {
            var handle = Addressables.LoadAssetsAsync<GameObject>("Panel", null);
            while (!handle.IsDone) {
                yield return null;
            }
            var list = handle.Result;
            if (list == null || list.Count == 0) {
                Debug.LogWarning("No Panel assets found.");
                yield break;
            }
            foreach (var go in list) {
                if (go == null) {
                    Debug.LogError("Panel_Load: Addressables returned a null panel prefab.");
                    continue;
                }

                var panel = go.GetComponent<IPanelAsset>();
                if (panel == null) {
                    Debug.LogError($"Panel_Load: {go.name} missing IPanelAsset (or script stripped/missing). Skip.");
                    continue;
                }

                bool succ = panels.TryAdd(panel.Type, go);
                if (!succ) {
                    Debug.LogError($"Panel Type: {panel.Type} already exists!");
                }
            }
            panelHandle = handle;
        }

        void Panel_Release() {
            if (panelHandle.IsValid()) {
                Addressables.Release(panelHandle);
            }
        }

        public bool Panel_TryGet(PanelType type, out GameObject go) {
            return panels.TryGetValue(type, out go);
        }
        #endregion

        #region Entity
        IEnumerator Entity_Load() {
            var handle = Addressables.LoadAssetsAsync<GameObject>("Entity", null);
            while (!handle.IsDone) {
                yield return null;
            }
            var list = handle.Result;
            if (list == null || list.Count == 0) {
                Debug.LogWarning("No Entity assets found.");
                yield break;
            }
            foreach (var go in list) {
                if (go == null) {
                    Debug.LogError("Entity_Load: Addressables returned a null entity prefab.");
                    continue;
                }

                var entity = go.GetComponent<IEntityAsset>();
                if (entity == null) {
                    Debug.LogError($"Entity_Load: {go.name} missing IEntityAsset (or script stripped/missing). Skip.");
                    continue;
                }

                bool succ = this.entity.TryAdd(entity.EntityType, go);
                if (!succ) {
                    Debug.LogError($"Entity Type: {entity.EntityType} already exists!");
                }
            }
            entityHandle = handle;
        }
        
        void Entity_Release() {
            if (entityHandle.IsValid()) {
                Addressables.Release(entityHandle);
            }
        }

        public bool Entity_TryGet(EntityType type, out GameObject go) {
            return entity.TryGetValue(type, out go);
        }

        #endregion
    }
}