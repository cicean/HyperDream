using Meta.XR;
using System.Collections.Generic;
using Meta.XR.EnvironmentDepth;
using Meta.XR.MRUtilityKit;
using UnityEngine.Android;
using UnityEngine;

namespace HyperDream
{
    /// <summary>
    /// Full-view overlay for the Minecraft filter. An inside-out sphere (2 m radius) around the head follows the head's
    /// position but not its rotation. The HyperDream/MinecraftWorld shader turns the whole view into blocks from one
    /// source, the headset's environment depth: block faces on a world-fixed grid laid on the seen surfaces, and on a box
    /// around the wearer beyond the far distance. Each face is a 16x16 picture in the real colours of the left camera
    /// picture (passed with the pose it was captured at and the intrinsics), with a block texture chosen by colour. Indoors the room scan (read through MRUK) only names surfaces, so a block texture is chosen by label; geometry is still depth only. Without a scan the texture is chosen by colour. Nothing is kept between frames.
    /// Cubes switch on one after another over `revealSeconds`. Depth stays on while the filter lives.
    /// Privacy: the camera image only goes to the GPU shader; nothing is stored or sent.
    /// </summary>
    public class MinecraftWorld : MonoBehaviour
    {
        [Tooltip("Material with shader HyperDream/MinecraftWorld; instanced so each filter keeps its own settings.")]
        [SerializeField] Material template;
        [SerializeField] ComputeShader fuse;
        [SerializeField] float radius = 2f;
        const int GridX = 48, GridY = 24, GridZ = 48;
        RenderTexture occ;
        int fuseKernel;
        [SerializeField] float revealSeconds = 2f;
        Material material;
        float started = -1f;          // set when the camera picture is first usable; until then nothing is drawn
        CameraFrameDisplay display;
        Matrix4x4 camRotation = Matrix4x4.identity;
        bool haveRotation, haveIntrinsics;
        static readonly int DepthTextureId = Shader.PropertyToID("_EnvironmentDepthTexture");
        EnvironmentDepthManager depth;
        float nextDepthLog;
        bool depthLogged;
        FilterToast toast;
        float noticeAt = -1f;
        float bornAt;
        Vector3 camPosition;
        int tuningVersion = -1;
        // tune.json keys and the shader property each one drives (see LiveTuning).
        static readonly (string key, string property)[] Tunables =
        {
            ("voxel", "_Voxel"), ("far", "_FarDist"), ("texels", "_Texels"), ("pattern", "_Pattern"), ("posterize", "_Posterize"),
            ("grain", "_Grain"), ("edge", "_Edge"), ("shade", "_Shade"), ("layers", "_Layers"), ("normalSpan", "_NormalSpan"), ("yawSteps", "_YawSteps"), ("detail", "_Detail"), ("blockVary", "_BlockVary"), ("smallScale", "_SmallScale"), ("cubeEdge", "_CubeEdge"),
            ("scanTex", "_ScanTex"), ("saturation", "_Saturation"), ("gain", "_Gain"), ("gamma", "_Gamma"),
        };
        readonly float[] defaults = new float[Tunables.Length];

        void Awake()
        {
            var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(sphere.GetComponent<Collider>());
            sphere.name = "CubeSphere";
            sphere.transform.SetParent(transform, false);
            sphere.transform.localScale = Vector3.one * (radius * 2f);

            material = new Material(template) { name = template.name + " (instance)" };
            if (fuse != null)
            {
                occ = new RenderTexture(GridX, GridY, 0, RenderTextureFormat.RHalf)
                {
                    dimension = UnityEngine.Rendering.TextureDimension.Tex3D, volumeDepth = GridZ, enableRandomWrite = true,
                    filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat, name = "MinecraftOcc"
                };
                occ.Create();
                fuseKernel = fuse.FindKernel("Fuse");
                material.SetTexture("_OccTex", occ);
                material.SetVector("_OccDim", new Vector4(GridX, GridY, GridZ, 0));
            }
            material.SetFloat("_OccOn", 0f);
            var r = sphere.GetComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;

            display = FindAnyObjectByType<CameraFrameDisplay>();
            toast = FindAnyObjectByType<FilterToast>();
            bornAt = Time.unscaledTime;

            // Real geometry: the headset's environment depth (needs the scene permission, asked once).
            depth = FindAnyObjectByType<EnvironmentDepthManager>(FindObjectsInactive.Include);
            if (!Permission.HasUserAuthorizedPermission(OVRPermissionsRequester.ScenePermission))
                Permission.RequestUserPermission(OVRPermissionsRequester.ScenePermission);
            if (depth != null) depth.enabled = true;
            else Debug.LogWarning("[HyperDream] Minecraft: no EnvironmentDepthManager in the scene; the whole view is far cells.");
            material.SetFloat("_DepthOn", 0f);
            for (var i = 0; i < Tunables.Length; i++) defaults[i] = material.GetFloat(Tunables[i].property);
            material.SetFloat("_Reveal", 0f);
            material.SetFloat("_SceneOn", 0f);
            SetTileBrightness(material);
            material.SetFloat("_ScanCount", 0f);
            LoadScan();
        }

