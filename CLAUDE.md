# CLAUDE.md — WallJumper 项目 AI 指令文件

> 每次在本项目中开始对话，必须先读取 `Assets/01程序TODO架构文档/02_架构文档.md` 获取项目完整上下文，避免重复探索代码结构浪费 Token。

---

## ⚠️ Token 节制（强制 · 最高优先级）

### 0.1 工具调用纪律
- **禁止**用 `Read` 整文件，能用 `Grep` 精确定位就用 `Grep`
- **禁止**对同一文件在一次对话中重复读取
- **禁止**为"再确认一下"做无意义的二次工具调用
- **禁止**没事就跑 `tsc`：只在改完一组相关文件后运行 1 次
- **禁止**没事就跑 `git status`：commit 前一次足够
- **禁止**主动启动子 Agent（Explore / general-purpose 等），除非用户明确要求

### 0.2 回答长度纪律
- **回复尽量短**，能 2 句说清就别写 5 段
- **禁止**大段重复架构文档原文
- **禁止**改完代码后写"预期效果 / 可能踩的坑"这种预测式长篇，**用户报错再说**

### 0.3 每次都要总结
- **每次回答结尾必须总结**，总结内容包括：告诉我做了什么内容

---

## 权限与自主操作

用户已授权 **完全自主操作**，无需询问确认：

- 直接读写任何文件
- 直接执行 git 命令（add / commit / push）
- 直接运行 tsc 类型检查
- 不需要在操作前请示用户

---

## TODO 工作流（必须严格遵守）

### 每完成一条 TODO 后的步骤：

1. **写代码** — 完成 `Assets/01程序TODO架构文档/TODO.md` 中对应的 `[ ]` 条目
2. **更新 TODO** — 把对应条目从 `[ ]` 改为 `[x]`
3. **git 提交** — 立刻提交，commit message 格式：
   ```
   <type>(phase<N>.<M>): <描述>

   Co-Authored-By: Claude Sonnet 4.6 <noreply@anthropic.com>
   ```
   type 取值：`feat` / `fix` / `chore` / `refactor`
   示例：`feat(phase1.1): 添加 Common/Const.cs 常量定义`

### 批量 TODO（同一小节的多个子条目）：
- 同一个 `###` 小节内的所有 `[ ]` 全部完成后，做一次 git 提交
- 不需要每个子条目单独提交
- 提交信息以小节标题为准，例如：`feat(phase1.1): Common 公共定义完成`

---

## 一、项目说明

- **游戏名**：WallJumper（爬墙跳跃）
- **类型**：极简竖屏平台跳跃微信小游戏
- **命名空间**：`WJ`
- **平台**：微信小游戏（竖屏）
- **引擎**：Unity 2D 正交
- **主要 Assembly**：`WJ.Common`（公共定义）→ `WJ.Game`（游戏逻辑）← `WJ.Editor`（编辑器工具）

---

## 二、目录结构

```
Assets/
├── 01程序TODO架构文档/         # 项目文档（架构文档、TODO、策划）
├── Plugins/                    # 第三方插件（TextMesh Pro）
├── Res_Runtime/                # 运行时资源（Addressables 管理）
│   ├── Scene_Game.unity        # 主场景
│   ├── Prefabs/                # 预制体
│   │   ├── Player/             # 玩家角色
│   │   ├── Platform/           # 平台（实心/单向/弹跳/消失）
│   │   ├── Obstacle/           # 障碍物（尖刺/移动/飞行）
│   │   └── Lava/               # 岩浆
│   ├── UI_Panels/              # UI 面板预制体
│   ├── Sprites/                # 精灵图
│   ├── Audio/                  # 音频资源
│   └── Config/                 # ScriptableObject 配置表
├── Src_Runtime/                # 运行时代码
│   ├── Common/                 # WJ.Common（枚举、接口、数据结构、工具类）
│   └── Game/                   # WJ.Game（全部游戏逻辑）← 核心
└── Src_Editor/                 # 编辑器工具（WJ.Editor）
```

