using System;
using UnityEngine;
using UnityEngine.UI;

namespace WJ {

    // 关卡选择面板：展示章节/关卡列表，玩家选中后触发新游戏
    public class Panel_LevelSelect : MonoBehaviour, IPanelAsset {

        public PanelType Type => PanelType.LevelSelect;

        [SerializeField] Button btn_close; // 关闭面板，返回主菜单

        // 关卡按钮容器，Phase 14 在此动态生成关卡选项
        [SerializeField] Transform content_levelGrid;

        CanvasGroup canvasGroup;

        // PanelController_LevelSelect 赋值的回调
        public Action OnCloseHandle;
        public Action<LevelConfigSO> OnSelectHandle; // 选中某关卡时携带配置

        // 初始化：绑定关闭按钮（由 UIManager 首次打开时调用一次）
        public void Ctor() {
            canvasGroup = GetComponent<CanvasGroup>();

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

        // TODO: Phase 14 — 动态生成关卡按钮，每个按钮点击触发 OnSelectHandle(config)
    }
}
