using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WJ {

    // 死亡面板：展示本局分数，提供重试/复活/返回主菜单三个出口
    public class Panel_Lose : MonoBehaviour, IPanelAsset {

        public PanelType Type => PanelType.Lose;

        [SerializeField] TextMeshProUGUI txt_score; // 本局最终高度分
        [SerializeField] Button btn_retry;          // 直接重试当前关
        [SerializeField] Button btn_revive;         // 看广告复活（每局限 1 次）
        [SerializeField] Button btn_home;           // 返回主菜单

        CanvasGroup canvasGroup;

        // PanelController_Lose 赋值的回调
        public Action OnRetryHandle;
        public Action OnReviveHandle;
        public Action OnHomeHandle;

        // 初始化：绑定按钮（由 UIManager 首次打开时调用一次）
        public void Ctor() {
            canvasGroup = GetComponent<CanvasGroup>();

            btn_retry.onClick.AddListener(() => {
                OnRetryHandle?.Invoke();
            });
            btn_revive.onClick.AddListener(() => {
                OnReviveHandle?.Invoke();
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

        // 控制复活按钮是否可点击（本局已复活则灰掉）
        public void SetReviveInteractable(bool interactable) {
            if (interactable) {
                btn_revive.interactable = true;
            } else {
                btn_revive.interactable = false;
            }
        }
    }
}
