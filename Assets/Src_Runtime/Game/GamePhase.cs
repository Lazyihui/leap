namespace WJ {

    // 游戏整体阶段
    public enum GamePhase {
        Home,    // 主菜单阶段
        Playing, // 游戏进行中
        Paused,  // 暂停
        Lose,    // 死亡结算
        Win,     // 通关结算
    }
}
