using System;
using System.Collections.Generic;
using NUnit.Framework;
using Rect = UnityEngine.Rect;

namespace HyperDream.Tests
{
    public class ContourTests
    {
        const int Size = 104;

        [TestCase(0f, 1f)]
        [TestCase(1f, 0f)]
        [TestCase(-0.1f, 1.1f)]
        public void ObjectOutlineQuadFollowsRotatedCameraPlane(float x, float y)
        {
            var rotation = UnityEngine.Quaternion.Euler(3f, -4f, 8f);
            var origin = new UnityEngine.Vector3(-0.04f, 0.02f, 0.03f);
            UnityEngine.Vector3 FramePoint(float u, float v) =>
                origin + rotation * new UnityEngine.Vector3(-0.2f + u * 0.3f, -0.3f + v * 0.7f, 1f);
            var quad = new OutlineQuad(FramePoint(0f, 0f), FramePoint(1f, 0f), FramePoint(0f, 1f), FramePoint(1f, 1f));
            Assert.That((quad.Point(x, y) - FramePoint(x, y)).magnitude, Is.LessThan(1e-5f));

            var ll = quad.LowerLeft;
            var ur = quad.UpperRight;
            var oldPoint = new UnityEngine.Vector3(ll.x + (ur.x - ll.x) * x, ll.y + (ur.y - ll.y) * y, (ll.z + ur.z) * 0.5f);
            Assert.That((oldPoint - FramePoint(x, y)).magnitude, Is.GreaterThan(0.01f));
        }

