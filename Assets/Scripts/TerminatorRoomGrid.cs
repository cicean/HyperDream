using Meta.XR.EnvironmentDepth;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HyperDream
{
    /// <summary>
    /// Stereo depth-driven 3D object scanner for the Terminator filter.
    /// Samples an 11x11 grid of stereo depth points around the user's gaze, segments the physical 3D object there
    /// (separating it from tables/floors and rejecting bare walls), locks its world-space 3D bounding box, and
    /// renders true per-eye depth silhouettes, 90-degree crease edges, and a world-locked surface grid via shader.
    /// Works on any physical object (including boxes, appliances, cups) with zero stereo parallax drift.
    /// Living targets (people/animals) remain on the existing PersonDetector / LivingView path untouched.
    /// </summary>
    public class TerminatorRoomGrid : MonoBehaviour
    {
        public static TerminatorRoomGrid Instance { get; private set; }

        /// <summary>True when the depth scanner is active and replaces the old 2D object outline.</summary>
        public bool Suppresses2DOutline => enabledByFilter && material != null && sampler != null && LiveTuning.Get("useRoomMesh", 1f) >= 0.5f;

        /// <summary>True while a physical 3D object is actively locked and being scanned by stereo depth.</summary>
        public bool HasActiveLock => hasLock && !livingActive && enabledByFilter;
        public Vector3 LockedSize => measuredSize;
        public float LockedDistance => head != null && hasLock ? Vector3.Distance(head.position, boxCenter) : 0f;
        public float LockProgress => hasLock ? Mathf.Clamp01((Time.unscaledTime - lockStart) / DrawDuration) : 0f;
        public float LockElapsed => hasLock ? Time.unscaledTime - lockStart : 0f;
        public int LockId => lockId;

        const int Grid = 15;
        const int Count = Grid * Grid;
        const float HalfFovDeg = 18f;
        const float DrawDuration = 1.1f;
        const float HoldDuration = 3.2f;
        const float FadeDuration = 0.7f;
        const float TotalDuration = DrawDuration + HoldDuration + FadeDuration;

        static readonly int DepthTextureId = Shader.PropertyToID("_EnvironmentDepthTexture");

        ComputeShader sampler;
        int kernel;
        ComputeBuffer pointsBuffer, resultBuffer;
        readonly Vector4[] rayPts = new Vector4[Count];
        readonly Vector3[] worldPts = new Vector3[Count];
        readonly float[] depthVals = new float[Count];
        readonly Vector3[] normals = new Vector3[Count];
        readonly bool[] visited = new bool[Count];
        readonly Queue<int> bfs = new Queue<int>(Count);
        readonly List<int> cluster = new List<int>(Count);
        readonly List<Vector3> horizPts = new List<Vector3>(Count);

        Material material;
        GameObject sphereGo;
        EnvironmentDepthManager depth;
        Transform head, leftEye;

        bool enabledByFilter, livingActive, pending;
        Quaternion lastHeadRot;
        bool hasLastHeadRot;
        float steadyTime, nextProbe, nextLog, cooldownUntil;

        bool hasLock;
        Vector3 boxCenter, boxAxisX, boxAxisZ, boxHalf, measuredSize;
        float cutY;
        float lockStart;
        int lockId;
        bool hasCompleted;
        Vector3 completedCenter;
        float completedRadius;
        string lastNote = "idle";

        public void SetActive(bool on)
        {
            enabledByFilter = on;
            if (!on)
            {
                ClearLock();
                hasCompleted = false;
                if (sphereGo != null) sphereGo.SetActive(false);
            }
        }

        public void SetLivingActive(bool active)
        {
            livingActive = active;
            if (active && sphereGo != null) sphereGo.SetActive(false);
        }

        void Awake()
        {
            Instance = this;
            var shader = Shader.Find("HyperDream/TerminatorRoomGrid");
            if (shader == null) { Debug.LogWarning("[HyperDream] depth scan: shader missing"); enabled = false; return; }
            material = new Material(shader) { color = TerminatorHud.MeshColor };

            sampler = Resources.Load<ComputeShader>("HyperDreamDepthPoints");
            if (sampler == null || !SystemInfo.supportsComputeShaders)
            {
                Debug.LogWarning("[HyperDream] depth scan: compute not available");
                sampler = null;
                return;
            }
            kernel = sampler.FindKernel("Sample");
            pointsBuffer = new ComputeBuffer(Count, 16);
            resultBuffer = new ComputeBuffer(Count, 16);

            sphereGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphereGo.name = "TerminatorDepthSphere";
            sphereGo.transform.SetParent(transform, false);
            sphereGo.transform.localScale = Vector3.one * 8f;
            var col = sphereGo.GetComponent<Collider>();
            if (col != null) Destroy(col);
            var mr = sphereGo.GetComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            sphereGo.SetActive(false);
        }

        void ClearLock()
        {
            hasLock = false;
            if (material != null) material.SetFloat("_ScanOn", 0f);
        }

        void LateUpdate()
        {
            if (head == null)
            {
                var rig = FindFirstObjectByType<OVRCameraRig>();
                if (rig != null) { head = rig.centerEyeAnchor; leftEye = rig.leftEyeAnchor; }
                else if (Camera.main != null) { head = Camera.main.transform; leftEye = head; }
            }

            if (enabledByFilter)
            {
                if (depth == null) depth = FindAnyObjectByType<EnvironmentDepthManager>(FindObjectsInactive.Include);
                if (depth != null && !depth.enabled) depth.enabled = true;
            }

            var depthReady = depth != null && depth.IsDepthAvailable;
            if (depthReady)
            {
                var depthTex = Shader.GetGlobalTexture(DepthTextureId);
                if (depthTex != null && depthTex.filterMode != FilterMode.Point) depthTex.filterMode = FilterMode.Point;
            }

            var now = Time.unscaledTime;
            if (now >= nextLog)
            {
                nextLog = now + 5f;
                var sz = boxHalf * 2f;
                var dist = head != null && hasLock ? Vector3.Distance(head.position, boxCenter) : 0f;
                Debug.Log($"[HyperDream] depth scan: on={enabledByFilter} living={livingActive} depth={depthReady} lock={hasLock} size={sz.x * 100f:F0}x{sz.y * 100f:F0}x{sz.z * 100f:F0}cm dist={dist:F2}m cutY={cutY:F2} note={lastNote}");
            }

            if (!enabledByFilter || livingActive || material == null || sampler == null || head == null || !depthReady || LiveTuning.Get("useRoomMesh", 1f) < 0.5f)
            {
                if (sphereGo != null) sphereGo.SetActive(false);
                if (!enabledByFilter || !depthReady) ClearLock();
                return;
            }

            // Track head steadiness so fast turns never trigger a "flashlight" sweep.
            var dt = Mathf.Max(Time.unscaledDeltaTime, 0.001f);
            var angSpeed = hasLastHeadRot ? Quaternion.Angle(lastHeadRot, head.rotation) / dt : 999f;
            lastHeadRot = head.rotation;
            hasLastHeadRot = true;
            if (angSpeed < 25f) steadyTime += dt;
            else steadyTime = 0f;

            // Update active lock lifecycle.
            if (hasLock)
            {
                var elapsed = now - lockStart;
                var lookAngle = Vector3.Angle(head.forward, (boxCenter - head.position).normalized);
                if (elapsed >= TotalDuration || lookAngle > 45f)
                {
                    if (elapsed >= TotalDuration)
                    {
                        hasCompleted = true;
                        completedCenter = boxCenter;
                        completedRadius = Mathf.Max(boxHalf.x, Mathf.Max(boxHalf.y, boxHalf.z));
                    }
                    else
                    {
                        hasCompleted = false;
                    }
                    ClearLock();
                    cooldownUntil = now + 0.35f;
                    lastNote = lookAngle > 45f ? "looked away" : "scan complete";
                }
            }

            // Probe for a new 3D object at gaze centre when unlocked and gaze is steady.
            if (!hasLock && !pending && now >= cooldownUntil && now >= nextProbe && steadyTime >= 0.22f)
            {
                nextProbe = now + 0.2f;
                RequestProbe();
            }

            if (hasLock)
            {
                var elapsed = now - lockStart;
                var progress = Mathf.Clamp01(elapsed / DrawDuration);
                var fade = elapsed <= DrawDuration + HoldDuration
                    ? 1f
                    : Mathf.Clamp01(1f - (elapsed - DrawDuration - HoldDuration) / FadeDuration);

                sphereGo.transform.position = head.position;
                sphereGo.transform.rotation = Quaternion.identity;
                material.SetFloat("_ScanOn", 1f);
                material.SetFloat("_Progress", progress);
                material.SetFloat("_Fade", fade);
                material.SetFloat("_Spacing", Mathf.Max(0.02f, LiveTuning.Get("gridSpacing", 0.06f)));
                material.SetFloat("_Alpha", Mathf.Clamp01(LiveTuning.Get("gridAlpha", 0.92f)));
                material.SetVector("_BoxCenter", new Vector4(boxCenter.x, boxCenter.y, boxCenter.z, 0f));
                material.SetVector("_BoxAxisX", new Vector4(boxAxisX.x, 0f, boxAxisX.z, 0f));
                material.SetVector("_BoxAxisZ", new Vector4(boxAxisZ.x, 0f, boxAxisZ.z, 0f));
                material.SetVector("_BoxHalf", new Vector4(boxHalf.x, boxHalf.y, boxHalf.z, 0f));
                material.SetFloat("_CutY", cutY);
                if (!sphereGo.activeSelf) sphereGo.SetActive(true);
            }
            else if (sphereGo.activeSelf)
            {
                sphereGo.SetActive(false);
            }
        }

        void RequestProbe()
        {
            var mats = Shader.GetGlobalMatrixArray("_EnvironmentDepthReprojectionMatrices");
            if (mats == null || mats.Length < 2 || Shader.GetGlobalTexture(DepthTextureId) == null)
            {
                lastNote = "no depth matrices";
                return;
            }

            var eyePos = leftEye != null ? leftEye.position : head.position;
            var fwd = head.forward;
            var right = head.right;
            var up = head.up;
            var tanMax = Mathf.Tan(HalfFovDeg * Mathf.Deg2Rad);

            var idx = 0;
            for (var r = 0; r < Grid; r++)
            {
                var fy = Mathf.Lerp(-tanMax, tanMax, r / (float)(Grid - 1));
                for (var c = 0; c < Grid; c++)
                {
                    var fx = Mathf.Lerp(-tanMax, tanMax, c / (float)(Grid - 1));
                    var pt = eyePos + (fwd + right * fx + up * fy).normalized * 2f;
                    rayPts[idx++] = new Vector4(pt.x, pt.y, pt.z, 1f);
                }
            }

            pointsBuffer.SetData(rayPts, 0, 0, Count);
            sampler.SetBuffer(kernel, "_Pts", pointsBuffer);
            sampler.SetBuffer(kernel, "_Out", resultBuffer);
            sampler.SetTextureFromGlobal(kernel, "_EnvironmentDepthTexture", "_EnvironmentDepthTexture");
            sampler.SetMatrix("_Reproj0", mats[0]);
            sampler.SetVector("_ZParams", Shader.GetGlobalVector("_EnvironmentDepthZBufferParams"));
            sampler.SetVector("_EyePos", new Vector4(eyePos.x, eyePos.y, eyePos.z, 1f));
            sampler.SetInt("_Count", Count);
            sampler.Dispatch(kernel, (Count + 63) / 64, 1, 1);

            pending = true;
            var probeOrigin = eyePos;
            AsyncGPUReadback.Request(resultBuffer, Count * 16, 0, req =>
            {
                pending = false;
                if (this == null || req.hasError || !enabledByFilter || livingActive || hasLock) return;
                var data = req.GetData<Vector4>();
                SegmentObject(data, probeOrigin);
            });
        }

        void SegmentObject(Unity.Collections.NativeArray<Vector4> data, Vector3 origin)
        {
            var validCount = 0;
            for (var i = 0; i < Count; i++)
            {
                var v = data[i];
                depthVals[i] = v.w;
                worldPts[i] = new Vector3(v.x, v.y, v.z);
                normals[i] = Vector3.zero;
                visited[i] = false;
                if (v.w > 0.25f) validCount++;
            }
            if (validCount < 8) { lastNote = $"few depth hits ({validCount})"; return; }

            // Estimate local surface normals from neighbouring valid grid cells.
            for (var r = 0; r < Grid; r++)
                for (var c = 0; c < Grid; c++)
                {
                    var i = r * Grid + c;
                    if (depthVals[i] <= 0.25f) continue;
                    var dx = Vector3.zero;
                    if (c > 0 && c < Grid - 1 && depthVals[i - 1] > 0.25f && depthVals[i + 1] > 0.25f)
                        dx = worldPts[i + 1] - worldPts[i - 1];
                    else if (c < Grid - 1 && depthVals[i + 1] > 0.25f) dx = worldPts[i + 1] - worldPts[i];
                    else if (c > 0 && depthVals[i - 1] > 0.25f) dx = worldPts[i] - worldPts[i - 1];

                    var dy = Vector3.zero;
                    if (r > 0 && r < Grid - 1 && depthVals[i - Grid] > 0.25f && depthVals[i + Grid] > 0.25f)
                        dy = worldPts[i + Grid] - worldPts[i - Grid];
                    else if (r < Grid - 1 && depthVals[i + Grid] > 0.25f) dy = worldPts[i + Grid] - worldPts[i];
                    else if (r > 0 && depthVals[i - Grid] > 0.25f) dy = worldPts[i] - worldPts[i - Grid];

                    var n = Vector3.Cross(dx, dy);
                    if (n.sqrMagnitude > 1e-8f)
                    {
                        n.Normalize();
                        if (Vector3.Dot(n, origin - worldPts[i]) < 0f) n = -n;
                        normals[i] = n;
                    }
                }

            // Pick the nearest valid cell in the central 3x3 around gaze centre as seed.
            var seed = -1;
            var seedZ = float.MaxValue;
            var mid = Grid / 2;
            for (var r = mid - 1; r <= mid + 1; r++)
                for (var c = mid - 1; c <= mid + 1; c++)
                {
                    var i = r * Grid + c;
                    if (depthVals[i] > 0.3f && depthVals[i] < 3.8f && depthVals[i] < seedZ)
                    {
                        seedZ = depthVals[i];
                        seed = i;
                    }
                }
            if (seed < 0) { lastNote = "no centre target"; return; }

            var seedP = worldPts[seed];
            var seedN = normals[seed];

            if (hasCompleted)
            {
                if (Vector3.Distance(seedP, completedCenter) < completedRadius + 0.14f)
                {
                    lastNote = "already scanned";
                    return;
                }
                hasCompleted = false;
            }

            // Reject bare walls / floors / ceilings: if almost the whole probe grid lies on the exact same plane
            // and touches >= 3 borders of the grid, the user is looking at a flat room surface, not an object.
            if (seedN.sqrMagnitude > 0.5f)
            {
                var onPlane = 0;
                bool touchL = false, touchR = false, touchB = false, touchT = false;
                for (var r = 0; r < Grid; r++)
                    for (var c = 0; c < Grid; c++)
                    {
                        var i = r * Grid + c;
                        if (depthVals[i] <= 0.25f) continue;
                        if (Mathf.Abs(Vector3.Dot(seedN, worldPts[i] - seedP)) < 0.035f)
                        {
                            onPlane++;
                            if (c == 0) touchL = true;
                            if (c == Grid - 1) touchR = true;
                            if (r == 0) touchB = true;
                            if (r == Grid - 1) touchT = true;
                        }
                    }
                var borders = (touchL ? 1 : 0) + (touchR ? 1 : 0) + (touchB ? 1 : 0) + (touchT ? 1 : 0);
                if (onPlane > validCount * 0.72f && borders >= 3)
                {
                    lastNote = $"flat surface ({onPlane}/{validCount})";
                    return;
                }
            }

            // Detect a dominant supporting horizontal plane (tabletop / counter / floor) below the seed BEFORE BFS.
            // Cutting everything at or below tableY + 1.8cm stops BFS from leaking across the contact seam onto the table
            // or down the vertical side of a kitchen island.
            horizPts.Clear();
            for (var i = 0; i < Count; i++)
            {
                if (depthVals[i] <= 0.25f) continue;
                var p = worldPts[i];
                if (normals[i].y > 0.68f && p.y < seedP.y - 0.015f && p.y > seedP.y - 0.9f)
                    horizPts.Add(p);
            }

            var hasTable = false;
            var tableY = -100f;
            if (horizPts.Count >= 6)
            {
                var bestCnt = 0;
                var bestY = 0f;
                for (var i = 0; i < horizPts.Count; i++)
                {
                    var y0 = horizPts[i].y;
                    var cnt = 0;
                    var mnX = float.MaxValue; var mxX = float.MinValue;
                    var mnZ = float.MaxValue; var mxZ = float.MinValue;
                    for (var j = 0; j < horizPts.Count; j++)
                    {
                        if (Mathf.Abs(horizPts[j].y - y0) < 0.025f)
                        {
                            cnt++;
                            if (horizPts[j].x < mnX) mnX = horizPts[j].x;
                            if (horizPts[j].x > mxX) mxX = horizPts[j].x;
                            if (horizPts[j].z < mnZ) mnZ = horizPts[j].z;
                            if (horizPts[j].z > mxZ) mxZ = horizPts[j].z;
                        }
                    }
                    var span = Mathf.Sqrt((mxX - mnX) * (mxX - mnX) + (mxZ - mnZ) * (mxZ - mnZ));
                    if (cnt > bestCnt && span >= 0.14f) { bestCnt = cnt; bestY = y0; }
                }
                if (bestCnt >= 6)
                {
                    var sumY = 0f; var cntY = 0;
                    for (var j = 0; j < horizPts.Count; j++)
                        if (Mathf.Abs(horizPts[j].y - bestY) < 0.025f) { sumY += horizPts[j].y; cntY++; }
                    tableY = sumY / cntY;
                    hasTable = true;
                }
            }

            var planeCutY = hasTable ? tableY + 0.02f : -100f;

            // 3D connected component BFS around seed, strictly staying above the supporting plane and within depth continuity.
            bfs.Clear();
            cluster.Clear();
            visited[seed] = true;
            bfs.Enqueue(seed);

            while (bfs.Count > 0)
            {
                var cur = bfs.Dequeue();
                cluster.Add(cur);
                int cr = cur / Grid, cc = cur % Grid;
                var curP = worldPts[cur];
                var curZ = depthVals[cur];

                for (var dr = -1; dr <= 1; dr++)
                    for (var dc = -1; dc <= 1; dc++)
                    {
                        if (dr == 0 && dc == 0) continue;
                        int nr = cr + dr, nc = cc + dc;
                        if (nr < 0 || nr >= Grid || nc < 0 || nc >= Grid) continue;
                        var ni = nr * Grid + nc;
                        if (visited[ni] || depthVals[ni] <= 0.25f) continue;

                        var nZ = depthVals[ni];
                        var nP = worldPts[ni];
                        if (hasTable && nP.y <= planeCutY) continue;

                        var zDiff = Mathf.Abs(curZ - nZ);
                        var zMaxStep = Mathf.Max(0.045f, 0.055f * Mathf.Min(curZ, nZ));
                        if (zDiff > zMaxStep) continue;
                        if ((curP - nP).magnitude > Mathf.Max(0.09f, 0.11f * curZ)) continue;

                        visited[ni] = true;
                        bfs.Enqueue(ni);
                    }
            }

            if (cluster.Count < 4) { lastNote = $"tiny cluster ({cluster.Count})"; return; }

            // Compute tight horizontal oriented bounding box (OBB) via 2D XZ PCA so angled boxes do not include table corners.
            var meanXZ = Vector2.zero;
            for (var i = 0; i < cluster.Count; i++)
            {
                var p = worldPts[cluster[i]];
                meanXZ.x += p.x; meanXZ.y += p.z;
            }
            meanXZ /= cluster.Count;

            float cxx = 0f, czz = 0f, cxz = 0f;
            for (var i = 0; i < cluster.Count; i++)
            {
                var p = worldPts[cluster[i]];
                var dx = p.x - meanXZ.x; var dz = p.z - meanXZ.y;
                cxx += dx * dx; czz += dz * dz; cxz += dx * dz;
            }
            var angle = 0.5f * Mathf.Atan2(2f * cxz, cxx - czz);
            var axX = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            var axZ = new Vector3(-axX.z, 0f, axX.x);

            var lMin = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            var lMax = new Vector3(float.MinValue, float.MinValue, float.MinValue);
            for (var i = 0; i < cluster.Count; i++)
            {
                var p = worldPts[cluster[i]];
                var lx = Vector3.Dot(p, axX);
                var lz = Vector3.Dot(p, axZ);
                if (lx < lMin.x) lMin.x = lx; if (lx > lMax.x) lMax.x = lx;
                if (p.y < lMin.y) lMin.y = p.y; if (p.y > lMax.y) lMax.y = p.y;
                if (lz < lMin.z) lMin.z = lz; if (lz > lMax.z) lMax.z = lz;
            }
            if (hasTable) lMin.y = Mathf.Max(lMin.y, planeCutY);

            var size = lMax - lMin;
            if (size.magnitude < 0.06f || size.x > 2.0f || size.y > 2.2f || size.z > 2.0f)
            {
                lastNote = $"out of size ({size.x:F2}x{size.y:F2}x{size.z:F2}m)";
                return;
            }

            var lMid = (lMin + lMax) * 0.5f;
            boxAxisX = axX;
            boxAxisZ = axZ;
            boxCenter = axX * lMid.x + Vector3.up * lMid.y + axZ * lMid.z;
            measuredSize = size;
            boxHalf = size * 0.5f + new Vector3(0.02f, hasTable ? 0.015f : 0.02f, 0.02f);
            cutY = planeCutY;
            hasLock = true;
            lockStart = Time.unscaledTime;
            lockId++;
            var dist = Vector3.Distance(origin, boxCenter);
            lastNote = $"LOCK #{lockId} {size.x * 100f:F0}x{size.y * 100f:F0}x{size.z * 100f:F0}cm @{dist:F2}m tbl={hasTable} ({cluster.Count}c)";
            Debug.Log($"[HyperDream] depth scan {lastNote}");
        }

        void OnDestroy()
        {
            pointsBuffer?.Release();
            resultBuffer?.Release();
            if (Instance == this) Instance = null;
            if (material != null) Destroy(material);
            if (sphereGo != null) Destroy(sphereGo);
        }
    }
}
