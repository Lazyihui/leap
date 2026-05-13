# System 层（业务系统）总结（含代码片段）

> 最后更新: 2026-05-13
> 目标: 喂给 AI，生成符合 TripleGoods 架构的 System 代码

---

## 一、核心规则（必读）

1. System 是 `public static class`，**没有任何字段/状态**。
2. 所有方法第一个参数是 `GameContext ctx`，通过 ctx 访问一切。
3. System 不持有状态，持久状态放 `SystemState`（`ctx.state_Xxx`）。
4. System 不直接操作实体数据，统一调 Controller / Domain / Manager。
5. 面板操作统一调 `PanelController_Xxx`，不直接引用 Panel 对象。
6. 协程型操作（需要等待）通过 `CoroutineHelper.StartCoroutine(...)` 启动，方法本身不是协程。

---

## 二、System 的三种行为模式

| 模式 | 特征 | 代表 |
|------|------|------|
| **Open/Close 型** | 有明确的打开/关闭生命周期，通常打开面板 | HomeSystem, PauseSystem, WinSystem, LoseSystem |
| **Tick 驱动型** | 在 ClientMain.Update 里被调用，每帧执行 | GameSystem.Tick, LoseSystem.Tick, PurchaseSystem.Tick |
| **纯指令型** | 一次性操作，无面板、无状态 | LoginSystem, NavSystem |

---

## 三、基础结构模板

```csharp
using System;
using NJM.Controllers;

namespace NJM.Systems_Xxx {

    // Xxx 系统：一句话说明职责
    public static class XxxSystem {

        // 打开系统（可选：协程方式）
        public static void OpenCo(GameContext ctx) {
            // 1. 写 State（需要跨方法记忆的值）
            ctx.state_Xxx.fromType = SystemType.Game;

            // 2. 启动协程打开面板（或直接调用 PanelController）
            CoroutineHelper.StartCoroutine(PanelController_Xxx.OpenIE(ctx));
        }

        // 关闭系统
        public static void Close(GameContext ctx) {
            PanelController_Xxx.Close(ctx);
        }

        // Tick（如果需要每帧驱动，在 ClientMain.Update 注册）
        public static void Tick(GameContext ctx, float dt) {
            PanelController_Xxx.Update(ctx);
        }
    }
}
```

---

## 四、Open/Close 型 System

### 4.1 PauseSystem — 最简 Open 型

打开时写 State，启动协程：

```csharp
public static class PauseSystem {

    public static void OpenCo(GameContext ctx, SystemType fromType) {
        // 记录来源，Resume 时用于判断回到哪个 System
        ctx.state_Pause.fromType = fromType;

        var res = ctx.userEntity.resourceComponent;
        CoroutineHelper.StartCoroutine(
            PanelController_Pause.OpenIE(ctx, fromType, res.heart, res.coin)
        );
    }
}
```

### 4.2 HomeSystem — Open 含副作用型

打开时同时启动 BGM、触发任务记录、刷新多个 Panel：

```csharp
public static class HomeSystem {

    public static void Open(GameContext ctx, Action onOpenDone = null) {
        // 启动面板协程
        CoroutineHelper.StartCoroutine(PanelController_Home.OpenIE(ctx, () => {
            onOpenDone?.Invoke();
        }));
        CoroutineHelper.StartCoroutine(PanelController_TopResourceInfo.OpenIE(ctx));

        // 等资源加载完再播 BGM（内部协程）
        CoroutineHelper.StartCoroutine(Wait_PartCDone_IE(ctx));

        // 任务记录
        UserQuestController.Record_Login(ctx);

        EngineController.FPS_AutoFit(ctx);
    }

    static IEnumerator Wait_PartCDone_IE(GameContext ctx) {
        yield return ctx.assetsModule.Wait_PartC_IE();

        // BGM：已有实例则淡入，否则新建
        var state = ctx.state_Home;
        if (state.bgm == null) {
            state.bgm = ctx.audioManager.Play(
                ctx.assetsModule.GameConfigSO_Get().bgm_home, 1f
            );
        } else {
            state.bgm.FadeIn(1f);
        }
    }

    public static void Close(GameContext ctx) {
        PanelController_Home.Close(ctx);
        PanelController_TopResourceInfo.Close(ctx);
    }

    public static void Resume(GameContext ctx) {
        // 从 PauseSystem 返回时调用，当前无额外操作
    }
}
```

### 4.3 WinSystem — Open 含数据结算型

Open 前先做数据计算，再打开面板：

