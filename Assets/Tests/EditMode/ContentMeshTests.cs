using System;
using System.Linq;
using NUnit.Framework;

namespace HyperDream.Tests
{
    public class ContentMeshTests
    {
        const int W = 96, H = 60;

        static float[] Picture(int seed)
        {
            var rnd = new Random(seed);
            var lum = new float[W * H];
            // a few bright and dark blobs at seed-dependent places: "features"
            for (var k = 0; k < 6; k++)
            {
                int cx = 20 + rnd.Next(56), cy = 12 + rnd.Next(36), r = 3 + rnd.Next(5);
                var v = (float)rnd.NextDouble();
                for (var y = 0; y < H; y++)
                    for (var x = 0; x < W; x++)
                        if ((x - cx) * (x - cx) + (y - cy) * (y - cy) < r * r) lum[y * W + x] = v;
            }
            return lum;
        }

        [Test]
        public void BuildFromContent_GivesAMeshInsideTheWindow()
        {
            var m = new FaceMesh();
            m.BuildFromContent(Picture(1), W, H, 1);
            Assert.GreaterOrEqual(m.Segments.Count, 250, "a dense mesh");
            foreach (var s in m.Segments)
            {
                Assert.GreaterOrEqual(s.from.x, -0.01f); Assert.LessOrEqual(s.from.x, 1.01f);
                Assert.GreaterOrEqual(s.from.y, -0.01f); Assert.LessOrEqual(s.from.y, 1.01f);
                Assert.GreaterOrEqual(s.order, 0f); Assert.LessOrEqual(s.order, 1f);
            }
        }

        [Test]
        public void BuildFromContent_DifferentPicturesGiveDifferentMeshes()
        {
            var a = new FaceMesh(); a.BuildFromContent(Picture(1), W, H, 1);
            var b = new FaceMesh(); b.BuildFromContent(Picture(2), W, H, 1);
            var sa = a.Segments.Select(s => (Math.Round(s.from.x, 3), Math.Round(s.from.y, 3), Math.Round(s.to.x, 3), Math.Round(s.to.y, 3))).ToHashSet();
            var sb = b.Segments.Select(s => (Math.Round(s.from.x, 3), Math.Round(s.from.y, 3), Math.Round(s.to.x, 3), Math.Round(s.to.y, 3))).ToHashSet();
            var common = sa.Intersect(sb).Count();
            Assert.Less(common, Math.Min(sa.Count, sb.Count) / 2, "two different pictures must not give the same mesh");
        }

        [Test]
        public void BuildFromContent_NoLongEdges()
        {
            var m = new FaceMesh();
            m.BuildFromContent(Picture(4), W, H, 1);
            foreach (var s in m.Segments)
            {
                var dx = s.from.x - s.to.x; var dy = s.from.y - s.to.y;
                Assert.Less(Math.Sqrt(dx * dx + dy * dy), 0.31, "a long sliver across the face");
            }
        }

        static bool Cross((float x, float y) a, (float x, float y) b, (float x, float y) c, (float x, float y) d)
        {
            float Cr((float x, float y) p, (float x, float y) q, (float x, float y) r) => (q.x - p.x) * (r.y - p.y) - (q.y - p.y) * (r.x - p.x);
            const float e = 1e-5f;
            if ((Math.Abs(a.x - c.x) < e && Math.Abs(a.y - c.y) < e) || (Math.Abs(a.x - d.x) < e && Math.Abs(a.y - d.y) < e) ||
                (Math.Abs(b.x - c.x) < e && Math.Abs(b.y - c.y) < e) || (Math.Abs(b.x - d.x) < e && Math.Abs(b.y - d.y) < e)) return false;   // shared end point
            var d1 = Cr(a, b, c); var d2 = Cr(a, b, d); var d3 = Cr(c, d, a); var d4 = Cr(c, d, b);
            return d1 * d2 < -1e-9f && d3 * d4 < -1e-9f;
        }

        [Test]
        public void BuildFromContent_EdgesDoNotCross()
        {
            var m = new FaceMesh();
            m.BuildFromContent(Picture(4), W, H, 1);
            var segs = m.Segments;
            var crossings = 0;
            for (var i = 0; i < segs.Count; i++)
                for (var j = i + 1; j < segs.Count; j++)
                    if (Cross(segs[i].from, segs[i].to, segs[j].from, segs[j].to)) crossings++;
            Assert.AreEqual(0, crossings, "a triangulation has no crossing edges");
        }

        [Test]
        public void BuildFromContent_NoisyPicture_EdgesDoNotCross()
        {
            var rnd = new Random(9);
            var lum = new float[W * H];
            for (var y = 0; y < H; y++)
                for (var x = 0; x < W; x++)
                    lum[y * W + x] = 0.5f + 0.25f * (float)Math.Sin(x * 0.3) * (float)Math.Cos(y * 0.25) + 0.15f * (float)rnd.NextDouble();
            var m = new FaceMesh();
            m.BuildFromContent(lum, W, H, 2);
            var segs = m.Segments;
            var crossings = 0;
            for (var i = 0; i < segs.Count; i++)
                for (var j = i + 1; j < segs.Count; j++)
                    if (Cross(segs[i].from, segs[i].to, segs[j].from, segs[j].to)) crossings++;
            Assert.AreEqual(0, crossings, "crossings in " + segs.Count + " edges");
        }

        [Test]
        public void BuildFromContent_RebuildReplacesTheOldMesh()
        {
            var m = new FaceMesh();
            m.BuildFromContent(Picture(3), W, H, 1);
            var first = m.Segments.Count;
            m.BuildFromContent(Picture(3), W, H, 1);
            Assert.AreEqual(first, m.Segments.Count);
        }
    }
}
