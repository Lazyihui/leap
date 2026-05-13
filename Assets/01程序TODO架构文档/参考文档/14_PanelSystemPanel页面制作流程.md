# Panel 制作流程文档

> 命名空间: `NJM`  
> 每个 Panel 由三部分组成：**Panel 脚本**、**PanelController 静态类**、**PanelType 枚举值**  
> Panel 预制体通过 **Addressables** 按需加载，由 `PanelManifestSO` 维护映射关系

---

## 一、制作步骤总览

```
1. 在 PanelType 枚举中新增枚举值
2. 编写 Panel_Xxx.cs（继承 Panel_Base）
3. 编写 PanelController_Xxx.cs（静态类）
4. 制作 Unity Prefab，挂载 Panel_Xxx 组件
5. 将 Prefab 添加到 Addressables（Label: Panel）
6. 在 PanelManifestSO 中执行 Bake，刷新映射
```

---

## 二、PanelType 枚举

路径: `Src_Runtime/HotReload/Common/Enums/PanelType.cs`

```csharp
public enum PanelType {
    Home            = 600,
    Nav             = 1300,
    Win             = 200,
    Lose            = 1000,
    Pause           = 800,
    Purchase        = 900,
    BBShop          = 1400,
    BBAcquire       = 1410,
    BBSell          = 1420,
    TopResourceInfo = 1500,
    Busy            = 1600,
    ConfirmPopup    = 1700,
    Quest           = 1800,
    // ... 等
}
```

**新增 Panel 时**：在此枚举添加一个唯一的整数值。

---

## 三、Panel_Xxx.cs 结构

继承 `Panel_Base`，`Panel_Base` 是 MonoBehaviour，只提供：
- `PanelType PanelType` 抽象属性（必须 override）
- `Base_BindCamera()` — 绑定主相机到 Canvas，设置 SortingLayer

```csharp
public class Panel_Xxx : Panel_Base {

    // 必须：声明本面板的类型
    public override PanelType PanelType => PanelType.Xxx;

    // 事件回调（由 PanelController 在 Binding 中赋值）
    public Action OnSomeHandle;
    public Action<TypeID> OnSomeDataHandle;

    // SerializeField：UI 控件引用
    [SerializeField] Button btn_confirm;
    [SerializeField] TextMeshProUGUI txt_title;

    // Ctor：面板初始化，由 PanelController 在第一次 Open 时调用一次
    public void Ctor(/* 需要的依赖，如 L10NManager */) {
        this.Base_BindCamera();  // 必须调用

        btn_confirm.onClick.AddListener(() => {
            OnSomeHandle?.Invoke();
        });
    }

    // Show / Hide：控制显隐
    public void Show() {
        gameObject.SetActive(true);
    }

    public void Hide() {
        gameObject.SetActive(false);
    }

    // TearDown：销毁面板时调用（不是每个面板都需要）
    public void TearDown() {
        GameObject.Destroy(gameObject);
    }

    // 数据刷新方法（按需）
    public void Refresh(/* 数据参数 */) {
        txt_title.text = "...";
    }
}
```

**约定：**
- `Ctor()` 只调用一次（首次实例化时）；后续 Open 直接复用实例。
- `Show/Hide` 用 `gameObject.SetActive`。
- 按钮事件只在 `Ctor()` 中绑定，不在 `Show()` 里重复绑定。
- 不要在 Panel 内写业务逻辑，只暴露 `Action` 回调给外部。

---

## 四、PanelController_Xxx.cs 结构

静态类，负责加载、实例化、事件绑定、数据填充。

