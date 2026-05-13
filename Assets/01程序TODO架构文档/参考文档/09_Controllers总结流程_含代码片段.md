# Controllers 总结（含代码片段）

> 最后更新: 2026-05-13
> 目标: 喂给 AI，生成符合 TripleGoods 架构的 Controller 代码

---

## 一、核心规则（必读）

1. 所有 Controller 都是 `public static class`，**没有任何字段/状态**。
2. 每个方法的**第一个参数必须是 `GameContext ctx`**，通过 ctx 访问所有依赖。
3. Controller 不持有任何数据，**只编排逻辑**：读 ctx -> 判断 -> 调 Repository / Domain / Manager / Entity。
4. 查询 Repository 时**必须使用 TryGet 模式**，判断 has == false 时要 return / 报错。
5. Controller 之间不要相互调用形成环，统一以 `ctx` 为中间媒介。

---

## 二、五种 Controller 类型

| 类型 | 举例 | 核心操作 |
|------|------|----------|
| 逻辑 Controller | `InputController`, `GoodController`, `StageController` | 游戏逻辑操作，频繁调用 Domain/Repository |
| 用户数据 Controller | `UserController`, `SaveController` | 操作 UserEntity 的 Component，联动 Panel 刷新 |
| 面板 Controller | `PanelController_Busy`, `PanelController_StageInfo` | Open/Close/Update 三件套 |
| 桥接 Controller | `SettingController`, `AdsController`, `VFXController` | 把 UI 事件翻译成 Manager 调用 |
| 协程 Controller | `StageController.NewStageIE`, `SaveController.TryLoad` | 返回 `IEnumerator`，在 ClientMain/System 层启动 |

---

## 三、基础结构模板

```csharp
using UnityEngine;

namespace NJM.Controllers {

    // XXX 控制器：一句话说明它负责什么
    public static class XxxController {

        // 所有方法第一个参数是 GameContext ctx
        public static void DoSomething(GameContext ctx, int param) {
            // 1. 从 ctx 取依赖
            var entity = ctx.xxxRepository.TryGet(param, out var result);
            if (!entity) {
                Debug.LogError("XxxController.DoSomething: 找不到目标");
                return;
            }

            // 2. 执行逻辑
            result.SomeField = param;

            // 3. 联动（Panel / Manager / Domain）
            PanelController_Xxx.Update(ctx);
        }
    }
}
```

---

## 四、逻辑 Controller

### 4.1 InputController — 输入分发与拖拽处理

职责：消费 InputModule 的输入状态，派发到各业务操作（点击柜子锁、拖拽货物、放置货物、施放技能）。

关键判断：
- UI 遮挡时不响应（EventSystem.IsPointerOverGameObject）。
- isCastingSkill 为 true 时禁止拖拽。
- MouseUp 时若未在拖拽中，执行 Put_Cancel 即可。

