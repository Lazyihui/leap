# Enum 创建规范

## 规则

1. **一个 enum 一个 .cs 文件**，文件名与 enum 名完全一致
2. **WJ.Common 层 enum**（无游戏依赖）→ 放 `Src_Runtime/Common/`
3. **WJ.Game 层 enum**（游戏逻辑相关）→ 放 `Src_Runtime/Game/`
4. **命名空间**统一使用 `namespace WJ`
5. **每个枚举值必须加中文注释**

---

## 归属判断

| enum | 所属层 | 路径 |
|------|--------|------|
| `PlatformType` | WJ.Common | `Src_Runtime/Common/PlatformType.cs` |
| `PlayerState` | WJ.Game | `Src_Runtime/Game/PlayerState.cs` |
| `ObstacleType` | WJ.Game | `Src_Runtime/Game/ObstacleType.cs` |
| `PanelType` | WJ.Game | `Src_Runtime/Game/PanelType.cs` |
| `WallSide` | WJ.Game | `Src_Runtime/Game/WallSide.cs` |
| `GamePhase` | WJ.Game | `Src_Runtime/Game/GamePhase.cs` |

---

## 文件模板

```csharp
namespace WJ {

    // 一句话说明这个枚举的用途
    public enum XxxType {
        ValueA, // 中文注释
        ValueB, // 中文注释
    }
}
```

---

## 新增 enum 步骤

1. 判断归属层（Common 还是 Game）
2. 在对应目录新建 `XxxType.cs`
3. 写枚举，每个值加中文注释
4. 在 TODO.md 对应条目打 `[x]`
5. git commit
