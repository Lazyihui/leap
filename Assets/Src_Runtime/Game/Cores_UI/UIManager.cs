using System;
using UnityEngine;
using UnityEngine.UI;

namespace WJ {

    // 这个Manager要TODO 不要context了
    public class UIManager : MonoBehaviour {

        UICoreContext ctx;

        [SerializeField] Transform root_middle;
        [SerializeField] Transform root_top;
        [SerializeField] Transform root_superTop;
        [SerializeField] Transform root_superTop_Top;
        CanvasScaler[] canvases;

        public void Ctor() {
            ctx = new UICoreContext();
            var roots = ctx.roots;
            roots.Add(UIRootLevel.Middle, root_middle);
            roots.Add(UIRootLevel.Top, root_top);
            roots.Add(UIRootLevel.SuperTop, root_superTop);
            roots.Add(UIRootLevel.SuperTop_Top, root_superTop_Top);

            canvases = GetComponentsInChildren<CanvasScaler>(true);
        }

        public void Inject(AssetModule assetModule) {
            ctx.assetModule = assetModule;
        }

        public Transform Root_Get(UIRootLevel level) {
            return ctx.roots[level];
        }

        public void Canvas_FitResolution(float matchHeightPercent, float aspect) {
            foreach (var canvas in canvases) {
                canvas.matchWidthOrHeight = matchHeightPercent;
            }
        }

        #region Panel
        public PanelOpenResult P_TryOpen<T>(PanelType panelType, UIRootLevel root, out T panel) where T : class, IPanelAsset {
            if (ctx.panelRepository.TryGetUnique<T>(panelType, out panel)) {
                return PanelOpenResult.ReOpen;
            }

            var rootTransform = Root_Get(root);

            if (ctx.assetModule.Panel_TryGet(panelType, out var prefab)) {
                var go = GameObject.Instantiate(prefab, rootTransform);
                panel = go.GetComponent<T>();
                ctx.panelRepository.AddUnique(panel);
                return PanelOpenResult.FirstOpen;
            }

            Debug.LogError($"TryOpen: Failed to get {panelType}");
            return default;
        }

        public bool P_TryGet<T>(PanelType panelType, out T panel) where T : class, IPanelAsset {
            return ctx.panelRepository.TryGetUnique<T>(panelType, out panel);
        }

        public void P_Remove(IPanelAsset panel) {
            ctx.panelRepository.RemoveUnique(panel);
        }
        #endregion
    }
}