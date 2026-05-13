# Pool、Repository、Domain 流程总结

> 最后更新: 2026-05-13
> 适用范围: TripleGoods.HotReload 运行时实体管理

---

## 一、三层职责

- Pool: 对象复用层，负责“借出”和“归还”，减少频繁创建销毁带来的 GC 压力。
- Repository: 运行时登记层，负责“当前活跃对象”的增删改查。
- Domain: 业务编排层，负责把“创建/初始化/注册/回收”串成完整生命周期流程。

一句话理解:
Domain 负责流程，Pool 负责复用，Repository 负责可查。

---

## 二、生成流程（Spawn）

### 2.1 目标

把一个可用实体放进场景，并让系统能够查询到它。

### 2.2 标准步骤

1. Domain 收到生成请求（例如按类型生成 Good 或 Cabinet）。
2. Domain 向 Pool 请求实例。
3. 如果 Pool 有可复用对象，则直接取出；否则创建新对象并做基础构造。
4. Domain 对实例做业务初始化（位置、深度、所属关系、配置数据等）。
5. Domain 将实例登记到 Repository。
6. 后续系统通过 Repository 查询并驱动逻辑。

### 2.3 流程图（文字版）

生成请求 -> Domain.Spawn -> Pool.Get -> 实例初始化 -> Repository.Add -> 进入活跃集合

---

## 三、回收流程（Unspawn）

### 3.1 目标

把不再参与逻辑的实体安全移出运行时集合，并回收到池中等待复用。

### 3.2 标准步骤

1. Domain 收到回收请求。
2. Domain 先从 Repository 移除该实例，确保后续查询不到。
3. Domain 清理实例的运行时状态（临时绑定、动画状态、引用关系等）。
4. Domain 将实例归还到 Pool。
5. 实例转为非活跃状态，等待下次借出。

### 3.3 流程图（文字版）

回收请求 -> Domain.Unspawn -> Repository.Remove -> 状态清理 -> Pool.Return -> 进入可复用集合

---

## 四、为什么顺序必须这样

- 先 Add 再使用: 保证系统 Tick 时可以统一查询到新对象。
- 回收时先 Remove 再 Return: 防止对象已入池但仍被 Repository 查到，造成重复驱动或脏引用。
- 初始化与清理都放在 Domain: 避免流程分散到各处，降低遗漏风险。

---

## 五、在 TripleGoods 中的典型模式

- GoodDomain.Spawn:
  - 从 GoodPool.Get 取对象
  - 设置 Good 的展示位、深度、类型等数据
  - 写入 GoodRepository

- GoodDomain.Unspawn:
  - 从 GoodRepository.Remove 移除对象
  - 清理运行时状态
  - 归还 GoodPool.Return

- CabinetDomain 也是同一套结构:
  - Spawn 负责取对象并注册
  - Unspawn 负责移除并回收

核心规则保持一致: 任何可复用实体都走“Domain 编排 + Repository 登记 + Pool 复用”。

---

## 六、常见问题与风险

- 只 Return 不 Remove:
  - Repository 残留脏数据，系统可能重复处理同一对象。

- 只 Remove 不 Return:
  - 对象无法复用，池失效，性能退化。

- 跳过 Domain 直接操作 Pool 或 Repository:
  - 生命周期断裂，初始化或清理步骤容易遗漏。

---

## 七、建议的开发约束

1. 外部系统不要直接创建或销毁实体，统一调用 Domain。
2. Repository 只存“活跃对象”，不存可复用但未启用对象。
3. Pool 中对象在借出前必须可重置，在归还前必须完成清理。
4. 新增实体类型时，优先按 Good/Cabinet 现有模式补齐 Domain、Repository、Pool 三件套。

---

## 八、代码判断与代码片段

下面给出一套可直接参考的“防御式写法”，重点是把关键判断写全，避免脏数据和重复回收。

### 8.1 Domain.Spawn 示例（含关键判断）

