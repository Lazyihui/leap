# System 三件套总结：State / Events / System 静态类

> 最后更新: 2026-05-12
> 以 GameSystem 为核心例，兼顾 WinSystem / PauseSystem 作对比

---

## 一、三件套是什么

每个业务 System 由三个独立的类构成，共同注入 `GameContext`，通过 `ctx` 传递：

| 类 | 职责 | 生命周期 |
|----|------|----------|
| `XxxSystemState` | **持久状态**，记录该系统运行期间的跨帧数据 | `ClientMain.Start()` 中 `new`，注入 `ctx`，全生命周期存活 |
| `XxxSystemEvents` | **事件总线**，持有委托引用和 Invoke 包装方法 | 同上，在 `BindingEvents()` 中挂接监听者 |
| `XxxSystem`（静态类） | **无状态逻辑入口**，所有方法接收 `ctx` 参数 | 无实例，通过静态方法调用 |

---

## 二、GameSystem 的特殊性

> **注意**: GameSystem 没有独立的 `GameSystemState` 类。

游戏运行状态直接存在 `GameContext.status`（`SystemStatus` 枚举）上，全局共享：

```csharp
// GameContext.cs
public class GameContext {
    public SystemStatus status;   // 全局游戏状态，GameSystem 直接读写
    // ...
}

// SystemStatus 枚举
public enum SystemStatus {
    None    = 0,   // 未初始化
    Running = 1,   // 游戏运行中
    Paused  = 2,   // 暂停（输入被屏蔽）
    Stopped = 3,   // 已停止（胜利/失败/退出后）
}
```

其他 System（如 HomeSystem / PauseSystem）才有独立 `XxxSystemState`，用于存放该系统自身的跨帧数据：

```csharp
// PauseSystemState —— 记录从哪个系统打开的暂停
public class PauseSystemState {
    public SystemType fromType;   // 记录暂停来源（Game / Home）
    public PauseSystemState() { }
}

// WinSystemState —— 记录本局奖励列表
public class WinSystemState {
    public List<RewardTC> winAwards;
    public WinSystemState() {
        winAwards = new List<RewardTC>();
    }
}
```

---

## 三、GameSystemEvents 详解

```csharp
// GameSystemEvents.cs
public class GameSystemEvents {

    // ── 胜利事件 ──────────────────────────────────────────────────
    public Action<StageEntity> OnWinHandle;
    public void Win(StageEntity stage) => OnWinHandle.Invoke(stage);

    // ── 失败事件 ──────────────────────────────────────────────────
    public Action<LoseReasonType> OnLoseHandle;
    public void Lose(LoseReasonType reasonType) => OnLoseHandle.Invoke(reasonType);

    // ── 暂停事件 ──────────────────────────────────────────────────
    public Action OnPauseHandle;
    public void Pause() => OnPauseHandle.Invoke();

    // ── 购买技能弹窗事件 ──────────────────────────────────────────
    public Action<TypeID> OnOpenPurchaseSkillHandle;
    public void OpenPurchaseSkill_Invoke(TypeID skillTypeID) => OnOpenPurchaseSkillHandle.Invoke(skillTypeID);

    public GameSystemEvents() { }
}
```

**字段 vs 方法的设计模式**:

每个事件都有**一对**成员：
- `public Action<T> OnXxxHandle` — 委托字段，在 `BindingEvents()` 中被外部赋值
- `public void Xxx(T arg)` — Invoke 包装方法，在 System 内部调用（不直接 `?.Invoke`）

这样的好处是：调用侧代码简洁（`ctx.events_Game.Win(stage)`），同时保持事件字段的封装性。

---

## 四、事件挂接：ClientMain.BindingEvents()

所有 Events 的监听者在 `ClientMain.BindingEvents()` 中**一次性**挂接，之后不再改变：

```csharp
void BindingEvents() {

    // ── GameSystemEvents ──────────────────────────────────────────
    events_Game.OnWinHandle = (stage) => {
        // 触发 WinSystem 结算流程
        WinSystem.WinStage(ctx);
        // 顺带记录任务进度
        UserQuestController.Record_StageWin_Count(ctx);
    };

    events_Game.OnLoseHandle = (loseReasonType) => {
        LoseSystem.OpenCo(ctx, loseReasonType);
    };

    events_Game.OnPauseHandle = () => {
        PauseSystem.OpenCo(ctx, SystemType.Game);
    };

    events_Game.OnOpenPurchaseSkillHandle = (stuffTypeID) => {
        PurchaseSystem.OpenCo(ctx, SystemType.Game, stuffTypeID);
    };

    // ── WinSystemEvents ────────────────────────────────────────────
    events_Win.BackHomeHandle = (awards, mul) => {
        if (userEntity.levelComponent.level <= 2) {
            // 新手关：胜利后直接下一关，不回主页
            GameSystem.ExitStage(ctx);
            GameSystem.NewStageCo(ctx, userEntity.levelComponent.level, () => { });
            UserController.SumupAwards(ctx, awards, mul);
            return;
        }
        // 正常关：回主页
        GameSystem.ExitStage(ctx);
        NavSystem.OpenAndChoose(ctx, NavType.Goods);
        UserController.SumupAwards(ctx, awards, mul);
    };

    // ── LoseSystemEvents ───────────────────────────────────────────
    events_Lose.OnExitHandle = () => {
        GameSystem.ExitStage(ctx);
        NavSystem.OpenAndChoose(ctx, NavType.Goods);
        TopResourceInfoSystem.HeartMinus(ctx);
    };

    events_Lose.OnReviveAdHandle = () => {
        GameSystem.Revive(ctx);
    };

    // ... 其余 System Events 同理
}
```

