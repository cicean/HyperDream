using NUnit.Framework;

namespace HyperDream.Tests
{
    public class GreenRampTests
    {
        [Test]
        public void GreenRamp_BlackAtZero_YellowGreenAtOne()
        {
            GreenRamp.Evaluate(0f, out var r0, out var g0, out var b0);
            Assert.AreEqual(0f, r0 + g0 + b0, 1e-5f);
            GreenRamp.Evaluate(1f, out var r1, out var g1, out var b1);
            Assert.AreEqual(1f, g1, 1e-5f);
            Assert.Greater(r1, 0.7f);      // highlights go yellow-green
            Assert.Less(b1, g1);
        }

        [Test]
        public void GreenRamp_GreenIsAlwaysStrongest_AndGetsBrighter()
        {
            var last = -1f;
            for (var i = 0; i <= 20; i++)
            {
                GreenRamp.Evaluate(i / 20f, out var r, out var g, out var b);
                Assert.GreaterOrEqual(g, r - 1e-5f);
                Assert.GreaterOrEqual(g, b - 1e-5f);
                Assert.GreaterOrEqual(r + g + b, last - 1e-5f);
                last = r + g + b;
            }
            GreenRamp.Evaluate(0.55f, out var mr, out var mg, out _);
            Assert.Greater(mg, 0.45f);
            Assert.Less(mr, 0.15f);
        }

        [Test]
        public void Matrix_LiftsShadows_BoostsBrightGreens_StaysMonotonic()
        {
            GreenRamp.Evaluate(0.3f, out _, out var g0, out _);
            GreenRamp.Matrix(0.3f, 3f, 0f, out _, out var gl, out _);
            Assert.Greater(gl, g0 * 2f);                       // dark green raised a lot
            GreenRamp.Matrix(0.6f, 0f, 0f, out _, out var gp, out _);
            GreenRamp.Matrix(0.6f, 0f, 0.8f, out _, out var gb, out _);
            Assert.Greater(gb, gp * 1.3f);                     // bright green boosted
            Assert.Less(GreenRamp.LiftShadows(0.9f, 3f) - 0.9f, 0.01f); // highlights barely touched by the lift
            var last = -1f;
            for (var i = 0; i <= 50; i++)
            {
                GreenRamp.Matrix(i / 50f, 3f, 0.8f, out var r, out var g, out var b);
                Assert.GreaterOrEqual(g, last - 1e-5f);
                Assert.GreaterOrEqual(g, r - 1e-5f);
                last = g;
            }
        }
    }
}
