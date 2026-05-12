namespace WJ {

    // 本局复活状态（每局开始前 Reset）
    public class UserReviveComponent {

        public bool hasRevived; // 本局是否已使用过复活（每局限 1 次）

        public UserReviveComponent() {
            hasRevived = false;
        }

        // 每局开始时调用
        public void Reset() {
            hasRevived = false;
        }
    }
}
