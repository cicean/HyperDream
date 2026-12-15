using System.Collections.Generic;
using Meta.XR.EnvironmentDepth;
using Meta.XR.MRUtilityKit;
using UnityEngine;
using UnityEngine.Android;

namespace HyperDream
{
    /// <summary>
    /// Dune World: a built Arrakis place drawn over the passthrough and aligned with the scanned room. The room's floor becomes sand,
    /// its walls and ceiling rock, window and door openings show the desert beyond (terrain, rock massifs, sky), all lit by one sun
    /// fixed in the world. Every surface is drawn by Floret/WorldSurface, which leaves out the pixels where the headset's depth
    /// says a real thing is nearer than the virtual surface (furniture, people, hands) and where the safety fade asks for it.
    /// Safety: the world exists only while a scanned room is loaded and the head is inside it; it fades out when the wearer leaves,
    /// down to 40 % when moving fast, and the left thumbstick click switches it off and on at once. Needs the scene permission and a
    /// scanned room; a notice names what is missing. Procedural only; nothing leaves the device.
    /// tune.json keys: worldMargin, worldFog, worldRock, sunElev, sunYaw, world (0 turns the world off).
    /// </summary>
    public class DuneWorld : MonoBehaviour
    {
        [Tooltip("Material with shader Floret/WorldSurface; instanced per surface.")]
        [SerializeField] Material template;
        [SerializeField] float revealSeconds = 2f;
        [SerializeField] float sunElevation = 18f, sunAzimuth = 60f;
        [SerializeField] float farDistance = 4.5f;

        GameObject root;
        GameObject sky;
        readonly List<Material> materials = new List<Material>();
        MRUKRoom room;
        bool loading, created, shellBuilt;
        float nextLoad, nextNotice, nextInRoom, bornAt, startYaw, speed, opacity, introSeconds;
        bool inRoom, haveHead, userOn = true;
        Vector3 lastHead;
        FilterToast toast;
        EnvironmentDepthManager depth;
        MatrixSurfaceMode mode;
        MRUK ownMruk;
        int tuningVersion = -1;

        static readonly int DepthTextureId = Shader.PropertyToID("_EnvironmentDepthTexture");

        float oldEyeScale;
        OVRManager.FoveatedRenderingLevel oldFoveation;
        bool oldDynamicFoveation, renderTuned;

        void Awake()
        {
            // Frame cost: the world is drawn over the whole view in both eyes. A smaller eye buffer and foveation cost nothing the
            // wearer sees (the real picture is the separate passthrough layer) and restore when the filter leaves.
            if (OVRManager.instance != null)
            {
                oldEyeScale = UnityEngine.XR.XRSettings.eyeTextureResolutionScale;
                oldFoveation = OVRManager.foveatedRenderingLevel;
                oldDynamicFoveation = OVRManager.useDynamicFoveatedRendering;
                UnityEngine.XR.XRSettings.eyeTextureResolutionScale = Mathf.Clamp(LiveTuning.Get("worldRes", 0.75f), 0.4f, 1f);
                OVRManager.foveatedRenderingLevel = OVRManager.FoveatedRenderingLevel.High;
                OVRManager.useDynamicFoveatedRendering = true;
                renderTuned = true;
            }
            toast = FindAnyObjectByType<FilterToast>();
            bornAt = Time.unscaledTime;
            var intro = GetComponent<DuneIntro>();
            introSeconds = intro != null ? intro.Seconds : 0f;

            mode = MatrixDeviceProfile.Resolve();
            if (mode == MatrixSurfaceMode.DepthSurface)
            {
                depth = FindAnyObjectByType<EnvironmentDepthManager>(FindObjectsInactive.Include);
                if (!Permission.HasUserAuthorizedPermission(OVRPermissionsRequester.ScenePermission))
                    Permission.RequestUserPermission(OVRPermissionsRequester.ScenePermission);
                if (depth != null) depth.enabled = true;
            }

            if (MRUK.Instance == null)
            {
                var go = new GameObject("MRUK (Dune World)");
                ownMruk = go.AddComponent<MRUK>();
                ownMruk.SceneSettings = new MRUK.MRUKSettings
                {
                    LoadSceneOnStartup = false,
                    RoomPrefabs = new GameObject[0],
                    SceneJsons = new TextAsset[0],
                };
            }

            root = new GameObject("DuneWorld");
            var head = transform.parent != null ? transform.parent : Camera.main != null ? Camera.main.transform : null;
            startYaw = head != null ? head.eulerAngles.y : 0f;
            ApplyGlobals();
            Shader.SetGlobalFloat("_DuneWorldOpacity", 0f);
        }

