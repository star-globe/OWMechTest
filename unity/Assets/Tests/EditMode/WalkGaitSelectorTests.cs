using NUnit.Framework;

namespace AdvancedGears.Tests
{
    public class WalkGaitSelectorTests
    {
        const float H = WalkGaitSelector.DefaultHysteresis;

        [TestCase(0f, WalkGait.Forward)]
        [TestCase(79f, WalkGait.Forward)]
        [TestCase(80f, WalkGait.Side)]
        [TestCase(99f, WalkGait.Side)]
        [TestCase(100f, WalkGait.Back)]
        [TestCase(180f, WalkGait.Back)]
        public void 余裕を持たせなければ角度で歩き方が決まる(float absAngle, WalkGait expected)
        {
            // 前回の歩き方がどれでも、余裕が 0 なら境界の角度で切り替わる
            foreach (WalkGait current in System.Enum.GetValues(typeof(WalkGait)))
                Assert.AreEqual(expected, WalkGaitSelector.SelectGait(current, absAngle, 0f), current.ToString());
        }

        [Test]
        public void 前歩きは境界を余裕の分だけ越えるまで続く()
        {
            Assert.AreEqual(WalkGait.Forward, WalkGaitSelector.SelectGait(WalkGait.Forward, 84f, H));
            Assert.AreEqual(WalkGait.Side, WalkGaitSelector.SelectGait(WalkGait.Forward, 85f, H));
            // 一気に後ろへ向けたら後ろ歩きになる
            Assert.AreEqual(WalkGait.Back, WalkGaitSelector.SelectGait(WalkGait.Forward, 150f, H));
        }

        [Test]
        public void カニ歩きは前後の境界の外へ余裕の分だけ出るまで続く()
        {
            Assert.AreEqual(WalkGait.Side, WalkGaitSelector.SelectGait(WalkGait.Side, 76f, H));
            Assert.AreEqual(WalkGait.Forward, WalkGaitSelector.SelectGait(WalkGait.Side, 74f, H));
            Assert.AreEqual(WalkGait.Side, WalkGaitSelector.SelectGait(WalkGait.Side, 104f, H));
            Assert.AreEqual(WalkGait.Back, WalkGaitSelector.SelectGait(WalkGait.Side, 105f, H));
        }

        [Test]
        public void 後ろ歩きは境界を余裕の分だけ戻るまで続く()
        {
            Assert.AreEqual(WalkGait.Back, WalkGaitSelector.SelectGait(WalkGait.Back, 96f, H));
            Assert.AreEqual(WalkGait.Side, WalkGaitSelector.SelectGait(WalkGait.Back, 94f, H));
            Assert.AreEqual(WalkGait.Forward, WalkGaitSelector.SelectGait(WalkGait.Back, 10f, H));
        }

        [Test]
        public void 境界の付近で角度が揺れても歩き方がちらつかない()
        {
            var selector = new WalkGaitSelector();
            selector.Update(true, 86f, 0.016f);
            Assert.AreEqual(WalkGait.Side, selector.Gait);

            foreach (var angle in new[] { 79f, 81f, 78f, 82f, 76f })
            {
                selector.Update(true, angle, 0.016f);
                Assert.AreEqual(WalkGait.Side, selector.Gait, angle.ToString());
            }
        }

        [TestCase(WalkGait.Forward, 30f, 30f)]
        [TestCase(WalkGait.Forward, -45f, -45f)]
        [TestCase(WalkGait.Side, 90f, 0f)]
        [TestCase(WalkGait.Side, -90f, 0f)]
        [TestCase(WalkGait.Back, 180f, 0f)]
        [TestCase(WalkGait.Back, 135f, -45f)]
        [TestCase(WalkGait.Back, -135f, 45f)]
        public void 歩き方ごとの下半身の目標の向き(WalkGait gait, float angle, float expected)
        {
            Assert.AreEqual(expected, WalkGaitSelector.CalcTargetYaw(gait, angle), 1e-4f);
        }

        [Test]
        public void 後ろ歩きの目標は真後ろをまたいでも連続する()
        {
            var a = WalkGaitSelector.CalcTargetYaw(WalkGait.Back, 179f);
            var b = WalkGaitSelector.CalcTargetYaw(WalkGait.Back, -179f);
            Assert.AreEqual(2f, System.Math.Abs(a - b), 1e-4f);
        }

        [TestCase(190f, -170f)]
        [TestCase(-190f, 170f)]
        [TestCase(540f, 180f)]
        [TestCase(-180f, 180f)]
        [TestCase(45f, 45f)]
        public void 角度を正規化する(float angle, float expected)
        {
            Assert.AreEqual(expected, WalkGaitSelector.NormalizeAngle(angle), 1e-4f);
        }

        [Test]
        public void 下半身は一定の速さで目標へ近づく()
        {
            var selector = new WalkGaitSelector(turnSpeed: 100f);
            selector.Update(true, 60f, 0.1f);
            Assert.AreEqual(10f, selector.LowerBodyYaw, 1e-4f);

            selector.Update(true, 60f, 1f);
            Assert.AreEqual(60f, selector.LowerBodyYaw, 1e-4f);
        }

        [Test]
        public void 歩いていないときは歩き方を保って下半身を正面へ戻す()
        {
            var selector = new WalkGaitSelector(turnSpeed: 100f);
            selector.Update(true, 150f, 10f);
            Assert.AreEqual(WalkGait.Back, selector.Gait);
            Assert.AreEqual(-30f, selector.LowerBodyYaw, 1e-4f);

            selector.Update(false, 0f, 0.1f);
            Assert.AreEqual(WalkGait.Back, selector.Gait);
            Assert.AreEqual(-20f, selector.LowerBodyYaw, 1e-4f);
        }

        [Test]
        public void 回す向きは近いほうを選ぶ()
        {
            // 170 度から -170 度へは、真後ろをまたいで 20 度だけ回る
            Assert.AreEqual(180f, WalkGaitSelector.MoveTowardsAngle(170f, -170f, 10f), 1e-4f);
            Assert.AreEqual(-170f, WalkGaitSelector.MoveTowardsAngle(170f, -170f, 30f), 1e-4f);
            // 前歩きの 70 度からカニ歩きの 0 度へは、0 度の側へ戻る
            Assert.AreEqual(60f, WalkGaitSelector.MoveTowardsAngle(70f, 0f, 10f), 1e-4f);
        }
    }
}
