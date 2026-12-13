#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using Meta.XR;
using UnityEngine;
using UnityEngine.Rendering;

namespace HyperDream
{
    /// <summary>
    /// Development-only registration trial (tuning `outlineStereoCorners`): finds the scanned object's silhouette corners in the
    /// left camera, matches each in the right camera along its epipolar line, and leaves a world-space cross at the triangulated
    /// point. Because the cross lives in the room, each display eye renders it from its own pose, so a recording of both eyes shows
    /// whether registration alone lands on the real corner.
    /// </summary>
    sealed class StereoCornerProbe
    {
        const int Steps = 121;
        const int HalfPatch = 6;
        const int Points = 32;
        const float InlierBand = 0.08f;
        const int MinInliers = 6;
        const float LocalBand = 0.12f;     // a point's depth against the median of its neighbours along the loop
        const float GlobalBand = 0.4f;     // and against the whole object's median
        const float FarDepth = 3f;         // beyond this, a shallow object gets one consensus depth
        bool pending;
        int shownTrack = -1;

        /// <summary>The track whose stereo-placed loop is on screen, or -1. While set, the fixed-plane outline is not drawn.</summary>
        public int ShownTrack => roomLoop != null ? shownTrack : -1;

        /// <summary>Drops the loop when the scan moves to another track or the target is lost.</summary>
        public void Track(int track)
        {
            if (track != shownTrack) Hide();
        }
        float retryAt;
        readonly List<LineRenderer> marks = new List<LineRenderer>();
        Material material;
        LineRenderer outlineLine;
        // The loop in the room (per-point stereo depth), redrawn every frame on each eye's own camera image.
        Vector3[] roomLoop;
        readonly LineRenderer[] eyeLines = new LineRenderer[2];
        Vector3[] eyeBuffer;

