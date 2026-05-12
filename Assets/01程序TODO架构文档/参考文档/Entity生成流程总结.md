# Entity 生成流程总结

> 最后更新: 2026-05-12
> 适用范围: `NJM.Domains` / `NJM` 命名空间下所有实体类

---

## 一、Entity 的两种基础形态

### 1.1 MonoBehaviour Entity（带 GameObject）

用于需要渲染、动画、Coroutine、物理碰撞的游戏对象。

**代表类**: `GoodEntity`, `CabinetEntity`, `WallpaperEntity`

**固定结构模板:**

```csharp
public class XxxEntity : MonoBehaviour {

    // ── 身份字段 ─────────────────────────────────────────────────
    public UniqueID uniqueID;   // 运行时唯一 ID (EntityType + 自增)
    public TypeID typeID;       // 分类标识 (格式: "a-b")

    // ── 业务字段 ─────────────────────────────────────────────────
    public XxxType someType;    // 枚举类型等业务数据
    // ...

    // ── 组件字段 ─────────────────────────────────────────────────
    [SerializeField] public XxxMod mod;   // 视图层 Mod (序列化)
    public XxxComponent someComponent;    // 纯数据组件 (运行时创建)

    // ── 生命周期 ─────────────────────────────────────────────────
    public void Ctor()  { /* 初始化 Mod、Component，调用 Release() 隐藏自身 */ }
    public void Init()  { /* 重置状态，准备被复用 */ }
    public void Reuse() { /* 从 Pool 取出，SetActive(true) */ }
    public void Release() { /* 归还 Pool 前，SetActive(false) */ }
}
```

---

### 1.2 纯数据 Entity（不继承 MonoBehaviour）

用于只有数据、没有 GameObject 的逻辑实体。

**代表类**: `StageEntity`

**固定结构模板:**

```csharp
public class StageEntity {

    // ── 业务字段 ─────────────────────────────────────────────────
    public int level;
    public float timer;
    // ...

    // ── 构造函数负责初始化子组件 ─────────────────────────────────
    public StageEntity() {
        comboComponent = new GameComboComponent();
    }

    // ── 无 Ctor/Init/Reuse/Release，直接 new 创建 ────────────────
}
```

---

## 二、Entity 生命周期方法详解

### 2.1 `Ctor()` — 构造期初始化（只调用一次）

- **调用时机**: `GameObject.Instantiate()` 之后立刻调用，对应 Domain 的 `Create()` 方法内
- **职责**: 初始化所有子 Mod / Component，调用 `Release()` 确保初始状态为隐藏

```csharp
// GoodEntity.Ctor() 示例
public void Ctor() {
    mod.Ctor();     // 初始化视图 Mod
    Release();      // 隐藏自身，等待 Reuse
}

// CabinetEntity.Ctor() 示例（需要 new Component）
public void Ctor() {
    exhibitComponent = new CabinetExhibitComponent();  // 创建纯数据组件
    fsmComponent = new CabinetFSMComponent();
    mod.Ctor();
    Release();
}
```

---

### 2.2 `Init()` — 每次复用时重置

- **调用时机**: `Reuse()` 之后，在 Domain.Spawn() 中赋好业务字段后调用
- **职责**: 停止所有 Coroutine，重置 Transform，初始化依赖自身字段的组件

```csharp
// GoodEntity.Init() 示例
public void Init() {
    StopAllCoroutines();
    if (co_dun != null) {
        StopCoroutine(co_dun);
        co_dun = null;
    }
    transform.localScale = Vector3.one;
    mod.belongGood = uniqueID;          // 依赖 uniqueID，所以先赋字段再调用 Init
    mod.transform.localScale = Vector3.one;
    mod.sr.transform.localScale = Vector3.one;
    transform.rotation = Quaternion.identity;
}

// CabinetEntity.Init() 示例（接收参数）
public void Init(int entityID, Canvas canvas_World) {
    rowCount = cabinetType.RowCount();
    uniqueSignature = new UniqueID((int)EntityType.Cabinet, entityID);
    mod.Init(uniqueSignature);
    exhibitComponent.Init(rowCount);
}
```