> **原则**: Events 委托只在 `BindingEvents()` 中赋值一次，不在运行时动态增删。
> `BindingEvents()` 是全局事件图的唯一声明点。

---

## 五、GameSystem 主循环（Update 驱动）

`ClientMain.Update()` 按帧调用 GameSystem 的三个 Tick 阶段：

```
ClientMain.Update()
  ├─ GameSystem.Tick(ctx, dt)        ← Pre Tick（输入 + 游戏逻辑）
  ├─ LoseSystem.Tick(ctx, dt)
  ├─ PurchaseSystem.Tick(ctx, dt)
  ├─ TopResourceInfoSystem.Tick(ctx, dt)
  ├─ CheatController.TryInput(ctx)
  │
  ├─ GameSystem.FixTick(ctx, fixdt)  ← Fix Tick（固定步长，物理/定时器）
  │
  └─ GameSystem.LateTick(ctx, dt)    ← Late Tick（UI 更新 + 后处理）
```

### 5.1 Tick（Pre Tick）

```csharp
public static void Tick(GameContext ctx, float dt) {
    // 1. 输入模块每帧采集
    var inputModule = ctx.inputModule;
    inputModule.Process(dt);

    // 2. 教程系统优先拦截输入
    bool isBlockByTutorial = TutorialController.TryInput(ctx);
    if (isBlockByTutorial) {
        return;   // 教程期间，后续逻辑全部跳过
    }

    // 3. 非 Running 状态跳过游戏逻辑（Paused / Stopped）
    if (ctx.status != SystemStatus.Running) {
        return;
    }

    // 4. 处理输入（委托给 InputController）
    ProcessInput(ctx, dt);

    // 5. 处理逻辑（PreTick 分发鼠标事件）
    PreTick(ctx, dt);
}

static void PreTick(GameContext ctx, float dt) {
    var inputModule = ctx.inputModule;

    if (inputModule.MouseStatus == InputMouseStatus.DownFirst) {
        InputController.MouseDown(ctx, dt);    // 按下瞬间
    } else if (inputModule.IsDragging) {
        InputController.MouseDrag(ctx, dt);    // 拖拽中
    } else if (inputModule.MouseStatus == InputMouseStatus.Up) {
        InputController.MouseUp(ctx, dt);      // 抬起
    }

    TutorialCursorController.AllStage_Tick(ctx);
}
```

### 5.2 FixTick（固定步长）

```csharp
public static void FixTick(GameContext ctx, float fixdt) {
    // 关卡倒计时（在 StageController 内判断 Paused/Stopped 后不 Tick）
    StageController.TimerTick(ctx, fixdt);

    // 每个柜子的 FSM 驱动（消除动画状态机）
    var cabinets = ctx.cabinetRepository.GetList();
    for (int i = cabinets.Count - 1; i >= 0; i--) {
        var cabinet = cabinets[i];
        CabinetController_FSM.Tick(ctx, cabinet, fixdt);
    }
}
```

### 5.3 LateTick

```csharp
public static void LateTick(GameContext ctx, float dt) {
    // 关卡进度 UI 刷新
    PanelController_StageInfo.Update(ctx);

    // 场上 BBCoin 类 Good 的后处理（飘动效果等）
    ctx.goodRepository.ForeachBBCoin((good) => {
        GoodController.LateTick(ctx, good);
    });
}
```

---

## 六、SystemStatus 状态机（ctx.status 流转）

```
                     NewStageCo() 结束
              ┌─────────────────────────────┐
              ▼                             │
         ┌─────────┐   Win / Lose / Exit    │
   ──►   │ Running │ ───────────────────►  Stopped
         └─────────┘                        │
              │                             │
           Pause()                          │
              ▼                             │
         ┌────────┐   Resume()              │
         │ Paused │ ─────────────────►  Running
         └────────┘

```

**各状态切换的触发点:**