```csharp
public static class GoodDomain {

  public static GoodEntity Spawn(GameContext ctx, TypeID typeID, Vector3 worldPos, int depth) {
    // 先判断上下文是否可用，避免空引用
    if (ctx == null) {
      Debug.LogError("GoodDomain.Spawn 失败: ctx 为 null");
      return null;
    }

    if (ctx.goodPool == null) {
      Debug.LogError("GoodDomain.Spawn 失败: goodPool 为 null");
      return null;
    }

    if (ctx.goodRepository == null) {
      Debug.LogError("GoodDomain.Spawn 失败: goodRepository 为 null");
      return null;
    }

    // 从池里取对象
    GoodEntity good = ctx.goodPool.Get();
    if (good == null) {
      Debug.LogError("GoodDomain.Spawn 失败: goodPool.Get 返回 null");
      return null;
    }

    // 业务初始化
    good.SetType(typeID);
    good.SetDepth(depth);
    good.SetWorldPosition(worldPos);
    good.SetActive(true);

    // 防重复登记判断
    bool hasSame = ctx.goodRepository.Contains(good.uniqueID);
    if (hasSame) {
      Debug.LogError($"GoodDomain.Spawn 失败: 重复注册 uniqueID={good.uniqueID}");
      // 失败时要归还，避免对象泄漏
      ctx.goodPool.Return(good);
      return null;
    }

    ctx.goodRepository.Add(good);
    return good;
  }
}
```

### 8.2 Domain.Unspawn 示例（含关键判断）

```csharp
public static class GoodDomain {

  public static bool Unspawn(GameContext ctx, GoodEntity good) {
    // 回收入口判空，避免无效调用
    if (ctx == null) {
      Debug.LogError("GoodDomain.Unspawn 失败: ctx 为 null");
      return false;
    }

    if (good == null) {
      Debug.LogWarning("GoodDomain.Unspawn 跳过: good 为 null");
      return false;
    }

    if (ctx.goodRepository == null || ctx.goodPool == null) {
      Debug.LogError("GoodDomain.Unspawn 失败: repository 或 pool 未初始化");
      return false;
    }

    // 先从 Repository 移除，确保后续逻辑查不到
    bool removed = ctx.goodRepository.Remove(good.uniqueID);
    if (!removed) {
      Debug.LogWarning($"GoodDomain.Unspawn 跳过: 未在仓库中找到 uniqueID={good.uniqueID}");
      return false;
    }

    // 再做状态清理
    good.ClearBinding();
    good.SetActive(false);
    good.ResetRuntimeState();

    // 最后归还对象池
    ctx.goodPool.Return(good);
    return true;
  }
}
```

### 8.3 Repository 示例（Add/Remove 防呆）

```csharp
public class GoodRepository {

  private readonly Dictionary<int, GoodEntity> _all = new Dictionary<int, GoodEntity>();

  public bool Contains(int uniqueID) {
    return _all.ContainsKey(uniqueID);
  }

  public bool Add(GoodEntity good) {
    if (good == null) {
      Debug.LogError("GoodRepository.Add 失败: good 为 null");
      return false;
    }

    if (_all.ContainsKey(good.uniqueID)) {
      Debug.LogError($"GoodRepository.Add 失败: 重复 uniqueID={good.uniqueID}");
      return false;
    }

    _all.Add(good.uniqueID, good);
    return true;
  }

  public bool Remove(int uniqueID) {
    if (!_all.ContainsKey(uniqueID)) {
      return false;
    }

    _all.Remove(uniqueID);
    return true;
  }
}
```

### 8.4 Pool 示例（Get/Return 防呆）

```csharp
public class GoodPool {

  private readonly Stack<GoodEntity> _cache = new Stack<GoodEntity>();
  private readonly GoodEntity _prefab;

  public GoodPool(GoodEntity prefab) {
    _prefab = prefab;
  }

  public GoodEntity Get() {
    GoodEntity entity = null;

    if (_cache.Count > 0) {
      entity = _cache.Pop();
    } else {
      if (_prefab == null) {
        Debug.LogError("GoodPool.Get 失败: prefab 为 null");
        return null;
      }
      entity = GameObject.Instantiate(_prefab);
      entity.Ctor();
    }

    entity.gameObject.SetActive(true);
    return entity;
  }

  public void Return(GoodEntity entity) {
    if (entity == null) {
      Debug.LogWarning("GoodPool.Return 跳过: entity 为 null");
      return;
    }

    entity.gameObject.SetActive(false);
    _cache.Push(entity);
  }
}
```

### 8.5 一条可执行的流程守则

```csharp
// 生成: Get -> Init -> Add
// 回收: Remove -> Clear -> Return
```

---

## 九、总结

这套结构本质是在运行时把“对象生命周期”拆成三个可维护层级：

- Domain 管流程正确性
- Repository 管可见性与查询
- Pool 管性能与复用

当三者严格按顺序协作时，代码会同时具备可读性、可维护性和性能稳定性。