        void ApplyGlobals()
        {
            SunDirection.Direction(startYaw, LiveTuning.Get("sunYaw", sunAzimuth), LiveTuning.Get("sunElev", sunElevation), out var x, out var y, out var z);
            Shader.SetGlobalVector("_DuneSunDir", new Vector4(x, y, z, 0f));
            Shader.SetGlobalFloat("_DuneFarDist", farDistance);
            foreach (var m in materials)
            {
                m.SetFloat("_Margin", LiveTuning.Get("worldMargin", 0.25f));
                m.SetFloat("_Fog", LiveTuning.Get("worldFog", 1f));
                m.SetFloat("_RockScale", LiveTuning.Get("worldRock", 1f));
            }
        }

        void Update()
        {
            if (tuningVersion != LiveTuning.Version) { tuningVersion = LiveTuning.Version; ApplyGlobals(); }
            if (depth != null && !depth.enabled && mode == MatrixSurfaceMode.DepthSurface) depth.enabled = true;
            var depthTexture = Shader.GetGlobalTexture(DepthTextureId);
            if (depthTexture != null && depthTexture.filterMode != FilterMode.Bilinear) depthTexture.filterMode = FilterMode.Bilinear;

            if (OVRInput.GetDown(OVRInput.Button.PrimaryThumbstick, OVRInput.Controller.LTouch)) userOn = !userOn;

            AcquireRoom();

            var head = transform.parent != null ? transform.parent : Camera.main != null ? Camera.main.transform : null;
            var dt = Mathf.Max(Time.unscaledDeltaTime, 1e-4f);
            if (head != null)
            {
                if (haveHead) speed = Mathf.Lerp(speed, (head.position - lastHead).magnitude / dt, 1f - Mathf.Exp(-dt / 0.2f));
                lastHead = head.position; haveHead = true;
                if (room != null && Time.unscaledTime >= nextInRoom)
                {
                    nextInRoom = Time.unscaledTime + 0.1f;
                    inRoom = room.IsPositionInRoom(head.position);
                }
                if (sky != null) sky.transform.position = head.position;
            }

            var enabledByTune = LiveTuning.Get("world", 1f) > 0.5f;
            var safe = shellBuilt && inRoom;
            var entering = Mathf.SmoothStep(0f, 1f, (Time.unscaledTime - bornAt - introSeconds) / Mathf.Max(0.1f, revealSeconds));
            opacity = WorldFade.Next(safe, speed, userOn && enabledByTune, opacity, dt);
            Shader.SetGlobalFloat("_DuneWorldOpacity", opacity * entering);

            Notices();
        }

        void Notices()
        {
            if (Time.unscaledTime - bornAt < introSeconds + 1f || Time.unscaledTime < nextNotice) return;
            string text = null;
            if (mode != MatrixSurfaceMode.DepthSurface) text = "Dune World needs a Quest 3 or Quest 3S";
            else if (!Permission.HasUserAuthorizedPermission(OVRPermissionsRequester.ScenePermission)) text = "Dune World: allow the scene (spatial data) permission";
            else if (!shellBuilt) text = "Dune World: no scanned room found. Scan your room in the headset's Space Setup";
            else if (!inRoom) text = "Dune World shows only inside your scanned room";
            if (text != null) { toast?.Show(text, 5f); nextNotice = Time.unscaledTime + 20f; }
        }