> **注意**: Cabinet 的 `Init()` 接收参数，因为需要在 Spawn 过程中才能确定 entityID。
> Good 的 `Init()` 无参，因为 uniqueID 已在 Spawn 内提前写入字段。

---

### 2.3 `Reuse()` — 从 Pool 取出时激活

- **调用时机**: `pool.Get()` 返回对象后，Domain.Spawn() 第一步调用
- **职责**: `SetActive(true)`，恢复 Mod 可见性

```csharp
// GoodEntity.Reuse()
public void Reuse() {
    gameObject.SetActive(true);
}

// CabinetEntity.Reuse()（Mod 也需要恢复）
public void Reuse() {
    mod.Reuse();
    gameObject.SetActive(true);
}
```

---

### 2.4 `Release()` — 归还 Pool 时隐藏

- **调用时机**: Domain.Unspawn() 内，归还 Pool 之前（或渐变动画结束后）调用
- **职责**: `SetActive(false)`，停止所有 Coroutine，清理临时状态

```csharp
// GoodEntity.Release()（同步，直接隐藏）
public void Release() {
    StopAllCoroutines();
    gameObject.SetActive(false);
}

// GoodEntity.Release_Ease()（异步，带淡出动画）
public void Release_Ease(float duration, Action onComplete) {
    StartCoroutine(Release_Ease_IE(duration, onComplete));
}
// IE 结束后调用 Release() 隐藏，再执行 onComplete (内部调用 pool.Return)
```

> **Good 的特殊点**: 消除时用 `Release_Ease()` 做淡出动画，动画结束后才归还 Pool。
> Pool.Return 被包在 `onComplete` 回调里，不是立即归还。

---

## 三、Pool 的两种设计

### 3.1 单类型 Pool（GoodPool）

所有 Good 类型共用一个 List，取出时靠 Domain 设置正确的 Sprite。

```csharp
public class GoodPool {
    List<GoodEntity> pool;

    // 取出：有就复用，没有就调用 createFunc 创建新的
    public GoodEntity Get(Func<GoodEntity> createFunc) {
        if (pool.Count > 0) {
            var lastIndex = pool.Count - 1;
            var goodEntity = pool[lastIndex];
            pool.RemoveAt(lastIndex);
            return goodEntity;
        } else {
            return createFunc();
        }
    }

    // 归还
    public void Return(GoodEntity goodEntity) {
        pool.Add(goodEntity);
    }
}
```

---

### 3.2 按类型分桶 Pool（CabinetPool）

不同 CabinetType 对应不同预制体，Prefab 结构不同，必须按类型分桶复用。

```csharp
public class CabinetPool {
    Dictionary<CabinetType, List<CabinetEntity>> poolDict;

    public CabinetEntity Get(CabinetType typeID, Func<CabinetEntity> createFunc) {
        if (!poolDict.TryGetValue(typeID, out var list)) {
            list = new List<CabinetEntity>();
            poolDict[typeID] = list;
        }
        if (list.Count > 0) {
            var entity = list[list.Count - 1];
            list.RemoveAt(list.Count - 1);
            return entity;
        } else {
            return createFunc();
        }
    }

    public void Return(CabinetEntity entity) {
        if (!poolDict.TryGetValue(entity.cabinetType, out var list)) {
            list = new List<CabinetEntity>();
            poolDict[entity.cabinetType] = list;
        }
        list.Add(entity);
    }
}
```

> **选择原则**: 如果同 Entity 类型下有多种 Prefab（外观/结构不同），用分桶 Pool。
> 如果所有实例共用同一 Prefab，用单 List Pool。

---

## 四、Domain 的标准写法

Domain 是 **静态类**，负责 Entity 的工厂创建 + 生命周期管理。固定包含三个静态方法:

```
Create()    → new GameObject 并 Ctor（私有，内部使用）
Spawn()     → 从 Pool 取出或 Create，赋值业务字段，加入 Repository
Unspawn()   → 从 Repository 移除，归还 Pool
```

---

### 4.1 GoodDomain 完整示例

```csharp
public static class GoodDomain {

    // ── 创建（私有）：实例化 Prefab + Ctor ─────────────────────────
    static GoodEntity Create(AssetsModule assetsModule) {
        GoodEntity good = assetsModule.Entity_Good_GetPrefab();
        good = GameObject.Instantiate(good);
        good.Ctor();
        return good;
    }

    // ── Spawn：Pool 取出 → 赋值 → Init → 加入 Repository ───────────
    public static GoodEntity Spawn(GoodRepository goodRepository, GoodPool pool,
        AssetsModule assetsModule, IDService idService, TypeID typeID) {

        // 1. 查 SO，确认 typeID 合法
        bool has = assetsModule.Good_TryGet(typeID, out GoodSO so);
        if (!has) {
            Debug.LogError($"GoodDomain: Good {typeID.GetString()} does not exist.");
            return null;
        }

        // 2. 从 Pool 取出（没有则调用 Create 创建新的）
        var good = pool.Get(() => GoodDomain.Create(assetsModule));
        good.Reuse();
        good.mod.Coll_Active(true);

        // 3. 编辑器下设置可读 name（便于调试）
#if UNITY_EDITOR
        good.name = $"Good_{so.typeName}";
#endif

        // 4. 赋值身份字段（uniqueID 必须在 Init 之前赋值，因为 Init 内部依赖它）
        good.uniqueID = new UniqueID((int)EntityType.Good, idService.PickGood());
        good.typeID = typeID;
        good.type = so.goodType;

        // 5. 赋值视觉
        good.Spr_Set(so.spr);

        // 6. 调用 Init 重置状态
        good.Init();

        // 7. 加入 Repository
        goodRepository.Add(good);
        return good;
    }

    // ── Unspawn：清理 → 从 Repository 移除 → 延迟归还 Pool ─────────
    public static void Unspawn(VFXManager vfxManager, GoodRepository goodRepository,
        GoodPool pool, GoodEntity good) {

        // 清理附属特效
        if (good.vfxBG != null) {
            vfxManager.Destroy(good.vfxBG);
            good.vfxBG = null;
        }

        good.mod.Coll_Active(false);
        good.Parent_Set(null);

        // 从 Repository 移除（立即，不等动画）
        goodRepository.Remove(good.uniqueID);

        // 带动画淡出后归还 Pool（异步）
        good.Release_Ease(GameConst.GOOD_KILL_EASE_DURATION, () => {
            pool.Return(good);
        });
    }
}
```

---

### 4.2 CabinetDomain Spawn 的特殊点（两个重载）

Cabinet 有两个 `Spawn` 重载：一个接收 `CabinetSpawnerTM`（关卡配置）、一个接收 `CabinetType + pos`（底层）。

```csharp
// 重载一（关卡配置入口，读取 spawnerTM 的全部参数）
public static CabinetEntity Spawn(..., CabinetSpawnerTM spawnerTM, int scrollDir) {
    // 委托给重载二完成基础 Spawn
    CabinetEntity cabinet = Spawn(..., spawnerTM.so.cabinetType, spawnerTM.cellPosition);

    // 再设置关卡专属字段
    cabinet.lockTimesMax = 4;
    cabinet.LockTimes_Set(4);
    cabinet.lockPriority = spawnerTM.lockPriority;
    cabinet.scrollSpeed = spawnerTM.scrollSpeed == 0 ? 1f : spawnerTM.scrollSpeed;
    cabinet.scrollDirection = scrollDir;
    // ...
    return cabinet;
}

// 重载二（底层实现：Pool + Init + Repository）
public static CabinetEntity Spawn(..., CabinetType type, Vector3 pos) {
    // 查 SO
    bool has = assetsModule.Cabinet_TryGet(type, out CabinetSO so);
    if (!has) { /* LogError + return null */ }

    // 按类型分桶取出
    CabinetEntity cabinet = pool.Get(type, () => Create(assetsModule, type));
    cabinet.Reuse();

    // 赋值基础字段
    cabinet.cabinetType = so.cabinetType;
    cabinet.columnIndex = (int)(pos.x / 0.5f);

    // Init（Cabinet 接收参数）
    cabinet.Init(idService.PickCabinet(), canvas_World);
    cabinet.TF_Pos_Set(pos);

    // Mod 的 World Canvas 挂接
    if (mod.canvas_WorldGroup != null) {
        mod.canvas_WorldGroup.transform.SetParent(canvas_World.transform, true);
    }

    cabinetRepository.Add(cabinet);
    return cabinet;
}
```