| 切换 | 触发位置 | 代码 |
|------|----------|------|
| `→ Running` | StageController.NewStageIE() 末尾 | `ctx.status = SystemStatus.Running;` |
| `→ Running` | GameSystem.Resume() | `ctx.status = SystemStatus.Running;` |
| `→ Running` | GameSystem.Revive() 内 | `ctx.status = SystemStatus.Running;` |
| `→ Paused` | StageController.Pause() | `ctx.status = SystemStatus.Paused;` |
| `→ Paused` | StageController.OpenPurchaseSkill() | `ctx.status = SystemStatus.Paused;` |
| `→ Stopped` | StageController.Win() | `ctx.status = SystemStatus.Stopped;` |
| `→ Stopped` | StageController.Lose() | `ctx.status = SystemStatus.Stopped;` |
| `→ Stopped` | GameSystem.ExitStage() | `ctx.status = SystemStatus.Stopped;` |
| `→ Stopped` | WinSystem.WinStage() | `ctx.status = SystemStatus.Stopped;` |

**状态对行为的影响:**

```csharp
// GameSystem.Tick —— Paused / Stopped 时屏蔽所有游戏逻辑
if (ctx.status != SystemStatus.Running) {
    return;
}

// StageController.TimerTick —— Paused / Stopped 时停止倒计时
if (ctx.status != SystemStatus.Running) {
    return;
}
```

---

## 七、Win / Lose / Pause 完整事件链路

### 7.1 Win（胜利）

```
StageController.GameResult_WinCheck(ctx)
  └─ 遍历所有 Cabinet，判断首行是否全空
       ↓ isWin = true
  StageController.Win(ctx)
    ├─ PanelController_TimeUpAlert.Close(ctx)
    ├─ ctx.status = SystemStatus.Stopped       ← 状态锁定
    └─ ctx.events_Game.Win(stage)              ← 触发 GameSystemEvents
         ↓ （BindingEvents 中挂接）
    events_Game.OnWinHandle = (stage) => {
        WinSystem.WinStage(ctx)                ← 开启结算面板
        UserQuestController.Record_StageWin_Count(ctx)
    }
```

### 7.2 Lose（失败）

```
StageController.GameResult_LoseCheck(ctx)
  └─ 判断: 全满 → LoseReasonType.NoEmptyCabinet
     或 TimerTick → LoseReasonType.TimeUp
       ↓
  StageController.Lose(ctx, reasonType)
    ├─ PanelController_TimeUpAlert.Close(ctx)
    ├─ ctx.status = SystemStatus.Stopped       ← 状态锁定
    ├─ stage.loseReason = reasonType           ← 记录失败原因
    └─ ctx.events_Game.Lose(reasonType)        ← 触发 GameSystemEvents
         ↓
    events_Game.OnLoseHandle = (loseReasonType) => {
        LoseSystem.OpenCo(ctx, loseReasonType)  ← 开启失败面板
    }
```

### 7.3 Pause（暂停）

```
按钮点击 → StageController.Pause(ctx)
  ├─ ctx.status = SystemStatus.Paused          ← 屏蔽游戏输入
  └─ ctx.events_Game.Pause()
       ↓
  events_Game.OnPauseHandle = () => {
      PauseSystem.OpenCo(ctx, SystemType.Game)  ← 开启暂停面板
  }

恢复 → GameSystem.Resume(ctx)
  └─ ctx.status = SystemStatus.Running          ← 恢复游戏输入
```

---

## 八、NewStageCo / ExitStage 完整流程

### 8.1 NewStageCo（开启新关卡）

```csharp
// GameSystem.NewStageCo —— 外部调用入口
public static void NewStageCo(GameContext ctx, int level, Action callback) {
    // 发送行为埋点
    NetworkInputController.BehaviourSample_SendByNow(...);
    // 启动协程
    CoroutineHelper.StartCoroutine(StageController.NewStageIE(ctx, level, callback));
}
```

```
StageController.NewStageIE(ctx, level, callback)
  ├─ PanelController_Busy.Open(ctx)              ← 全屏遮罩
  ├─ assetsModule.Stage_LoadIE(level)             ← 加载关卡 SO
  ├─ 超过2关且已游玩过 → so.RandomPlaceGoods()     ← 重随机货物
  │
  ├─ StageDomain.NewStage()                       ← 创建 StageEntity
  ├─ WallpaperDomain.Spawn()                      ← 生成壁纸
  │
  ├─ 遍历 cabinetSpawners:
  │    ├─ CabinetDomain.Spawn()                   ← 生成柜子
  │    ├─ CabinetController_FSM.Normal_Enter()    ← 柜子进入正常状态
  │    └─ 遍历 exhibitTMs:
  │         └─ GoodDomain.Spawn()                 ← 生成货物
  │              └─ 设置 Parent / Depth / Pos / Slot
  │
  ├─ 计算 progress_total = totalGoods / 3
  ├─ BGM.Play() / BGM.Resume()
  ├─ 开启 UI 面板 (StageInfo / SkillShortcut)
  ├─ callback?.Invoke()
  ├─ TutorialController.TryTrigger_WhenStageBegin()
  ├─ ctx.status = SystemStatus.Running             ← 正式开始
  └─ PanelController_Busy.Close(ctx)              ← 关闭遮罩
```