```csharp
public static class InputController {

    static Collider2D[] tempHits = new Collider2D[100];

    public static void MouseDown(GameContext ctx, float dt) {
        // UI 遮挡时直接跳过
        if (UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject()) {
            return;
        }

        // 技能施放中禁止点击
        var stage = ctx.stageRepository.GetCurrent();
        if (stage.isCastingSkill) {
            return;
        }

        var mousePos = ctx.inputModule.MouseScreenPosition;
        var cam = ctx.cameraRepository.GetMainCamera();
        int count = Physics2D.OverlapCircleNonAlloc(
            cam.ScreenToWorldPoint(mousePos), 0.1f, tempHits,
            LayerConst.CabinetLock_Mask | LayerConst.Good_Mask
        );

        // 优先检测锁
        for (int i = 0; i < count; i++) {
            var cab = tempHits[i].GetComponentInParent<CabinetEntity>();
            if (tempHits[i].gameObject.layer == LayerConst.CabinetLock_Layer && cab != null) {
                if (cab.fsmComponent.type != CabinetFSMType.Normal) {
                    continue;
                }
                CabinetController.Lock_Click(ctx, cab);
                return;
            }
        }

        // 再检测货物
        for (int i = 0; i < count; i++) {
            var mod = tempHits[i].GetComponent<GoodMod>();
            if (mod == null) {
                continue;
            }

            bool has = ctx.goodRepository.TryGet(mod.belongGood, out var good);
            if (!has) {
                break;
            }

            var desc = good.belongToExhibit;
            bool hasCab = ctx.cabinetRepository.TryGet(desc.belongCabinet, out var cabinet);
            if (hasCab && cabinet.IsAllowDrag()) {
                var inputComp = ctx.gameEntity.inputComponent;
                inputComp.isDraggingGood = true;
                inputComp.dragGoodUniqueID = good.uniqueID;
                good.mod.SR_Order_SetForDrag(100);
            }
            break;
        }
    }

    public static void MouseDrag(GameContext ctx, float dt) {
        var inputComp = ctx.gameEntity.inputComponent;
        if (!inputComp.isDraggingGood) {
            return;
        }

        bool has = ctx.goodRepository.TryGet(inputComp.dragGoodUniqueID, out var good);
        if (!has) {
            inputComp.Reset();
            return;
        }

        var cam = ctx.cameraRepository.GetMainCamera();
        Vector3 worldPos = cam.ScreenToWorldPoint(ctx.inputModule.MouseScreenPosition);
        worldPos.z = -5f;
        good.TF_Pos_Set(worldPos);
    }

    public static void MouseUp(GameContext ctx, float dt) {
        var inputComp = ctx.gameEntity.inputComponent;
        if (!inputComp.isDraggingGood) {
            inputComp.Reset();
            return;
        }

        bool has = ctx.goodRepository.TryGet(inputComp.dragGoodUniqueID, out var good);
        if (!has) {
            inputComp.Reset();
            return;
        }

        // ...放置逻辑（匹配柜子、Put_Succ / PutFailed）
        inputComp.Reset();
    }
}
```

---

### 4.2 GoodController — 货物状态变更

职责：货物被消除、被锤击、变身（BecomeSame 技能），以及每帧 LateTick（BBCoin VFX 跟随）。

```csharp
public static class GoodController {

    public static void BeKill(GameContext ctx, CabinetEntity cab, GoodEntity good) {
        // 播放消除特效
        var config = ctx.assetsModule.GameConfigSO_Get();
        ctx.vfxManager.Play(config.vfx_match3_eliminate, good.transform.position);

        // 柜子卸载槽位
        cab.Good_Eliminate(good.belongToExhibit.depth, good.belongToExhibit.slotIndex);

        // Domain 回收（Remove -> Clear -> Return）
        GoodDomain.Unspawn(ctx.vfxManager, ctx.goodRepository, ctx.goodPool, good);
    }

    public static void Become(GameContext ctx, GoodEntity fromGood, TypeID toTypeID) {
        bool has = ctx.assetsModule.Good_TryGet(toTypeID, out GoodSO toSO);
        if (!has) {
            Debug.LogError($"GoodController.Become: GoodSO 不存在 {toTypeID}");
            return;
        }

        bool hasCab = ctx.cabinetRepository.TryGet(fromGood.belongToExhibit.belongCabinet, out var cab);
        if (!hasCab) {
            Debug.LogError("GoodController.Become: CabinetEntity 不存在");
            return;
        }

        // 更新柜子槽位信息
        bool hasSlot = cab.Good_TryGet(fromGood.belongToExhibit.depth, fromGood.belongToExhibit.slotIndex, out var slot);
        if (!hasSlot) {
            Debug.LogError("GoodController.Become: 槽位不存在");
            return;
        }

        slot.goodTypeID = toTypeID;
        cab.Good_Update(fromGood.belongToExhibit.depth, fromGood.belongToExhibit.slotIndex, slot);

        // 更新实体外观
        fromGood.typeID = toTypeID;
        fromGood.type = toSO.goodType;
        fromGood.Spr_Set(toSO.spr);
        fromGood.Anim_Become();
    }
}
```

---

### 4.3 StageController — 关卡生命周期（协程型）

职责：新建关卡（含加载 SO、生成 Cabinet 和 Good）、倒计时。返回 `IEnumerator`，由 GameSystem 启动。

