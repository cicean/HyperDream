using NUnit.Framework;

namespace HyperDream.Tests
{
    public class DuneHeightTests
    {
        [Test]
        public void FlatInsideTheRoomRadius_ExactlyZero()
        {
            for (var a = 0f; a < 6.3f; a += 0.7f)
                Assert.AreEqual(0f, DuneHeight.At(7.9f * (float)System.Math.Cos(a), 7.9f * (float)System.Math.Sin(a), 8f, 1f, 0f));
            Assert.AreEqual(0f, DuneHeight.At(0f, 0f, 8f, 0f, 1f));
        }

        [Test]
        public void Bounded_Deterministic_AndSmooth()
        {
            var maxStep = 0f;
            for (var x = -300f; x <= 300f; x += 1f)
            {
                var h = DuneHeight.At(x, 120f, 8f, 0.6f, 0.8f);
                Assert.LessOrEqual(System.Math.Abs(h), DuneHeight.MaxHeight);
                Assert.AreEqual(h, DuneHeight.At(x, 120f, 8f, 0.6f, 0.8f));
                maxStep = System.Math.Max(maxStep, System.Math.Abs(h - DuneHeight.At(x + 1f, 120f, 8f, 0.6f, 0.8f)));
            }
            Assert.Less(maxStep, 3f);          // no cliffs at one-metre steps
        }

        [Test]
        public void RisesFarFromTheRoom()
        {
            var max = 0f;
            for (var x = 20f; x <= 300f; x += 2f) max = System.Math.Max(max, System.Math.Abs(DuneHeight.At(x, 0f, 8f, 0f, 1f)));
            Assert.Greater(max, 3f);           // there are dunes out there
        }
    }

    public class WorldFadeTests
    {
        [Test]
        public void GoneAtOnce_WhenTheToggleIsOff()
        {
            Assert.AreEqual(0f, WorldFade.Next(true, 0f, false, 1f, 0.01f));
        }

        [Test]
        public void FadesWithinHalfASecond_WhenOutsideTheRoom()
        {
            var o = 1f;
            for (var i = 0; i < 50; i++) o = WorldFade.Next(false, 0f, true, o, 0.01f);
            Assert.AreEqual(0f, o, 1e-3f);
        }

        [Test]
        public void GoesToFortyPercent_WhenFast_AndComesBackWithinOneAndAHalfSeconds()
        {
            var o = 1f;
            for (var i = 0; i < 60; i++) o = WorldFade.Next(true, 1.5f, true, o, 0.01f);
            Assert.AreEqual(WorldFade.FastOpacity, o, 1e-3f);
            for (var i = 0; i < 150; i++) o = WorldFade.Next(true, 0.2f, true, o, 0.01f);
            Assert.AreEqual(1f, o, 1e-3f);
        }

        [Test]
        public void ALongFrame_DoesNotJump()
        {
            Assert.GreaterOrEqual(WorldFade.Next(false, 0f, true, 1f, 5f), 0.79f);   // capped at 0.1 s of a 0.5 s fall
        }
    }

    public class RectListTests
    {
        [Test]
        public void ContainsPointsInsideAnyRectangle()
        {
            var r = new[] { 1f, 1f, 2f, 2f, 5f, 0f, 6f, 1f };
            Assert.IsTrue(RectList.Contains(r, 2, 1.5f, 1.5f));
            Assert.IsTrue(RectList.Contains(r, 2, 5.5f, 0.5f));
            Assert.IsFalse(RectList.Contains(r, 2, 3f, 1.5f));
            Assert.IsFalse(RectList.Contains(r, 1, 5.5f, 0.5f));      // only the first rectangle counts
            Assert.IsFalse(RectList.Contains(null, 0, 0f, 0f));
        }
    }
}