        public async void TrySample(PassthroughCameraAccess left, PassthroughCameraAccess right, OutlineQuad quad,
            float[] contour, int track, string label)
        {
            if (pending || Time.unscaledTime < retryAt || contour == null || contour.Length < 8) return;
            retryAt = Time.unscaledTime + 0.5f;
            var skew = (right.Timestamp - left.Timestamp).TotalMilliseconds;
            if (!SystemInfo.supportsAsyncGPUReadback || left.Timestamp == default || right.Timestamp == default) return;
            if (Math.Abs(skew) > 5)
            {
                Debug.Log($"[HyperDream] stereo corners track={track} skew={skew:F1}ms rejected: unsynced pair");
                return;
            }
            var lp = left.GetCameraPose();
            var rp = right.GetCameraPose();
            var lt = left.GetTexture();
            var rt = right.GetTexture();
            if (lp.rotation == default || rp.rotation == default || lt == null || rt == null) return;
            int lw = lt.width, lh = lt.height, rw = rt.width, rh = rt.height;

            var corners = new List<Vector2>();
            var outline = new List<Vector2>();
            var centroid = Vector2.zero;
            foreach (var p in Resample(contour, Points))
            {
                var v = (Vector2)left.WorldToViewportPoint(quad.Point(p.x, p.y), lp);
                corners.Add(v);
                centroid += v;
            }
            for (var i = 0; i + 1 < contour.Length; i += 2)
                outline.Add(left.WorldToViewportPoint(quad.Point(contour[i], contour[i + 1]), lp));
            centroid /= corners.Count;
            var outlineArc = ArcFractions(contour);

            var forward = lp.rotation * Vector3.forward;
            Vector3 AxialRay(Vector2 uv)
            {
                var ray = left.ViewportPointToRay(uv, lp);
                return ray.direction / Vector3.Dot(ray.direction, forward);
            }
            var samples = new List<(Vector2 corner, Vector2 point, Vector3 cornerRay, (Vector2 c, Vector2 dx, Vector2 dy)[] cand, float arc)>();
            for (var ci = 0; ci < corners.Count; ci++)
            {
                var corner = corners[ci];
                var inward = centroid - corner;
                var pixels = Vector2.Scale(inward, new Vector2(lw, lh)).magnitude;
                if (pixels < 3 * HalfPatch) continue;
                var point = corner + inward * (HalfPatch / pixels);
                point = new Vector2((Mathf.Floor(point.x * lw) + 0.5f) / lw, (Mathf.Floor(point.y * lh) + 0.5f) / lh);
                var direction = AxialRay(point);
                var directionX = AxialRay(point + new Vector2(1f / lw, 0f));
                var directionY = AxialRay(point + new Vector2(0f, 1f / lh));
                Vector2 Project(Vector3 ray, float depth) => right.WorldToViewportPoint(lp.position + ray * depth, rp);
                var cand = new (Vector2 c, Vector2 dx, Vector2 dy)[Steps];
                for (var i = 0; i < Steps; i++)
                {
                    var z = Depth(i);
                    var c = Project(direction, z);
                    cand[i] = (c, Project(directionX, z) - c, Project(directionY, z) - c);
                }
                samples.Add((corner, point, AxialRay(corner), cand, (float)ci / corners.Count));
            }
            if (samples.Count == 0) return;

            pending = true;
            try
            {
                var lq = AsyncGPUReadback.Request(lt, 0, TextureFormat.RGBA32);
                var rq = AsyncGPUReadback.Request(rt, 0, TextureFormat.RGBA32);
                Color32[] ldata = null, rdata = null;
                var timeout = Time.realtimeSinceStartup + 1f;
                while (ldata == null || rdata == null)
                {
                    if ((ldata == null && lq.hasError) || (rdata == null && rq.hasError) || Time.realtimeSinceStartup > timeout) return;
                    if (ldata == null && lq.done) ldata = lq.GetData<Color32>().ToArray();
                    if (rdata == null && rq.done) rdata = rq.GetData<Color32>().ToArray();
                    if (ldata == null || rdata == null) await Awaitable.NextFrameAsync();
                }

                var found = new List<(Vector3 world, float z, float score, float arc)>();
                var log = new System.Text.StringBuilder();
                foreach (var s in samples)
                {
                    var lx = Mathf.FloorToInt(s.point.x * lw);
                    var ly = Mathf.FloorToInt(s.point.y * lh);
                    if (lx < HalfPatch || ly < HalfPatch || lx >= lw - HalfPatch || ly >= lh - HalfPatch) { log.Append(" edge"); continue; }
                    var template = Template(ldata, lw, lx, ly);
                    if (template == null) { log.Append(" flat"); continue; }
                    var scores = new float[Steps];
                    var best = -1;
                    for (var i = 0; i < Steps; i++)
                    {
                        var p = s.cand[i];
                        scores[i] = Correlation(template, rdata, rw, rh, new Vector2(p.c.x * rw - 0.5f, p.c.y * rh - 0.5f),
                            Vector2.Scale(p.dx, new Vector2(rw, rh)), Vector2.Scale(p.dy, new Vector2(rw, rh)));
                        if (best < 0 || scores[i] > scores[best]) best = i;
                    }
                    if (best <= 0 || best >= Steps - 1 || scores[best] < 0.8f) { log.Append($" weak{scores[Mathf.Max(best, 0)]:F2}"); continue; }
                    var ambiguous = false;
                    for (var i = 0; i < Steps && !ambiguous; i++)
                    {
                        var sep = Vector2.Scale(s.cand[i].c - s.cand[best].c, new Vector2(rw, rh));
                        ambiguous = sep.sqrMagnitude >= 16f && scores[i] >= scores[best] - 0.05f;
                    }
                    if (ambiguous) { log.Append($" ambiguous{scores[best]:F2}"); continue; }
                    var z = Depth(best);
                    found.Add((lp.position + s.cornerRay * z, z, scores[best], s.arc));
                    log.Append($" {z:F2}m/{scores[best]:F2}");
                }
                var depths = found.ConvertAll(f => f.z);
                depths.Sort();
                var median = depths.Count > 0 ? depths[depths.Count / 2] : 0f;
                // Per-point consensus: a depth must agree with its neighbours along the loop and roughly with the whole object.
                var inliers = new List<(Vector3 world, float z, float score, float arc)>();
                for (var i = 0; i < found.Count; i++)
                {
                    var near = new List<float>();
                    for (var k = -2; k <= 2; k++) if (k != 0 && found.Count > 1) near.Add(found[(i + k + found.Count) % found.Count].z);
                    near.Sort();
                    var local = near.Count > 0 ? near[near.Count / 2] : found[i].z;
                    if (Mathf.Abs(found[i].z - local) <= LocalBand * local && Mathf.Abs(found[i].z - median) <= GlobalBand * median)
                        inliers.Add(found[i]);
                }
                var spread = 0f;
                foreach (var f in inliers) spread = Mathf.Max(spread, Mathf.Abs(f.z - median) / median);
                var accepted = inliers.Count >= MinInliers && inliers.Count * 2 >= found.Count;
                var consensus = median >= FarDepth && spread <= InlierBand;
                Debug.Log($"[HyperDream] stereo contour {label} track={track} skew={skew:F1}ms " +
                    $"baseline={Vector3.Distance(lp.position, rp.position):F3}m points={samples.Count} matched={found.Count} " +
                    $"inliers={inliers.Count} median={median:F2}m spread={spread * 100f:F1}% {(consensus ? "consensus" : "per-point")} " +
                    $"{(accepted ? "accepted" : "rejected")}:{log}");
                if (!accepted) return;
                var loopWorld = new List<Vector3>(outline.Count);
                for (var i = 0; i < outline.Count; i++)
                    loopWorld.Add(lp.position + AxialRay(outline[i]) * (consensus ? median : DepthAt(inliers, outlineArc[i])));
                shownTrack = track;
                roomLoop = loopWorld.ToArray();
            }
            finally { pending = false; }
        }

