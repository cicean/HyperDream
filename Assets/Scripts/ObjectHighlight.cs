using UnityEngine;

namespace HyperDream
{
    /// <summary>
    /// The scan presentation of the object being scanned, as in the reference clip: a thin white outline that flashes (dashed where occluded),
    /// "SCAN LEVEL n" counter, "VISUAL: MODEL n NAME" under the outline, an ANALYSIS table beside it and "ASSESS: SUITABLE".
    /// Text types in on the schedule of ObjectScan, with a click per character.
    /// </summary>
    class ObjectHighlight
    {
        readonly GameObject root;

        readonly ContourOutline contour;
        /// <summary>Brackets and a scan line on the object's box, as in the reference clip, instead of a line along its edge:
        /// both eyes see the same box, so a few centimetres of offset still reads as a lock on the object.</summary>
        public static bool BracketTargets = false;
        /// <summary>Set while a stereo-placed loop stands in for the fixed-plane outline (development trial).</summary>
        public bool SuppressOutline;
        readonly Transform[] brackets = new Transform[9];
        readonly ShadowText scanLevel, label, analysis, assess;
        string lastLabel, lastTable, lastLevel;
        int labelShown, tableShown;
        bool assessShown;
        int boundId = -1;
        string fullLabel, fullTable;

        public ObjectHighlight(Transform parent)
        {
            root = new GameObject("ObjectHighlight");
            root.transform.SetParent(parent, false);
            contour = new ContourOutline(root.transform);
            var barMaterial = new Material(Shader.Find("Sprites/Default")) { color = TerminatorHud.LineColor, renderQueue = 3010 };
            for (var i = 0; i < brackets.Length; i++)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Object.Destroy(q.GetComponent<Collider>());
                q.name = "Bracket";
                q.transform.SetParent(root.transform, false);
                var r = q.GetComponent<MeshRenderer>();
                r.sharedMaterial = barMaterial;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                brackets[i] = q.transform;
            }
            scanLevel = new ShadowText(root.transform, "ScanLevel", 0.0042f, TextAnchor.LowerLeft);
            label = new ShadowText(root.transform, "Visual", 0.0042f, TextAnchor.UpperLeft);
            analysis = new ShadowText(root.transform, "Analysis", 0.0036f, TextAnchor.UpperLeft);
            assess = new ShadowText(root.transform, "Assess", 0.0036f, TextAnchor.UpperLeft);
        }

        public void Hide() => root.SetActive(false);

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public void CopyRenderedSegments(System.Collections.Generic.List<Vector3> worldSegments) => contour.CopyRenderedSegments(worldSegments);
#endif

        public void Destroy()
        {
            contour.Destroy();
            Object.Destroy(root);
        }

        /// <summary>
        /// Corners in head space on the feed plane. `outline` is the target's steady contour (box-relative; the line is drawn in the
        /// outline); `scanTime` runs from the start of the scan and drives the outline and typing; `hidden` marks the contour points behind a nearer target.
        /// </summary>
        /// <summary>
        /// The object as a low-poly solid: its silhouette simplified to a few corners, an inner copy pulled towards the middle, and the
        /// edges that join them, so the outline reads as the faceted shell of the object's shape.
        /// </summary>
        void BuildFacets(float[] pts)
        {
            cuboid.Clear();
            var n = pts.Length / 2;
            var loop = new System.Collections.Generic.List<(float x, float y)>(n);
            for (var i = 0; i < n; i++) loop.Add((pts[i * 2], pts[i * 2 + 1]));
            var poly = HyperDream.ContourTracer.FitPolygon(loop, 0.025f, 28, false);
            if (poly == null)
            {
                poly = new System.Collections.Generic.List<(float x, float y)>();
                for (var i = 0; i < n; i += 4) poly.Add(loop[i]);
            }
            var m = poly.Count;
            if (m < 3) return;
            float cx = 0f, cy = 0f;
            foreach (var v in poly) { cx += v.x; cy += v.y; }
            cx /= m; cy /= m;
            var inner = new Vector2[m];
            for (var i = 0; i < m; i++) inner[i] = new Vector2(cx + (poly[i].x - cx) * 0.55f, cy + (poly[i].y - cy) * 0.55f);
            for (var i = 0; i < m; i++)                                   // the shell
            {
                var a = poly[i]; var b = poly[(i + 1) % m];
                cuboid.Add(new Vector4(a.x, a.y, b.x, b.y));
            }
            for (var i = 0; i < m; i++)                                   // the facets between shell and core: a spoke and a diagonal each
            {
                var a = poly[i];
                cuboid.Add(new Vector4(a.x, a.y, inner[i].x, inner[i].y));
                cuboid.Add(new Vector4(a.x, a.y, inner[(i + 1) % m].x, inner[(i + 1) % m].y));
            }
            for (var i = 0; i < m; i++)                                   // the core
                cuboid.Add(new Vector4(inner[i].x, inner[i].y, inner[(i + 1) % m].x, inner[(i + 1) % m].y));
        }

        readonly System.Collections.Generic.List<Vector4> cuboid = new System.Collections.Generic.List<Vector4>();

