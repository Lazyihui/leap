using System.Collections;
using UnityEngine;

namespace WJ {

    public static class TimeHelper {

        // 等待指定秒数（协程用）
        public static IEnumerator WaitSeconds(float seconds) {
            yield return new WaitForSeconds(seconds);
        }

        // 等待下一帧（协程用）
        public static IEnumerator WaitNextFrame() {
            yield return null;
        }

        // 当前帧时间戳（秒）
        public static float NowSeconds() {
            return Time.time;
        }
    }
}
