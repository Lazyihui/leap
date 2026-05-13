using UnityEngine;

namespace WJ {

    // 全屏加载遮罩面板：阻挡操作，无任何按钮逻辑
    public class Panel_Busy : MonoBehaviour {

        CanvasGroup canvasGroup;

        // 初始化：初始隐藏（由 ClientMain.Start 调用一次）
        public void Ctor() {
            canvasGroup = GetComponent<CanvasGroup>();
            Hide();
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