---

### 4.3 StageDomain（纯数据 Entity，无 Pool）

纯数据 Entity 没有 Pool，直接 `new` 创建。`NewStage` 代替 `Spawn` 命名（因为没有复用）。

```csharp
public static class StageDomain {

    // 直接 new，不走 Pool
    public static StageEntity NewStage(StageRepository stageRepository,
        AssetsModule assetsModule, StageSO so) {

        StageEntity stage = new StageEntity();
        stage.level = so.level;
        stage.timerMax = so.timerMax;
        stage.timer = so.timerMax;
        stage.lastPutTime = Time.time;
        stage.isInTutorial = false;
        stage.isCastingSkill = false;
        stage.score = 0;

        stageRepository.Add(stage);
        return stage;
    }

    public static void Unspawn(StageRepository stageRepository, StageEntity stage) {
        stageRepository.Remove(stage);
        // 不需要 Release/Pool.Return，GC 自动回收
    }
}
```

---

## 五、标准 Spawn 执行顺序（流程图）

```
Domain.Spawn() 调用

  ① 查 SO（TryGet 验证 typeID 合法，失败则 LogError + return null）
       ↓
  ② pool.Get(createFunc)
       ├─ pool 有空闲实体 → 直接取出
       └─ pool 为空       → createFunc() → Instantiate(prefab) → .Ctor()
       ↓
  ③ entity.Reuse()     （SetActive(true)）
       ↓
  ④ 赋值身份字段        （uniqueID, typeID, 枚举类型...）
       ↓
  ⑤ 赋值业务字段        （sprite, 位置, 锁次数...）
       ↓
  ⑥ entity.Init()      （重置 Transform、Coroutine、依赖字段的 Mod 初始化）
       ↓
  ⑦ repository.Add()   （登记到全局查询表）
       ↓
  ⑧ return entity
```

---

## 六、标准 Unspawn 执行顺序

```
Domain.Unspawn() 调用

  ① 清理附属资源（VFX、引用归 null）
       ↓
  ② repository.Remove()  （立即从全局查询表移除，不等动画）
       ↓
  ③-A entity.Release()          （同步：直接 SetActive(false) → pool.Return）
  ③-B entity.Release_Ease(...)  （异步：动画结束后 callback 内 pool.Return）
```

> **关键原则**: Repository.Remove 必须在动画开始前（同步）执行，
> 防止动画期间仍被其他系统查询到这个"死亡"实体。

---

## 七、字段命名规律速查

| 字段 | 类型 | 说明 |
|------|------|------|
| `uniqueID` | `UniqueID` | 运行时唯一 ID，格式: `EntityType` + 自增 int |
| `typeID` | `TypeID` | 分类标识，格式: `"a-b"`（如 `"2-3"`） |
| `mod` | `XxxMod` | 视图层组件，`[SerializeField]` 挂在 Prefab 上 |
| `xxxComponent` | `XxxComponent` | 纯数据组件，在 `Ctor()` 内 `new` 创建 |
| `co_xxx` | `Coroutine` | 协程引用，用于 Stop 时精确控制 |

