using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WJ {

    // 通关面板：展示本局得分，提供进入下一关或返回主菜单
    public class Panel_Win : MonoBehaviour, IPanelAsset {

        public PanelType Type => PanelType.Win;

        [SerializeField] TextMeshProUGUI txt_score; // 本局最终高度分
        [SerializeField] Button btn_nextLevel;      // 进入下一关
        [SerializeField] Button btn_home;           // 返回主菜单

        CanvasGroup canvasGroup;

        // PanelController_Win 赋值的回调
        public Action OnNextLevelHandle;
        public Action OnHomeHandle;

        // 初始化：绑定按钮（由 UIManager 首次打开时调用一次）
        public void Ctor() {
            canvasGroup = GetComponent<CanvasGroup>();

            btn_nextLevel.onClick.AddListener(() => {
                OnNextLevelHandle?.Invoke();
            });
            btn_home.onClick.AddListener(() => {
                OnHomeHandle?.Invoke();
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

        // 打开面板时填入本局分数
        public void Refresh(int score) {
            txt_score.text = score.ToString();
        }
    }
}
