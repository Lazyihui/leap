# WallJumper TODO 开发清单

> 按依赖顺序从底层到上层，每完成一条立刻打 [x] 并提交 git。

---

## Phase 1 — WJ.Common（公共基础层）

### 1.1 程序集 & 目录结构
- [ ] 创建 `Src_Runtime/Common/WJ.Common.asmdef`
- [ ] 创建 `Src_Runtime/Game/WJ.Game.asmdef`（依赖 WJ.Common + InputSystem + TextMeshPro）
- [ ] 创建 `Src_Editor/WJ.Editor.asmdef`（依赖 WJ.Game + WJ.Common，defineConstraints: UNITY_EDITOR）

### 1.2 常量 & 枚举
- [ ] `Common/DefineConst.cs` — 平台宏常量字符串（UNITY_WXGAME / WJ_TEST）
- [ ] `Common/Enums.cs` — WJ.Common 层枚举：`PlatformType`（Solid / OneWay / Bouncy / Fade）

### 1.3 工具类
- [ ] `Common/CLog.cs` — 带前缀的 Debug.Log 封装，支持 WJ_TEST 宏开关
- [ ] `Common/TimeHelper.cs` — 帧时间/协程等常用时间工具
- [ ] `Common/StringHelper.cs` — 字符串格式化工具（分数/高度显示）

---

## Phase 2 — WJ.Game 枚举 & 常量

### 2.1 游戏枚举（全部放 `Game/Common/Enums.cs`）
- [ ] `PlayerState`（Walking / Airborne / WallSlide / Dead）
- [ ] `ObstacleType`（Spike / Moving / Flying）
- [ ] `PanelType`（MainMenu / HUD / Lose / Win / Pause / LevelSelect / Settings / Busy）
- [ ] `WallSide`（Left / Right）
- [ ] `GamePhase`（Home / Playing / Paused / Lose / Win）

---

## Phase 3 — Entity & Component（数据层）

### 3.1 玩家实体
- [ ] `Entities/PlayerEntity.cs` — MonoBehaviour，字段：`state`、`velocity`、`isOnGround`、`wallSide`、`isInvincible`、`worldY`

### 3.2 岩浆实体
- [ ] `Entities/LavaEntity.cs` — MonoBehaviour，字段：`speed`、`worldY`

### 3.3 平台实体
- [ ] `Entities/PlatformEntity.cs` — MonoBehaviour，字段：`platformType`、`side`（WallSide）、`worldY`

### 3.4 障碍物实体
- [ ] `Entities/ObstacleEntity.cs` — MonoBehaviour，字段：`obstacleType`、`ownerPlatform`（PlatformEntity 引用）

### 3.5 用户实体
- [ ] `Entities/UserProgressComponent.cs` — 字段：`unlockedChapter`、`unlockedLevel`
- [ ] `Entities/UserScoreComponent.cs` — 字段：`bestScoreGlobal`、`bestScores`（Dictionary<string,int>）
- [ ] `Entities/UserSettingComponent.cs` — 字段：`bgmOn`、`sfxOn`、`vibrateOn`
- [ ] `Entities/UserReviveComponent.cs` — 字段：`hasRevived`
- [ ] `Entities/UserEntity.cs` — 聚合上述 4 个 Component

### 3.6 游戏状态实体
- [ ] `Entities/GameSystemState.cs` — 字段：`isPlaying`、`isPaused`、`phase`（GamePhase）、`currentHeight`、`hasRevived`
- [ ] `Entities/GameEntity.cs` — 聚合 GameSystemState，持有当前章节/关卡编号

---

## Phase 4 — ScriptableObject 配置

### 4.1 数值配置
- [ ] `Entities/GameConfigSO.cs` — 所有可调数值（walkSpeed / jumpVelocity / gravity / wallSlideSpeed / wallJumpHorizontalSpeed / wallTriggerDistance / platformSpacingY / lavaBaseSpeed / reviveInvincibleDuration / deathPauseDuration / cameraDeathBelowOffset）

### 4.2 关卡配置
- [ ] `Entities/PlatformRuleSO.cs` — 字段：`platformType`、`spawnWeight`、`minY`、`maxY`、`canHaveObstacle`
- [ ] `Entities/ObstacleRuleSO.cs` — 字段：`obstacleType`、`spawnWeight`
- [ ] `Entities/LevelConfigSO.cs` — 字段：`chapter`、`levelIndex`、`platformRules[]`、`obstacleRules[]`、`lavaSpeedMultiplier`、`totalPlatformCount`

### 4.3 创建资源文件（Unity 编辑器内手动创建 So_* 资产，此处打勾代表 SO 类代码完成）
- [ ] `GameConfigSO` 代码完成，可在 `Res_Runtime/Config/` 创建资产
- [ ] `LevelConfigSO` 代码完成，可在 `Res_Runtime/Config/` 创建关卡资产

