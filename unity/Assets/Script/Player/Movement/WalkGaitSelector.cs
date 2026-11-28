using System;

namespace AdvancedGears
{
    /// <summary>歩き方。Animator の Gait パラメーター（int）の値と揃える</summary>
    public enum WalkGait
    {
        Forward = 0,
        Side = 1,
        Back = 2,
    }

    /// <summary>
    /// 歩行時の歩き方と下半身の向きを決める（docs/spec/プレイヤー操作.md の「歩行」）。
    /// 上半身は本体の正面（カメラの方向）を向いたままにし、下半身だけを回す。
    /// 移動方向の角度（本体の正面から）が 80 度未満なら前歩きで移動方向へ、80〜100 度ならカニ歩きで正面のまま、
    /// 100 度以上なら後ろ歩きで移動方向の反対へ向ける。境界の付近でちらつかないよう、
    /// 切り替えの角度に余裕（ヒステリシス）を持たせ、下半身の角度は一定の速さで目標へ近づける
    /// </summary>
    public class WalkGaitSelector
    {
        /// <summary>前歩きとカニ歩きの境界の角度（度）</summary>
        public const float SideAngle = 80f;
        /// <summary>カニ歩きと後ろ歩きの境界の角度（度）</summary>
        public const float BackAngle = 100f;
        /// <summary>境界の前後に持たせる余裕（度）。境界 ± この値を越えるまで歩き方を変えない</summary>
        public const float DefaultHysteresis = 5f;
        /// <summary>下半身を回す速さ（度/秒）</summary>
        public const float DefaultTurnSpeed = 360f;

        readonly float hysteresis;
        readonly float turnSpeed;

        public WalkGaitSelector(float hysteresis = DefaultHysteresis, float turnSpeed = DefaultTurnSpeed)
        {
            this.hysteresis = hysteresis;
            this.turnSpeed = turnSpeed;
        }

        /// <summary>今の歩き方</summary>
        public WalkGait Gait { get; private set; } = WalkGait.Forward;

        /// <summary>下半身を本体の正面から回す角度（度、上から見て時計回りが正）</summary>
        public float LowerBodyYaw { get; private set; }

        /// <summary>
        /// 毎フレーム呼ぶ。isWalking が false（止まっている・空中）のときは歩き方を変えず、下半身を正面へ戻す。
        /// moveAngle は本体の正面から見た移動方向の角度（度、右が正。範囲は問わない）
        /// </summary>
        public void Update(bool isWalking, float moveAngle, float delta)
        {
            float target = 0f;
            if (isWalking)
            {
                var angle = NormalizeAngle(moveAngle);
                Gait = SelectGait(Gait, Math.Abs(angle), hysteresis);
                target = CalcTargetYaw(Gait, angle);
            }

            LowerBodyYaw = MoveTowardsAngle(LowerBodyYaw, target, turnSpeed * delta);
        }

        /// <summary>前回の歩き方と、移動方向の角度の大きさ（0〜180 度）から歩き方を選ぶ</summary>
        public static WalkGait SelectGait(WalkGait current, float absAngle, float hysteresis)
        {
            // 今の歩き方の範囲を hysteresis だけ広げ、その外に出たときだけ切り替える
            switch (current)
            {
                case WalkGait.Forward:
                    if (absAngle < SideAngle + hysteresis)
                        return WalkGait.Forward;
                    break;
                case WalkGait.Side:
                    if (absAngle >= SideAngle - hysteresis && absAngle < BackAngle + hysteresis)
                        return WalkGait.Side;
                    break;
                case WalkGait.Back:
                    if (absAngle >= BackAngle - hysteresis)
                        return WalkGait.Back;
                    break;
            }

            if (absAngle < SideAngle)
                return WalkGait.Forward;
            if (absAngle < BackAngle)
                return WalkGait.Side;
            return WalkGait.Back;
        }

        /// <summary>歩き方と移動方向の角度（-180〜180 度）から、下半身の目標の角度を決める</summary>
        public static float CalcTargetYaw(WalkGait gait, float angle)
        {
            switch (gait)
            {
                case WalkGait.Forward:
                    return angle;
                case WalkGait.Back:
                    // 移動方向の反対（カメラ寄り）を向く。±180 度をまたいでも連続になる
                    return angle >= 0f ? angle - 180f : angle + 180f;
                default:
                    return 0f;
            }
        }

        /// <summary>角度を -180〜180 度にする</summary>
        public static float NormalizeAngle(float angle)
        {
            angle %= 360f;
            if (angle > 180f)
                angle -= 360f;
            else if (angle <= -180f)
                angle += 360f;
            return angle;
        }

        /// <summary>current から target へ、近い回り方で最大 maxDelta 度だけ近づける（結果は -180〜180 度）</summary>
        public static float MoveTowardsAngle(float current, float target, float maxDelta)
        {
            var diff = NormalizeAngle(target - current);
            if (Math.Abs(diff) <= maxDelta)
                return target;
            return NormalizeAngle(current + Math.Sign(diff) * maxDelta);
        }
    }
}
