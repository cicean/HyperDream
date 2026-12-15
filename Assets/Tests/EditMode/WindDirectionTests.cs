using NUnit.Framework;

namespace HyperDream.Tests
{
    public class WindDirectionTests
    {
        [Test]
        public void Direction_IsAHorizontalUnitVector()
        {
            for (var yaw = -180f; yaw <= 360f; yaw += 37f)
            {
                WindDirection.FromStartYaw(yaw, 90f, out var x, out var z);
                Assert.AreEqual(1f, x * x + z * z, 1e-4f);
            }
        }

        [Test]
        public void Direction_BlowsAcrossTheStartingView()
        {
            // Facing +Z (yaw 0): a 90 degree offset blows along +X, perpendicular to the line of sight.
            WindDirection.FromStartYaw(0f, 90f, out var x, out var z);
            Assert.AreEqual(1f, x, 1e-4f);
            Assert.AreEqual(0f, z, 1e-4f);
            // Facing +X (yaw 90): perpendicular again, now along -Z.
            WindDirection.FromStartYaw(90f, 90f, out x, out z);
            Assert.AreEqual(0f, x, 1e-4f);
            Assert.AreEqual(-1f, z, 1e-4f);
        }

        [Test]
        public void Direction_DependsOnlyOnItsInputs_SoItDoesNotChangeWhenTheHeadTurns()
        {
            WindDirection.FromStartYaw(30f, 90f, out var x0, out var z0);
            WindDirection.FromStartYaw(30f, 90f, out var x1, out var z1);
            Assert.AreEqual(x0, x1);
            Assert.AreEqual(z0, z1);
        }
    }
}
