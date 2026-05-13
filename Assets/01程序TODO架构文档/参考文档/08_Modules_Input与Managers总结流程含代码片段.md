# Modules_Input 与 Managers 总结（含代码片段）

> 最后更新: 2026-05-13
> 目标: 用于快速喂给 AI，生成符合 TripleGoods 架构的实现代码

---

## 一、总览关系

- InputModule: 采集输入状态，不直接处理游戏业务。
- InputController: 消费输入状态，处理点击、拖拽、放置、技能输入。
- AudioManager: 音频播放与生命周期管理（Assets + Repository + Pool + Entity）。
- VFXManager: 特效播放与生命周期管理（Assets + Repository + Pool + Entity）。
- AdsManager: 广告播放与平台桥接（主要是微信小游戏）。
- VibrateManager: 震动开关与多平台震动调用。

核心链路:
GameSystem.Tick -> InputModule.Process -> InputController

核心 LateTick:
ClientMain.Update -> audioManager.Tick + vfxManager.Tick

---

## 二、Modules_Input

### 2.1 职责

- 只做输入采样与状态缓存。
- 对外暴露 MouseStatus、MouseScreenPosition、IsDragging。
- 不在模块内做业务判定（例如柜子可放置、技能冷却）。

### 2.2 关键判断

- Pointer 为 null 时，不更新鼠标状态。
- DownFirst 时标记拖拽开始。
- Up 时仅在拖拽中才输出 Up。

### 2.3 代码片段：输入采样模板

```csharp
using UnityEngine;
using UnityEngine.InputSystem;

namespace NJM {

    // 输入模块：仅采样，不处理业务
    public class InputModule : MonoBehaviour {

        NJInputActions player1;

        public InputMouseStatus MouseStatus { get; private set; }
        public Vector3 MouseScreenPosition { get; private set; }
        public bool IsDragging { get; private set; }

        public void Ctor() {
            player1 = new NJInputActions();
            player1.Enable();
        }

        public void Process(float dt) {
            var pointer = Pointer.current;
            if (pointer == null) {
                return;
            }

            MouseStatus = InputMouseStatus.None;
            MouseScreenPosition = pointer.position.ReadValue();

            if (pointer.press.wasPressedThisFrame) {
                MouseStatus = InputMouseStatus.DownFirst;
                IsDragging = true;
            } else {
                if (pointer.press.wasReleasedThisFrame) {
                    if (IsDragging) {
                        MouseStatus = InputMouseStatus.Up;
                    }
                    IsDragging = false;
                } else {
                    if (pointer.press.isPressed) {
                        MouseStatus = InputMouseStatus.DownMaintain;
                    }
                }
            }
        }

        public void TearDown() {
            if (player1 != null) {
                player1.Disable();
            }
        }
    }
}
```

### 2.4 代码片段：GameSystem 输入分发模板

```csharp
namespace NJM.Systems_Game {

    public static class GameSystem {

        public static void Tick(GameContext ctx, float dt) {
            ctx.inputModule.Process(dt);

            bool isBlockByTutorial = TutorialController.TryInput(ctx);
            if (isBlockByTutorial) {
                return;
            }

            if (ctx.status != SystemStatus.Running) {
                return;
            }

            if (ctx.inputModule.MouseStatus == InputMouseStatus.DownFirst) {
                InputController.MouseDown(ctx, dt);
            } else {
                if (ctx.inputModule.IsDragging) {
                    InputController.MouseDrag(ctx, dt);
                } else {
                    if (ctx.inputModule.MouseStatus == InputMouseStatus.Up) {
                        InputController.MouseUp(ctx, dt);
                    }
                }
            }
        }
    }
}
```

---

## 三、Manager_Audio

### 3.1 职责

- 管理 AudioSO 数据加载。
- 负责播放、停止、音量层级开关。
- 在 Tick 中自动回收非循环音频实体。

### 3.2 关键判断

- 播放前先 TryGet(typeID)。
- isKeepIfPlaying 为 true 时避免重复播同一音频。
- Loop 音频同 typeID 默认只保留一个实例。

### 3.3 代码片段：Play 与 Tick 模板