---

## Phase 5 — Pool & Repository & Domain

### 5.1 平台
- [ ] `Entities/PlatformPool.cs` — 基于 Queue 的对象池，持有 4 种类型预制体
- [ ] `Entities/PlatformRepository.cs` — 运行时平台列表管理（Add / Remove / GetAll / GetHighest）
- [ ] `Domains/PlatformDomain.cs` — `Spawn(type, side, worldY)` / `Unspawn(entity)`

### 5.2 障碍物
- [ ] `Entities/ObstaclePool.cs` — 障碍物对象池
- [ ] `Entities/ObstacleRepository.cs` — 运行时障碍物列表管理
- [ ] `Domains/ObstacleDomain.cs` — `Spawn(type, platform)` / `Unspawn(entity)`

---

## Phase 6 — Manager & Module（基础设施）

### 6.1 输入
- [ ] `Modules_Input/InputModule.cs` — MonoBehaviour，封装 `IsTouchDown`、`IsTouchHeld`、`TouchPosition`

### 6.2 音频
- [ ] `Manager_Audio/AudioManager.cs` — BGM 播放/淡入淡出、音效播放、岩浆临近渐强（`Tick` 接口）

### 6.3 特效
- [ ] `Manager_VFX/VFXManager.cs` — 粒子特效生命周期管理（跳跃/贴墙/死亡/通关），`Tick` 接口

### 6.4 广告
- [ ] `Manager_Ads/AdsManager.cs` — `ShowRewardedAd(onComplete, onFail)` 接口，`#if UNITY_WXGAME` 真实调用，否则 Mock 延迟后直接回调 `onComplete`

### 6.5 震动
- [ ] `Manager_Vibrate/VibrateManager.cs` — `VibrateShort()` / `VibrateLong()`，`#if UNITY_WXGAME` 调用微信 SDK，否则空实现

---

## Phase 7 — Controller 层

### 7.1 输入控制器
- [ ] `Controllers/InputController.cs` — 静态类，`Tick(ctx)` 消费 InputModule 状态 → 触发 `events_Game.OnJumpHandle`

### 7.2 玩家控制器
- [ ] `Controllers/PlayerController.cs` — 静态类，状态机主体：
  - [ ] `Tick(ctx, dt)` — 重力/移动/贴墙检测/落地检测
  - [ ] `HandleJump(ctx)` — 根据当前状态处理跳跃
  - [ ] `SetInvincible(ctx, duration)` — 设置无敌时长
  - [ ] `ResetToPosition(ctx, pos)` — 复活后重置位置

### 7.3 岩浆控制器
- [ ] `Controllers/LavaController.cs` — 静态类：
  - [ ] `Tick(ctx, dt)` — 岩浆上升逻辑
  - [ ] `ResetBelowScreen(ctx)` — 复活后下移到屏幕外

### 7.4 摄像机控制器
- [ ] `Controllers/CameraController.cs` — 静态类，`Tick(ctx, dt)` Y 轴只升不降 Lerp 追随

### 7.5 关卡控制器
- [ ] `Controllers/LevelController.cs` — 静态类：
  - [ ] `NewLevelIE(ctx, config)` 协程 — 清理 → 重置实体 → 生成初始平台/障碍物
  - [ ] `Tick(ctx)` — 动态生成新平台/回收旧平台
  - [ ] `ClearLevel(ctx)` — 回收所有平台和障碍物

### 7.6 存档控制器
- [ ] `Controllers/SaveController.cs` — 静态类，`Load(ctx)` / `Save(ctx)`，PlayerPrefs JSON 序列化

---

## Phase 8 — SystemEvents & SystemState（纯数据）

- [ ] `Systems_Game/GameSystemEvents.cs` — `OnJumpHandle`、`OnLoseHandle`、`OnWinHandle`、`OnPauseHandle`
- [ ] `Systems_Home/HomeSystemEvents.cs` — `OnStartHandle`、`OnLevelSelectHandle`
- [ ] `Systems_Lose/LoseSystemEvents.cs` — `OnRetryHandle`、`OnReviveHandle`、`OnHomeHandle`
- [ ] `Systems_Win/WinSystemEvents.cs` — `OnNextLevelHandle`、`OnHomeHandle`
- [ ] `Systems_Pause/PauseSystemEvents.cs` — `OnResumeHandle`、`OnExitHandle`
- [ ] `Systems_LevelSelect/LevelSelectSystemEvents.cs` — `OnSelectHandle`

---

## Phase 9 — System 层（业务系统）

