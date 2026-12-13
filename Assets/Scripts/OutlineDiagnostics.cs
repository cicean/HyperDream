#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using Meta.XR;
using UnityEngine;
using UnityEngine.Rendering;

namespace HyperDream
{
    // The in-memory image is also the source of the corresponding inference.
    sealed class OutlineDiagnostics
    {
        readonly Transform parent;
        readonly PassthroughCameraAccess camera;
        readonly List<Vector4> displayedSegments = new List<Vector4>();
        readonly float[][] overlays = new float[2][];
        GameObject root, panel, maskPanel;
        Material imageMaterial, maskMaterial;
        Texture2D frame, maskTexture;
        Mesh maskMesh;
        ContourOutline outline;
        ShadowText label;
        int mode, captureId, boundaryCount;
        float maskPad;
        Rect crop;
        Pose capturePose;
        string captureLabel, targetName;

        public bool WantsCapture { get; private set; }
        public bool WantsCrop { get; private set; }
        public bool Pending { get; private set; }
        public bool AwaitingDisplay { get; private set; }
        public bool HoldScan => Pending || AwaitingDisplay;
        public bool Showing => frame != null && !Pending && !AwaitingDisplay;
        public ContourFilter FullFrameContour { get; } = new ContourFilter();
        public bool IsTarget(int id) => Pending && captureId == id;
        public bool IsAwaitingDisplay(int id) => AwaitingDisplay && captureId == id;

        public OutlineDiagnostics(Transform parent, PassthroughCameraAccess camera)
        {
            this.parent = parent;
            this.camera = camera;
        }

        public void Update(int nextMode, bool cropRequested)
        {
            nextMode = Mathf.Clamp(nextMode, 0, 4);
            if (nextMode == mode) return;
            var oldMode = mode;
            mode = nextMode;
            if (mode == 0) { Clear(); return; }
            if (oldMode == 0)
            {
                WantsCapture = true;
                WantsCrop = cropRequested;
                Debug.Log("[HyperDream] outline diagnostic armed; waiting for a scanned object");
            }
            Show();
        }

        public async Awaitable<Texture> Begin(Texture source, Pose pose, Rect sourceCrop, int id, string name)
        {
            WantsCapture = false;
            Pending = true;
            captureId = id;
            targetName = name;
            crop = sourceCrop;
            capturePose = pose;
            displayedSegments.Clear();
            captureLabel = $"LEFT CAMERA FRAME - NOT LIVE VIEW\n{targetName}  {camera.Timestamp.ToUniversalTime():HH:mm:ss.fff} UTC\n" +
                $"CROP {crop.x:F2},{crop.y:F2} {crop.width:F2}x{crop.height:F2}";
            if (!SystemInfo.supportsAsyncGPUReadback)
            {
                Abort("asynchronous camera readback is not supported");
                return null;
            }
            // GetTexture's native texture is updated on the render thread; a synchronous Blit can read the previous image.
            var request = AsyncGPUReadback.Request(source, 0, TextureFormat.RGBA32);
            while (!request.done) await Awaitable.NextFrameAsync();
            if (!Pending) return null;
            if (request.hasError)
            {
                Abort("camera readback failed");
                return null;
            }
            frame = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false) { name = "OutlineDiagnosticFrame" };
            frame.LoadRawTextureData(request.GetData<byte>());
            frame.Apply(false, true);
            return frame;
        }

        bool TryViewport(Vector3 world, Pose pose, out Vector2 uv)
        {
            uv = default;
            if ((Quaternion.Inverse(pose.rotation) * (world - pose.position)).z <= 0f) return false;
            uv = camera.WorldToViewportPoint(world, pose);
            return true;
        }