```csharp
using UnityEngine;

namespace NJM {

    public class AudioManager {

        AudioAssets assets;
        AudioRepository repository;
        AudioPool pool;

        public AudioManager() {
            assets = new AudioAssets();
            repository = new AudioRepository();
            pool = new AudioPool();
        }

        public AudioEntity Play(TypeID typeID, float fadeInDuration, bool isKeepIfPlaying) {
            AudioSO so;
            bool has = assets.TryGet(typeID, out so);
            if (!has) {
                Debug.LogWarning($"AudioSO 不存在: {typeID}");
                return null;
            }

            if (isKeepIfPlaying) {
                System.Collections.Generic.List<AudioEntity> list;
                bool hasPlaying = repository.TryGetByTypeID(typeID, out list);
                if (hasPlaying) {
                    if (list.Count > 0) {
                        return list[0];
                    }
                }
            }

            AudioEntity entity = Spawn(so);
            entity.Play(fadeInDuration);
            return entity;
        }

        public void Tick(float dt) {
            var all = repository.GetAll();
            var toDestroy = new System.Collections.Generic.List<AudioEntity>();

            foreach (var entity in all) {
                if (!entity.isLoop) {
                    entity.lifeTime -= dt;
                    if (entity.lifeTime <= 0f) {
                        toDestroy.Add(entity);
                    }
                }
            }

            foreach (var entity in toDestroy) {
                repository.Remove(entity);
                pool.Return(entity);
                entity.Release();
            }
        }

        AudioEntity Spawn(AudioSO so) {
            AudioEntity entity = pool.Get(() => {
                // 这里创建实体，实际项目里会挂 AudioSource
                var go = new GameObject("AudioEntity");
                var e = go.AddComponent<AudioEntity>();
                e.Ctor();
                return e;
            });

            entity.Reuse();
            entity.typeID = so.typeID;
            entity.layer = so.layer;
            entity.clip = so.clip;
            entity.isLoop = so.isLoop;
            repository.Add(entity);
            return entity;
        }
    }
}
```

---

## 四、Manager_VFX

### 4.1 职责

- 管理 VFXSO。
- 按 TypeID 生成/复用特效实体。
- 在 Tick 中回收非循环特效。

### 4.2 关键判断

- Play(typeID) 前必须 TryGet(typeID)。
- 按 typeID 分桶池化，避免不同特效串用。
- lifeTime <= 0 时统一走 Release。

### 4.3 代码片段：Play 与 Release 模板

```csharp
using UnityEngine;

namespace NJM {

    public class VFXManager {

        VFXAssets assets;
        VFXRepository repository;
        VFXPool pool;

        public VFXManager() {
            assets = new VFXAssets();
            repository = new VFXRepository();
            pool = new VFXPool();
        }

        public VFXEntity Play(TypeID typeID, Vector3 worldPos) {
            VFXSO so;
            bool has = assets.TryGet(typeID, out so);
            if (!has) {
                Debug.LogError($"VFXSO 不存在: {typeID}");
                return null;
            }

            VFXEntity entity = pool.Get(typeID, () => {
                // 这里创建实体，实际项目会实例化 psPrefab
                var go = new GameObject($"VFX_{typeID}");
                var e = go.AddComponent<VFXEntity>();
                e.Ctor();
                return e;
            });

            entity.Reuse();
            entity.typeID = so.typeID;
            entity.isLoop = so.isLoop;
            entity.lifeTime = so.lifeTime;
            entity.TF_Pos_Set(worldPos);
            repository.Add(entity);
            return entity;
        }

        public void Tick(float dt) {
            var toRelease = new System.Collections.Generic.List<VFXEntity>();

            foreach (var entity in repository.GetAll()) {
                if (!entity.isLoop) {
                    entity.lifeTime -= dt;
                    if (entity.lifeTime <= 0f) {
                        toRelease.Add(entity);
                    }
                }
            }

            foreach (var entity in toRelease) {
                repository.Remove(entity);
                pool.Return(entity);
                entity.Release();
            }
        }
    }
}
```

---

## 五、Manager_Ads

### 5.1 职责

- 管理 AdsSO 与广告实体缓存。
- 统一封装 Banner 与 RewardVideo 的播放入口。
- 做平台编译开关隔离（UNITY_WXGAME）。

### 5.2 关键判断

