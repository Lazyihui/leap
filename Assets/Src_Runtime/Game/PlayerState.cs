namespace WJ {

    // 玩家状态机状态
    public enum PlayerState {
        Walking,   // 在平台上行走
        Airborne,  // 空中（上升或下落）
        WallSlide, // 贴墙下滑
        Dead,      // 死亡
    }
}
