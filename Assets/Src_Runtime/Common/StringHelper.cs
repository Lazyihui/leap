using UnityEngine;

namespace WJ {

    public static class StringHelper {

        // 将世界 Y 坐标换算为显示高度字符串（米）
        public static string FormatHeight(float worldY) {
            return $"{Mathf.RoundToInt(worldY)}m";
        }

        // 分数格式化，带千位分隔符
        public static string FormatScore(int score) {
            return score.ToString("N0");
        }
    }
}