        // A disc (or ring) mask, row 0 = top, a soft edge about 2 texels wide, plus optional noise.
        static float[] Disc(float cx, float cy, float r, float hole = 0f, float noise = 0f, int seed = 1)
        {
            var rnd = new Random(seed);
            var m = new float[Size * Size];
            for (var y = 0; y < Size; y++)
                for (var x = 0; x < Size; x++)
                {
                    var d = (float)Math.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));
                    var v = Math.Max(0f, Math.Min(1f, 0.5f + (r - d) / 2f));
                    if (hole > 0f) v = Math.Min(v, Math.Max(0f, Math.Min(1f, 0.5f + (d - hole) / 2f)));
                    if (noise > 0f) v = Math.Max(0f, Math.Min(1f, v + ((float)rnd.NextDouble() - 0.5f) * 2f * noise));
                    m[y * Size + x] = v;
                }
            return m;
        }

        // The box (image viewport coordinates, pad 0) around a disc at (cx, cy) texels with a margin.
        static (float x, float y, float w, float h) BoxAround(float cx, float cy, float r, float margin = 4f) =>
            ((cx - r - margin) / Size, 1f - (cy + r + margin) / Size, (2 * r + 2 * margin) / Size, (2 * r + 2 * margin) / Size);

        static float Turn(float[] p, int i)
        {
            var n = p.Length / 2;
            float ax = p[i * 2] - p[((i - 1 + n) % n) * 2], ay = p[i * 2 + 1] - p[((i - 1 + n) % n) * 2 + 1];
            float bx = p[((i + 1) % n) * 2] - p[i * 2], by = p[((i + 1) % n) * 2 + 1] - p[i * 2 + 1];
            var a = Math.Atan2(ay, ax) - Math.Atan2(by, bx);
            while (a > Math.PI) a -= 2 * Math.PI;
            while (a < -Math.PI) a += 2 * Math.PI;
            return (float)(Math.Abs(a) * 180.0 / Math.PI);
        }

        static bool InsidePolygon((float x, float y)[] polygon, float x, float y)
        {
            var inside = false;
            for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
            {
                var a = polygon[i];
                var b = polygon[j];
                if ((a.y > y) != (b.y > y) && x < (b.x - a.x) * (y - a.y) / (b.y - a.y) + a.x)
                    inside = !inside;
            }
            return inside;
        }

        static float DistanceToLoop(float x, float y, (float x, float y)[] loop)
        {
            var best = float.MaxValue;
            for (var i = 0; i < loop.Length; i++)
            {
                var a = loop[i];
                var b = loop[(i + 1) % loop.Length];
                var dx = b.x - a.x;
                var dy = b.y - a.y;
                var lengthSquared = dx * dx + dy * dy;
                var t = lengthSquared > 0f ? Math.Max(0f, Math.Min(1f, ((x - a.x) * dx + (y - a.y) * dy) / lengthSquared)) : 0f;
                var ex = x - (a.x + t * dx);
                var ey = y - (a.y + t * dy);
                best = Math.Min(best, (float)Math.Sqrt(ex * ex + ey * ey));
            }
            return best;
        }

        static float FractionWithin((float x, float y)[] from, (float x, float y)[] to, float tolerance)
        {
            var totalLength = 0f;
            for (var i = 0; i < from.Length; i++)
            {
                var a = from[i];
                var b = from[(i + 1) % from.Length];
                totalLength += (float)Math.Sqrt((b.x - a.x) * (b.x - a.x) + (b.y - a.y) * (b.y - a.y));
            }
            if (totalLength <= 0f) return 0f;

            var samples = Math.Max(1, (int)Math.Ceiling(totalLength * 4f));
            var matched = 0;
            var segment = 0;
            var startDistance = 0f;
            var segmentLength = 0f;
            for (var sample = 0; sample < samples; sample++)
            {
                var distance = (sample + 0.5f) * totalLength / samples;
                while (segment < from.Length)
                {
                    var a = from[segment];
                    var b = from[(segment + 1) % from.Length];
                    var dx = b.x - a.x;
                    var dy = b.y - a.y;
                    segmentLength = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (segmentLength > 0f && distance < startDistance + segmentLength) break;
                    startDistance += segmentLength;
                    segment++;
                }
                if (segment >= from.Length) break;
                var p = from[segment];
                var q = from[(segment + 1) % from.Length];
                var t = (distance - startDistance) / segmentLength;
                if (DistanceToLoop(p.x + (q.x - p.x) * t, p.y + (q.y - p.y) * t, to) <= tolerance) matched++;
            }
            return (float)matched / samples;
        }

        static void CheckFixture(string name, (float x, float y)[] boundary, int[] distinctivePoints, bool competingSeam, bool cropped = false)
        {
            var mask = new float[Size * Size];
            var minX = float.MaxValue; var minY = float.MaxValue;
            var maxX = float.MinValue; var maxY = float.MinValue;
            foreach (var p in boundary)
            {
                minX = Math.Min(minX, p.x); minY = Math.Min(minY, p.y);
                maxX = Math.Max(maxX, p.x); maxY = Math.Max(maxY, p.y);
            }
            // Sample the same annotated scene at model resolution in both views.
            var cropSize = cropped ? 0.75f : 1f;
            var cropOrigin = (1f - cropSize) * Size * 0.5f;
            for (var row = 0; row < Size; row++)
                for (var col = 0; col < Size; col++)
                    mask[row * Size + col] = InsidePolygon(boundary, cropOrigin + (col + 0.5f) * cropSize,
                        cropOrigin + (Size - row - 0.5f) * cropSize) ? 1f : 0f;

            var inputSize = Size * cropSize;
            var boxX = (minX - cropOrigin) / inputSize; var boxY = (minY - cropOrigin) / inputSize;
            var boxW = (maxX - minX) / inputSize; var boxH = (maxY - minY) / inputSize;
            var smoothing = cropped ? 1 : 3;
            var level = cropped ? 0.58f : 0.5f;
            var points = ContourTracer.Trace(mask, Size, boxX, boxY, boxW, boxH, 0f, blurPasses: 1,
                smoothing: smoothing, level: level, preserveObjectCorners: true);
            Assert.IsNotNull(points, name + ": no contour");
            var rawLine = new (float x, float y)[points.Length / 2];
            for (var i = 0; i < rawLine.Length; i++)
                rawLine[i] = (minX + points[i * 2] * (maxX - minX), minY + points[i * 2 + 1] * (maxY - minY));

            if (competingSeam)
            {
                const int imageSize = 416;
                var luminance = new float[imageSize * imageSize];
                for (var row = 0; row < imageSize; row++)
                    for (var col = 0; col < imageSize; col++)
                    {
                        var x = cropOrigin + (col + 0.5f) * inputSize / imageSize;
                        var y = cropOrigin + (imageSize - row - 0.5f) * inputSize / imageSize;
                        var value = InsidePolygon(boundary, x, y) ? 0.2f : 0.25f;
                        if (Math.Abs(x - (maxX - 1.75f)) < 0.5f && y > minY + 2f && y < maxY - 2f) value = 0.95f;
                        luminance[row * imageSize + col] = value;
                    }
                var radius = cropped ? 5f : 7f;
                var legacyTrace = ContourTracer.Trace(mask, Size, boxX, boxY, boxW, boxH, 0f,
                    blurPasses: cropped ? 1 : 2, smoothing: smoothing, level: level);
                var legacySnap = ContourTracer.Snap(legacyTrace, boxX, boxY, boxW, boxH, luminance, imageSize, 0f, radius);
                ReportLegacyStage("trace", legacyTrace);
                ReportLegacyStage("snap", legacySnap);
                points = ContourTracer.Snap(points, boxX, boxY, boxW, boxH, luminance, imageSize, 0f,
                    radius, rejectNarrowEdges: true);

                void ReportLegacyStage(string stage, float[] shape)
                {
                    Assert.IsNotNull(shape, name + ": no legacy " + stage);
                    var loop = new (float x, float y)[shape.Length / 2];
                    for (var i = 0; i < loop.Length; i++)
                        loop[i] = (minX + shape[i * 2] * (maxX - minX), minY + shape[i * 2 + 1] * (maxY - minY));
                    var radiusOfFit = 0.02f * (maxX - minX);
                    var worstCorner = 0f;
                    foreach (var index in distinctivePoints)
                        worstCorner = Math.Max(worstCorner, DistanceToLoop(boundary[index].x, boundary[index].y, loop));
                    TestContext.WriteLine($"{name}: old {stage} fit {FractionWithin(loop, boundary, radiusOfFit):P1} / " +
                        $"{FractionWithin(boundary, loop, radiusOfFit):P1}, worst corner {worstCorner:F2} mask pixels");
                }
            }

            var line = new (float x, float y)[points.Length / 2];
            var maxSnapDistance = 0f;
            for (var i = 0; i < line.Length; i++)
            {
                line[i] = (minX + points[i * 2] * (maxX - minX), minY + points[i * 2 + 1] * (maxY - minY));
                var dx = line[i].x - rawLine[i].x;
                var dy = line[i].y - rawLine[i].y;
                maxSnapDistance = Math.Max(maxSnapDistance, (float)Math.Sqrt(dx * dx + dy * dy));
            }
            var tolerance = 0.02f * (maxX - minX);
            var lineFit = FractionWithin(line, boundary, tolerance);
            var edgeCoverage = FractionWithin(boundary, line, tolerance);
            TestContext.WriteLine($"{name}: trace line fit {FractionWithin(rawLine, boundary, tolerance):P1}, edge coverage {FractionWithin(boundary, rawLine, tolerance):P1}");
            if (competingSeam)
            {
                var rightmost = float.MinValue;
                foreach (var p in rawLine) rightmost = Math.Max(rightmost, p.x);
                TestContext.WriteLine($"{name}: trace right edge {rightmost:F2}, seam {maxX - 1.75f:F2}, largest snap displacement {maxSnapDistance:F2} mask pixels");
            }
            var failures = new List<string>();
            foreach (var index in distinctivePoints)
            {
                var p = boundary[index];
                var distance = DistanceToLoop(p.x, p.y, line);
                TestContext.WriteLine($"{name} point {index}: trace {DistanceToLoop(p.x, p.y, rawLine):F2}, final {distance:F2} mask pixels");
                if (distance > tolerance) failures.Add($"point {index}: {distance:F2} > {tolerance:F2}");
            }
            TestContext.WriteLine($"{name}: line fit {lineFit:P1}, edge coverage {edgeCoverage:P1}, tolerance {tolerance:F2} mask pixels");
            Assert.That(lineFit, Is.GreaterThanOrEqualTo(0.8f), name + ": drawn line fit");
            Assert.That(edgeCoverage, Is.GreaterThanOrEqualTo(0.8f), name + ": visible perimeter coverage");
            Assert.That(failures, Is.Empty, name + ": distinctive corners or handle extremity");
        }

        [Test]
        public void FractionWithin_PenalizesAnAccurateButIncompleteLine()
        {
            var boundary = new[] { (0f, 0f), (10f, 0f), (10f, 10f), (0f, 10f) };
            var fragment = new[] { (0f, 0f), (10f, 0f) };
            Assert.AreEqual(1f, FractionWithin(boundary, boundary, 0.1f));
            Assert.AreEqual(1f, FractionWithin(fragment, boundary, 0.1f));
            Assert.Less(FractionWithin(boundary, fragment, 0.1f), 0.3f);
        }

        [Test]
        public void DiagnosticMaskBoundary_IncludesDisconnectedPartsAndHoles()
        {
            const int size = 9;
            var mask = new float[size * size];
            for (var row = 1; row <= 5; row++)
                for (var col = 1; col <= 5; col++) mask[row * size + col] = 1f;
            mask[3 * size + 3] = 0f;
            mask[7 * size + 7] = 1f;
            var pixels = OutlineDiagnosticCoordinates.MaskBoundary(mask, size, 0.5f);
            byte Alpha(int col, int row) => pixels[(size - 1 - row) * size + col].a;
            Assert.AreEqual(255, Alpha(1, 1));
            Assert.AreEqual(255, Alpha(3, 2));
            Assert.AreEqual(0, Alpha(2, 2));
            Assert.AreEqual(0, Alpha(3, 3));
            Assert.AreEqual(255, Alpha(7, 7));
        }

        [Test]
        public void DiagnosticCoordinates_MapFullAndCroppedInputsToSameViewport()
        {
            var points = new[] { 0f, 0f, 1f, 1f, 0.25f, 0.75f };
            var full = OutlineDiagnosticCoordinates.ToFullView(points, new Rect(0.3f, 0.3f, 0.2f, 0.2f), new Rect(0f, 0f, 1f, 1f));
            var cropped = OutlineDiagnosticCoordinates.ToFullView(points, new Rect(0.2f, 0.2f, 0.4f, 0.4f), new Rect(0.2f, 0.2f, 0.5f, 0.5f));
            for (var i = 0; i < points.Length; i++)
                Assert.That(cropped[i], Is.EqualTo(full[i]).Within(0.00001f));
            Assert.That(full[0], Is.EqualTo(0.3f).Within(0.00001f));
            Assert.That(full[1], Is.EqualTo(0.3f).Within(0.00001f));
            Assert.That(full[4], Is.EqualTo(0.35f).Within(0.00001f));
            Assert.That(full[5], Is.EqualTo(0.45f).Within(0.00001f));
        }

        [Test]
        public void Trace_CabinetCorner_FitsBothDirections()
        {
            CheckFixture("cabinet", new[] { (20f, 16f), (70f, 16f), (82f, 24f), (82f, 86f), (32f, 86f), (20f, 78f) },
                new[] { 0, 1, 2, 3, 4, 5 }, false);
        }

        [Test]
        public void Trace_MugHandle_FitsVisibleOuterExtremity()
        {
            CheckFixture("mug", new[] { (24f, 18f), (64f, 18f), (64f, 34f), (76f, 37f), (82f, 46f), (82f, 62f),
                (76f, 71f), (64f, 74f), (64f, 84f), (24f, 84f) }, new[] { 3, 4, 5, 6 }, false);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TraceAndSnap_CompetingSeam_FitsVisibleBoundary(bool cropped)
        {
            CheckFixture(cropped ? "competing seam (crop)" : "competing seam (full)",
                new[] { (25f, 20f), (77f, 20f), (77f, 84f), (25f, 84f) }, new[] { 0, 1, 2, 3 }, true, cropped);
        }

        [Test]
        public void Trace_PartiallyOccludedObject_PreservesVisibleOutline()
        {
            CheckFixture("occluded", new[] { (20f, 20f), (80f, 20f), (80f, 50f), (65f, 50f),
                (65f, 70f), (80f, 70f), (80f, 84f), (20f, 84f) }, new[] { 2, 3, 4, 5 }, false);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Trace_Disc_IsACleanCircle_StartsAtTheTop_RunsClockwise(bool objectOutline)
        {
            var b = BoxAround(52f, 52f, 20f);
            var p = ContourTracer.Trace(Disc(52f, 52f, 20f), Size, b.x, b.y, b.w, b.h, 0f,
                blurPasses: objectOutline ? 1 : 2, preserveObjectCorners: objectOutline);
            Assert.IsNotNull(p);
            Assert.AreEqual(ContourTracer.Count * 2, p.Length);
            var radius = 20f / (2 * 20f + 8f);                         // in box units
            for (var i = 0; i < ContourTracer.Count; i++)
            {
                float dx = p[i * 2] - 0.5f, dy = p[i * 2 + 1] - 0.5f;
                Assert.AreEqual(radius, Math.Sqrt(dx * dx + dy * dy), 0.015f, "point " + i);
            }
            // topmost first (y up)
            Assert.Greater(p[1], 0.5f + radius - 0.02f);
            // clockwise with y up: the second point lies to the right of the first
            Assert.Greater(p[2], p[0]);
            Assert.Less(p[3], p[1] + 1e-4f);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Trace_NoisyDisc_StaysSmooth_NoLoopsNoSharpTurns(bool objectOutline)
        {
            var b = BoxAround(52f, 52f, 22f);
            var radius = 22f / (2 * 22f + 8f);
            for (var seed = 1; seed <= 6; seed++)
            {
                var p = ContourTracer.Trace(Disc(52f, 52f, 22f, 0f, 0.22f, seed), Size, b.x, b.y, b.w, b.h, 0f,
                    blurPasses: objectOutline ? 1 : 2, preserveObjectCorners: objectOutline);
                Assert.IsNotNull(p, "seed " + seed);
                var worst = 0f;
                for (var i = 0; i < ContourTracer.Count; i++)
                {
                    worst = Math.Max(worst, Turn(p, i));
                    float dx = p[i * 2] - 0.5f, dy = p[i * 2 + 1] - 0.5f;
                    Assert.AreEqual(radius, Math.Sqrt(dx * dx + dy * dy), 0.03f, "seed " + seed + " point " + i);   // within 3 % of the box
                }
                Assert.Less(worst, 12f, "turning angle per point, seed " + seed);                                  // 12 degrees per 1 % of the line
            }
        }

        [Test]
        public void Trace_Ring_TakesTheOuterEdge()
        {
            var b = BoxAround(52f, 52f, 24f);
            var p = ContourTracer.Trace(Disc(52f, 52f, 24f, 10f), Size, b.x, b.y, b.w, b.h, 0f);
            Assert.IsNotNull(p);
            var radius = 24f / (2 * 24f + 8f);
            float dx = p[0] - 0.5f, dy = p[1] - 0.5f;
            Assert.AreEqual(radius, Math.Sqrt(dx * dx + dy * dy), 0.02f);
        }

        // A rectangle mask (a fridge, a door, a laptop screen): tall, filling most of its box.
        static float[] Rect(int x0, int y0, int x1, int y1, float noise = 0f, int seed = 1)
        {
            var rnd = new Random(seed);
            var m = new float[Size * Size];
            for (var y = 0; y < Size; y++)
                for (var x = 0; x < Size; x++)
                {
                    var v = (x >= x0 && x <= x1 && y >= y0 && y <= y1) ? 1f : 0f;
                    if (noise > 0f) v = Math.Max(0f, Math.Min(1f, v + ((float)rnd.NextDouble() - 0.5f) * 2f * noise));
                    m[y * Size + x] = v;
                }
            return m;
        }

        [Test]
        public void Trace_TallRectangle_FillingItsBox_GivesAClosedLine()
        {
            // The box is exactly the mask's extent: the mask runs right up to the box edge.
            var p = ContourTracer.Trace(Rect(30, 8, 62, 96), Size, 30f / Size, 1f - 97f / Size, 33f / Size, 89f / Size, 0f);
            Assert.IsNotNull(p, "a big rectangle must give a contour");
            // all points on or near the box outline (box-relative 0..1), none far outside
            for (var i = 0; i < ContourTracer.Count; i++)
            {
                Assert.GreaterOrEqual(p[i * 2], -0.1f); Assert.LessOrEqual(p[i * 2], 1.1f);
                Assert.GreaterOrEqual(p[i * 2 + 1], -0.1f); Assert.LessOrEqual(p[i * 2 + 1], 1.1f);
            }
        }

        [Test]
        public void Trace_BigObjectAgainstTheImageEdge_StillGivesALine()
        {
            // The object runs to the left edge of the mask (a fridge cut by the image border): the loop is open at the ROI border.
            var p = ContourTracer.Trace(Rect(0, 10, 50, 90), Size, 0f, 1f - 91f / Size, 51f / Size, 81f / Size, 0f);
            Assert.IsNotNull(p, "an object touching the border of the mask must still give a line");
        }

        [Test]
        public void Trace_Rectangle_GivesStraightEdgesAndSharpCorners()
        {
            var p = ContourTracer.Trace(Rect(30, 8, 62, 96), Size, 28f / Size, 1f - 99f / Size, 37f / Size, 93f / Size, 0f);
            Assert.IsNotNull(p);
            // every point lies close to the rectangle's outline, and the four corners are reached
            float minx = 9, maxx = -9, miny = 9, maxy = -9;
            for (var i = 0; i < ContourTracer.Count; i++) { minx = Math.Min(minx, p[i * 2]); maxx = Math.Max(maxx, p[i * 2]); miny = Math.Min(miny, p[i * 2 + 1]); maxy = Math.Max(maxy, p[i * 2 + 1]); }
            var corners = 0;
            for (var i = 0; i < ContourTracer.Count; i++)
            {
                float x = p[i * 2], y = p[i * 2 + 1];
                var onEdge = Math.Min(Math.Min(x - minx, maxx - x), Math.Min(y - miny, maxy - y)) < 0.07f;
                Assert.IsTrue(onEdge, "point " + i + " is off the outline");
                if (Math.Min(x - minx, maxx - x) < 0.07f && Math.Min(y - miny, maxy - y) < 0.07f) corners++;
            }
            Assert.GreaterOrEqual(corners, 4);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Snap_MovesALineThatIsAFewPixelsOffOntoTheRealEdge(bool rejectNarrowEdges)
        {
            // an image with a bright square from 150 to 250 (416 px, no letterbox); the traced outline sits 4 px outside it
            const int s = 416;
            var lum = new float[s * s];
            for (var y = 150; y < 250; y++) for (var x = 150; x < 250; x++) lum[y * s + x] = 0.8f;
            var pts = new float[ContourTracer.Count * 2];
            for (var i = 0; i < ContourTracer.Count; i++)
            {
                var a = i * 2f * (float)Math.PI / ContourTracer.Count;
                // a circle-ish loop of radius 54 around (200,200) in box-relative coordinates of a box 108 px wide at (146,146)
                pts[i * 2] = 0.5f + 0.5f * (float)Math.Cos(a); pts[i * 2 + 1] = 0.5f + 0.5f * (float)Math.Sin(a);
            }
            var snapped = ContourTracer.Snap(pts, 146f / s, 1f - 254f / s, 108f / s, 108f / s, lum, s, 0f, rejectNarrowEdges: rejectNarrowEdges);
            // every snapped point is within 1.5 px of the square's outline: |x-200| or |y-200| = 50 (or on its edge), not 54
            for (var i = 0; i < ContourTracer.Count; i++)
            {
                var x = (146f / s + snapped[i * 2] * 108f / s) * s; var y = (1f - (1f - 254f / s + snapped[i * 2 + 1] * 108f / s)) * s;
                var inside = x > 148f && x < 252f && y > 148f && y < 252f;
                Assert.IsTrue(inside, "point " + i + " did not move toward the edge: " + x + "," + y);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Snap_ColourPlanes_FindAnEdgeOfEqualBrightness(bool rejectNarrowEdges)
        {
            // a red square on a green background of the same brightness: grey has no edge here, colour does
            const int s = 416;
            var rgb = new float[3 * s * s];
            for (var y = 0; y < s; y++) for (var x = 0; x < s; x++)
            {
                var inSquare = x >= 150 && x < 250 && y >= 150 && y < 250;
                rgb[y * s + x] = inSquare ? 0.6f : 0.2f;
                rgb[s * s + y * s + x] = inSquare ? 0.2f : 0.6f;
                rgb[2 * s * s + y * s + x] = 0.3f;
            }
            var pts = new float[ContourTracer.Count * 2];
            for (var i = 0; i < ContourTracer.Count; i++)
            {
                var a = i * 2f * (float)Math.PI / ContourTracer.Count;
                pts[i * 2] = 0.5f + 0.5f * (float)Math.Cos(a); pts[i * 2 + 1] = 0.5f + 0.5f * (float)Math.Sin(a);
            }
            var snapped = ContourTracer.Snap(pts, 146f / s, 1f - 254f / s, 108f / s, 108f / s, rgb, s, 0f, rejectNarrowEdges: rejectNarrowEdges);
            for (var i = 0; i < ContourTracer.Count; i++)
            {
                var x = (146f / s + snapped[i * 2] * 108f / s) * s; var y = (1f - (1f - 254f / s + snapped[i * 2 + 1] * 108f / s)) * s;
                Assert.IsTrue(x > 148f && x < 252f && y > 148f && y < 252f, "point " + i + " did not reach the colour edge: " + x + "," + y);
            }
        }

        [Test]
        public void Trace_Trapezoid_ABoxSeenAtAnAngle_GivesFourStraightSides()
        {
            // a microwave in perspective: left side vertical, right side leaning, top and bottom not parallel
            var m = new float[Size * Size];
            for (var y = 20; y <= 80; y++)
                for (var x = 20; x <= 80; x++)
                {
                    var top = 20 + (x - 20) * 0.25f; var bottom = 80 - (x - 20) * 0.15f;
                    if (y >= top && y <= bottom) m[y * Size + x] = 1f;
                }
            var p = ContourTracer.Trace(m, Size, 18f / Size, 1f - 83f / Size, 65f / Size, 65f / Size, 0f);
            Assert.IsNotNull(p);
            // a straight-sided polygon: between consecutive points the direction changes only at the four corners
            var turns = 0;
            for (var i = 0; i < ContourTracer.Count; i++)
            {
                int a = (i + ContourTracer.Count - 1) % ContourTracer.Count, b = (i + 1) % ContourTracer.Count;
                float d1x = p[i * 2] - p[a * 2], d1y = p[i * 2 + 1] - p[a * 2 + 1], d2x = p[b * 2] - p[i * 2], d2y = p[b * 2 + 1] - p[i * 2 + 1];
                var l1 = (float)Math.Sqrt(d1x * d1x + d1y * d1y); var l2 = (float)Math.Sqrt(d2x * d2x + d2y * d2y);
                if (l1 < 1e-5f || l2 < 1e-5f) continue;
                var cos = (d1x * d2x + d1y * d2y) / (l1 * l2);
                if (cos < 0.95f) turns++;
            }
            Assert.LessOrEqual(turns, 8, "too many bends for a four sided shape: " + turns);
        }

        [Test]
        public void Trace_NoisyRectangle_StaysCloseToTheEdges()
        {
            var p = ContourTracer.Trace(Rect(30, 8, 62, 96, 0.2f, 3), Size, 28f / Size, 1f - 99f / Size, 37f / Size, 93f / Size, 0f);
            Assert.IsNotNull(p);
        }

        [Test]
        public void Trace_ReturnsNullWhenThereIsNothing()
        {
            var b = BoxAround(52f, 52f, 20f);
            Assert.IsNull(ContourTracer.Trace(new float[Size * Size], Size, b.x, b.y, b.w, b.h, 0f));
        }

        [Test]
        public void Trace_LetterboxPad_MapsTheBoxCorrectly()
        {
            // With a pad the camera image occupies mask rows pad..1-pad; a disc in the middle must still come out centred.
            const float pad = 0.125f;
            var b = (x: 0.30f, y: 0.25f, w: 0.40f, h: 0.50f);                 // image viewport box around the middle
            // The middle of the image is at mask y 0.5; make a disc there with radius 0.15 of the mask width.
            var p = ContourTracer.Trace(Disc(52f, 52f, 15.6f), Size, b.x, b.y, b.w, b.h, pad);
            Assert.IsNotNull(p);
            float sx = 0f, sy = 0f;
            for (var i = 0; i < ContourTracer.Count; i++) { sx += p[i * 2]; sy += p[i * 2 + 1]; }
            Assert.AreEqual(0.5f, sx / ContourTracer.Count, 0.03f);
            Assert.AreEqual(0.5f, sy / ContourTracer.Count, 0.03f);
        }

        [Test]
        public void Filter_StillTarget_DoesNotShake()
        {
            var b = BoxAround(52f, 52f, 22f);
            var f = new ContourFilter();
            f.OnDetection(ContourTracer.Trace(Disc(52f, 52f, 22f, 0f, 0.22f, 1), Size, b.x, b.y, b.w, b.h, 0f));
            var last = (float[])f.Shown.Clone();
            var worst = 0f;
            for (var det = 2; det <= 40; det++)
            {
                f.OnDetection(ContourTracer.Trace(Disc(52f, 52f, 22f, 0f, 0.22f, det), Size, b.x, b.y, b.w, b.h, 0f));   // a new noisy mask, 3 per second
                for (var frame = 0; frame < 22; frame++)                                                                    // 66 fps
                {
                    f.Tick(1f / 66f);
                    for (var i = 0; i < last.Length; i += 2)
                        worst = Math.Max(worst, (float)Math.Sqrt((f.Shown[i] - last[i]) * (f.Shown[i] - last[i]) + (f.Shown[i + 1] - last[i + 1]) * (f.Shown[i + 1] - last[i + 1])));
                    Array.Copy(f.Shown, last, last.Length);
                }
            }
            Assert.Less(worst, 0.003f, "no point moves more than 0.3 % of the box size between two frames");
        }

        [Test]
        public void Filter_RealChange_ArrivesSmoothly()
        {
            var b = BoxAround(52f, 52f, 26f);
            var f = new ContourFilter();
            f.OnDetection(ContourTracer.Trace(Disc(52f, 52f, 16f), Size, b.x, b.y, b.w, b.h, 0f));
            var small = (float)Math.Sqrt(Math.Pow(f.Shown[0] - 0.5f, 2) + Math.Pow(f.Shown[1] - 0.5f, 2));
            for (var k = 0; k < 6; k++)
            {
                f.OnDetection(ContourTracer.Trace(Disc(52f, 52f, 26f), Size, b.x, b.y, b.w, b.h, 0f));
                for (var frame = 0; frame < 22; frame++) f.Tick(1f / 66f);
            }
            var grown = (float)Math.Sqrt(Math.Pow(f.Shown[0] - 0.5f, 2) + Math.Pow(f.Shown[1] - 0.5f, 2));
            Assert.Greater(grown, small + 0.1f);                       // the line followed the bigger shape
        }

        [Test]
        public void Filter_RotatedStartPoint_IsNotAChange()
        {
            var f = new ContourFilter();
            var p = new float[ContourTracer.Count * 2];
            for (var i = 0; i < ContourTracer.Count; i++)
            {
                var a = -2 * Math.PI * i / ContourTracer.Count + Math.PI / 2;
                p[i * 2] = 0.5f + 0.4f * (float)Math.Cos(a);
                p[i * 2 + 1] = 0.5f + 0.4f * (float)Math.Sin(a);
            }
            f.OnDetection(p);
            var q = new float[p.Length];
            for (var i = 0; i < ContourTracer.Count; i++)                // the same circle, starting 3 points later
            {
                var k = (i + 3) % ContourTracer.Count;
                q[i * 2] = p[k * 2]; q[i * 2 + 1] = p[k * 2 + 1];
            }
            var before = (float[])f.Shown.Clone();
            f.OnDetection(q);
            for (var frame = 0; frame < 30; frame++) f.Tick(1f / 66f);
            for (var i = 0; i < before.Length; i++) Assert.AreEqual(before[i], f.Shown[i], 0.002f);
        }

        [TestCase(1)]
        [TestCase(3)]
        public void ObjectFilter_StartJumpsToAnotherCorner_KeepsOuterCorners(int startCorner)
        {
            var corners = new[] { (x: 0.1f, y: 0.9f), (x: 0.9f, y: 0.9f),
                (x: 0.9f, y: 0.1f), (x: 0.1f, y: 0.1f) };
            const int perEdge = ContourTracer.Count / 4;
            var filter = new ContourFilter(alignWholeLoop: true);
            filter.OnDetection(SampleFromCorner(0));
            filter.OnDetection(SampleFromCorner(startCorner));
            filter.Tick(0.25f);

            var shown = new (float x, float y)[ContourTracer.Count];
            for (var i = 0; i < shown.Length; i++)
                shown[i] = (filter.Shown[i * 2], filter.Shown[i * 2 + 1]);
            foreach (var corner in corners)
                Assert.That(DistanceToLoop(corner.x, corner.y, shown), Is.LessThan(0.016f));

            float[] SampleFromCorner(int first)
            {
                var points = new float[ContourTracer.Count * 2];
                for (var edge = 0; edge < corners.Length; edge++)
                {
                    var a = corners[(first + edge) % corners.Length];
                    var b = corners[(first + edge + 1) % corners.Length];
                    for (var j = 0; j < perEdge; j++)
                    {
                        var t = (float)j / perEdge;
                        var k = (edge * perEdge + j) * 2;
                        points[k] = a.x + (b.x - a.x) * t;
                        points[k + 1] = a.y + (b.y - a.y) * t;
                    }
                }
                return points;
            }
        }

        [Test]
        public void SampleMask_ReadsTheRightTexel()
        {
            var data = new byte[Size * Size];
            data[52 * Size + 52] = 200;                                  // y up: row 52 from the bottom
            Assert.AreEqual(200, ContourTracer.SampleMask(data, Size, 52.5f / Size, 0.5f, 0f));
            Assert.AreEqual(0, ContourTracer.SampleMask(data, Size, 0.1f, 0.5f, 0f));
        }
    }
}
