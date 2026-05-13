using System;
using System.Collections;
using UnityEngine;

namespace WJ {

    // 广告管理器：统一封装激励广告入口，隔离平台差异
    // 微信小游戏平台调用真实 WX SDK；编辑器环境 Mock 模拟延迟后回调
    public class AdsManager : MonoBehaviour {

        // 防止激励广告并发播放
        bool isPlaying = false;

        // 播放激励广告
        // onComplete: 用户完整观看广告后回调（发放奖励）
        // onFail:     广告加载失败或用户提前关闭时回调
        public void ShowRewardedAd(Action onComplete, Action onFail) {
            if (isPlaying) {
                // 已有广告在播，直接回调失败，不重复请求
                Debug.LogWarning("AdsManager.ShowRewardedAd 跳过: 广告正在播放中");
                onFail?.Invoke();
                return;
            }

#if UNITY_WXGAME
            isPlaying = true;

            // 微信小游戏激励广告（WX-WASM-SDK-V2）
            // 需在 WeChatMinigame 后台配置 adUnitId 并填入下方
            var ad = WX.CreateRewardedVideoAd(new WXCreateRewardedVideoAdParam {
                adUnitId = ""  // TODO: 填入微信后台申请的广告单元 ID
            });

            ad.OnLoad((res) => {
                ad.Show((showRes) => {
                    isPlaying = false;
                    onComplete?.Invoke();
                }, (errRes) => {
                    isPlaying = false;
                    onFail?.Invoke();
                });
            });

            ad.OnError((err) => {
                isPlaying = false;
                Debug.LogWarning($"AdsManager 广告加载失败: {err.errMsg}");
                onFail?.Invoke();
            });
#else
            // 编辑器 Mock：模拟 1.5 秒广告观看，直接回调完成
            StartCoroutine(MockRewardedAd(onComplete));
#endif
        }

#if !UNITY_WXGAME
        // 编辑器专用：模拟广告延迟，1.5 秒后视为看完
        IEnumerator MockRewardedAd(Action onComplete) {
            isPlaying = true;
            yield return new WaitForSeconds(1.5f);
            isPlaying = false;
            onComplete?.Invoke();
        }
#endif
    }
}