        // ---- Room scan: surfaces named by label, used only to choose the block texture ----
        const int MaxAnchors = 48;

        async void LoadScan()
        {
            var mruk = MRUK.Instance;
            if (mruk == null) { Debug.LogWarning("[HyperDream] Minecraft: no MRUK in the scene; textures are chosen by colour"); return; }
            for (var i = 0; i < 40 && this != null; i++)
            {
                if (Permission.HasUserAuthorizedPermission(OVRPermissionsRequester.ScenePermission)) break;
                await System.Threading.Tasks.Task.Delay(500);
            }
            if (this == null) return;
            var room = mruk.GetCurrentRoom() ?? (mruk.Rooms.Count > 0 ? mruk.Rooms[0] : null);
            if (room == null)
            {
                try
                {
                    var result = await mruk.LoadSceneFromDevice(false, true);
                    Debug.Log($"[HyperDream] Minecraft scan: load {result}");
                }
                catch (System.Exception e) { Debug.LogWarning("[HyperDream] Minecraft scan: load failed: " + e.Message); return; }
                if (this == null) return;
                room = mruk.GetCurrentRoom() ?? (mruk.Rooms.Count > 0 ? mruk.Rooms[0] : null);
            }
            if (room == null) { Debug.Log("[HyperDream] Minecraft scan: no room; textures are chosen by colour"); return; }
            UploadScan(room);
        }

        // (side tile, top tile) per label; tiles of Assets/Textures/MinecraftBlocks.png.
        static bool TilesFor(string label, out int side, out int top, out int order)
        {
            top = -1; order = 2;
            switch (label)
            {
                case "FLOOR": side = 0; top = 0; order = 0; return true;
                case "CEILING": side = 3; order = 0; return true;
                case "WALL_FACE": case "INVISIBLE_WALL_FACE": case "INNER_WALL_FACE": side = 1; order = 0; return true;
                case "WINDOW_FRAME": side = 9; order = 1; return true;
                case "DOOR_FRAME": side = 10; order = 1; return true;
                case "WALL_ART": side = 0; order = 1; return true;
                case "TABLE": side = 14; top = 4; return true;
                case "COUCH": case "BED": side = 5; return true;
                case "STORAGE": side = 6; top = 7; return true;
                case "SCREEN": side = 8; return true;
                case "LAMP": side = 11; return true;
                case "PLANT": side = 12; return true;
                case "OTHER": side = 13; return true;
                default: side = 0; return false;
            }
        }

        void UploadScan(MRUKRoom room)
        {
            var list = new List<(int order, Matrix4x4 w2l, Vector4 ctr, Vector4 ext, float top)>();
            foreach (var a in room.Anchors)
            {
                var label = a.Label.ToString();
                var sep = label.IndexOf(',');
                if (sep >= 0) label = label.Substring(0, sep).Trim();
                if (!TilesFor(label, out var side, out var top, out var order)) continue;
                Vector3 c, e;
                if (a.VolumeBounds.HasValue) { var b = a.VolumeBounds.Value; c = b.center; e = b.extents; }
                else if (a.PlaneRect.HasValue) { var r = a.PlaneRect.Value; c = new Vector3(r.center.x, r.center.y, 0f); e = new Vector3(r.width * 0.5f + 0.05f, r.height * 0.5f + 0.05f, 0.15f); }
                else continue;
                Debug.Log($"[HyperDream] Minecraft scan: {label} pos={a.transform.position:F2} plane={a.PlaneRect?.size:F2} box={a.VolumeBounds?.size:F2}");
                if (a.VolumeBounds.HasValue || order == 1) order = 2; else order = Mathf.Min(order, 1);
                list.Add((order, a.transform.worldToLocalMatrix, c, new Vector4(e.x, e.y, e.z, side), top));
            }
            list.Sort((x, y) => x.order.CompareTo(y.order));
            var n = Mathf.Min(list.Count, MaxAnchors);
            var w2l = new Matrix4x4[MaxAnchors];
            var ctr = new Vector4[MaxAnchors];
            var ext = new Vector4[MaxAnchors];
            var tops = new float[MaxAnchors];
            for (var i = 0; i < MaxAnchors; i++) { w2l[i] = Matrix4x4.identity; tops[i] = -1f; }
            for (var i = 0; i < n; i++) { w2l[i] = list[i].w2l; ctr[i] = list[i].ctr; ext[i] = list[i].ext; tops[i] = list[i].top; }
            material.SetMatrixArray("_AnchorW2L", w2l);
            material.SetVectorArray("_AnchorCtr", ctr);
            material.SetVectorArray("_AnchorExt", ext);
            material.SetFloatArray("_AnchorTop", tops);
            material.SetFloat("_ScanCount", n);
            var vol = 0;
            for (var i = 0; i < n; i++) if (list[i].order < 2) vol = i + 1;
            material.SetFloat("_VolStart", vol);
            Debug.Log($"[HyperDream] Minecraft scan: {n} surfaces named ({list.Count} found); textures recomputed");
            toast?.Show("Minecraft: room scan loaded", 3f);
        }

