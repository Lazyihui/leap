# SystemEvents & SystemState 总结（含代码片段）

> 最后更新: 2026-05-13
> 目标: 喂给 AI，生成符合 TripleGoods 架构的 SystemEvents / SystemState

---

## 一、核心定位

- SystemEvents: **跨系统通讯的信号管道**。Panel 或 System 内部的 UI 回调 → 通过 Events 广播 → 由 ClientMain.BindingEvents 接收并转发给目标 System。
- SystemState: **System 运行期的临时持久状态**，生命周期跟随游戏会话（不存档）。存放"当前打开的 BGM 实例"、"从哪个 System 跳转过来"等跨方法共享的少量信息。

---

## 二、两者的本质

| | SystemEvents | SystemState |
|---|---|---|
| 是什么 | 普通 class，存 `Action<T>` 委托字段 | 普通 class，存运行期标量/引用字段 |
| 职责 | 触发跨系统业务跳转 | 保留跨方法调用的临时状态 |
| 状态 | 无，纯委托 | 有，存当前值 |
| 存档 | 不存档 | 不存档 |
| 持有方 | `GameContext.events_Xxx` | `GameContext.state_Xxx` |
| 绑定时机 | `ClientMain.BindingEvents()` | 在 System.Open 时读写 |

---

## 三、完整生命周期

```
ClientMain.Start()
  ├─ new XxxSystemEvents()  →  ctx.events_Xxx = ...
  ├─ new XxxSystemState()   →  ctx.state_Xxx = ...
  └─ BindingEvents()
       └─ events_Xxx.OnXxxHandle = (args) => {
              // 读 state_Xxx 做判断
              // 调 System / Controller
          };

运行时（Panel 收到按钮点击）
  └─ ctx.events_Xxx.OnXxxInvoke(args)
       └─ 触发 BindingEvents 里注册的 lambda
            └─ System.DoSomething(ctx, ...)
```

---

## 四、SystemEvents 代码规则

1. 普通 class（非 static），字段全部 public。
2. 每个事件一对：`Action<T> XxxHandle` + `void XxxInvoke(T args)` 包装方法。
3. 构造函数为空，只做 `public XxxSystemEvents() { }`。
4. 只声明委托，**不在类内写任何业务逻辑**。

### 4.1 最小 Events 模板

```csharp
using System;

namespace NJM {

    // XxxSystem 的跨系统事件容器
    public class XxxSystemEvents {

        // 关闭事件
        public Action OnCloseHandle;
        public void OnCloseInvoke() => OnCloseHandle.Invoke();

        public XxxSystemEvents() { }
    }
}
```

### 4.2 携带参数的 Events 模板

```csharp
using System;

namespace NJM {

    // 购买系统事件：需要传来源系统类型和购买结果
    public class PurchaseSystemEvents {

        // 关闭购买面板
        public Action<SystemType> OnCloseHandle;
        public void OnCloseInvoke(SystemType fromSystemType) => OnCloseHandle.Invoke(fromSystemType);

        // 购买体力成功
        public Action<SystemType, int> OnPurchaseHeartSuccessHandle;
        public void OnPurchaseHeartSuccessInvoke(SystemType fromSystemType, int count) 
            => OnPurchaseHeartSuccessHandle.Invoke(fromSystemType, count);

        // 购买技能成功
        public Action<SystemType, TypeID, int> OnPurchaseSkillSuccessHandle;
        public void OnPurchaseSkillSuccessInvoke(SystemType fromSystemType, TypeID skillTypeID, int count) 
            => OnPurchaseSkillSuccessHandle.Invoke(fromSystemType, skillTypeID, count);

        public PurchaseSystemEvents() { }
    }
}
```

### 4.3 按功能区用 #region 分组（HomeSystemEvents 风格）

