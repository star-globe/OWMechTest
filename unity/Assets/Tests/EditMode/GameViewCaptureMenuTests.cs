using System;
using NUnit.Framework;

namespace AdvancedGears.Tests
{
    public class GameViewCaptureMenuTests
    {
        [Test]
        public void BuildFileName_撮影した時刻から年月日と時分秒の名前を作る()
        {
            var name = GameViewCaptureMenu.BuildFileName(new DateTime(2026, 12, 6, 9, 5, 7));

            Assert.AreEqual("GameView_20261206_090507.png", name);
        }

        [Test]
        public void BuildFileName_時刻が違えば名前も違う()
        {
            var first = GameViewCaptureMenu.BuildFileName(new DateTime(2026, 12, 6, 9, 5, 7));
            var second = GameViewCaptureMenu.BuildFileName(new DateTime(2026, 12, 6, 9, 5, 8));

            Assert.AreNotEqual(first, second);
        }
    }
}