```csharp
public static class StageController {

    public static IEnumerator NewStageIE(GameContext ctx, int level, Action callback) {
        PanelController_Busy.Open(ctx);

        // 加载关卡配置
        StageSO so = null;
        yield return ctx.assetsModule.Stage_LoadIE(level, (_so) => {
            so = _so;
        });

        if (so == null) {
            Debug.LogError($"StageController: StageSO 为 null，level={level}");
            PanelController_Busy.Close(ctx);
            yield break;
        }

        // 打乱货物（重复游玩时）
        if (ctx.gameEntity.StageTimes_TryGet(level, out int times)) {
            so.RandomPlaceGoods();
        } else {
            ctx.gameEntity.StageTimes_Add(level);
        }

        // 生成 Stage 实体
        var stage = StageDomain.NewStage(ctx.stageRepository, ctx.assetsModule, so);
        ctx.stageRepository.SetCurrent(stage);

        // 生成柜子和货物
        foreach (var spawner in so.cabinetSpawners) {
            var cabinet = CabinetDomain.Spawn(
                ctx.cabinetRepository, ctx.assetsModule, ctx.cabinetPool,
                ctx.idService, ctx.canvas_World, spawner, 1
            );
            CabinetController_FSM.Normal_Enter(ctx, cabinet);

            for (int depth = 0; depth < spawner.exhibitTMs.Count; depth++) {
                var exhibitTM = spawner.exhibitTMs[depth];
                var line = cabinet.Good_GetLineFromPool();
                for (int slotIndex = 0; slotIndex < exhibitTM.good.Length; slotIndex++) {
                    var goodSO = exhibitTM.good[slotIndex];
                    if (goodSO == null) {
                        line.Slot_SetEmpty(slotIndex);
                        continue;
                    }
                    var good = GoodDomain.Spawn(
                        ctx.goodRepository, ctx.goodPool, ctx.assetsModule,
                        ctx.idService, goodSO.typeID
                    );
                    good.Parent_Set(cabinet.transform);
                    good.belongToExhibit = new ExhibitPosDescription(cabinet.uniqueSignature, depth, slotIndex, good.uniqueID, good.typeID);
                    good.Depth_Set(depth);
                    good.TF_Pos_Set(cabinet.GetExhibitPosition(slotIndex));
                    line.SetSlot(slotIndex, new CabinetSlotST(true, good.uniqueID, good.typeID));
                }
                cabinet.Good_Push(line);
            }
        }

        PanelController_Busy.Close(ctx);
        callback?.Invoke();
    }
}
```

---

## 五、用户数据 Controller

### 5.1 UserController — 资源加减与通知联动

规律：操作 Component -> 联动 PanelController 刷新 UI -> 联动 QuestController 记录。

```csharp
public static class UserController {

    public static void Coin_Add(GameContext ctx, int amount) {
        // 修改数据
        ctx.userEntity.resourceComponent.Coin_Add(amount);
        // 联动面板（飞行动画 + UI 刷新）
        PanelController_TopResourceInfo.Coin_Trail(ctx, amount);
        // 联动任务记录
        UserQuestController.Record_CoinCollect(ctx, amount);
    }

    public static void Heart_Add(GameContext ctx, int amount) {
        ctx.userEntity.resourceComponent.Heart_Add(amount);
        PanelController_TopResourceInfo.Heart_Trail(ctx, amount);
        PanelController_TopResourceInfo.Resource_Update(ctx);
    }

    public static void Heart_Cost(GameContext ctx) {
        ctx.userEntity.resourceComponent.Heart_Reduce(1);
    }
}
```

### 5.2 SaveController — 序列化（协程型）

```csharp
public static class SaveController {

    public static IEnumerator TryLoad(GameContext ctx) {
        Init_Pre(ctx);                // 预填充 Repository 空槽位

        yield return ctx.fileManager.ReadString(SAVE_FILE_NAME, (json) => {
            if (!string.IsNullOrEmpty(json)) {
                LoadData(ctx, json);  // 从 JSON 填充所有 Component
            } else {
                NewData(ctx);         // 首次启动，写默认值
            }
        });

        Init_Post(ctx);               // 后处理（初始化随机数等）
    }

    public static void SaveAll(GameContext ctx) {
        if (!ctx.userEntity.isValid) {
            return;
        }
        var save = new SaveModel();
        // 逐字段把 Entity -> SaveModel
        // ctx.fileManager.WriteString(SAVE_FILE_NAME, json);
    }
}
```

---

## 六、面板 Controller（PanelController_Xxx）

