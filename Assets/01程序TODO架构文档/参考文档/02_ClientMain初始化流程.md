# ClientMain 初始化流程标准文档

> 本文档描述 `ClientMain.Start()` 的标准写法、对象图构建顺序，以及 `UserEntity` 的组件设计规范。

---

## 一、Start() 标准顺序

```
1. Ctor（构造所有对象）
2. Inject（注入到 GameContext）
3. BindingEvents（绑定所有事件回调）
4. StartCoroutine(InitIE())
```

### 1. Ctor — 构造所有对象

在 `Start()` 中按以下分组顺序 `new` 所有对象：

```
ctx = new GameContext();

// Module（AssetsModule / InputModule）
// Manager（AudioManager / VFXManager / FileManager ...）
// Repository（PanelRepository / StageRepository / PieceRepository）
// Pool（PiecePool）
// Entity（UserEntity / GameEntity / BoardEntity）
// SystemState（PauseSystemState / HomeSystemState ...）
// SystemEvents（GameSystemEvents / WinSystemEvents ...）
```

每个分组内部的顺序无所谓，但分组顺序必须保持：**底层基础设施 → 数据层 → 状态/事件**。

### 2. Inject — 注入到 GameContext

`GameContext` 是纯数据容器，字段全部 `public`，无逻辑。构造完成后统一赋值：

```csharp
ctx.assetsModule = assetsModule;
ctx.audioManager = audioManager;
ctx.panelRepository = panelRepository;
ctx.userEntity = userEntity;
// ...
```

### 3. BindingEvents — 事件链路

所有 System 之间的事件回调在 `BindingEvents()` 中集中绑定，格式：

```csharp
events_Game.OnWinHandle = () => {
    WinSystem.OpenCo(ctx);
};
```

- **禁止**在 System 内部互相持有引用；事件路由全部集中在 `ClientMain.BindingEvents()`。
- Lambda 必须使用块形式 `() => { ... }`，禁止单行表达式。

### 4. InitIE — 协程初始化

```
LoadCoreIE()          → 加载 Core 标签资源（Panel / Sprite / Audio / Font）
AudioManager.Init()   → 初始化音频
FileManager.Load()    → 读取本地存档，填充 UserEntity
LoginSystem.LoadPlayerData(ctx) → 若有网络登录，等待登录完成
HomeSystem.Open(ctx)  → 打开主页，进入游戏主流程
```

---

## 二、UserEntity 组件设计规范

### 结构

```csharp
public class UserEntity {

    public bool isSaveLoaded;   // 本地存档已加载标志

    public UserProgressComponent progressComponent;
    public UserSettingComponent  settingComponent;
    public UserStatsComponent    statsComponent;

    public UserEntity() {
        progressComponent = new UserProgressComponent();
        settingComponent  = new UserSettingComponent();
        statsComponent    = new UserStatsComponent();
    }
}
```

### 规则

| 规则 | 说明 |
|------|------|
| 无 `[Serializable]` | `UserEntity` 本身不参与 Unity 序列化，Component 内部才标 `[Serializable]` |
| 构造函数中 `new` 所有 Component | 保证字段永不为 `null` |
| 字段名统一为 `xxxComponent` | 与 NJM 标准对齐，便于跨项目阅读 |
| 不含业务逻辑 | 只是数据容器；读写由 `UserController` / `SaveController` 负责 |

### 各 Component 职责

| Component | 字段 | 说明 |
|-----------|------|------|
| `UserProgressComponent` | `currentLevel`, `clearedLevels` | 关卡进度与已通关记录 |
| `UserSettingComponent` | `bgm`, `sfx`, `vibrate` | 音效/振动开关，默认全开 |
| `UserStatsComponent` | `totalPlay` | 统计类数据（游玩次数等） |

---

## 三、GameContext 字段分组规范

`GameContext` 字段按如下分组排列，顺序与 `ClientMain.Start()` 中的 Inject 步骤一致：

```
// ==== SystemState ====
// ==== Events ====
// ==== Module ====
// ==== Manager ====
// ==== Repository ====
// ==== Pool ====
// ==== Entity ====
// ==== Unity ====   （Canvas / EventSystem 等）
```

---

## 四、Update() 标准 Tick 顺序

```csharp
void Update() {
    float dt = Time.deltaTime;

    InputController.Tick(ctx, dt);   // 输入采样
    ShootController.Tick(ctx, dt);   // 发射逻辑
    GameSystem.LateTick(ctx, dt);    // 胜利判定等后处理

    audioManager.Tick(dt);
    vfxManager.Tick(dt);
}
```

---

## 五、屏幕适配规范

- 设计分辨率：`750 × 1442`（宽高比约 0.52，适合大多数手机）
- 宽屏（ratioDisplay > targetRatio）：以高度为准，`matchWidthOrHeight = 1`
- 窄屏（ratioDisplay < targetRatio）：以宽度为准，`matchWidthOrHeight = 0`，Camera `orthographicSize` 等比放大
- 每帧 `LateUpdate` 检测比例变化，比例不变则跳过
