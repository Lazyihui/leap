using System.Diagnostics;
using UnityEngine;

namespace WJ {

    /// <summary>
    /// 统一调试打印工具，仅在编辑器或开发构建中输出，发布包自动剔除
    /// </summary>
    public static class DebugUntil {

        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public static void Log(object message, UnityEngine.Object context = null) {
            UnityEngine.Debug.Log(message, context);
        }

        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public static void LogWarning(object message, UnityEngine.Object context = null) {
            UnityEngine.Debug.LogWarning(message, context);
        }

        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public static void LogError(object message, UnityEngine.Object context = null) {
            UnityEngine.Debug.LogError(message, context);
        }

        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public static void LogFormat(string format, params object[] args) {
            UnityEngine.Debug.LogFormat(format, args);
        }
    }
}