        // --- the scanned room --------------------------------------------------------------------------------------------
        void AcquireRoom()
        {
            if (shellBuilt || loading || Time.unscaledTime < nextLoad) return;
            if (MRUK.Instance == null || !Permission.HasUserAuthorizedPermission(OVRPermissionsRequester.ScenePermission)) return;
            nextLoad = Time.unscaledTime + 3f;
            LoadRoom();
        }

        async void LoadRoom()
        {
            loading = true;
            try
            {
                await MRUK.Instance.LoadSceneFromDevice(false);
                var r = MRUK.Instance.GetCurrentRoom();
                if (r != null && this != null) { room = r; BuildWorld(r); }
            }
            catch (System.Exception e) { Debug.LogWarning("[Floret] Dune World: room load failed: " + e.Message); }
            loading = false;
        }

        // --- building ----------------------------------------------------------------------------------------------------
        Material NewMaterial(string name, float kind)
        {
            var m = new Material(template) { name = name };
            m.SetFloat("_Kind", kind);
            // The room shell draws first, the far world after it, so the far world's pixels behind walls are rejected by depth.
            m.renderQueue = 2000 + (kind > 3.5f ? 8 : kind > 2.5f ? 6 : 4);
            materials.Add(m);
            return m;
        }

        GameObject AddMesh(string name, Mesh mesh, Material m)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }

        // Furniture the scan found (table, couch, bed, storage, other): the real pieces get a brutalist sandstone skin where they
        // are seen. Boxes are grown a few centimetres so the real edge stays inside the skin; at most 8, the largest first.
        const int MaxFurniture = 4;
        const float SkinGrow = 0.04f;
        void SetFurniture(MRUKRoom r)
        {
            var list = new List<MRUKAnchor>();
            foreach (var a in r.Anchors)
                if (a.VolumeBounds.HasValue && a.HasAnyLabel(MRUKAnchor.SceneLabels.TABLE | MRUKAnchor.SceneLabels.COUCH | MRUKAnchor.SceneLabels.BED | MRUKAnchor.SceneLabels.STORAGE))
                    list.Add(a);
            list.Sort((x, y) => Volume(y).CompareTo(Volume(x)));
            var inv = new Matrix4x4[8];
            var size = new Vector4[8];
            for (var i = 0; i < 8; i++) { inv[i] = Matrix4x4.identity; size[i] = Vector4.one; }
            var n = Mathf.Min(list.Count, MaxFurniture);
            for (var i = 0; i < n; i++)
            {
                var b = list[i].VolumeBounds.Value;
                var grown = b.size + Vector3.one * (2f * SkinGrow);
                inv[i] = (list[i].transform.localToWorldMatrix * Matrix4x4.TRS(b.center, Quaternion.identity, grown)).inverse;
                // lowest world height of the box (the foot), independent of which local axis the scan calls up
                var m = list[i].transform.localToWorldMatrix * Matrix4x4.TRS(b.center, Quaternion.identity, grown);
                var foot = float.MaxValue;
                for (var c = 0; c < 8; c++)
                    foot = Mathf.Min(foot, m.MultiplyPoint3x4(new Vector3((c & 1) == 0 ? -0.5f : 0.5f, (c & 2) == 0 ? -0.5f : 0.5f, (c & 4) == 0 ? -0.5f : 0.5f)).y);
                size[i] = new Vector4(grown.x, grown.y, grown.z, foot);
            }
            Shader.SetGlobalMatrixArray("_FurnInv", inv);
            Shader.SetGlobalVectorArray("_FurnSize", size);
            Shader.SetGlobalFloat("_FurnCount", n);
            Debug.Log("[Floret] Dune World furniture skinned: " + n);
        }

        static float Volume(MRUKAnchor a) { var s = a.VolumeBounds.Value.size; return s.x * s.y * s.z; }

