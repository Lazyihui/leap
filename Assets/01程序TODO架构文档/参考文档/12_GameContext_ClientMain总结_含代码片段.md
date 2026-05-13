# GameContext & ClientMain 总结（含代码片段）

> 最后更新: 2026-05-13
> 目标: 喂给 AI，生成符合 TripleGoods 架构的 GameContext 字段注册和 ClientMain 生命周期

---

## 一、核心定位

- GameContext: **纯数据容器**，持有所有运行时依赖的引用。本身没有任何逻辑，只是一个"超级结构体"，所有 System / Controller / Domain 通过 `ctx` 参数访问一切。
- ClientMain: **热更入口 MonoBehaviour**，负责三件事：  
  1. 构造（Ctor）并注入所有依赖到 ctx  
  2. 绑定跨系统事件（BindingEvents）  
  3. 驱动主循环（Update）

---

## 二、GameContext 字段分类

```
GameContext
├── SystemStatus status              ← 主循环运行状态 (Running / Stopped)
│
├── SystemState  state_Xxx           ← 每个 System 的临时运行期状态
├── SystemEvents events_Xxx          ← 跨系统通讯委托容器
│
├── Module       inputModule         ← 输入采样 (MonoBehaviour)
│                assetsModule        ← Addressables 资源管理
│                networkModule       ← 网络收发
│
├── Manager      audioManager        ← 音频（Assets+Repository+Pool+Entity）
│                vfxManager          ← 特效
│                l10NManager         ← 本地化
│                vibrateManager      ← 震动
│                fileManager         ← 文件读写
│                adsManager          ← 广告（MonoBehaviour）
│
├── Service      idService           ← UniqueID 自增发号器
│
├── Repository   cameraRepository    ← 相机
│                stageRepository     ← 关卡
│                cabinetRepository   ← 柜子
│                goodRepository      ← 货物
│                wallpaperRepository ← 壁纸
│                panelRepository     ← 面板缓存
│
├── Pool         goodPool
│                cabinetPool
│                wallpaperPool
│
├── Entity       userEntity          ← 玩家数据实体
│                gameEntity          ← 游戏运行时状态实体
│                tutorialCursorEntity
│                tutorialMaskEntity
│                bgm_game            ← 当前游戏 BGM AudioEntity
│
└── Engine       canvas_World        ← 世界空间 Canvas（SerializeField）
                 eventSystem         ← EventSystem 引用
```

---

## 三、GameContext 字段格式（新增时参考）

```csharp
// 全局上下文容器：纯数据，无任何逻辑
public class GameContext {

    public SystemStatus status;

    // ==== SystemState ====
    public HomeSystemState state_Home;
    // 补: public XxxSystemState state_Xxx;

    // ==== SystemEvents ====
    public GameSystemEvents events_Game;
    // 补: public XxxSystemEvents events_Xxx;

    // ==== Module ====
    public InputModule inputModule;
    public AssetsModule assetsModule;
    public NetworkModule networkModule;

    // ==== Manager ====
    public AudioManager audioManager;
    // ... vfxManager / l10NManager / vibrateManager / fileManager / adsManager

    // ==== Service ====
    public IDService idService;

    // ==== Repository ====
    public GoodRepository goodRepository;
    // ... cameraRepository / stageRepository / cabinetRepository / wallpaperRepository / panelRepository

    // ==== Pool ====
    public GoodPool goodPool;
    // ... cabinetPool / wallpaperPool

    // ==== Entity ====
    public UserEntity userEntity;
    public GameEntity gameEntity;
    // ... tutorialCursorEntity / tutorialMaskEntity / bgm_game

    // ==== Engine ====
    public Canvas canvas_World;
    public EventSystem eventSystem;
}
```

---

## 四、ClientMain 生命周期

