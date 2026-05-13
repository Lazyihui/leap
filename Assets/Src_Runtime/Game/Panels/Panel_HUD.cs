using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WJ {

    // 游戏内 HUD 面板：实时高度/历史最高分显示 + 暂停按钮
    public class Panel_HUD : MonoBehaviour, IPanelAsset {

        public PanelType Type => PanelType.HUD;

        [SerializeField] TextMeshProUGUI txt_currentHeight; // 本局当前高度
        [SerializeField] TextMeshProUGUI txt_bestScore;     // 历史最高分
        [SerializeField] Button btn_pause;                  // 暂停游戏

        CanvasGroup canvasGroup;

        // PanelController_HUD 赋值的回调
        public Action OnPauseHandle;

        // 初始化：绑定按钮（由 UIManager 首次打开时调用一次）
        public void Ctor() {
            canvasGroup = GetComponent<CanvasGroup>();

            btn_pause.onClick.AddListener(() => {
                OnPauseHandle?.Invoke();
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

        // 每帧由 HUDController.Tick 调用，刷新数字显示
        public void Refresh(float currentHeight, int bestScore) {
            txt_currentHeight.text = Mathf.FloorToInt(currentHeight).ToString();
            txt_bestScore.text = bestScore.ToString();
        }
    }
}