        void BuildWorld(MRUKRoom r)
        {
            SetFurniture(r);
            var outline = r.GetRoomOutline();
            if (outline == null || outline.Count < 3) { Debug.LogWarning("[Floret] Dune World: the room has no outline"); return; }

            // The room as a polygon for the shader (cut-out of the desert seen through openings) and its centre and size.
            var poly = new List<Vector2>();
            var step = Mathf.Max(1, Mathf.CeilToInt(outline.Count / 32f));
            for (var i = 0; i < outline.Count; i += step) poly.Add(new Vector2(outline[i].x, outline[i].z));
            var polyArr = new Vector4[16];
            for (var i = 0; i < poly.Count; i += 2)
                polyArr[i / 2] = new Vector4(poly[i].x, poly[i].y, i + 1 < poly.Count ? poly[i + 1].x : poly[i].x, i + 1 < poly.Count ? poly[i + 1].y : poly[i].y);
            Shader.SetGlobalVectorArray("_RoomPoly", polyArr);
            Shader.SetGlobalFloat("_RoomPolyCount", poly.Count);

            var centre = Vector3.zero;
            foreach (var p in outline) centre += p;
            centre /= outline.Count;
            var floorY = outline[0].y;
            foreach (var p in outline) floorY = Mathf.Min(floorY, p.y);
            var radius = 0f;
            foreach (var p in outline) radius = Mathf.Max(radius, new Vector2(p.x - centre.x, p.z - centre.z).magnitude);

            // Openings: window and door frames, expressed in the wall they lie in.
            var frames = new List<MRUKAnchor>();
            foreach (var a in r.Anchors)
                if (a.HasAnyLabel(MRUKAnchor.SceneLabels.WINDOW_FRAME | MRUKAnchor.SceneLabels.DOOR_FRAME) && a.PlaneRect.HasValue) frames.Add(a);

            foreach (var w in r.WallAnchors)
                if (w.PlaneRect.HasValue) BuildWall(w, frames);
            foreach (var f in r.FloorAnchors) BuildPlane(f, NewMaterial("DuneFloor", 0f), "Floor");
            foreach (var c in r.CeilingAnchors) BuildPlane(c, NewMaterial("DuneCeiling", 2f), "Ceiling");

            BuildTerrain(centre, floorY, radius + 1.5f);
            BuildMassifs(centre, floorY, radius + 1.5f);
            sky = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(sky.GetComponent<Collider>());
            sky.name = "DuneSky";
            sky.transform.SetParent(root.transform, false);
            sky.transform.localScale = Vector3.one * 800f;
            var skyRenderer = sky.GetComponent<MeshRenderer>();
            skyRenderer.sharedMaterial = NewMaterial("DuneSky", 4f);
            skyRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ApplyGlobals();
            shellBuilt = true;
            Debug.Log("[Floret] Dune World built: walls " + r.WallAnchors.Count + ", openings " + frames.Count + ", flat radius " + (radius + 1.5f).ToString("F1") + " m");
        }

        void BuildWall(MRUKAnchor w, List<MRUKAnchor> frames)
        {
            var rect = w.PlaneRect.Value;
            var m = NewMaterial("DuneWall", 1f);
            var open = new Vector4[8];
            var n = 0;
            foreach (var f in frames)
            {
                if (n >= 8) break;
                var fr = f.PlaneRect.Value;
                float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue, zmax = 0f;
                foreach (var c in new[] { new Vector2(fr.xMin, fr.yMin), new Vector2(fr.xMax, fr.yMin), new Vector2(fr.xMax, fr.yMax), new Vector2(fr.xMin, fr.yMax) })
                {
                    var lp = w.transform.InverseTransformPoint(f.transform.TransformPoint(new Vector3(c.x, c.y, 0f)));
                    x0 = Mathf.Min(x0, lp.x); x1 = Mathf.Max(x1, lp.x); y0 = Mathf.Min(y0, lp.y); y1 = Mathf.Max(y1, lp.y); zmax = Mathf.Max(zmax, Mathf.Abs(lp.z));
                }
                var cx = (x0 + x1) * 0.5f; var cy = (y0 + y1) * 0.5f;
                if (zmax > 0.4f || cx < rect.xMin || cx > rect.xMax || cy < rect.yMin || cy > rect.yMax) continue;
                open[n++] = new Vector4(x0, y0 - rect.yMin, x1, y1 - rect.yMin);
            }
            m.SetVectorArray("_Open", open);
            m.SetFloat("_OpenCount", n);

            var mesh = new Mesh { name = "DuneWall" };
            var corners = new[] { new Vector2(rect.xMin, rect.yMin), new Vector2(rect.xMax, rect.yMin), new Vector2(rect.xMax, rect.yMax), new Vector2(rect.xMin, rect.yMax) };
            var vs = new Vector3[4]; var uvs = new Vector2[4]; var ns = new Vector3[4];
            for (var i = 0; i < 4; i++)
            {
                vs[i] = w.transform.TransformPoint(new Vector3(corners[i].x, corners[i].y, 0f));
                uvs[i] = new Vector2(corners[i].x, corners[i].y - rect.yMin);
                ns[i] = w.transform.forward;
            }
            mesh.vertices = vs; mesh.uv = uvs; mesh.normals = ns;
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateBounds();
            AddMesh("Wall", mesh, m);
        }