---

## 八、Component 的设计规范

Component 是挂载在 Entity 上的**纯数据结构**，不继承 MonoBehaviour，在 `Entity.Ctor()` 内用 `new` 创建。

---

### 8.1 三种 Component 类型

#### 类型一：简单状态容器（无 Init，只有 Reset）

字段少，状态简单，只需要在每次使用前 `Reset()` 即可。

```csharp
// GameInputComponent — 输入状态
public class GameInputComponent {

    public bool isDraggingGood;
    public UniqueID dragGoodUniqueID;

    public GameInputComponent() { }   // 构造无逻辑

    public void Reset() {
        isDraggingGood = false;
        dragGoodUniqueID = UniqueID.Zero;
    }
}
```

#### 类型二：带配置数据的逻辑组件（构造内初始化配置，有 Reset）

构造函数内初始化不变配置（如阈值表），`Reset()` 只重置运行时状态。

```csharp
// GameComboComponent — Combo 计数
public class GameComboComponent {

    public int currentCombo;
    public int maxCombo;
    public float comboTimer;
    SortedList<int, float> comboTimerThresholds;   // 不变配置

    public GameComboComponent() {
        currentCombo = 0;
        maxCombo = 100;
        // 阈值表在构造时一次性初始化，不在 Reset 里重建
        comboTimerThresholds = new SortedList<int, float>() {
            { 5, 12f },
            { 10, 7.5f },
            { 15, 5f },
            { 20, 3.5f },
        };
    }

    public float ComborTimerMax_Get() { /* 查表逻辑 */ }

    public void Reset() {
        currentCombo = 0;
        comboTimer = 0f;
        // maxCombo 和 comboTimerThresholds 不需要重置
    }
}
```

#### 类型三：带 Init 的复用型组件（构造 + Init 分离，自带内部 Pool）

本身也需要跟随 Entity 的 Pool 复用，每次 Entity 被 Spawn 时调用 `Init()` 重置。
内部若有集合，可维护自己的子 Pool 避免 GC。

```csharp
// CabinetExhibitComponent — 货柜展品槽位
public class CabinetExhibitComponent {

    int exhibitRowCount;
    List<CabinetLineModel> lines;
    Pool<CabinetLineModel> pool;   // 内部子 Pool，避免 GC

    public CabinetExhibitComponent() {
        lines = new List<CabinetLineModel>();
        pool = new Pool<CabinetLineModel>(10, () => new CabinetLineModel());
    }

    // 每次 CabinetEntity 被 Spawn 时调用，清空 lines 并重置行数
    public void Init(int exhibitRowCount) {
        foreach (var line in lines) {
            pool.Return(line);   // 旧 line 归还子 Pool，不产生 GC
        }
        lines.Clear();
        this.exhibitRowCount = exhibitRowCount;
    }

    // 对外提供 domain-level 操作
    public void Push(CabinetLineModel line) { lines.Add(line); }
    public CabinetLineModel GetLineFromPool() { /* 从子 Pool 取 */ }
    // ...
}
```

#### 类型四：属性封装型（private set，对外只暴露方法）

字段用 `{ get; private set; }` 保护，修改必须走方法，防止外部随意写值。

```csharp
// UserResourceComponent — 玩家资源
public class UserResourceComponent {

    public int heart { get; private set; }
    public int coin { get; private set; }
    public int bbCoin { get; private set; }

    public UserResourceComponent() {
        heart = 0;
        coin = 0;
    }

    // 外部只能通过方法修改
    public void Heart_Set(int amount) { heart = amount; }
    public void Heart_Add(int amount) { heart += amount; }
    public void Heart_Reduce(int amount) {
        heart -= amount;
        heart = Math.Max(0, heart);   // 不允许低于 0
    }

    // 离线恢复体力（复杂业务逻辑封装在组件内）
    public void CalculateHeartRecovery(int heartMax, int heartRecoverIntervalSec, long lastTimeMS) {
        // ...
    }
}
```