### 6.1 通用三件套：Open / Close / Update

```csharp
public static class PanelController_Xxx {

    public static void Open(GameContext ctx) {
        // 先查缓存
        bool has = ctx.panelRepository.TryGet<Panel_Xxx>(PanelType.Xxx, out var panel);
        if (!has) {
            // 未加载则实例化
            ctx.assetsModule.Panel_TryGet(PanelType.Xxx, out var prefab);
            if (prefab == null) {
                Debug.LogError("Panel 预制体缺失");
                return;
            }
            var go = GameObject.Instantiate(prefab);
            panel = go.GetComponent<Panel_Xxx>();
            panel.Ctor();
            ctx.panelRepository.Set(PanelType.Xxx, panel);
        }
        panel.Show();
    }

    public static void Close(GameContext ctx) {
        bool has = ctx.panelRepository.TryGet<Panel_Xxx>(PanelType.Xxx, out var panel);
        if (has) {
            panel.Hide();
        }
    }

    public static void Update(GameContext ctx) {
        bool has = ctx.panelRepository.TryGet<Panel_Xxx>(PanelType.Xxx, out var panel);
        if (!has) {
            return;
        }
        // 刷新 panel 中的 UI 元素
    }
}
```

---

## 七、桥接 Controller

### 7.1 SettingController — 设置桥接到 Manager

```csharp
public static class SettingController {

    public static void BGM_Set(GameContext ctx, bool isOn) {
        ctx.userEntity.settingComponent.bgm_isOn = isOn;       // 持久化状态
        ctx.audioManager.Volume_On(AudioLayer.BGM, isOn);      // 通知 Manager
    }

    public static void SFX_Set(GameContext ctx, bool isOn) {
        ctx.userEntity.settingComponent.sfx_isOn = isOn;
        ctx.audioManager.Volume_On(AudioLayer.SFX, isOn);
    }

    public static void Vibrate_Set(GameContext ctx, bool isOn) {
        ctx.userEntity.settingComponent.vibrate_isOn = isOn;
        ctx.vibrateManager.SetOn(isOn);
    }
}
```

### 7.2 AdsController — 广告播放包一层 UI 逻辑

```csharp
public static class AdsController {

    public static void Play(GameContext ctx, TypeID typeID, Action onCompleted, Action onFailed) {
        PanelController_Busy.Open(ctx);                          // 遮罩防误点
        ctx.adsManager.Reward_Play(typeID, () => {
            PanelController_Busy.Close(ctx);
            UserQuestController.Record_AdWatch(ctx);             // 任务记录
            onCompleted?.Invoke();
        }, (failType) => {
            PanelController_Busy.Close(ctx);
            if (failType == AdsFailedType.NoAds) {
                PanelController_Alert.Show_NoAds(ctx);           // 弹提示
            }
            onFailed?.Invoke();
        });
    }
}
```

---

## 八、喂给 AI 的提示模板

```text
在 TripleGoods(HybridCLR) 项目中实现一个新的 Controller，规则如下：

1) Controller 是 public static class，不允许有任何字段。
2) 所有方法第一个参数是 GameContext ctx，通过 ctx 访问 Repository / Manager / Entity / Domain。
3) Repository 查询必须用 TryGet，查不到时 return 或 LogError。
4) 逻辑 Controller 操作数据后，必须同步调用对应 PanelController.Update 刷新 UI。
5) 面板 Controller 遵循：Open（TryGet -> 缺失则实例化 -> Show）、Close（TryGet -> Hide）、Update（TryGet -> 刷新字段）。
6) 协程型操作返回 IEnumerator，由 System 层用 CoroutineHelper.StartCoroutine 启动。
7) 所有 if/else/for 都使用大括号，不使用三元表达式，关键判断加中文注释。
8) 命名空间：NJM.Controllers，文件放在 Controllers/ 目录。
```

---

## 九、落地检查清单

- Controller 类是否没有任何字段。
- 所有方法是否以 `GameContext ctx` 为第一参数。
- Repository 查询是否全部走 `TryGet` + `if (!has) return`。
- 数据变更后是否同步调用了对应 PanelController 刷新。
- 协程型操作是否返回 IEnumerator，而非在内部 StartCoroutine。
- 面板 Controller 是否具备 Open/Close/Update 三件套。