- TryGet(typeID) 失败要回调失败。
- ads.type 必须匹配调用入口（Banner / RewardVideo）。
- isPlaying 为 true 时禁止并发播放激励视频。
- adUnitID 为空时直接失败。

### 5.3 代码片段：激励广告播放模板

```csharp
using System;
using UnityEngine;

namespace NJM {

    public class AdsManager : MonoBehaviour {

        AdsAssets assets;
        AdsRepository repository;
        bool isPlaying;

        public void Ctor() {
            assets = new AdsAssets();
            repository = new AdsRepository();
            isPlaying = false;
        }

        public void Reward_Play(TypeID typeID, Action onCompleted, Action<AdsFailedType> onFailed) {
            AdsSO so;
            bool hasAds = assets.TryGet(typeID, out so);
            if (!hasAds) {
                onFailed?.Invoke(AdsFailedType.NoAds);
                return;
            }

            if (so.type != AdsType.RewardVideo) {
                onFailed?.Invoke(AdsFailedType.Failed);
                return;
            }

            if (isPlaying) {
                onFailed?.Invoke(AdsFailedType.Failed);
                return;
            }

            if (string.IsNullOrEmpty(so.adUnitID)) {
                onFailed?.Invoke(AdsFailedType.Failed);
                return;
            }

#if UNITY_WXGAME
            isPlaying = true;

            IAdsEntity entity;
            bool hasEntity = repository.TryGet(so.typeID, out entity);
            if (!hasEntity) {
                entity = new WXAdsRewardEntity();
                entity.Init(so.typeID, so.adUnitID);
                repository.Add(entity);
            }

            entity.Play(() => {
                isPlaying = false;
                onCompleted?.Invoke();
            }, (failedType) => {
                isPlaying = false;
                onFailed?.Invoke(failedType);
            });
#else
            onFailed?.Invoke(AdsFailedType.NoAds);
#endif
        }
    }
}
```

---

## 六、Manager_Vibrate

### 6.1 职责

- 统一震动开关。
- 按平台编译宏分发到 Android / iOS / 微信小游戏。

### 6.2 关键判断

- isOn 为 false 时直接返回。
- 各平台分支必须保持无副作用降级。

### 6.3 代码片段：震动模板

```csharp
using UnityEngine;

namespace NJM {

    public class VibrateManager {

        bool isOn;

        public VibrateManager() {
            isOn = true;
        }

        public void SetOn(bool enabled) {
            isOn = enabled;
        }

        public void Vibrate(long milliseconds) {
            // 总开关关闭时不执行任何平台震动
            if (!isOn) {
                return;
            }

#if UNITY_ANDROID
            Handheld.Vibrate();
#elif UNITY_IOS
            Handheld.Vibrate();
#elif UNITY_WXGAME
            // 微信小游戏通常走 WX.VibrateShort
#else
            // 其他平台留空或按需接入
#endif
        }
    }
}
```

---

## 七、喂给 AI 的推荐模板

把下面这段直接发给 AI，能显著减少偏题代码：

```text
你在 TripleGoods(HybridCLR) 项目中编写 C# 代码。
请严格按以下约束实现：
1) InputModule 只做输入采样，不写业务逻辑；业务逻辑放 InputController。
2) AudioManager/VFXManager 采用 Assets + Repository + Pool + Entity 模式。
3) 生命周期顺序必须稳定：Spawn 时 Add，回收时先 Remove 再 Return。
4) AdsManager 必须有 type 校验、adUnitID 校验、isPlaying 防并发、UNITY_WXGAME 平台分支。
5) VibrateManager 必须有总开关 SetOn，并按平台宏分发。
6) 所有 if/else/for/while 都使用大括号。
7) 不使用三元表达式，必要时展开为 if/else。
8) 输出完整方法代码，并在关键判断处加中文注释。
```

---

## 八、落地检查清单

- InputModule 是否只暴露输入状态，没有柜子/道具业务判断。
- GameSystem.Tick 是否先 Process 输入，再走教程拦截，再分发 MouseDown/Drag/Up。
- Audio/VFX 是否在 Tick 自动回收非循环实体。
- Ads 是否正确回调失败类型（NoAds/Failed）。
- Vibrate 是否被 SettingController 的开关状态驱动。