```csharp
using System;

namespace NJM {

    // 主页系统事件：UI 回调 → 跨系统跳转
    public class HomeSystemEvents {

        #region 资源栏
        public Action<bool> OnHeartAddHandle;
        public void OnHeartAddInvoke(bool isFromStartButton) => OnHeartAddHandle.Invoke(isFromStartButton);

        public Action OnCoinAddHandle;
        public void OnCoinAddInvoke() => OnCoinAddHandle.Invoke();
        #endregion

        #region 开始游戏
        public Action OnStartGameHandle;
        public void OnStartGameInvoke() => OnStartGameHandle.Invoke();

        public Action OnBBoxShopHandle;
        public void OnBBoxShopInvoke() => OnBBoxShopHandle.Invoke();
        #endregion

        public HomeSystemEvents() { }
    }
}
```

---

## 五、SystemState 代码规则

1. 普通 class（非 static），字段全部 public。
2. 只存"System 需要跨方法共享的临时值"，**不存档**，**不存业务数据**（业务数据在 UserEntity）。
3. 构造函数初始化默认值（如 List 需 new）。
4. 典型用途：记录来源 System 类型（back 时用）、当前播放的 BGM 实体、当前选中 NavType。

### 5.1 标量状态模板

```csharp
using System;

namespace NJM {

    // 暂停系统状态：记录从哪个 System 跳转来的，用于 Resume 回原 System
    public class PauseSystemState {

        public SystemType fromType;

        public PauseSystemState() { }
    }
}
```

### 5.2 引用状态模板

```csharp
using System;

namespace NJM {

    // 主页系统状态：记录当前正在播放的 BGM 实体
    public class HomeSystemState {

        public AudioEntity bgm;  // BGM 实体，用于 Stop/淡出

        public HomeSystemState() { }
    }
}
```

### 5.3 含集合的状态模板

```csharp
using System;
using System.Collections.Generic;

namespace NJM {

    // 胜利系统状态：暂存本局通关奖励，显示在结算面板
    public class WinSystemState {

        public List<RewardTC> winAwards;

        public WinSystemState() {
            winAwards = new List<RewardTC>();
        }
    }
}
```

---

## 六、在 ClientMain 中的完整注册流程

### 6.1 Ctor 阶段（实例化 & 注入 ctx）

```csharp
// 实例化
events_Game = new GameSystemEvents();
events_Home = new HomeSystemEvents();
events_Pause = new PauseSystemEvents();
events_Purchase = new PurchaseSystemEvents();
events_Nav = new NavSystemEvents();

state_Home = new HomeSystemState();
state_Pause = new PauseSystemState();
state_Purchase = new PurchaseSystemState();
state_Nav = new NavSystemState();
state_Win = new WinSystemState();

// 注入 GameContext
ctx.events_Game = events_Game;
ctx.events_Home = events_Home;
ctx.events_Pause = events_Pause;
ctx.events_Purchase = events_Purchase;
ctx.events_Nav = events_Nav;

ctx.state_Home = state_Home;
ctx.state_Pause = state_Pause;
ctx.state_Purchase = state_Purchase;
ctx.state_Nav = state_Nav;
ctx.state_Win = state_Win;
```

### 6.2 BindingEvents 阶段（把 lambda 挂进委托）

规律：先读 State 做判断，再调 System 执行业务。