        void Show(List<(Vector3 world, float z, float score, float arc)> found, List<Vector3> loop, float depth)
        {
            if (material == null) material = new Material(Shader.Find("Sprites/Default")) { color = Color.white, renderQueue = 3010 };
            while (marks.Count < found.Count * 2)
            {
                var go = new GameObject("StereoCornerMark");
                var line = go.AddComponent<LineRenderer>();
                line.sharedMaterial = material;
                line.useWorldSpace = true;
                line.positionCount = 2;
                line.startColor = line.endColor = Color.white;
                marks.Add(line);
            }
            if (outlineLine == null)
            {
                outlineLine = new GameObject("StereoContourLoop").AddComponent<LineRenderer>();
                outlineLine.sharedMaterial = material;
                outlineLine.useWorldSpace = true;
                outlineLine.loop = true;
                outlineLine.startColor = outlineLine.endColor = Color.white;
            }
            outlineLine.enabled = true;
            outlineLine.positionCount = loop.Count;
            outlineLine.SetPositions(loop.ToArray());
            outlineLine.startWidth = outlineLine.endWidth = 0.0015f * depth;
            for (var i = 0; i < marks.Count; i++) marks[i].enabled = i < found.Count * 2;
            for (var i = 0; i < found.Count; i++)
            {
                var (world, z, _, _) = found[i];
                var size = 0.012f * z;
                var width = 0.0015f * z;
                var head = Camera.main != null ? Camera.main.transform : null;
                var rightDir = head != null ? head.right : Vector3.right;
                var upDir = head != null ? head.up : Vector3.up;
                Set(marks[i * 2], world - rightDir * size, world + rightDir * size, width);
                Set(marks[i * 2 + 1], world - upDir * size, world + upDir * size, width);
            }
        }

        static void Set(LineRenderer line, Vector3 a, Vector3 b, float width)
        {
            line.SetPosition(0, a);
            line.SetPosition(1, b);
            line.startWidth = line.endWidth = width;
        }

        /// <summary>
        /// Draws the loop on each eye's feed quad at the loop's position in that eye's latest camera image. Each eye sees only its
        /// own camera image, so a line at the image position of the edge fits that eye at any distance; depth only moves the loop
        /// from the left image into the right one and follows head motion since the frame the loop was found in.
        /// </summary>
        public void Draw(CameraFrameDisplay display)
        {
            if (roomLoop == null || display == null) { HideEyeLines(); return; }
            if (material == null) material = new Material(Shader.Find("Sprites/Default")) { color = Color.white, renderQueue = 3010 };
            var shader = Shader.Find("HyperDream/EyeLine");
            if (eyeBuffer == null || eyeBuffer.Length != roomLoop.Length) eyeBuffer = new Vector3[roomLoop.Length];
            for (var eye = 0; eye < 2; eye++)
            {
                var cam = eye == 0 ? display.LeftCamera : display.RightCamera;
                var quad = eye == 0 ? display.LeftQuad : display.RightQuad;
                if (cam == null || quad == null || shader == null) continue;
                var pose = cam.GetCameraPose();
                if (pose.rotation == default) continue;
                var line = eyeLines[eye];
                if (line == null)
                {
                    line = new GameObject(eye == 0 ? "EyeLoopLeft" : "EyeLoopRight").AddComponent<LineRenderer>();
                    var m = new Material(shader);
                    m.SetFloat("_Eye", eye);
                    line.sharedMaterial = m;
                    line.useWorldSpace = true;
                    line.loop = true;
                    line.startColor = line.endColor = Color.white;
                    eyeLines[eye] = line;
                }
                var plane = display.Distance * 0.98f;
                for (var i = 0; i < roomLoop.Length; i++)
                {
                    var uv = (Vector2)cam.WorldToViewportPoint(roomLoop[i], pose);
                    eyeBuffer[i] = quad.TransformPoint(display.HeadPoint(cam, uv.x, uv.y, plane));
                }
                line.enabled = true;
                line.positionCount = eyeBuffer.Length;
                line.SetPositions(eyeBuffer);
                line.startWidth = line.endWidth = 0.0018f * plane;
            }
        }

        void HideEyeLines()
        {
            foreach (var l in eyeLines) if (l != null) l.enabled = false;
        }

        public void Hide()
        {
            roomLoop = null;
            HideEyeLines();
            foreach (var m in marks) if (m != null) m.enabled = false;
            if (outlineLine != null) outlineLine.enabled = false;
            shownTrack = -1;
        }