        public void Complete(int id, float[] mask, int size, Rect box, float pad, float level, float[] trace, float[] snapped)
        {
            if (!Pending || id != captureId) return;
            var boundary = OutlineDiagnosticCoordinates.MaskBoundary(mask, size, level);
            boundaryCount = 0;
            foreach (var pixel in boundary) if (pixel.a != 0) boundaryCount++;
            maskTexture = new Texture2D(size, size, TextureFormat.RGBA32, false, true)
            {
                name = "OutlineDiagnosticMask",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            maskTexture.SetPixels32(boundary);
            maskTexture.Apply(false, true);
            maskPad = pad;
            overlays[0] = trace == null ? null : OutlineDiagnosticCoordinates.ToFullView(trace, box, crop);
            overlays[1] = snapped == null ? null : OutlineDiagnosticCoordinates.ToFullView(snapped, box, crop);
            // Only the full-frame contour is already relative to the tracked display box.
            if (!WantsCrop) FullFrameContour.Replace(snapped);
            Pending = false;
            AwaitingDisplay = true;
        }

        public void CaptureDisplay(ObjectHighlight highlight)
        {
            if (!AwaitingDisplay) return;
            var world = new List<Vector3>();
            highlight?.CopyRenderedSegments(world);
            for (var i = 0; i + 1 < world.Count; i += 2)
            {
                if (!TryViewport(world[i], capturePose, out var a) || !TryViewport(world[i + 1], capturePose, out var b)) continue;
                displayedSegments.Add(new Vector4(a.x, a.y, b.x, b.y));
            }
            if (displayedSegments.Count == 0)
                Debug.LogWarning("[HyperDream] outline diagnostic: captured object has no visible displayed outline");
            AwaitingDisplay = false;
            FullFrameContour.Clear();
            Debug.Log($"[HyperDream] outline diagnostic captured {targetName} #{captureId}, eye left, crop {crop}, {displayedSegments.Count} displayed segments");
            Show();
        }

        void Show()
        {
            if (mode == 0 || frame == null || Pending || AwaitingDisplay) return;
            if (panel == null)
            {
                root = new GameObject("OutlineDiagnosticRoot");
                root.transform.SetParent(parent, false);
                panel = GameObject.CreatePrimitive(PrimitiveType.Quad);
                UnityEngine.Object.Destroy(panel.GetComponent<Collider>());
                panel.name = "OutlineDiagnostic";
                panel.transform.SetParent(root.transform, false);
                panel.transform.localPosition = new Vector3(0f, 0f, 0.9f);
                panel.transform.localScale = new Vector3(0.9f, 0.675f, 1f);
                imageMaterial = new Material(Shader.Find("Sprites/Default")) { renderQueue = 3000 };
                panel.GetComponent<Renderer>().sharedMaterial = imageMaterial;
                maskPanel = new GameObject("OutlineDiagnosticMask");
                maskPanel.transform.SetParent(root.transform, false);
                maskMesh = new Mesh { name = "OutlineDiagnosticMask" };
                maskPanel.AddComponent<MeshFilter>().sharedMesh = maskMesh;
                maskMaterial = new Material(Shader.Find("Sprites/Default")) { renderQueue = 3010 };
                maskPanel.AddComponent<MeshRenderer>().sharedMaterial = maskMaterial;
                outline = new ContourOutline(root.transform);
                label = new ShadowText(root.transform, "OutlineDiagnosticLabel", 0.0035f, TextAnchor.LowerLeft);
            }
            panel.SetActive(true);
            imageMaterial.mainTexture = frame;
            var ll = new Vector3(-0.45f, -0.3375f, 0.9f);
            var ur = new Vector3(0.45f, 0.3375f, 0.9f);
            var names = new[] { "MASK", "TRACE", "SNAP", "DISPLAY (SAME INPUT SHAPE)" };
            maskPanel.SetActive(mode == 1);
            if (mode == 1)
            {
                outline.SetActive(false);
                var x0 = ll.x + 0.9f * crop.x;
                var x1 = x0 + 0.9f * crop.width;
                var y0 = ll.y + 0.675f * crop.y;
                var y1 = y0 + 0.675f * crop.height;
                maskMesh.Clear();
                maskMesh.vertices = new[] { new Vector3(x0, y0, 0.898f), new Vector3(x1, y0, 0.898f), new Vector3(x0, y1, 0.898f), new Vector3(x1, y1, 0.898f) };
                maskMesh.uv = new[] { new Vector2(0f, maskPad), new Vector2(1f, maskPad), new Vector2(0f, 1f - maskPad), new Vector2(1f, 1f - maskPad) };
                maskMesh.triangles = new[] { 0, 2, 1, 2, 3, 1 };
                maskMesh.RecalculateBounds();
                maskMaterial.mainTexture = maskTexture;
            }
            else if (mode < 4) outline.Set(ll, ur, overlays[mode - 2], null, 1f, 1f);
            else outline.SetSegments(ll, ur, displayedSegments, 1f, 1f);
            var status = mode == 1 && boundaryCount == 0 ? " (NO MASK BOUNDARY)" :
                mode > 1 && mode < 4 && overlays[mode - 2] == null ? " (NO CONTOUR)" :
                mode == 4 && displayedSegments.Count == 0 ? " (NO VISIBLE LINE)" : "";
            label.Set($"{names[mode - 1]}{status}\n{captureLabel}", new Vector3(-0.45f, 0.345f, 0.895f));
            var count = mode == 1 ? boundaryCount : mode < 4 ? (overlays[mode - 2]?.Length ?? 0) / 2 : displayedSegments.Count;
            Debug.Log($"[HyperDream] outline diagnostic layer {names[mode - 1]}, {count} {(mode == 1 ? "pixels" : mode < 4 ? "points" : "segments")}");
        }

        public void Abort(string reason)
        {
            Debug.LogWarning("[HyperDream] outline diagnostic: " + reason);
            Clear();
        }

        public void Clear()
        {
            Pending = false;
            AwaitingDisplay = false;
            FullFrameContour.Clear();
            WantsCapture = false;
            for (var i = 0; i < overlays.Length; i++) overlays[i] = null;
            displayedSegments.Clear();
            if (frame != null) { UnityEngine.Object.Destroy(frame); frame = null; }
            if (maskTexture != null) { UnityEngine.Object.Destroy(maskTexture); maskTexture = null; }
            if (outline != null) { outline.Destroy(); outline = null; }
            if (imageMaterial != null) { UnityEngine.Object.Destroy(imageMaterial); imageMaterial = null; }
            if (maskMaterial != null) { UnityEngine.Object.Destroy(maskMaterial); maskMaterial = null; }
            if (maskMesh != null) { UnityEngine.Object.Destroy(maskMesh); maskMesh = null; }
            if (root != null) { UnityEngine.Object.Destroy(root); root = null; }
            panel = maskPanel = null;
            label = null;
        }
    }
}
#endif