---

### 8.2 Component 方法命名规律

| 方法 | 说明 |
|------|------|
| `XxxField_Set(value)` | 直接赋值（替代属性 setter） |
| `XxxField_Add(value)` | 累加（通常含边界保护） |
| `XxxField_Reduce(value)` | 减少（通常含 `Math.Max(0, ...)` 保护） |
| `XxxField_Get()` | 有计算逻辑时封装为方法，纯字段直接 `public` |
| `Reset()` | 重置运行时状态（不重建配置数据） |
| `Init(...)` | 带参重置，用于跟随 Entity Pool 复用 |

---

### 8.3 Entity.Ctor() 中创建 Component 的规律

```csharp
public void Ctor() {
    // 1. new 所有 Component（不依赖业务字段，无参）
    exhibitComponent = new CabinetExhibitComponent();
    fsmComponent = new CabinetFSMComponent();

    // 2. 初始化 Mod（视图层）
    mod.Ctor();

    // 3. 最后 Release（初始隐藏）
    Release();
}
```

```csharp
public void Init(int entityID, Canvas canvas_World) {
    // 4. Init Component（依赖业务字段，带参）
    //    必须在 Spawn 赋好业务字段之后才调用 Init
    exhibitComponent.Init(rowCount);
    mod.Init(uniqueSignature);
}
```

> **规律**: `new XxxComponent()` 在 `Ctor()` 里（只创建一次），
> `component.Init(...)` 在 `Init()` / `Spawn()` 里（每次复用都要调用）。

---

## 九、目录结构规范

每个 Entity 独占一个子目录，目录内放该 Entity 相关的所有文件。

```
Entities/
├── Player/
│   └── PlayerEntity.cs
├── Lava/
│   └── LavaEntity.cs
├── Platform/
│   ├── PlatformEntity.cs
│   ├── PlatformPool.cs
│   └── PlatformRepository.cs
├── Obstacle/
│   ├── ObstacleEntity.cs
│   ├── ObstaclePool.cs
│   └── ObstacleRepository.cs
├── User/
│   ├── UserEntity.cs
│   ├── UserProgressComponent.cs
│   ├── UserScoreComponent.cs
│   ├── UserSettingComponent.cs
│   └── UserReviveComponent.cs
└── Game/
    ├── GameEntity.cs
    └── GameSystemState.cs
```

**规则：**

| 规则 | 说明 |
|------|------|
| 一 Entity 一目录 | 目录名与 Entity 名一致（去掉 `Entity` 后缀），如 `Platform/` |
| Pool / Repository 同目录 | `PlatformPool.cs` 和 `PlatformRepository.cs` 放在 `Platform/` 里 |
| Component 随 Entity | `UserXxxComponent.cs` 全部放在 `User/` 里 |
| 纯状态类随所属 Entity | `GameSystemState.cs` 放在 `Game/` 里 |

---

## 十、新增 Entity 时的检查清单

- [ ] 在 `Entities/` 下新建以实体名命名的子目录（如 `Entities/Item/`）
- [ ] Entity 类继承 `MonoBehaviour`（或纯数据类）
- [ ] 走 Pool 的 Entity 实现 `Ctor()` / `Init()` / `Reuse()` / `Release()`
- [ ] `Ctor()` 最后调用 `Release()`，确保初始状态为隐藏
- [ ] `Init()` 停止所有 Coroutine 并重置 Transform
- [ ] Pool / Repository 文件放在同一子目录
- [ ] Domain 是 **静态类**，包含 `Create()` / `Spawn()` / `Unspawn()`
- [ ] Spawn 顺序: Reuse → 赋字段 → Init → Repository.Add
- [ ] Unspawn 顺序: 清理资源 → Repository.Remove → Release（/Release_Ease）→ Pool.Return
- [ ] Pool 选型: 单类型用 `List<T>`，多 Prefab 用 `Dictionary<Type, List<T>>`