        // Floor and ceiling: the anchor's outline as a fan round its centre.
        void BuildPlane(MRUKAnchor a, Material m, string name)
        {
            List<Vector2> b = a.PlaneBoundary2D;
            if ((b == null || b.Count < 3) && a.PlaneRect.HasValue)
            {
                var r = a.PlaneRect.Value;
                b = new List<Vector2> { new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMax), new Vector2(r.xMin, r.yMax) };
            }
            if (b == null || b.Count < 3) return;
            var c = Vector2.zero;
            foreach (var p in b) c += p;
            c /= b.Count;
            var vs = new List<Vector3> { a.transform.TransformPoint(new Vector3(c.x, c.y, 0f)) };
            foreach (var p in b) vs.Add(a.transform.TransformPoint(new Vector3(p.x, p.y, 0f)));
            var tris = new List<int>();
            for (var i = 1; i <= b.Count; i++) { tris.Add(0); tris.Add(i); tris.Add(i % b.Count + 1); }
            var ns = new Vector3[vs.Count];
            for (var i = 0; i < ns.Length; i++) ns[i] = a.transform.forward;
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vs); mesh.SetTriangles(tris, 0); mesh.normals = ns;
            mesh.RecalculateBounds();
            AddMesh(name, mesh, m);
        }

        // The desert: rings of vertices round the room, fine near, coarse far, heights from DuneHeight (flat under the room).
        void BuildTerrain(Vector3 centre, float floorY, float flatRadius)
        {
            WindDirection.FromStartYaw(startYaw, 90f, out var wx, out var wz);
            const int rings = 44, segs = 96;
            const float rMax = 320f;
            var vs = new List<Vector3>((rings + 1) * segs);
            var ns = new List<Vector3>((rings + 1) * segs);
            for (var i = 0; i <= rings; i++)
            {
                var r = i == 0 ? 0.01f : 1.5f * Mathf.Pow(rMax / 1.5f, (i - 1) / (float)(rings - 1));
                for (var s = 0; s < segs; s++)
                {
                    var a = s / (float)segs * Mathf.PI * 2f;
                    var x = Mathf.Sin(a) * r; var z = Mathf.Cos(a) * r;
                    var h = DuneHeight.At(x, z, flatRadius, wx, wz);
                    vs.Add(new Vector3(centre.x + x, floorY + h - (r <= flatRadius ? 0.03f : 0f), centre.z + z));
                    var e = 1.5f;
                    var nx = DuneHeight.At(x - e, z, flatRadius, wx, wz) - DuneHeight.At(x + e, z, flatRadius, wx, wz);
                    var nz = DuneHeight.At(x, z - e, flatRadius, wx, wz) - DuneHeight.At(x, z + e, flatRadius, wx, wz);
                    ns.Add(new Vector3(nx, 2f * e, nz).normalized);
                }
            }
            var tris = new List<int>();
            for (var i = 0; i < rings; i++)
                for (var s = 0; s < segs; s++)
                {
                    int a0 = i * segs + s, a1 = i * segs + (s + 1) % segs, b0 = (i + 1) * segs + s, b1 = (i + 1) * segs + (s + 1) % segs;
                    tris.Add(a0); tris.Add(b0); tris.Add(a1);
                    tris.Add(a1); tris.Add(b0); tris.Add(b1);
                }
            var mesh = new Mesh { name = "DuneTerrain", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(vs); mesh.SetNormals(ns); mesh.SetTriangles(tris, 0);
            mesh.uv = new Vector2[vs.Count];
            mesh.bounds = new Bounds(new Vector3(centre.x, floorY, centre.z), new Vector3(rMax * 2f, 120f, rMax * 2f));
            AddMesh("Terrain", mesh, NewMaterial("DuneTerrain", 3f));
        }

        // A few rock massifs on the horizon: low-poly displaced cones, fixed by a seed.
        void BuildMassifs(Vector3 centre, float floorY, float flatRadius)
        {
            WindDirection.FromStartYaw(startYaw, 90f, out var wx, out var wz);
            var rng = new System.Random(7);
            var m = NewMaterial("DuneMassif", 5f);
            for (var k = 0; k < 5; k++)
            {
                var az = (k / 5f + (float)rng.NextDouble() * 0.12f) * Mathf.PI * 2f;
                var dist = 150f + (float)rng.NextDouble() * 120f;
                var baseR = 28f + (float)rng.NextDouble() * 30f;
                var height = 30f + (float)rng.NextDouble() * 45f;
                var x = Mathf.Sin(az) * dist; var z = Mathf.Cos(az) * dist;
                var y = floorY + DuneHeight.At(x, z, flatRadius, wx, wz) - 4f;
                const int segs = 18, levels = 4;
                var vs = new List<Vector3>();
                for (var l = 0; l <= levels; l++)
                {
                    var t = l / (float)levels;
                    var rr = baseR * Mathf.Lerp(1f, 0.38f, t * t);
                    for (var s = 0; s < segs; s++)
                    {
                        var a = s / (float)segs * Mathf.PI * 2f;
                        var jitter = 0.75f + 0.5f * (float)rng.NextDouble();
                        vs.Add(new Vector3(centre.x + x + Mathf.Sin(a) * rr * jitter, y + t * height * (0.85f + 0.3f * (float)rng.NextDouble()), centre.z + z + Mathf.Cos(a) * rr * jitter));
                    }
                }
                var tris = new List<int>();
                for (var l = 0; l < levels; l++)
                    for (var s = 0; s < segs; s++)
                    {
                        int a0 = l * segs + s, a1 = l * segs + (s + 1) % segs, b0 = (l + 1) * segs + s, b1 = (l + 1) * segs + (s + 1) % segs;
                        tris.Add(a0); tris.Add(b0); tris.Add(a1); tris.Add(a1); tris.Add(b0); tris.Add(b1);
                    }
                var mesh = new Mesh { name = "DuneMassif" };
                mesh.SetVertices(vs); mesh.SetTriangles(tris, 0);
                mesh.uv = new Vector2[vs.Count];
                mesh.RecalculateNormals(); mesh.RecalculateBounds();
                AddMesh("Massif", mesh, m);
            }
        }

        void OnDestroy()
        {
            if (renderTuned && OVRManager.instance != null)
            {
                UnityEngine.XR.XRSettings.eyeTextureResolutionScale = oldEyeScale;
                OVRManager.foveatedRenderingLevel = oldFoveation;
                OVRManager.useDynamicFoveatedRendering = oldDynamicFoveation;
            }
            Shader.SetGlobalFloat("_DuneWorldOpacity", 0f);
            Shader.SetGlobalFloat("_FurnCount", 0f);
            if (depth != null) depth.enabled = false;
            if (root != null) Destroy(root);
            foreach (var m in materials) if (m != null) Destroy(m);
            if (ownMruk != null) Destroy(ownMruk.gameObject);
        }
    }
}