```csharp
public static class WinSystem {

    // 由 GameSystemEvents.OnWinHandle 触发
    public static void WinStage(GameContext ctx) {
        // 停止主循环
        ctx.status = SystemStatus.Stopped;

        var stage = ctx.stageRepository.GetCurrent();
        var user = ctx.userEntity;

        // 结算奖励：暂存到 State，面板读取
        var state = ctx.state_Win;
        state.winAwards.Clear();
        if (ctx.assetsModule.Stage_TryGet(stage.level, out var stageSO)) {
            state.winAwards.AddRange(stageSO.awards);
        }

        // BBCoin 加成
        user.resourceComponent.BBCoin_Add(stage.bbCoinThisStage);

        // 推进关卡
        var levelComp = user.levelComponent;
        int nextLevel = levelComp.level + 1;
        if (nextLevel > ctx.assetsModule.Stage_Max()) {
            levelComp.Cycle_Set(levelComp.cycle + 1);
            nextLevel = ctx.assetsModule.Stage_CycleStart();
        }
        levelComp.Level_Set(nextLevel);

        // 打开结算面板
        CoroutineHelper.StartCoroutine(PanelController_Win.OpenIE(ctx, user.levelComponent.level, null));

        // SFX
        ctx.audioManager.Play(ctx.assetsModule.GameConfigSO_Get().sfx_win, 0f);

        // 解锁任务
        UserQuestController.TryUnlock(ctx);
    }
}
```

---

## 五、Tick 驱动型 System

### 5.1 GameSystem — 主循环驱动型

Tick / FixTick / LateTick 三段，在 ClientMain.Update 里按序调用：

```csharp
public static class GameSystem {

    // Pre Tick：采集输入 -> 拦截教程 -> 分发业务输入
    public static void Tick(GameContext ctx, float dt) {
        ctx.inputModule.Process(dt);

        bool isBlockByTutorial = TutorialController.TryInput(ctx);
        if (isBlockByTutorial) {
            return;
        }

        if (ctx.status != SystemStatus.Running) {
            return;
        }

        if (ctx.inputModule.MouseStatus == InputMouseStatus.DownFirst) {
            InputController.MouseDown(ctx, dt);
        } else {
            if (ctx.inputModule.IsDragging) {
                InputController.MouseDrag(ctx, dt);
            } else {
                if (ctx.inputModule.MouseStatus == InputMouseStatus.Up) {
                    InputController.MouseUp(ctx, dt);
                }
            }
        }
    }

    // Fix Tick：物理步 + 柜子状态机
    public static void FixTick(GameContext ctx, float fixdt) {
        StageController.TimerTick(ctx, fixdt);

        var cabinets = ctx.cabinetRepository.GetList();
        for (int i = cabinets.Count - 1; i >= 0; i--) {
            CabinetController_FSM.Tick(ctx, cabinets[i], fixdt);
        }
    }

    // Late Tick：UI 刷新 + 实体后处理
    public static void LateTick(GameContext ctx, float dt) {
        PanelController_StageInfo.Update(ctx);

        ctx.goodRepository.ForeachBBCoin((good) => {
            GoodController.LateTick(ctx, good);
        });
    }
}
```

### 5.2 LoseSystem — Tick + Open 混合型

```csharp
public static class LoseSystem {

    // 触发失败（由 GameSystemEvents.OnLoseHandle 调用）
    public static void OpenCo(GameContext ctx, LoseReasonType reason) {
        UserController.Heart_Cost(ctx);

        CoroutineHelper.StartCoroutine(PanelController_Lose.OpenIE(ctx, reason));

        ctx.audioManager.Play(ctx.assetsModule.GameConfigSO_Get().sfx_lose, 0f);
    }

    // 每帧更新体力 UI（在 ClientMain.Update 注册）
    public static void Tick(GameContext ctx, float dt) {
        PanelController_Lose.Heart_Update(ctx);
    }
}
```

---

## 六、纯指令型 System

### 6.1 NavSystem — 只做面板调度 + Events 通知

```csharp
public static class NavSystem {

    // 打开导航并选中某页（同时触发 OnNavButtonInvoke，让 BindingEvents 执行对应 System.Open）
    public static void OpenAndChoose(GameContext ctx, NavType navType) {
        CoroutineHelper.StartCoroutine(PanelController_Nav.OpenIE(ctx, navType));
        ctx.events_Nav.OnNavButtonInvoke(navType);
    }

    // 静默打开，不触发 Events（不执行 System.Open）
    public static void OpenWithoutNotify(GameContext ctx, NavType navType) {
        CoroutineHelper.StartCoroutine(PanelController_Nav.OpenIE(ctx, navType));
    }

    public static void Close(GameContext ctx) {
        ctx.state_Nav.current = NavType.None;
        PanelController_Nav.Close(ctx);
    }
}
```

### 6.2 LoginSystem — 纯数据加载（协程返回值型）

