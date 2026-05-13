# 存档系统 (SaveSystem) 架构文档

> 命名空间: `NJM`  
> 文件路径: `Src_Runtime/HotReload/Controllers/SaveController.cs`  
> 序列化: **Newtonsoft.Json**，字段使用短 key 节省体积

---

## 一、存档文件

| 项 | 值 |
|----|----|
| 文件名 | `p.2.json` |
| 格式 | JSON 字符串 |
| 读写 | `ctx.fileManager.ReadString / WriteString` |
| 云端同步 | 通过 Network 消息（`SaveReadMessage` / `SaveWriteMessage`）与服务器双向同步 |

---

## 二、SaveModel 完整字段

```csharp
public class SaveModel {
    [JsonProperty("v")]   ulong generation;            // 存档版本号

    // 登录
    [JsonProperty("l1")]  ValidValue<long>  leaveGameTimestamp;     // 离开时间戳（毫秒）
    [JsonProperty("l2")]  ValidValue<long>  saveGameTimestamp;      // 保存时间戳
    [JsonProperty("l3")]  ValidValue<int>   loginConsecutiveDays;   // 连续登录天数
    [JsonProperty("l4")]  ValidValue<int>   loginTotalDays;         // 累计登录天数

    // 体力
    [JsonProperty("h")]   ValidValue<int>   heart;
    [JsonProperty("h1")]  ValidValue<int>   heartMax;
    [JsonProperty("h2")]  ValidValue<float> heartRecoverTimer;

    // 关卡
    [JsonProperty("e")]   ValidValue<int>   levelCycle;  // 循环周期（第几轮）
    [JsonProperty("lv")]  ValidValue<int>   level;       // 当前关卡编号

    // 货币
    [JsonProperty("c")]   ValidValue<int>   coin;
    [JsonProperty("b")]   ValidValue<int>   bbCoin;

    // 设置
    [JsonProperty("s1")]  ValidValue<bool>  setting_BGM_IsOn;
    [JsonProperty("s2")]  ValidValue<bool>  setting_Vibrate_IsOn;
    [JsonProperty("s3")]  ValidValue<bool>  setting_SFX_IsOn;

    // 随机数状态（可复现随机）
    [JsonProperty("r1")]  ValidValue<int>   random_seed;
    [JsonProperty("r2")]  ValidValue<int>   random_times;

    // 技能槽
    [JsonProperty("sk")]  List<SaveSkillModel>       skills;

    // 收藏品（盲盒/扭蛋）
    [JsonProperty("cs")]  ValidValue<int>   chosenSeries;    // 当前选中系列
    [JsonProperty("bt")]  ValidValue<int>   buyTimes;        // 已购次数
    [JsonProperty("ns")]  ValidValue<int>   neverSSRTimes;   // 保底计数
    [JsonProperty("c1")]  List<SaveCollectionModel>  collections;

    // 教程
    [JsonProperty("ct")]  List<TypeID>      completedTutorials;

    // BB币汇率快照
    [JsonProperty("bb")]  List<SaveBBCoinRateModel>  bbCoinRates;

    // 每日任务
    [JsonProperty("dq")]  List<SaveQuestModel>  quests_accepted;   // 进行中/已完成未领取
    [JsonProperty("dqc")] List<TypeID>          quests_claimed;    // 已领取
    [JsonProperty("dqt")] ValidValue<long>      quest_lastRefreshTimestamp; // 上次刷新时间戳
}
```

---

## 三、子模型

```csharp
// 技能
struct SaveSkillModel {
    [JsonProperty("t")] TypeID typeID;
    [JsonProperty("n")] int    times;   // 剩余使用次数
}

// 收藏品
class SaveCollectionModel {
    [JsonProperty("t")] TypeID typeID;
    [JsonProperty("c")] int    count;
}

// BB币汇率
class SaveBBCoinRateModel {
    int x; int y;          // 汇率坐标 (Vector2Int key)
    [JsonProperty("c")] int count;
}

// 每日任务
class SaveQuestModel {
    [JsonProperty("t")]  TypeID     typeID;
    [JsonProperty("p")]  List<int>  progress;  // 每个 require 的当前进度
    [JsonProperty("cl")] bool       isClaimed;
}
```

> `ValidValue<T>` 是项目自定义包装器，带 `isValid` 标志，序列化为 `{isValid, value}`。  
> 读取时用 `save.xxx.GetValue(fallback)` 取值，写入时用 `save.xxx.SetValue(value)`。

---

## 四、SaveController 流程

### 4.1 加载流程 (`TryLoad`)

```
TryLoad(ctx)
  ├─ Init_Pre()          // 初始化收藏品全集（清空后按 StuffSO 重建空槽）
  ├─ fileManager.ReadString(p.2.json)
  │    ├─ 有 JSON → LoadData(ctx, json)
  │    └─ 无文件  → NewData(ctx)
  ├─ Init_Post()         // 初始化随机数状态
  └─ NetworkInputController.SaveRead_Req()   // 向服务器请求云存档对比
```

### 4.2 保存流程 (`SaveAll`)

```
SaveAll(ctx)
  ├─ 构造 SaveModel，逐字段从 UserEntity 各 Component 读取
  ├─ JsonConvert.SerializeObject(save)
  ├─ fileManager.WriteString(p.2.json, json)   // 本地落盘
  └─ NetworkInputController.SaveWrite_Req()    // 上传云端
```

### 4.3 云端对比 (`Cloud_OnLoad`)

```
收到 SaveReadMessage_Res
  ├─ 无服务端存档 → 忽略
  ├─ localCycle > serverCycle  → 保留本地
  ├─ localCycle == serverCycle && localLevel >= serverLevel → 保留本地
  └─ 其他 → LoadData(ctx, res.fullSaveJson)  // 用云端覆盖本地
```

### 4.4 新建存档 (`NewData`)

新玩家首次启动时调用，按 `GameConfigSO` 中的默认值初始化所有字段，并调用 `UserQuestController.Refresh()` 生成首日任务。

---

## 五、触发时机

| 触发点 | 说明 |
|--------|------|
| `OnApplicationFocus(false)` | 应用切后台自动保存 |
| `OnApplicationQuit()` | 退出时保存 |
| `OnDestroy()` | 销毁时保存 |

---

## 六、关键设计约定

1. **短 Key**：所有 `[JsonProperty]` 使用 1-2 字符短名，减小 JSON 体积。
2. **ValidValue 包装**：所有可选字段用 `ValidValue<T>` 包装，防止旧存档缺字段时崩溃。
3. **本地 + 云端双轨**：本地文件为主，云端为备份；以 `(cycle, level)` 为新鲜度判据，取较新存档。
4. **Quest 每日刷新**：加载后对比 `quest_lastRefreshTimestamp` 与当前日期，如需刷新则清空重生成，不依赖服务器下发。
5. **随机数可复现**：通过保存 `seed + times` 实现关卡随机布局可复现。
