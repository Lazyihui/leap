using System.Collections.Generic;
using UnityEngine;

namespace WJ {

    // 特效类型，对应游戏中四种粒子特效场景
    public enum VFXType {
        Jump,      // 跳跃离地特效
        WallSlide, // 贴墙下滑特效
        Death,     // 玩家死亡特效
        Win,       // 通关庆祝特效
    }

    // 内部用：记录一个活跃中的特效实例
    class VFXHandle {
        public ParticleSystem ps;   // 粒子系统实例
        public VFXType type;        // 所属类型（归还池时用）
        public float remainTime;    // 剩余生命时间（秒）
    }

    // 特效管理器：按类型分桶池化，Tick 自动回收到期特效
    public class VFXManager {

        // 每种类型对应一个预制体，由外部注册
        readonly Dictionary<VFXType, ParticleSystem> prefabs = new Dictionary<VFXType, ParticleSystem>();
        // 各类型的空闲对象池
        readonly Dictionary<VFXType, Queue<ParticleSystem>> pool = new Dictionary<VFXType, Queue<ParticleSystem>>();
        // 当前活跃中的特效列表
        readonly List<VFXHandle> active = new List<VFXHandle>();

        // 特效实例的父节点（用于控制场景层级）
        readonly Transform parent;

        public VFXManager(Transform parent) {
            this.parent = parent;
        }

        // 注册预制体，初始化时由 ClientMain 调用
        public void RegisterPrefab(VFXType type, ParticleSystem prefab) {
            prefabs[type] = prefab;
        }

        // 播放特效，worldPos 为世界坐标，duration 为自动回收时间
        public void Play(VFXType type, Vector3 worldPos, float duration) {
            if (!prefabs.TryGetValue(type, out ParticleSystem prefab) || prefab == null) {
                Debug.LogError($"VFXManager.Play 失败: 未注册 VFXType={type} 的预制体");
                return;
            }

            ParticleSystem ps = GetFromPool(type, prefab);
            ps.transform.position = worldPos;
            ps.gameObject.SetActive(true);
            ps.Play();

            VFXHandle handle = new VFXHandle {
                ps = ps,
                type = type,
                remainTime = duration,
            };

            active.Add(handle);
        }

        // 立即停止并回收指定特效（死亡/关卡结束强制清场时调用）
        public void Destroy(ParticleSystem ps) {
            if (ps == null) {
                return;
            }

            VFXHandle target = null;
            foreach (VFXHandle handle in active) {
                if (handle.ps == ps) {
                    target = handle;
                    break;
                }
            }

            if (target == null) {
                return;
            }

            active.Remove(target);
            ReleaseHandle(target);
        }

        // 每帧由 ClientMain.Update 调用，自动回收到期特效
        public void Tick(float dt) {
            List<VFXHandle> toRelease = new List<VFXHandle>();

            foreach (VFXHandle handle in active) {
                handle.remainTime -= dt;
                if (handle.remainTime <= 0f) {
                    toRelease.Add(handle);
                }
            }

            foreach (VFXHandle handle in toRelease) {
                active.Remove(handle);
                ReleaseHandle(handle);
            }
        }

        // 停止特效并归还对象池
        void ReleaseHandle(VFXHandle handle) {
            handle.ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            handle.ps.gameObject.SetActive(false);
            ReturnToPool(handle);
        }

        // 从对应类型的桶取出实体；池空则实例化新对象
        ParticleSystem GetFromPool(VFXType type, ParticleSystem prefab) {
            if (!pool.TryGetValue(type, out Queue<ParticleSystem> bucket)) {
                bucket = new Queue<ParticleSystem>();
                pool[type] = bucket;
            }

            if (bucket.Count > 0) {
                return bucket.Dequeue();
            }

            // 池空，实例化新粒子系统挂到 parent 下
            return Object.Instantiate(prefab, parent);
        }

        void ReturnToPool(VFXHandle handle) {
            if (!pool.TryGetValue(handle.type, out Queue<ParticleSystem> bucket)) {
                bucket = new Queue<ParticleSystem>();
                pool[handle.type] = bucket;
            }

            bucket.Enqueue(handle.ps);
        }
    }
}
