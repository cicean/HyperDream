using NUnit.Framework;

namespace HyperDream.Tests
{
    public class SunDirectionTests
    {
        [Test]
        public void Direction_IsAUnitVector()
        {
            for (var yaw = -180f; yaw <= 360f; yaw += 41f)
            {
                SunDirection.Direction(yaw, 30f, 18f, out var x, out var y, out var z);
                Assert.AreEqual(1f, x * x + y * y + z * z, 1e-4f);
            }
        }

        [Test]
        public void Elevation_IsRespected_AndClamped()
        {
            SunDirection.Direction(0f, 0f, 20f, out _, out var y, out _);
            Assert.AreEqual((float)System.Math.Sin(20 * System.Math.PI / 180), y, 1e-4f);
            SunDirection.Direction(0f, 0f, 200f, out _, out y, out _);
            Assert.Less(y, 1f);                 // clamped below the zenith
            SunDirection.Direction(0f, 0f, -5f, out _, out y, out _);
            Assert.Greater(y, 0f);              // clamped above the horizon
        }

        [Test]
        public void Azimuth_FollowsTheStartYaw_NotLaterTurns()
        {
            // Facing +Z, sun straight ahead: it lies along +Z. The function takes only the start yaw, so a later head turn cannot move it.
            SunDirection.Direction(0f, 0f, 10f, out var x, out _, out var z);
            Assert.AreEqual(0f, x, 1e-4f);
            Assert.Greater(z, 0.9f);
            SunDirection.Direction(90f, 0f, 10f, out x, out _, out z);
            Assert.Greater(x, 0.9f);
        }
    }

    public class WalkingStrengthTests
    {
        [Test]
        public void Rises_AboveWalkingPace_Within_HalfASecond()
        {
            var s = 0f;
            for (var i = 0; i < 50; i++) s = WalkingStrength.Next(1.2f, s, 0.01f);
            Assert.AreEqual(1f, s, 1e-3f);
            Assert.Less(WalkingStrength.Next(1.2f, 0f, 0.1f), 0.5f);   // not instant
        }

        [Test]
        public void Falls_WhenSlow_Within_AboutOneAndAHalfSeconds_AndHoldsBetween()
        {
            var s = 1f;
            for (var i = 0; i < 150; i++) s = WalkingStrength.Next(0.1f, s, 0.01f);
            Assert.AreEqual(0f, s, 1e-3f);
            Assert.AreEqual(0.6f, WalkingStrength.Next(0.6f, 0.6f, 0.05f), 1e-6f);   // between the thresholds it holds
        }

        [Test]
        public void StaysWithin_ZeroAndOne_AndALongFrameDoesNotJump()
        {
            Assert.AreEqual(0.2f, WalkingStrength.Next(2f, 0f, 5f), 1e-4f);    // capped at 0.1 s: 0.1 / 0.5
            Assert.AreEqual(1f, WalkingStrength.Next(2f, 1f, 0.1f), 1e-6f);
            Assert.AreEqual(0f, WalkingStrength.Next(0f, 0f, 0.1f), 1e-6f);
        }
    }
}
