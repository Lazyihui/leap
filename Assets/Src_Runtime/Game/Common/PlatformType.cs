namespace WJ {

    // 平台类型，决定碰撞规则与平台行为
    public enum PlatformType {
        Solid,  // 实心平台，四面碰撞
        OneWay, // 单向平台，仅顶面可站立
        Bouncy, // 弹跳平台（预留）
        Fade,   // 消失平台（预留）
    }
}