        // Average brightness of each atlas tile (8 x 2 tiles), so a tile adds its light/dark pattern without changing how
        // bright the real colour is.
        static void SetTileBrightness(Material m)
        {
            const int columns = 8, rows = 2;
            var lum = new float[columns * rows];
            for (var i = 0; i < lum.Length; i++) lum[i] = 0.2f;
            if (m.GetTexture("_Atlas") is Texture2D atlas && atlas.isReadable)
            {
                var tw = atlas.width / columns;
                var th = atlas.height / rows;
                for (var i = 0; i < lum.Length; i++)
                {
                    var px = atlas.GetPixels(i % columns * tw, (rows - 1 - i / columns) * th, tw, th);   // texture y runs bottom-up
                    var sum = 0f;
                    var n = 0;
                    foreach (var c in px)
                        if (c.a > 0.5f) { var l = c.linear; sum += 0.299f * l.r + 0.587f * l.g + 0.114f * l.b; n++; }
                    if (n > 0) lum[i] = sum / n;
                }
            }
            else Debug.LogWarning("[HyperDream] Minecraft: block atlas missing or not readable; texture pattern uses a fixed brightness");
            m.SetFloatArray("_TileLum", lum);
        }

        void LateUpdate()
        {
            var head = transform.parent;
            if (head != null)
            {
                transform.position = head.position;
                transform.rotation = Quaternion.identity;
            }


            if (tuningVersion != LiveTuning.Version)
            {
                tuningVersion = LiveTuning.Version;
                for (var i = 0; i < Tunables.Length; i++)
                    material.SetFloat(Tunables[i].property, LiveTuning.Get(Tunables[i].key, defaults[i]));
            }

            // A previous overlay destroyed after this one was created turns depth off in its OnDestroy: switch it back on.
            if (depth != null && !depth.enabled) depth.enabled = true;
            material.SetFloat("_DepthOn", depth != null && depth.enabled && depth.IsDepthAvailable ? 1f : 0f);
            if (!depthLogged && depth != null && depth.IsDepthAvailable)
            {
                depthLogged = true;
                Debug.Log($"[HyperDream] depth: available after {Time.unscaledTime - bornAt:F2} s");
            }
            // Point filtering keeps the depth map from blending near and far surfaces into a surface that is not there.
            if (depth != null && depth.IsDepthAvailable)
            {
                var depthTexture = Shader.GetGlobalTexture(DepthTextureId);
                if (depthTexture != null && depthTexture.filterMode != FilterMode.Point) depthTexture.filterMode = FilterMode.Point;
            }
            if (Time.unscaledTime >= nextDepthLog)
            {
                nextDepthLog = Time.unscaledTime + 3f;
                // Without depth the whole view is far cells; say why, and repeat now and then until it is fixed.
                var granted = Permission.HasUserAuthorizedPermission(OVRPermissionsRequester.ScenePermission);
                var ready = depth != null && depth.IsDepthAvailable;
                if (!ready && Time.unscaledTime - bornAt > 4f && Time.unscaledTime >= noticeAt)
                {
                    toast?.Show(!EnvironmentDepthManager.IsSupported ? "Minecraft: depth is not available on this device (flat view)"
                        : !granted ? "Minecraft: allow the scene (spatial data) permission for real 3D"
                        : "Minecraft: waiting for depth...", 5f);
                    noticeAt = Time.unscaledTime + 20f;
                }
                Debug.Log($"[HyperDream] depth: manager={(depth != null)} supported={EnvironmentDepthManager.IsSupported} enabled={(depth != null && depth.enabled)} available={(depth != null && depth.IsDepthAvailable)} permission={Permission.HasUserAuthorizedPermission(OVRPermissionsRequester.ScenePermission)} scene={material.GetFloat("_SceneOn")}");
            }
            UpdateDepthMap();
            UpdateScene();

            // Nothing is drawn (the normal passthrough shows) until the camera picture is usable; then the cubes build up.
            if (started < 0f && haveRotation && haveIntrinsics && material.GetFloat("_SceneOn") > 0.5f) started = Time.unscaledTime;
            var t = started < 0f ? 0f : Mathf.Clamp01((Time.unscaledTime - started) / Mathf.Max(0.01f, revealSeconds));
            var reveal = Mathf.SmoothStep(0f, 1f, t);
            material.SetFloat("_Reveal", reveal);
        }