---

## 三、程序集划分

| 程序集 | 路径 | 职责 |
|--------|------|------|
| **WJ.Common** | `Src_Runtime/Common/` | 枚举、接口、数据结构、工具类 |
| **WJ.Game** | `Src_Runtime/Game/` | 全部游戏逻辑、UI、实体、系统、管理器 |
| **WJ.Editor** | `Src_Editor/` | 关卡编辑器、数值配置工具 |

**依赖关系：**
```
WJ.Game   → WJ.Common
WJ.Editor → WJ.Game + WJ.Common
```

---

## 四、架构规则（必须遵守）

1. **底层不能调用高层，底层不能依赖高层**
2. **System 是无状态静态类**，通过 `GameContext ctx` 参数传递依赖
3. **Entity 是纯数据对象**，由多个 Component 组合，不含业务逻辑
4. **Module / Manager 不含业务逻辑**，只封装技术能力
5. **Panel 由各 PanelController 管理**，通过 Addressables 加载实例
6. **关卡配置用 LevelConfigSO**（ScriptableObject），禁止硬编码数值

---

## 五、分层总览

```
┌──────────────────────────────────────────────────┐
│                    ClientMain                     │  ← MonoBehaviour 主循环
│           (Start / Update / BindingEvents)        │
├──────────────────────────────────────────────────┤
│                    Systems                        │  ← 业务系统（无状态静态类）
│  GameSystem / HomeSystem / WinSystem / LoseSystem │
│  ReviveSystem / PauseSystem / LevelSelectSystem   │
├──────────────────────────────────────────────────┤
│                   Controllers                     │  ← 控制器（逻辑操作）
│  PlayerController / LavaController               │
│  LevelController / InputController               │
│  SaveController / CameraController               │
│  PanelController_XXX（各面板控制器）              │
├──────────────────────────────────────────────────┤
│                    Domains                        │  ← 实体生命周期管理
│         PlatformDomain / ObstacleDomain          │
├──────────────────────────────────────────────────┤
│  Entities / Repository / Pool                    │  ← 数据层
├──────────────────────────────────────────────────┤
│  Modules (Input) / Managers (Audio/VFX/Ads/...)  │  ← 基础设施
└──────────────────────────────────────────────────┘
```

## 六、代码风格约定（强制）

### 6.1 控制语句必须加大括号
```csharp
// 正确
if (condition) {
    return true;
}

// 错误（禁止）
if (condition) return true;
```

### 6.2 禁止三元表达式赋值布尔值
```csharp
// 正确
if (piece.isAlive) {
    btn.interactable = true;  // piece 存活，按钮可点击
} else {
    btn.interactable = false; // piece 已消除，按钮不可点击
}

// 错误（禁止）
btn.interactable = piece.isAlive;
```

### 6.3 Lambda 必须使用块形式
```csharp
// 正确
panel.OnHandle = () => {
    DoSomething();
};

// 错误（禁止）
panel.OnHandle = () => DoSomething();
```

### 6.4 禁止三元表达式赋非布尔值
```csharp
// 正确
int count;
if (levelSO != null) {
    count = levelSO.pieces.Length; // 有配置，取关卡棋子数
} else {
    count = 0; // 无配置，默认0
}

// 错误（禁止）
int count = levelSO != null ? levelSO.pieces.Length : 0;
```

### 6.5 禁止隐式依赖判断
```csharp
// 正确
public bool CanFire(PieceEntity piece) {
    return !HasBlockingPiece(piece); // 语义明确
}

// 错误（禁止）：用查找结果 null 隐式表达业务判断
public bool CanFire(PieceEntity piece) {
    return GetBlocker(piece) == null;
}
```

### 6.6 注释使用中文

### 6.7 字段初始化必须放在构造函数中，禁止内联初始化
```csharp
// 正确
public class PanelRepository {
    Dictionary<Type, MonoBehaviour> _panels;

    public PanelRepository() {
        _panels = new Dictionary<Type, MonoBehaviour>(); // 在构造函数里初始化
    }
}

// 错误（禁止）
public class PanelRepository {
    Dictionary<Type, MonoBehaviour> _panels = new Dictionary<Type, MonoBehaviour>();
}
```