```csharp
public static class LoginSystem {

    // 返回 IEnumerator，由 ClientMain.InitIE 直接 yield return
    public static IEnumerator LoadPlayerData(GameContext ctx) {
        yield return SaveController.TryLoad(ctx);
    }
}
```

---

## 七、GameSystem 关卡流程完整片段

```csharp
public static class GameSystem {

    // 新关卡（由 HomeSystem / WinSystem 调用）
    public static void NewStageCo(GameContext ctx, int level, Action callback) {
        CoroutineHelper.StartCoroutine(StageController.NewStageIE(ctx, level, callback));
    }

    // 退出关卡（通用，清理实体 + 停止 BGM）
    public static void ExitStage(GameContext ctx) {
        ctx.status = SystemStatus.Stopped;
        StageController.ExitGame(ctx);

        var bgm = ctx.bgm_game;
        if (bgm != null) {
            ctx.audioManager.Destroy(bgm);
            ctx.bgm_game = null;
        }
    }

    // 重试（三种来源：体力/金币/广告）
    public static void RetryStage_ByHeart(GameContext ctx) {
        UserController.Heart_Cost(ctx);
        Retry(ctx);
    }

    public static void RetryStage_ByCoin(GameContext ctx) {
        UserController.Coin_Reduce(ctx, 500);
        Retry(ctx);
    }

    public static void RetryStage_ByAd(GameContext ctx) {
        Retry(ctx);
    }

    static void Retry(GameContext ctx) {
        StageController.ExitGame(ctx);
        ctx.status = SystemStatus.Running;
        NewStageCo(ctx, ctx.userEntity.levelComponent.level, () => { });
    }

    // 复活（时间到 / 特殊失败后）
    public static void Revive(GameContext ctx) {
        PanelController_TimeUpAlert.Close(ctx);
        var stage = ctx.stageRepository.GetCurrent();
        stage.Revive();
        ctx.status = SystemStatus.Running;
    }

    // 暂停恢复
    public static void Resume(GameContext ctx) {
        ctx.status = SystemStatus.Running;
    }
}
```

---

## 八、在 ClientMain 里注册 Tick

```csharp
// ClientMain.Update()
void Update() {
    if (!isInit) { return; }

    float dt = Time.deltaTime;

    // Pre Tick
    GameSystem.Tick(ctx, dt);
    LoseSystem.Tick(ctx, dt);
    PurchaseSystem.Tick(ctx, dt);
    TopResourceInfoSystem.Tick(ctx, dt);

    // Fix Tick（固定时间步 + 物理）
    restTickTime += dt;
    do {
        float step = Math.Min(restTickTime, fixInterval);
        restTickTime -= step;
        GameSystem.FixTick(ctx, step);
        Physics2D.Simulate(step);
    } while (restTickTime > fixInterval);

    // Late Tick
    GameSystem.LateTick(ctx, dt);
    audioManager.Tick(dt);
    vfxManager.Tick(dt);
}
```

---

## 九、喂给 AI 的提示模板

```text
在 TripleGoods(HybridCLR) 项目中实现一个新的 System，规则如下：

1) System 是 public static class，不允许有任何字段。
2) 所有方法第一个参数是 GameContext ctx。
3) 运行期状态存到对应 SystemState（ctx.state_Xxx），不存在 System 类内。
4) 面板操作统一调 PanelController_Xxx，不直接引用 Panel 对象。
5) 需要等待的操作用 CoroutineHelper.StartCoroutine(...)，方法本身不返回 IEnumerator
   （除非是纯数据加载需要被 yield return 等待的场景，如 LoginSystem）。
6) 数据操作统一调 Controller（UserController / SaveController 等），不直接改 Entity 字段。
7) 触发跨系统跳转时调 ctx.events_Xxx.OnXxxInvoke(...)，不直接调目标 System。
8) Tick 型方法在 ClientMain.Update 中注册，不在 System 内自启动。
9) 所有 if/else 使用大括号，不使用三元表达式，关键判断加中文注释。
10) 命名空间: NJM.Systems_Xxx，文件放在 Systems_Xxx/ 目录。
```

---

## 十、落地检查清单

- System 类是否没有任何字段。
- 需要持久的运行期状态是否写到 `ctx.state_Xxx` 而非类内静态变量。
- 面板操作是否全部通过 `PanelController_Xxx` 间接调用。
- 需要等待的操作是否用 `CoroutineHelper.StartCoroutine`，方法签名是否为 `void` 而非 `IEnumerator`（LoginSystem 等纯数据加载场景除外）。
- 跨系统通知是否走 `ctx.events_Xxx.Invoke`，而不是直接调另一个 System。
- 如果有 Tick，是否已在 `ClientMain.Update` 里注册调用。