- [ ] `Systems_Game/GameSystem.cs` — `NewLevelIE` / `RetryLevel` / `NextLevelIE` / `ExitLevel` / `Resume` / `Pause`
- [ ] `Systems_Home/HomeSystem.cs` — `Open` / `Close`，打开主菜单面板、BGM 控制
- [ ] `Systems_Lose/LoseSystem.cs` — `OpenCo(ctx)` 协程，死亡停顿 + 打开 Panel_Lose
- [ ] `Systems_Win/WinSystem.cs` — `OpenCo(ctx)` 协程，通关结算 + 打开 Panel_Win
- [ ] `Systems_Pause/PauseSystem.cs` — `Open` / `Close`
- [ ] `Systems_Revive/ReviveSystem.cs` — `TryReviveIE(ctx)` 协程，广告 → 重置 → 复活
- [ ] `Systems_LevelSelect/LevelSelectSystem.cs` — `Open` / `Close`

---

## Phase 10 — GameContext & ClientMain

- [ ] `GameContext.cs` — 纯数据容器，持有所有 Entity / Module / Manager / Controller / Repository / Pool / Events 引用
- [ ] `ClientMain.cs` — MonoBehaviour 主入口：
  - [ ] `Start()` — 创建 GameContext，实例化依赖，调用 `BindingEvents()`，启动 `InitIE()`
  - [ ] `Update()` — 主循环（InputController → PlayerController → LavaController → CameraController → LevelController → CollisionSystem → HUD → Audio → VFX）
  - [ ] `BindingEvents()` — 建立所有事件链路
  - [ ] `InitIE()` 协程 — AudioManager.Init → SaveController.Load → 加载关卡配置 → 打开主菜单

---

## Phase 11 — CollisionSystem & HUDController

- [ ] `Systems_Game/CollisionSystem.cs` — 静态类，`Tick(ctx)` 每帧检测岩浆/镜头底部死亡
- [ ] `Controllers/HUDController.cs` — 静态类，`Tick(ctx)` 刷新 Panel_HUD 上的高度/最高分 UI

---

## Phase 12 — UI Panels

### 12.1 基类
- [ ] `Panels/Panel_Base.cs` — MonoBehaviour，管理 CanvasGroup 显隐，提供 `Show()` / `Hide()`

### 12.2 各面板 MonoBehaviour（绑定 UI 引用）
- [ ] `Panels/Panel_MainMenu.cs`
- [ ] `Panels/Panel_HUD.cs`
- [ ] `Panels/Panel_Lose.cs`
- [ ] `Panels/Panel_Win.cs`
- [ ] `Panels/Panel_Pause.cs`
- [ ] `Panels/Panel_LevelSelect.cs`
- [ ] `Panels/Panel_Settings.cs`
- [ ] `Panels/Panel_Busy.cs`

### 12.3 PanelController（业务逻辑）
- [ ] `Controllers/PanelController_MainMenu.cs`
- [ ] `Controllers/PanelController_HUD.cs`
- [ ] `Controllers/PanelController_Lose.cs`
- [ ] `Controllers/PanelController_Win.cs`
- [ ] `Controllers/PanelController_Pause.cs`
- [ ] `Controllers/PanelController_LevelSelect.cs`
- [ ] `Controllers/PanelController_Settings.cs`

---

## Phase 13 — WJ.Editor 工具

- [ ] `Src_Editor/WJ.Editor.asmdef` — 已在 Phase 1 创建
- [ ] `LevelEditor/LevelEditorWindow.cs` — 关卡配置可视化编辑窗口（EditorWindow）
- [ ] `ConfigEditor/GameConfigEditorWindow.cs` — GameConfigSO 数值编辑工具

---

## Phase 14 — 场景 & 预制体 & 资源

- [ ] 配置主场景 `Scene_Game.unity`（Camera / Canvas / ClientMain 挂载）
- [ ] 创建 Player 预制体（Sprite + Collider + PlayerEntity）
- [ ] 创建 4 种 Platform 预制体（PlatformEntity + Collider）
- [ ] 创建 3 种 Obstacle 预制体（ObstacleEntity + Trigger）
- [ ] 创建 Lava 预制体（LavaEntity + Sprite）
- [ ] 创建所有 UI Panel 预制体（Addressables 配置）
- [ ] 创建 `So_GameConfig` 资产并填写参考数值
- [ ] 创建 `So_Level_1-1_Tutorial` 及后续关卡资产

---

## Phase 15 — 测试 & 优化

- [ ] 编辑器内完整跑通主流程（主菜单 → 开始 → 死亡 → 重试）
- [ ] 测试复活广告 Mock 流程
- [ ] 测试存读档（PlayerPrefs）
- [ ] 微信小游戏平台构建验证（`UNITY_WXGAME` 宏）
- [ ] 性能优化（对象池验证无泄漏）
