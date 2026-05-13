using UnityEngine;

namespace WJ {

    // 全屏加载遮罩面板：阻挡操作，无任何按钮逻辑
    public class Panel_Busy : MonoBehaviour, IPanelAsset {

        public PanelType Type => PanelType.Busy;

        CanvasGroup canvasGroup;

        // 初始化：绑定组件（由 UIManager 首次打开时调用一次）
        public void Ctor() {
            canvasGroup = GetComponent<CanvasGroup>();
        }

        public void Init() {
        }

        public void Show() {
            canvasGroup.alpha = 1f;
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;
        }

        public void Hide() {
            canvasGroup.alpha = 0f;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
        }
    }
}
