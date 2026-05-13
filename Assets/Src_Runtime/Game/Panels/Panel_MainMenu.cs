using System;
using UnityEngine;
using UnityEngine.UI;

namespace WJ {

    // 主菜单面板：入口三按钮（开始/关卡选择/设置），不含任何业务逻辑
    public class Panel_MainMenu : MonoBehaviour, IPanelAsset {

        public PanelType Type => PanelType.MainMenu;

        [SerializeField] Button btn_start;       // 开始游戏
        [SerializeField] Button btn_levelSelect; // 进入关卡选择
        [SerializeField] Button btn_settings;    // 打开设置

        CanvasGroup canvasGroup;

        // PanelController_MainMenu 赋值的回调
        public Action OnStartHandle;
        public Action OnLevelSelectHandle;
        public Action OnSettingsHandle;

        // 初始化：绑定按钮，初始隐藏（由 ClientMain.Start 调用一次）
        public void Ctor() {
            canvasGroup = GetComponent<CanvasGroup>();

            btn_start.onClick.AddListener(() => {
                OnStartHandle?.Invoke();
                DebugUntil.Log("Start Clicked");
            });
            btn_levelSelect.onClick.AddListener(() => {
                OnLevelSelectHandle?.Invoke();
                DebugUntil.Log("Level Select Clicked");
            });
            btn_settings.onClick.AddListener(() => {
                OnSettingsHandle?.Invoke();
                DebugUntil.Log("Settings Clicked");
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