```
Start()
 ├─ 1. 平台 SDK 初始化（微信）
 ├─ 2. Ctor：new 所有依赖 → 注入 ctx
 ├─ 3. BindingEvents()：把 lambda 挂进 Events 委托
 └─ 4. StartCoroutine(InitIE())

InitIE()（协程）
 ├─ Camera / InputModule 初始化
 ├─ PartA_Load_IE()：加载核心资源（L10N / Audio / VFX）
 ├─ PanelController_Busy.Open
 ├─ LoginSystem.LoadPlayerData（等待存档 + 登录）
 ├─ 分支:
 │   level > 2 → PartB_Load_IE + PartC_Load_IE(后台) → NavSystem.OpenAndChoose
 │   level ≤ 2 → GameSystem.NewStageCo + PartBC_Load_IE(后台)
 └─ isInit = true

Update()
 ├─ networkModule.Tick()（始终）
 ├─ [isInit] Pre Tick: GameSystem / LoseSystem / PurchaseSystem / TopResourceInfoSystem
 ├─ [isInit] Fix Tick: GameSystem.FixTick + Physics2D.Simulate
 └─ [isInit] Late Tick: GameSystem.LateTick + audioManager.Tick + vfxManager.Tick

OnApplicationFocus(false) → UserController.AFK + SaveController.SaveAll
OnApplicationQuit / OnDestroy → TearDown()

TearDown()
 ├─ SaveController.SaveAll
 ├─ networkModule.Disconnect
 ├─ adsManager.TearDown
 ├─ assetsModule.UnloadAll
 ├─ fileManager.UnloadAll
 └─ inputModule.TearDown
```

---

## 五、ClientMain Ctor 阶段代码片段

三步：new → 注入 ctx → BindingEvents。

```csharp
void Start() {
    ctx = new GameContext();

    // Step 1: new（MonoBehaviour 从场景取，其余 new）
    inputModule = GetComponentInChildren<InputModule>();
    inputModule.Ctor();
    assetsModule = new AssetsModule();
    // ... networkModule
    audioManager = new AudioManager();
    // ... vfxManager / l10NManager / vibrateManager / fileManager
    adsManager = GetComponentInChildren<AdsManager>();
    adsManager.Ctor();
    idService = new IDService();
    goodRepository = new GoodRepository();
    // ... 其余 Repository / Pool / Entity
    state_Home = new HomeSystemState();
    // ... 其余 SystemState
    events_Game = new GameSystemEvents();
    // ... 其余 SystemEvents

    // Step 2: 注入 ctx（每个字段对应赋值一次）
    ctx.inputModule = inputModule;
    ctx.audioManager = audioManager;
    ctx.state_Home = state_Home;
    ctx.events_Game = events_Game;
    // ... 其余字段同理
    ctx.canvas_World = canvas_World;
    ctx.eventSystem = EventSystem.current;

    // Step 3: 绑定事件 + 启动
    BindingEvents();
    StartCoroutine(InitIE());
}
```

---

## 六、InitIE 代码片段

```csharp
IEnumerator InitIE() {
    inputModule.Init();
    yield return PartA_Load_IE();           // 同步：L10N / Audio / VFX
    PanelController_Busy.Open(ctx);
    yield return LoginSystem.LoadPlayerData(ctx);

    // 等待登录 + 存档就绪（各超时 2s）
    float timeout = 2f;
    while (!userEntity.isLoginSucc && timeout > 0f) { timeout -= Time.deltaTime; yield return null; }
    timeout = 2f;
    while (!userEntity.isSaveLoaded && timeout > 0f) { timeout -= Time.deltaTime; yield return null; }

    // 按关卡进度选入口
    if (userEntity.levelComponent.level > 2) {
        yield return PartB_Load_IE();
        StartCoroutine(PartC_Load_IE());            // 后台加载
        PanelController_Busy.Close(ctx);
        NavSystem.OpenAndChoose(ctx, NavType.Goods);
    } else {
        GameSystem.NewStageCo(ctx, userEntity.levelComponent.level, () => { });
        PanelController_Busy.Close(ctx);
        StartCoroutine(PartBC_Load_IE());           // 后台加载
    }

    isInit = true;
    EngineAPI.TriggerGC();
}
```

---

## 七、Update 主循环代码片段