        // Camera image and the pose it was taken at; directions are mapped with the capture pose, not the head pose,
        // so the lookup stays glued to the room between camera frames.
        void UpdateScene()
        {
            var cam = display != null ? display.LeftCamera : null;
            if (cam == null || !cam.enabled || !cam.IsPlaying) { SceneOff(); return; }
            var texture = cam.GetTexture();
            if (texture == null) { SceneOff(); return; }

            if (cam.IsUpdatedThisFrame)
            {
                var pose = cam.GetCameraPose();
                if (pose.rotation != default)
                {
                    camRotation = Matrix4x4.Rotate(Quaternion.Inverse(pose.rotation));
                    camPosition = pose.position;
                    haveRotation = true;
                }
            }
            if (!haveIntrinsics) haveIntrinsics = SetIntrinsics(cam);

            material.SetTexture("_SceneTex", texture);
            material.SetMatrix("_CamRot", camRotation);
            material.SetVector("_CamPos", camPosition);
            material.SetFloat("_SceneOn", haveRotation && haveIntrinsics ? 1f : 0f);
        }

        void SceneOff() => material.SetFloat("_SceneOn", 0f);

        // Same geometry as MatrixRain.SetIntrinsics (inverse of CameraFrameDisplay.HeadPoint).
        bool SetIntrinsics(PassthroughCameraAccess cam)
        {
            var k = cam.Intrinsics;
            var sensor = (Vector2)k.SensorResolution;
            var cur = (Vector2)cam.CurrentResolution;
            if (sensor.x <= 0f || sensor.y <= 0f || cur.x <= 0f || cur.y <= 0f) return false;

            var scale = cur / sensor;
            scale /= Mathf.Max(scale.x, scale.y);
            var crop = new Rect(sensor.x * (1f - scale.x) * 0.5f, sensor.y * (1f - scale.y) * 0.5f,
                sensor.x * scale.x, sensor.y * scale.y);
            var pp = new Vector2(k.PrincipalPoint.x, sensor.y - k.PrincipalPoint.y);

            var a = new Vector4(
                (pp.x - crop.x) / crop.width, k.FocalLength.x / crop.width,
                (pp.y - crop.y) / crop.height, k.FocalLength.y / crop.height);
            material.SetVector("_CamA", a);
            return true;
        }

        // Feeds the 3D map from the depth frame and tells the shader where the map is.
        void UpdateDepthMap()
        {
            if (occ == null || depth == null || !depth.IsDepthAvailable) { material.SetFloat("_OccOn", 0f); return; }
            var mats = Shader.GetGlobalMatrixArray("_EnvironmentDepthReprojectionMatrices");
            var depthTexture = Shader.GetGlobalTexture(DepthTextureId);
            if (mats == null || mats.Length < 2 || depthTexture == null) { material.SetFloat("_OccOn", 0f); return; }
            var v = Mathf.Max(0.04f, LiveTuning.Get("cube", 0.12f));
            var p = transform.position;
            var origin = new Vector3Int(Mathf.FloorToInt(p.x / v) - GridX / 2, Mathf.FloorToInt((p.y - 1.9f) / v), Mathf.FloorToInt(p.z / v) - GridZ / 2);
            var range = Mathf.Min(GridX, GridZ) * v * 0.5f - v;
            fuse.SetTextureFromGlobal(fuseKernel, "_EnvironmentDepthTexture", "_EnvironmentDepthTexture");
            fuse.SetTexture(fuseKernel, "_Occ", occ);
            fuse.SetMatrix("_Reproj0", mats[0]);
            fuse.SetMatrix("_Reproj1", mats[1]);
            fuse.SetVector("_ZParams", Shader.GetGlobalVector("_EnvironmentDepthZBufferParams"));
            fuse.SetInts("_Origin", origin.x, origin.y, origin.z, 0);
            fuse.SetInts("_Dim", GridX, GridY, GridZ, 0);
            fuse.SetVector("_Head", new Vector4(p.x, p.y, p.z, range));
            fuse.SetVector("_Cfg", new Vector4(v, LiveTuning.Get("cubeUp", 0.25f), LiveTuning.Get("cubeDown", 0.05f), 0));
            fuse.Dispatch(fuseKernel, GridX / 4, GridY / 4, GridZ / 4);
            material.SetVector("_OccOrigin", new Vector4(origin.x, origin.y, origin.z, v));
            material.SetFloat("_OccOn", 1f);
        }

        void OnDestroy()
        {
            if (occ != null) { occ.Release(); Destroy(occ); }
            if (depth != null) depth.enabled = false;
            if (material != null) Destroy(material);
        }
    }
}