        /// <summary>Front face and the three edges that run back to the rear face (the hidden ones are left out), in box-relative coordinates.</summary>
        void BuildCuboid(float w, float h)
        {
            cuboid.Clear();
            if (w <= 0f || h <= 0f) return;
            var depth = 0.16f * Mathf.Min(w, h);
            float kx = depth / w, ky = depth / h;              // the rear face is shifted up and to the right by this much
            float fx = 1f - kx, fy = 1f - ky;                  // the front face
            // front face
            cuboid.Add(new Vector4(0f, 0f, fx, 0f)); cuboid.Add(new Vector4(fx, 0f, fx, fy));
            cuboid.Add(new Vector4(fx, fy, 0f, fy)); cuboid.Add(new Vector4(0f, fy, 0f, 0f));
            // edges back: top-left, top-right, bottom-right
            cuboid.Add(new Vector4(0f, fy, kx, 1f)); cuboid.Add(new Vector4(fx, fy, 1f, 1f)); cuboid.Add(new Vector4(fx, 0f, 1f, ky));
            // rear face: top and right edges
            cuboid.Add(new Vector4(kx, 1f, 1f, 1f)); cuboid.Add(new Vector4(1f, 1f, 1f, ky));
        }

        public void Set(Vector3 lowerLeft, Vector3 upperRight, int id, int classId, ContourFilter outline, bool[] hidden, float scanTime, float alpha, OutlineQuad? quad)
        {
            if (alpha <= 0f) { root.SetActive(false); return; }
            root.SetActive(true);
            if (id != boundId)
            {
                boundId = id;
                fullLabel = ObjectScan.Label(id, classId);
                fullTable = "ANALYSIS:   MATCH:\n" + string.Join("\n", ObjectScan.Table(id));
                lastLabel = lastTable = lastLevel = null;
                labelShown = tableShown = 0;
                assessShown = false;
            }

            var z = (lowerLeft.z + upperRight.z) * 0.5f;
            float x0 = lowerLeft.x, y0 = lowerLeft.y, x1 = upperRight.x, y1 = upperRight.y;
            // The outline is the silhouette from the segmentation mask; the shader maps the quad onto the mask.
            // As in the film: one thin white line along the object's own silhouette (the car roof, the motorbike's handlebars), flashed once.
            var points = outline != null && outline.Has ? outline.Shown : null;
            var progress = ObjectScan.OutlineProgress(scanTime);
            var outlineAlpha = SuppressOutline ? 0f : alpha * ObjectScan.OutlineAlpha(scanTime);
            if (BracketTargets)
            {
                contour.Set(lowerLeft, upperRight, null, null, 0f, 0f);
                SetBrackets(x0, y0, x1, y1, z, scanTime);
            }
            else
            {
                if (quad.HasValue) contour.SetQuad(quad.Value, points, hidden, progress, outlineAlpha);
                else contour.Set(lowerLeft, upperRight, points, hidden, progress, outlineAlpha);
            }

            // Scan level counter above the top-left corner.
            var lvl = ObjectScan.ShowCounter(scanTime) ? "SCAN LEVEL  " + ObjectScan.ScanLevel(id, scanTime) : "";
            if (lvl != lastLevel) { lastLevel = lvl; scanLevel.SetText(lvl); }
            scanLevel.SetPosition(new Vector3(x0, y1 + 0.012f, z));

            // Visual label under the box, typed in.
            Type(label, fullLabel, scanTime, ObjectScan.LabelAt, ObjectScan.LabelSeconds, ref labelShown, ref lastLabel);
            label.SetPosition(new Vector3(x0, y0 - 0.010f, z));

            // Analysis table to the right of the box.
            Type(analysis, fullTable, scanTime, ObjectScan.TableAt, ObjectScan.TableSeconds, ref tableShown, ref lastTable);
            analysis.SetPosition(new Vector3(x1 + 0.015f, y1, z));

            var showAssess = ObjectScan.ShowAssess(scanTime);
            if (showAssess && !assessShown) HudTypeSound.Done();
            assessShown = showAssess;
            assess.SetText(showAssess ? "ASSESS: SUITABLE" : "");
            assess.SetPosition(new Vector3(x1 + 0.015f, y1 - 0.145f, z));
        }

        // Corner brackets that close onto the box in about a quarter of a second, and a line that sweeps down it while it is scanned.
        void SetBrackets(float x0, float y0, float x1, float y1, float z, float scanTime)
        {
            var grow = 1f + 0.5f * Mathf.Exp(-scanTime * 12f);
            var cx = (x0 + x1) * 0.5f; var cy = (y0 + y1) * 0.5f;
            x0 = cx + (x0 - cx) * grow; x1 = cx + (x1 - cx) * grow;
            y0 = cy + (y0 - cy) * grow; y1 = cy + (y1 - cy) * grow;
            float w = x1 - x0, h = y1 - y0;
            const float t = 0.004f;
            var c = Mathf.Clamp(Mathf.Min(w, h) * 0.22f, 0.02f, 0.12f);
            Bar(0, x0 + c / 2, y1, z, c, t); Bar(1, x0, y1 - c / 2, z, t, c);
            Bar(2, x1 - c / 2, y1, z, c, t); Bar(3, x1, y1 - c / 2, z, t, c);
            Bar(4, x0 + c / 2, y0, z, c, t); Bar(5, x0, y0 + c / 2, z, t, c);
            Bar(6, x1 - c / 2, y0, z, c, t); Bar(7, x1, y0 + c / 2, z, t, c);
            var sweep = Mathf.Repeat(scanTime / 1.4f, 1f);
            Bar(8, cx, y1 - h * sweep, z, w, t * 0.6f);
        }

        void Bar(int i, float x, float y, float z, float w, float h)
        {
            brackets[i].gameObject.SetActive(true);
            brackets[i].localPosition = new Vector3(x, y, z);
            brackets[i].localScale = new Vector3(w, h, 1f);
        }

        static void Type(ShadowText text, string full, float scanTime, float start, float seconds, ref int shown, ref string last)
        {
            var count = ObjectScan.Typed(full.Length, scanTime, start, seconds);
            if (count > shown) HudTypeSound.Typed();
            shown = count;
            var s = full.Substring(0, count);
            if (s == last) return;
            last = s;
            text.SetText(s);
        }
    }
}