```csharp
float restTickTime = 0f;

void Update() {
    float dt = Time.deltaTime;

    // 网络 Tick 始终执行，不受 isInit 影响
    networkModule.Tick();

    if (!isInit) {
        return;
    }

    // Pre Tick
    GameSystem.Tick(ctx, dt);
    LoseSystem.Tick(ctx, dt);
    PurchaseSystem.Tick(ctx, dt);
    TopResourceInfoSystem.Tick(ctx, dt);
    UserQuestController.Tick(ctx);

    // Fix Tick（固定时间步 + 物理）
    restTickTime += dt;
    do {
        float step = Math.Min(restTickTime, dt);
        restTickTime -= step;
        GameSystem.FixTick(ctx, step);
        Physics2D.Simulate(step);
    } while (restTickTime > dt);

    // Late Tick
    GameSystem.LateTick(ctx, dt);
    audioManager.Tick(dt);
    vfxManager.Tick(dt);
}
```

---

## 八、TearDown 代码片段

```csharp
void TearDown() {
    if (!isInit || isTearDown) {
        return;
    }

    // 存档（失焦时也会存，这里做最终保障）
    UserController.AFK(ctx);
    SaveController.SaveAll(ctx);
    isTearDown = true;

    // 释放各依赖
    networkModule.Disconnect();
    adsManager.TearDown();
    assetsModule.UnloadAll();
    fileManager.UnloadAll();
    inputModule.TearDown();
}
```

---

## 九、新增 System 时的完整步骤

新增一个 `XxxSystem` 需要在四处同步添加，缺一不可：

```
1. 新建文件
   ├── Systems_Xxx/XxxSystem.cs          ← public static class，主逻辑
   ├── Systems_Xxx/XxxSystemEvents.cs    ← 有 Events 时
   └── Systems_Xxx/XxxSystemState.cs     ← 有运行期状态时

2. GameContext.cs
   ├── public XxxSystemState state_Xxx;
   └── public XxxSystemEvents events_Xxx;

3. ClientMain.cs — Start() Ctor 区块
   ├── state_Xxx = new XxxSystemState();
   ├── events_Xxx = new XxxSystemEvents();
   ├── ctx.state_Xxx = state_Xxx;
   └── ctx.events_Xxx = events_Xxx;

4. ClientMain.cs — BindingEvents() 区块
   └── events_Xxx.OnXxxHandle = (...) => { XxxSystem.DoSomething(ctx, ...); };
```

---

## 十、喂给 AI 的提示模板

```text
在 TripleGoods(HybridCLR) 项目中，GameContext 和 ClientMain 的规则如下：

GameContext:
1) 纯数据容器，public class，无任何方法和逻辑。
2) 字段分为 8 类：SystemState / SystemEvents / Module / Manager / Service / Repository / Pool / Entity。
3) 新增字段按分类放入对应区块，并加上对齐的注释行。

ClientMain（MonoBehaviour）:
1) Start() 分三步：new 所有依赖 → 逐一注入 ctx → BindingEvents() → StartCoroutine(InitIE())。
2) InitIE() 是协程：Camera 初始化 → PartA 加载 → 等待存档 → 按关卡进度选入口。
3) Update() 分三段：Pre Tick（GameSystem / LoseSystem / Purchase / TopResource）→
   Fix Tick（FixTick + Physics2D.Simulate）→ Late Tick（LateTick + audioManager + vfxManager）。
4) 网络 Tick（networkModule.Tick）在 Update 开头，不受 isInit 保护。
5) TearDown 在 OnApplicationQuit / OnDestroy 触发，必须有 isTearDown 防重入。
6) 新增 System 时：GameContext 补字段 → ClientMain Ctor 补 new + 注入 → BindingEvents 补绑定。
7) 所有 if/else 使用大括号，关键判断加中文注释。
```

---

## 十一、落地检查清单

- GameContext 是否只有字段，没有任何方法。
- ClientMain.Start 是否按 new → 注入 → BindingEvents → InitIE 顺序执行。
- 新增的 State/Events 是否在 GameContext、ClientMain Ctor、BindingEvents 三处都补全。
- Update 的 networkModule.Tick 是否在 isInit 判断之前。
- TearDown 是否有 `isTearDown` 防止重复调用。
- Fix Tick 是否用 do-while 累加 restTickTime，不是直接 `FixTick(dt)`。