```csharp
void BindingEvents() {

    // ---- Nav ----
    events_Nav.OnNavButtonClickHandle = (navType) => {
        // 重复点击当前页不响应
        if (navType == state_Nav.current) {
            return;
        }
        state_Nav.current = navType;    // 写 State
        HomeSystem.Open(ctx);           // 调 System
    };

    // ---- Game 胜利/失败/暂停 ----
    events_Game.OnWinHandle = (stage) => {
        WinSystem.WinStage(ctx);
    };

    events_Game.OnLoseHandle = (loseReasonType) => {
        LoseSystem.OpenCo(ctx, loseReasonType);
    };

    events_Game.OnPauseHandle = () => {
        PauseSystem.OpenCo(ctx, SystemType.Game);
    };

    // ---- Pause Resume（依赖 state_Pause.fromType）----
    events_Pause.OnResumeHandle = (fromType) => {
        if (fromType == SystemType.Game) {
            GameSystem.Resume(ctx);
        } else {
            if (fromType == SystemType.Home) {
                HomeSystem.Resume(ctx);
            }
        }
    };

    // ---- Purchase 成功（依赖 state_Purchase.fromSystemType）----
    events_Purchase.OnPurchaseHeartSuccessHandle = (fromSystemType, count) => {
        if (fromSystemType == SystemType.Home) {
            UserController.Heart_Add(ctx, count);
            if (ctx.state_Purchase.isFromHomeStartButton) {
                GameSystem.NewStageCo(ctx, ctx.userEntity.levelComponent.level, () => {
                    // 进入游戏
                });
            }
        }
    };
}
```

### 6.3 Panel 内触发事件（调用 Invoke 方法）

Panel 的按钮回调里只调 Invoke，**不做任何业务判断**：

```csharp
// 在 Panel_Home 的按钮回调中
void OnStartButtonClick() {
    ctx.events_Home.OnStartGameInvoke();    // 触发事件，业务在 BindingEvents 处理
}

void OnPauseButtonClick() {
    ctx.events_Game.Pause();                // 触发暂停事件
}
```

---

## 七、GameContext 字段声明（新增 System 时必须补）

```csharp
public class GameContext {

    // ── SystemState ──────────────────────────────
    public HomeSystemState state_Home;
    public PauseSystemState state_Pause;
    public PurchaseSystemState state_Purchase;
    public NavSystemState state_Nav;
    public WinSystemState state_Win;
    // 新增: public XxxSystemState state_Xxx;

    // ── SystemEvents ─────────────────────────────
    public GameSystemEvents events_Game;
    public WinSystemEvents events_Win;
    public HomeSystemEvents events_Home;
    public PauseSystemEvents events_Pause;
    public PurchaseSystemEvents events_Purchase;
    public LoseSystemEvents events_Lose;
    public NavSystemEvents events_Nav;
    // 新增: public XxxSystemEvents events_Xxx;
}
```

---

## 八、喂给 AI 的提示模板

```text
在 TripleGoods(HybridCLR) 项目中新增一个 System 的 Events 和 State，规则如下：

SystemEvents:
1) 普通 class，不是 static，字段全 public。
2) 每个事件声明两行：Action<T> XxxHandle + void XxxInvoke(T args) => XxxHandle.Invoke(args)。
3) 构造函数为空，不写任何业务逻辑。
4) 按功能分 #region 分组。

SystemState:
1) 普通 class，不是 static，字段全 public。
2) 只存"跨方法调用的临时运行期状态"，不存档，不存 UserEntity 级别的业务数据。
3) 含 List 字段的在构造函数里 new 出来。

注册流程:
1) ClientMain.Start() 中 new 出来后注入 ctx。
2) ClientMain.BindingEvents() 中把 lambda 挂进 Handle 委托。
3) lambda 内先读 state_Xxx 做条件判断，再调 System 执行业务。
4) Panel 的按钮回调只调 Invoke 方法，不写业务逻辑。

所有 if/else 使用大括号，不使用三元表达式，关键判断加中文注释。
命名空间: NJM（或 NJM.Systems_Xxx）
```

---

## 九、落地检查清单

- SystemEvents 类是否没有任何业务逻辑，只有委托字段和 Invoke 包装。
- SystemState 类是否没有方法，只有纯数据字段。
- BindingEvents 里的 lambda 是否先判断 State 再调 System。
- Panel 内按钮回调是否只调 Invoke，没有直接调 System 方法。
- 新增的 Events / State 是否在 GameContext 补字段、在 ClientMain Ctor 补 new、在 BindingEvents 补绑定。