        // Depth at a position along the loop, linear between the nearest inliers on either side (inliers are in loop order).
        static float DepthAt(List<(Vector3 world, float z, float score, float arc)> inliers, float arc)
        {
            var n = inliers.Count;
            for (var i = 0; i < n; i++)
            {
                var a = inliers[i];
                var b = inliers[(i + 1) % n];
                var span = b.arc - a.arc;
                if (span <= 0f) span += 1f;
                var offset = arc - a.arc;
                if (offset < 0f) offset += 1f;
                if (offset <= span) return Mathf.Lerp(a.z, b.z, span > 1e-5f ? offset / span : 0f);
            }
            return inliers[0].z;
        }

        static float[] ArcFractions(float[] contour)
        {
            var n = contour.Length / 2;
            var result = new float[n];
            var total = 0f;
            for (var i = 0; i < n; i++)
            {
                result[i] = total;
                var j = (i + 1) % n;
                total += Vector2.Distance(new Vector2(contour[2 * i], contour[2 * i + 1]), new Vector2(contour[2 * j], contour[2 * j + 1]));
            }
            if (total > 0f) for (var i = 0; i < n; i++) result[i] /= total;
            return result;
        }

        static List<Vector2> Resample(float[] contour, int count)
        {
            var n = contour.Length / 2;
            var cumulative = new float[n + 1];
            for (var i = 0; i < n; i++)
            {
                var j = (i + 1) % n;
                cumulative[i + 1] = cumulative[i] + Vector2.Distance(new Vector2(contour[2 * i], contour[2 * i + 1]), new Vector2(contour[2 * j], contour[2 * j + 1]));
            }
            var result = new List<Vector2>(count);
            var k = 0;
            for (var s = 0; s < count; s++)
            {
                var target = cumulative[n] * s / count;
                while (k < n - 1 && cumulative[k + 1] < target) k++;
                var j = (k + 1) % n;
                var t = cumulative[k + 1] > cumulative[k] ? (target - cumulative[k]) / (cumulative[k + 1] - cumulative[k]) : 0f;
                result.Add(Vector2.Lerp(new Vector2(contour[2 * k], contour[2 * k + 1]), new Vector2(contour[2 * j], contour[2 * j + 1]), t));
            }
            return result;
        }

        static float Depth(int index) => 1f / Mathf.Lerp(1f / 8f, 1f / 0.3f, (float)index / (Steps - 1));

        static float[] Template(Color32[] pixels, int width, int cx, int cy)
        {
            var count = (2 * HalfPatch + 1) * (2 * HalfPatch + 1);
            var values = new float[count];
            var index = 0;
            float sum = 0f, square = 0f;
            for (var y = -HalfPatch; y <= HalfPatch; y++)
                for (var x = -HalfPatch; x <= HalfPatch; x++)
                {
                    var value = Lum(pixels[(cy + y) * width + cx + x]);
                    values[index++] = value;
                    sum += value;
                    square += value * value;
                }
            var variance = square - sum * sum / count;
            if (variance < 25 * count) return null;
            var mean = sum / count;
            var scale = 1f / Mathf.Sqrt(variance);
            for (var i = 0; i < count; i++) values[i] = (values[i] - mean) * scale;
            return values;
        }

        static float Correlation(float[] template, Color32[] pixels, int width, int height, Vector2 center, Vector2 dx, Vector2 dy)
        {
            var margin = HalfPatch * (new Vector2(Mathf.Abs(dx.x), Mathf.Abs(dx.y)) + new Vector2(Mathf.Abs(dy.x), Mathf.Abs(dy.y)));
            if (center.x - margin.x < 0 || center.x + margin.x >= width - 1 ||
                center.y - margin.y < 0 || center.y + margin.y >= height - 1) return -1f;
            var index = 0;
            float sum = 0f, square = 0f, dot = 0f;
            for (var y = -HalfPatch; y <= HalfPatch; y++)
                for (var x = -HalfPatch; x <= HalfPatch; x++)
                {
                    var p = center + dx * x + dy * y;
                    var ix = Mathf.FloorToInt(p.x);
                    var iy = Mathf.FloorToInt(p.y);
                    var k = iy * width + ix;
                    var a = Mathf.Lerp(Lum(pixels[k]), Lum(pixels[k + 1]), p.x - ix);
                    var b = Mathf.Lerp(Lum(pixels[k + width]), Lum(pixels[k + width + 1]), p.x - ix);
                    var value = Mathf.Lerp(a, b, p.y - iy);
                    sum += value;
                    square += value * value;
                    dot += template[index++] * value;
                }
            var variance = square - sum * sum / template.Length;
            return variance >= 25 * template.Length ? dot / Mathf.Sqrt(variance) : -1f;
        }

        static float Lum(Color32 color) => 0.299f * color.r + 0.587f * color.g + 0.114f * color.b;
    }
}
#endif
