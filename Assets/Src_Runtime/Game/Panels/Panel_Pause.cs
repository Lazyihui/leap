using System;
using UnityEngine;
using UnityEngine.UI;

namespace WJ {

    // 暂停菜单面板：继续游戏或退出到主菜单
    public class Panel_Pause : MonoBehaviour, IPanelAsset {

        public PanelType Type => PanelType.Pause;

        [SerializeField] Button btn_resume; // 继续游戏
        [SerializeField] Button btn_exit;   // 退出到主菜单

        CanvasGroup canvasGroup;

        // PanelController_Pause 赋值的回调
        public Action OnResumeHandle;
        public Action OnExitHandle;

        // 初始化：绑定按钮（由 UIManager 首次打开时调用一次）
        public void Ctor() {
            canvasGroup = GetComponent<CanvasGroup>();

            btn_resume.onClick.AddListener(() => {
                OnResumeHandle?.Invoke();
            });
            btn_exit.onClick.AddListener(() => {
                OnExitHandle?.Invoke();
            });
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
