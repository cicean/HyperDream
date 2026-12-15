using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace HyperDream.Tests
{
    public class DuneRampTests
    {
        [Test]
        public void DuneRamp_ShadowsAreNearBlackBrown_NotPureBlack()
        {
            DuneRamp.Evaluate(0f, out var r, out var g, out var b);
            Assert.Greater(r + g + b, 0.05f);          // lifted: never pure black
            Assert.Less(r + g + b, 0.3f);              // but dark
            Assert.Greater(r, b);                      // brown, not grey or blue
        }

        [Test]
        public void DuneRamp_HighlightsAreCreamGold_AndNoChannelExceedsOne()
        {
            DuneRamp.Evaluate(1f, out var r, out var g, out var b);
            Assert.AreEqual(1f, r, 1e-5f);
            Assert.Greater(g, 0.85f);
            Assert.Less(b, g);                         // warm: blue is the weakest
            for (var i = 0; i <= 50; i++)
            {
                DuneRamp.Evaluate(i / 50f, out r, out g, out b);
                Assert.LessOrEqual(Mathf.Max(r, Mathf.Max(g, b)), 1f + 1e-5f);
            }
        }

        [Test]
        public void DuneRamp_GetsBrighter_AndStaysWarm()
        {
            var last = -1f;
            for (var i = 0; i <= 40; i++)
            {
                DuneRamp.Evaluate(i / 40f, out var r, out var g, out var b);
                Assert.GreaterOrEqual(r, g - 1e-5f);   // red >= green >= blue on every tone
                Assert.GreaterOrEqual(g, b - 1e-5f);
                var lum = 0.2126f * r + 0.7152f * g + 0.0722f * b;
                Assert.GreaterOrEqual(lum, last - 1e-5f);
                last = lum;
            }
        }

        [Test]
        public void DuneRamp_MidTonesAreOchre_NotNeonOrGrey()
        {
            DuneRamp.Evaluate(0.55f, out var r, out var g, out var b);
            Assert.Greater(r - b, 0.25f);              // clearly warm
            Assert.Less(Mathf.Max(r, Mathf.Max(g, b)) - Mathf.Min(r, Mathf.Min(g, b)), 0.6f);   // never saturated
        }

        [Test]
        public void ShaderRamp_MatchesCSharpRamp()
        {
            // FloretDuneRamp() in HyperDreamRamp.cginc must use the same stops and colours as DuneRamp.
            var path = Path.Combine(Application.dataPath, "Shaders", "HyperDreamRamp.cginc");
            var text = File.ReadAllText(path);
            var fn = text.Substring(text.IndexOf("FloretDuneRamp", System.StringComparison.Ordinal));
            var matches = Regex.Matches(fn, @"const float3 d(\d)\s*=\s*float3\(([^)]*)\)");
            Assert.AreEqual(DuneRamp.Colors.Length, matches.Count, "five colour constants expected in FloretDuneRamp");
            foreach (Match m in matches)
            {
                var i = int.Parse(m.Groups[1].Value);
                var parts = m.Groups[2].Value.Split(',');
                for (var c = 0; c < 3; c++)
                    Assert.AreEqual(DuneRamp.Colors[i][c], float.Parse(parts[c], CultureInfo.InvariantCulture), 0.02f, "d" + i + " channel " + c);
            }
            // The breakpoints 0.25 / 0.55 / 0.80 appear in the function body.
            foreach (var stop in new[] { "0.25", "0.55", "0.80" })
                StringAssert.Contains("t < " + stop, fn);
        }
    }
}
