using System;
using UnityEngine;
using UnityEngine.UI;

namespace WJ {

    // 设置面板：控制 BGM/音效/震动开关，以及关闭按钮
    public class Panel_Settings : MonoBehaviour, IPanelAsset {

        public PanelType Type => PanelType.Settings;

        [SerializeField] Toggle toggle_bgm;     // BGM 开关
        [SerializeField] Toggle toggle_sfx;     // 音效开关
        [SerializeField] Toggle toggle_vibrate; // 震动开关
        [SerializeField] Button btn_close;      // 关闭设置，返回主菜单

        CanvasGroup canvasGroup;

        // PanelController_Settings 赋值的回调
        public Action<bool> OnBgmToggle;
        public Action<bool> OnSfxToggle;
        public Action<bool> OnVibrateToggle;
        public Action OnCloseHandle;

        // 初始化：绑定控件（由 UIManager 首次打开时调用一次）
        public void Ctor() {
            canvasGroup = GetComponent<CanvasGroup>();

            toggle_bgm.onValueChanged.AddListener((isOn) => {
                OnBgmToggle?.Invoke(isOn);
            });
            toggle_sfx.onValueChanged.AddListener((isOn) => {
                OnSfxToggle?.Invoke(isOn);
            });
            toggle_vibrate.onValueChanged.AddListener((isOn) => {
                OnVibrateToggle?.Invoke(isOn);
            });
            btn_close.onClick.AddListener(() => {
                OnCloseHandle?.Invoke();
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

        // 打开面板时同步存档中的设置状态（SetIsOnWithoutNotify 避免触发回调）
        public void Refresh(bool bgmOn, bool sfxOn, bool vibrateOn) {
            toggle_bgm.SetIsOnWithoutNotify(bgmOn);
            toggle_sfx.SetIsOnWithoutNotify(sfxOn);
            toggle_vibrate.SetIsOnWithoutNotify(vibrateOn);
        }
    }
}