```csharp
public static class PanelController_Xxx {

    // Open：加载预制体 → 首次实例化 → Binding → Show → 填充数据
    public static IEnumerator OpenIE(GameContext ctx) {
        // 1. 异步加载预制体（已缓存则直接返回）
        GameObject prefab = null;
        yield return ctx.assetsModule.Panel_LoadIE(PanelType.Xxx, (_prefab) => {
            prefab = _prefab;
        });
        if (prefab == null) {
            yield break;
        }

        // 2. 取出已有实例，若无则实例化
        var panel = ctx.panelRepository.Get<Panel_Xxx>(PanelType.Xxx);
        if (panel == null) {
            panel = GameObject.Instantiate(prefab).GetComponent<Panel_Xxx>();
            panel.Ctor(/* 注入依赖 */);
            Binding(ctx, panel);                          // 3. 绑定事件
            ctx.panelRepository.Set(PanelType.Xxx, panel); // 4. 注册到 Repository
        }

        // 5. 显示并填充数据
        panel.Show();
        panel.Refresh(/* 传入数据 */);
    }

    // Close：隐藏或销毁面板
    public static void Close(GameContext ctx) {
        bool has = ctx.panelRepository.TryGet<Panel_Xxx>(PanelType.Xxx, out var panel);
        if (has) {
            panel.TearDown();
            ctx.panelRepository.Remove(PanelType.Xxx);
        }
    }

    // Binding：将 Panel 暴露的 Action 接入业务逻辑
    static void Binding(GameContext ctx, Panel_Xxx panel) {
        panel.OnSomeHandle = () => {
            // 触发对应 System 或 Controller 的方法
            ctx.events_Xxx.OnSomeHandle?.Invoke();
        };
    }
}
```

---

## 五、AssetsModule 中的加载机制

`Panel_LoadIE` 会查询 `PanelManifestSO`，通过 Addressables AA名称异步加载预制体，首次加载后缓存在内存中（不重复加载）。

```csharp
// AssetsModule 内部（已有，无需修改）
public IEnumerator Panel_LoadIE(PanelType panelType, Action<GameObject> callback) {
    // 已缓存 → 直接回调
    // 未缓存 → PanelManifestSO.TryGet(panelType) 取 aaName
    //         → Addressables.LoadAssetAsync<GameObject>(aaName)
    //         → 缓存并回调
}
```

预加载（不实例化）：在 `ClientMain.InitIE()` 中可提前调用 `Panel_LoadIE` 预热常用面板（如 Busy、ConfirmPopup）。

---

## 六、PanelManifestSO

路径: `Res_Runtime/FileConfig/So_PanelManifest.asset`

维护 `PanelType → AA名称` 的映射。  
**新增面板后**：打开该 SO，点击 **Bake** 按钮，会自动扫描所有带 `Panel_Base` 组件的预制体并刷新映射。

---

## 七、PanelRepository

运行时维护 `PanelType → Panel_Base` 实例字典。常用 API：

```csharp
ctx.panelRepository.Set(PanelType.Xxx, panel);           // 注册
ctx.panelRepository.Get<Panel_Xxx>(PanelType.Xxx);       // 获取（不存在返回 null）
ctx.panelRepository.TryGet<Panel_Xxx>(PanelType.Xxx, out var panel); // 安全获取
ctx.panelRepository.Remove(PanelType.Xxx);               // 注销
```

---

## 八、完整文件清单（新增一个 Panel）

| 文件 | 操作 |
|------|------|
| `PanelType.cs` | 添加枚举值 |
| `Panels/Xxx/Panel_Xxx.cs` | 新建面板脚本 |
| `Systems_Xxx/PanelController_Xxx.cs` 或 `Controllers/PanelController_Xxx.cs` | 新建控制器 |
| Unity Prefab（`Res_Runtime/UI_Panels/`） | 制作并挂载脚本，加入 Addressables |
| `So_PanelManifest.asset` | 点击 Bake 刷新 |
| `ClientMain.cs` 或对应 System | 调用 `PanelController_Xxx.OpenIE()` |

---

## 九、关键约定

1. **面板不持有业务状态**，只通过 `Action` 回调向外通知事件。
2. **实例复用**：`Open` 时判断 Repository 是否已有实例，有则直接 Show，无则 Instantiate。
3. **TearDown vs Hide**：长期不用的面板调 `TearDown`（销毁 + Remove Repository）；频繁开关的面板只 `Hide`。
4. **Ctor 只调一次**：事件绑定、`Base_BindCamera` 等初始化逻辑放 `Ctor`，不放 `Show`。
5. **数据填充在 Open 中**：每次 Open 时调 `Refresh` 或直接赋值刷新显示数据，不在 Ctor 里填数据。
