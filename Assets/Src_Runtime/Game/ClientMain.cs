using System.Collections;
using UnityEngine;
using WJ.Controllers;
using WJ.Systems_Game;
using WJ.Systems_Home;
using WJ.Systems_Lose;
using WJ.Systems_Win;
using WJ.Systems_Pause;
using WJ.Systems_Revive;
using WJ.Systems_LevelSelect;

namespace WJ {

    // 游戏主入口：MonoBehaviour，负责构造依赖、绑定事件、驱动主循环
    public class ClientMain : MonoBehaviour {

        // ==== Module ====
        public AssetModule assetModule;

        // ==== Manager ====
        public UIManager uiManager;



        GameContext ctx;
        bool isInit;

        // ==== 生命周期 ====

        void Start() {

            // ctor
            ctx = new GameContext();

            assetModule = new AssetModule();
            assetModule.Ctor(); // 初始化内部字典

            uiManager = GetComponentInChildren<UIManager>();
            uiManager.Ctor();

            // Inject
            ctx.assetModule = assetModule;
            ctx.uiManager = uiManager;

            // TODO
            ctx.uiManager.Inject(ctx.assetModule);

            // Step 4：绑定事件链路，启动初始化协程
            BindingEvents();
            StartCoroutine(InitIE());
        }

        void Update() {
            if (!isInit) {
                return;
            }

            float dt = Time.deltaTime;
            // 采集输入（游戏运行时派发跳跃事件）
        }

        // ==== 初始化协程 ====

        IEnumerator InitIE() {
            // 读取本地存档，恢复用户进度和设置
            // SaveController.Load(ctx);

            // 加载资源
            yield return assetModule.LoadAllIE();

            yield return null; // 留一帧给其他初始化
            // 打开主菜单
            HomeSystem.Open(ctx);

            isInit = true;
        }

        // ==== 事件绑定 ====

        void BindingEvents() {

            // ---- Game ----
            ctx.events_Game.OnJumpHandle = () => {
                PlayerController.HandleJump(ctx);
            };

            ctx.events_Game.OnLoseHandle = () => {
                LoseSystem.OpenCo(ctx);
            };

            ctx.events_Game.OnWinHandle = () => {
                WinSystem.OpenCo(ctx);
            };

            ctx.events_Game.OnPauseHandle = () => {
                PauseSystem.Open(ctx);
            };

            // ---- Home ----
            ctx.events_Home.OnStartHandle = () => {
                // 关闭主菜单，用当前 config 开始游戏
                HomeSystem.Close(ctx);
                GameSystem.NewLevelIE(ctx, ctx.currentLevelConfig);
            };

            ctx.events_Home.OnLevelSelectHandle = () => {
                LevelSelectSystem.Open(ctx);
            };

            // ---- Lose ----
            ctx.events_Lose.OnRetryHandle = () => {
                GameSystem.RetryLevel(ctx);
            };

            ctx.events_Lose.OnReviveHandle = () => {
                ReviveSystem.TryReviveIE(ctx);
            };

            ctx.events_Lose.OnHomeHandle = () => {
                GameSystem.ExitLevel(ctx);
                HomeSystem.Open(ctx);
            };

            // ---- Win ----
            ctx.events_Win.OnNextLevelHandle = () => {
                GameSystem.NextLevelIE(ctx);
            };

            ctx.events_Win.OnHomeHandle = () => {
                GameSystem.ExitLevel(ctx);
                HomeSystem.Open(ctx);
            };

            // ---- Pause ----
            ctx.events_Pause.OnResumeHandle = () => {
                PauseSystem.Close(ctx);
                GameSystem.Resume(ctx);
            };

            ctx.events_Pause.OnExitHandle = () => {
                PauseSystem.Close(ctx);
                GameSystem.ExitLevel(ctx);
                HomeSystem.Open(ctx);
            };

            // ---- LevelSelect ----
            ctx.events_LevelSelect.OnSelectHandle = (config) => {
                LevelSelectSystem.Close(ctx);
                ctx.currentLevelConfig = config;
                GameSystem.NewLevelIE(ctx, config);
            };
        }

        // ==== 应用焦点 / 退出 ====

        void OnApplicationFocus(bool hasFocus) {
            if (!isInit) {
                return;
            }

            if (!hasFocus) {
                // 失去焦点时保存，防止数据丢失
                SaveController.Save(ctx);
            }
        }

        void OnApplicationQuit() {
            if (isInit) {
                SaveController.Save(ctx);
            }
        }
    }
}