### 8.2 ExitStage（退出关卡）

```csharp
// GameSystem.ExitStage —— 外部调用入口
public static void ExitStage(GameContext ctx) {
    ctx.status = SystemStatus.Stopped;      // 立即停止游戏逻辑
    StageController.ExitGame(ctx);          // 清理所有游戏对象
    // 销毁 BGM
    if (ctx.bgm_game != null) {
        ctx.audioManager.Destroy(ctx.bgm_game);
        ctx.bgm_game = null;
    }
}
```

```
StageController.ExitGame(ctx)
  ├─ ctx.gameEntity.ResetStageInfo()          ← 重置输入状态
  │
  ├─ goodRepository.TakeAll() → GoodDomain.Unspawn() × N     ← 清理所有货物
  ├─ cabinetRepository.TakeAll() → CabinetDomain.Unspawn() × N ← 清理所有柜子
  │
  ├─ wallpaperRepository.GetCurrent()
  │    └─ WallpaperDomain.Unspawn()           ← 清理壁纸
  │
  ├─ stageRepository.GetCurrent()
  │    └─ StageDomain.Unspawn()              ← 清理关卡数据
  │
  ├─ TutorialCursorController.Close(ctx)
  ├─ 关闭 UI 面板 (StageInfo / SkillShortcut / Notice / TimeUpAlert)
  ├─ SaveController.SaveAll(ctx)             ← 触发存档
  └─ EngineAPI.TriggerGC()                  ← 主动 GC
```

---

## 九、Revive（复活）与 Retry（重试）的区别

### 9.1 Revive — 不退出当前关，恢复到 Running

```csharp
public static void Revive(GameContext ctx) {
    PanelController_TimeUpAlert.Close(ctx);

    var stage = ctx.stageRepository.GetCurrent();
    LoseReasonType reason = stage.loseReason;
    stage.Revive();   // 清除 loseReason

    if (reason == LoseReasonType.TimeUp) {
        // 时间到失败：追加60秒
        CabinetController.Clock_AddTime(ctx, 60f);
        ctx.status = SystemStatus.Running;
    } else {
        // 填满失败：用锤子随机消除1个
        CabinetController.Hammer_KillRandomGoods(ctx, 1, () => {
            ctx.status = SystemStatus.Running;   // 消除动画完成后恢复
        });
    }

    UserQuestController.Record_Revive(ctx);
}
```

### 9.2 Retry — 退出当前关，重新生成同一关

```csharp
// 三种入口，扣资源后统一调用 Retry()
public static void RetryStage_ByHeart(GameContext ctx) {
    UserController.Heart_Cost(ctx);
    Retry(ctx);
}
public static void RetryStage_ByAd(GameContext ctx) { Retry(ctx); }
public static void RetryStage_ByCoin(GameContext ctx) {
    UserController.Coin_Reduce(ctx, 500);
    Retry(ctx);
}

static void Retry(GameContext ctx) {
    StageController.ExitGame(ctx);                              // 清理当前关
    ctx.status = SystemStatus.Running;
    NewStageCo(ctx, ctx.userEntity.levelComponent.level, () => { }); // 重新开始同关
}
```

| | Revive | Retry |
|-|--------|-------|
| 是否清理实体 | 否，保留现场 | 是，全部清理重建 |
| 重新生成关卡 | 否 | 是 |
| Status 切换 | Stopped → Running（可能异步） | Stopped → Running（ExitGame 后立刻） |

---

## 十、新增 System 三件套的检查清单

- [ ] `XxxSystemState` 是普通类（不是静态类），在构造中初始化集合等字段
- [ ] `XxxSystemEvents` 是普通类，每个事件有 `Action<T> OnXxxHandle` + `void Xxx(T)` 包装方法
- [ ] `XxxSystem` 是 **`static` 类**，方法第一个参数统一为 `GameContext ctx`
- [ ] 在 `ClientMain.Start()` 中 `new` State 和 Events，并注入 `ctx`
- [ ] 在 `ClientMain.BindingEvents()` 中给 Events 赋值监听者（`= (args) => { ... }`，不用 `+=`）
- [ ] System 内部不持有任何字段，所有状态通过 `ctx.state_Xxx` 或 `ctx.status` 访问
- [ ] 需要改变 `ctx.status` 时，在触发事件 **之前** 切换状态，防止事件处理期间状态不一致
