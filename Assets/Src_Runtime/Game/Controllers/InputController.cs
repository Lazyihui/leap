namespace WJ {

    // 输入控制器：每帧读取 InputModule 触屏状态，在游戏运行时分发跳跃事件
    public static class InputController {

        // 每帧调用：刷新输入状态，按游戏阶段决定是否派发事件
        public static void Tick(GameContext ctx) {
            ctx.inputModule.Process();

            // 未在游戏中或已暂停，丢弃所有输入
            if (!ctx.gameEntity.state.isPlaying || ctx.gameEntity.state.isPaused) {
                return;
            }

            // 触屏按下时派发跳跃事件
            if (ctx.inputModule.IsTouchDown) {
                ctx.gameSystemEvents.OnJumpHandle?.Invoke();
            }
        }
    }
}