### 6.8 Enum 规范：一个 enum 一个文件，每个枚举值必须加中文注释
```csharp
// 正确：PanelType.cs
public enum PanelType {
    Home,    // 主页面板
    Win,     // 胜利结算面板
}

// 错误（禁止）：把 enum 塞进其他类文件里
```


## 七、命名规范速查

| 类型 | 规则 | 示例 |
|------|------|------|
| System（静态类） | `XxxSystem` | `GameSystem`, `LoseSystem` |
| System 事件 | `XxxSystemEvents` | `GameSystemEvents` |
| System 状态 | `XxxSystemState` | `GameSystemState` |
| Controller（静态类） | `XxxController` | `PlayerController`, `LavaController` |
| 面板 Controller | `PanelController_Xxx` | `PanelController_Lose` |
| Domain（静态类） | `XxxDomain` | `PlatformDomain`, `ObstacleDomain` |
| Entity | `XxxEntity` | `PlayerEntity`, `LavaEntity` |
| Repository | `XxxRepository` | `PlatformRepository` |
| Pool | `XxxPool` | `PlatformPool`, `ObstaclePool` |
| Manager | `XxxManager` | `AudioManager`, `VFXManager` |
| Module | `XxxModule` | `InputModule` |
| SO 配置（代码类名） | `XxxSO` | `LevelConfigSO`, `GameConfigSO` |
| Component | `XxxComponent` | `UserProgressComponent` |
| 资源文件（SO） | `So_大类_名称` | `So_Level_1-1_Tutorial` |
| 精灵 | `Spr_实体_描述` | `Spr_Platform_Solid`, `Spr_Player_Idle` |
| 音效 | `Sfx_描述` | `Sfx_Player_Jump` |
| BGM | `Bgm_描述` | `Bgm_Chapter1` |
| 特效 | `Vfx_描述` | `Vfx_Player_Death` |

---

## 八、面板列表

| 面板 | 所属 System | 说明 |
|------|-------------|------|
| `Panel_MainMenu` | HomeSystem | 主菜单（开始/关卡选择/设置） |
| `Panel_HUD` | GameSystem | 游戏内 HUD（当前高度/历史最高） |
| `Panel_Lose` | LoseSystem | 死亡面板（分数/复活/重试/返回） |
| `Panel_Win` | WinSystem | 通关面板（分数/下一关/返回） |
| `Panel_Pause` | PauseSystem | 暂停菜单 |
| `Panel_LevelSelect` | LevelSelectSystem | 章节/关卡选择 |
| `Panel_Settings` | HomeSystem | 设置（BGM/音效/振动） |
| `Panel_Busy` | — | 全屏加载遮罩 |

---

## 九、管理器体系

| Manager | 职责 |
|---------|------|
| `AudioManager` | BGM 播放/淡入淡出、音效播放、岩浆临近渐强 |
| `VFXManager` | 跳跃/贴墙/死亡/通关粒子特效生命周期管理 |
| `AdsManager` | 激励广告调用（微信小游戏 API / 编辑器 Mock） |
| `VibrateManager` | 跳跃/死亡震动反馈（微信小游戏 API） |

---

## 十、平台宏定义

| 宏 | 说明 |
|----|------|
| `UNITY_WXGAME` | 微信小游戏平台 |
| `UNITY_EDITOR` | Unity 编辑器环境 |
| `WJ_TEST` | 测试环境（Mock 广告、跳过启动流程）|

---

## 十一、第三方依赖

| 依赖 | 用途 |
|------|------|
| **Addressables** | 资源寻址与远端加载 |
| **TextMesh Pro** | 高质量文本渲染 |
| **Unity Input System** | 新版输入系统 |
| **DOTween** | UI 动画缓动 |
| **WX-WASM-SDK-V2** | 微信小游戏 SDK |
