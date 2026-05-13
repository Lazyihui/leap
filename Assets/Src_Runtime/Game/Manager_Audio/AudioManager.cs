using UnityEngine;

namespace WJ {

    // 音频管理器：BGM 淡入淡出、SFX 单次播放、岩浆临近渐强
    // 创建时需传入 parent Transform，内部自动创建两个 AudioSource
    public class AudioManager {

        AudioSource bgmSource; // 循环 BGM 声源
        AudioSource sfxSource; // 一次性音效声源

        float bgmBaseVolume = 1f;    // 用户设置的基础音量（0~1）
        float fadeCurrent = 1f;      // 淡变过程中的当前音量
        float fadeTarget = 1f;       // 淡变目标音量
        float fadeDuration = 0f;     // 本次淡变总时长（0 表示不在淡变）
        float fadeElapsed = 0f;      // 本次淡变已经过时间
        bool stopAfterFade = false;  // 淡出完成后是否停止播放

        public AudioManager(Transform parent) {
            bgmSource = CreateSource(parent, "BGM_Source", true);
            sfxSource = CreateSource(parent, "SFX_Source", false);
        }

        // 创建并挂载 AudioSource 到指定父节点
        static AudioSource CreateSource(Transform parent, string name, bool loop) {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var src = go.AddComponent<AudioSource>();
            src.loop = loop;
            src.playOnAwake = false;
            return src;
        }

        // 播放 BGM，fadeInDuration > 0 时做淡入
        public void PlayBGM(AudioClip clip, float fadeInDuration = 0f) {
            if (clip == null) {
                Debug.LogWarning("AudioManager.PlayBGM 跳过: clip 为 null");
                return;
            }

            bgmSource.clip = clip;
            bgmSource.Play();
            stopAfterFade = false;

            if (fadeInDuration > 0f) {
                // 从静音开始淡入到基础音量
                bgmSource.volume = 0f;
                fadeCurrent = 0f;
                fadeTarget = bgmBaseVolume;
                fadeDuration = fadeInDuration;
                fadeElapsed = 0f;
            } else {
                bgmSource.volume = bgmBaseVolume;
                fadeCurrent = bgmBaseVolume;
                fadeTarget = bgmBaseVolume;
                fadeDuration = 0f;
            }
        }

        // 停止 BGM，fadeOutDuration > 0 时做淡出
        public void StopBGM(float fadeOutDuration = 0f) {
            if (fadeOutDuration > 0f) {
                fadeTarget = 0f;
                fadeDuration = fadeOutDuration;
                fadeElapsed = 0f;
                stopAfterFade = true;
            } else {
                bgmSource.Stop();
                fadeCurrent = 0f;
                fadeDuration = 0f;
            }
        }

        // 播放一次性音效（支持同帧多次调用叠加播放）
        public void PlaySFX(AudioClip clip) {
            if (clip == null) {
                Debug.LogWarning("AudioManager.PlaySFX 跳过: clip 为 null");
                return;
            }

            sfxSource.PlayOneShot(clip);
        }

        // 每帧由 ClientMain.Update 调用
        // lavaProximity: 0=岩浆很远，1=岩浆紧贴玩家，用于渐强 BGM 音量
        public void Tick(float dt, float lavaProximity) {
            // 推进淡入/淡出进度
            if (fadeDuration > 0f) {
                fadeElapsed += dt;
                float t = Mathf.Clamp01(fadeElapsed / fadeDuration);
                fadeCurrent = Mathf.Lerp(fadeCurrent, fadeTarget, t);

                if (fadeElapsed >= fadeDuration) {
                    fadeCurrent = fadeTarget;
                    fadeDuration = 0f;

                    if (stopAfterFade) {
                        // 淡出完成，停止播放
                        bgmSource.Stop();
                        stopAfterFade = false;
                    }
                }

                bgmSource.volume = fadeCurrent;
            } else {
                // 非淡变状态：根据岩浆临近程度提升音量（最大 1.5 倍基础音量）
                float lavaBoost = Mathf.Lerp(1f, 1.5f, lavaProximity);
                float target = Mathf.Clamp01(bgmBaseVolume * lavaBoost);
                bgmSource.volume = Mathf.MoveTowards(bgmSource.volume, target, dt * 0.5f);
            }
        }

        // 供 SettingController 调用，设置 BGM 音量（0~1）
        public void SetBGMVolume(float volume) {
            bgmBaseVolume = Mathf.Clamp01(volume);
            bgmSource.volume = bgmBaseVolume;
        }

        // 供 SettingController 调用，设置音效音量（0~1）
        public void SetSFXVolume(float volume) {
            sfxSource.volume = Mathf.Clamp01(volume);
        }
    }
}
