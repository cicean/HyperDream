using System.Collections.Generic;
using Meta.XR;
using Meta.XR.EnvironmentDepth;
using UnityEngine.Android;
using UnityEngine;

namespace HyperDream
{
    /// <summary>
    /// Full-view overlay for the Minecraft filter. An inside-out sphere (2 m radius) around the head follows the head's
    /// position but not its rotation, so the cube tiling stays fixed to the room's directions. The left camera image is
    /// passed to the HyperDream/MinecraftWorld shader together with the pose it was captured at and the intrinsics, so each
    /// cube can take its colour from the picture in its direction. Cubes switch on one after another over `revealSeconds`.
    /// With a room scan (Space Setup), a MinecraftRoom in world space draws the room as 25 cm textured blocks and this
    /// sphere only draws live 12.5 cm cubes where the live depth is nearer than the room (people, moved things); without a
    /// scan the sphere draws everything at 25 cm. Depth stays on while the filter lives, so both layers are real 3D.
    /// Privacy: the camera image only goes to the GPU shader; nothing is stored or sent.
    /// </summary>
    public class MinecraftWorld : MonoBehaviour
    {
        [Tooltip("Material with shader HyperDream/MinecraftWorld; instanced so each filter keeps its own settings.")]
        [SerializeField] Material template;
        [SerializeField] float radius = 2f;
        [SerializeField] float revealSeconds = 2f;
        [Tooltip("Material with shader HyperDream/MinecraftRoom (atlas assigned); instanced. Empty = no room layer.")]
        [SerializeField] Material roomTemplate;
        [SerializeField] MinecraftBlockTable blockTable;
        [SerializeField] float liveVoxelWithRoom = 0.125f;
        [SerializeField] float liveVoxelWithoutRoom = 0.25f;
        [Tooltip("Cube size for detected people (bigger blocks read as a Minecraft character); 0 = same as other live cubes.")]
        [SerializeField] float personVoxel = 0.375f;
        [Tooltip("Person boxes from the detector are flat; this much depth (m) is added in front of and behind each one.")]
        [SerializeField] float personDepthPad = 0.35f;

        const int MaxPeople = 4;
        PersonDetector detector;
        readonly List<(Vector3 lowerLeft, Vector3 upperRight)> people = new List<(Vector3, Vector3)>();
        readonly Vector4[] personMin = new Vector4[MaxPeople], personMax = new Vector4[MaxPeople];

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
        Material roomMaterial;
        Material[] materials;
        MinecraftRoom room;
        MinecraftRoom.State roomState = (MinecraftRoom.State)(-1);
        float roomVoxelDefault, tintDefault, texMetresDefault;

        // tune.json keys and the shader property each one drives (see LiveTuning).
        static readonly (string key, string property)[] Tunables =
        {
            ("far", "_FarDist"), ("lightSteps", "_LightSteps"), ("lightFloor", "_LightFloor"), ("keep", "_Keep"),
            ("saturation", "_Saturation"), ("gain", "_Gain"), ("gamma", "_Gamma"), ("liveMargin", "_LiveMargin"), ("liveMarginPerM", "_LiveMarginPerM"),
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
            var r = sphere.GetComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;

            display = FindAnyObjectByType<CameraFrameDisplay>();
            toast = FindAnyObjectByType<FilterToast>();
            detector = FindAnyObjectByType<PersonDetector>();
            bornAt = Time.unscaledTime;

            // Real geometry: the headset's environment depth (needs the scene permission, asked once).
            depth = FindAnyObjectByType<EnvironmentDepthManager>(FindObjectsInactive.Include);
            if (!Permission.HasUserAuthorizedPermission(OVRPermissionsRequester.ScenePermission))
                Permission.RequestUserPermission(OVRPermissionsRequester.ScenePermission);
            if (depth != null) depth.enabled = true;
            else Debug.LogWarning("[HyperDream] Minecraft: no EnvironmentDepthManager in the scene; cubes use a flat far wall.");
            material.SetFloat("_DepthOn", 0f);
            for (var i = 0; i < Tunables.Length; i++) defaults[i] = material.GetFloat(Tunables[i].property);
            material.SetFloat("_Reveal", 0f);
            material.SetFloat("_SceneOn", 0f);
            material.SetMatrix("_WorldToGrid", Matrix4x4.identity);
            material.SetMatrix("_GridToWorld", Matrix4x4.identity);
            material.SetFloat("_Voxel", liveVoxelWithRoom);

            if (roomTemplate != null)
            {
                roomMaterial = new Material(roomTemplate) { name = roomTemplate.name + " (instance)" };
                roomVoxelDefault = roomMaterial.GetFloat("_Voxel");
                tintDefault = roomMaterial.GetFloat("_Tint");
                texMetresDefault = roomMaterial.GetFloat("_TexMetres");
                roomMaterial.SetFloat("_Reveal", 0f);
                roomMaterial.SetFloat("_SceneOn", 0f);
                roomMaterial.SetVectorArray("_Lamps", new Vector4[4]);
                SetTileMeans(roomMaterial);
                var go = new GameObject("MinecraftRoom", typeof(MeshFilter), typeof(MeshRenderer));
                room = go.AddComponent<MinecraftRoom>();
                room.Init(blockTable, roomMaterial, roomVoxelDefault);
            }
        }

        // Average colour of each atlas tile, so the camera tint keeps each texture's pattern but takes the real colour.
        static void SetTileMeans(Material m)
        {
            var means = new Vector4[BlockTiles.Columns * BlockTiles.Rows];
            for (var i = 0; i < means.Length; i++) means[i] = new Vector4(0.5f, 0.5f, 0.5f, 1f);
            if (m.GetTexture("_Atlas") is Texture2D atlas && atlas.isReadable)
            {
                var tw = atlas.width / BlockTiles.Columns;
                var th = atlas.height / BlockTiles.Rows;
                for (var i = 0; i < means.Length; i++)
                {
                    var row = BlockTiles.Rows - 1 - i / BlockTiles.Columns;      // texture y runs bottom-up
                    var px = atlas.GetPixels(i % BlockTiles.Columns * tw, row * th, tw, th);
                    var sum = Color.clear;
                    var n = 0;
                    foreach (var c in px) if (c.a > 0.5f) { sum += c; n++; }
                    if (n > 0) means[i] = (Vector4)(sum / n);
                }
            }
            else Debug.LogWarning("[HyperDream] Minecraft: block atlas missing or not readable; tint uses grey means");
            m.SetVectorArray("_TileMean", means);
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
                {
                    var value = LiveTuning.Get(Tunables[i].key, defaults[i]);
                    material.SetFloat(Tunables[i].property, value);
                    if (roomMaterial != null && roomMaterial.HasProperty(Tunables[i].property)) roomMaterial.SetFloat(Tunables[i].property, value);
                }
                if (roomMaterial != null)
                {
                    roomMaterial.SetFloat("_Tint", LiveTuning.Get("tint", tintDefault));
                    roomMaterial.SetFloat("_TexMetres", LiveTuning.Get("texMetres", texMetresDefault));
                    var roomVoxel = LiveTuning.Get("roomVoxel", roomVoxelDefault);
                    roomMaterial.SetFloat("_Voxel", roomVoxel);
                    room.SetVoxel(roomVoxel);
                }
                roomState = (MinecraftRoom.State)(-1);      // re-apply the live voxel below
            }
            UpdateRoom();
            UpdatePeople();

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
                // Without depth the cubes sit on a flat far wall; say why, and repeat now and then until it is fixed.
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
            UpdateScene();

            // Nothing is drawn (the normal passthrough shows) until the camera picture is usable; then the cubes build up.
            if (started < 0f && haveRotation && haveIntrinsics && material.GetFloat("_SceneOn") > 0.5f) started = Time.unscaledTime;
            var t = started < 0f ? 0f : Mathf.Clamp01((Time.unscaledTime - started) / Mathf.Max(0.01f, revealSeconds));
            var reveal = Mathf.SmoothStep(0f, 1f, t);
            material.SetFloat("_Reveal", reveal);
            if (roomMaterial != null) roomMaterial.SetFloat("_Reveal", reveal);
        }

        // People get bigger live cubes: each detector box (a flat rectangle facing the camera) becomes a world-space box
        // with some depth; the shader picks the person cube size for depth points inside one.
        void UpdatePeople()
        {
            var n = 0;
            var size = LiveTuning.Get("personVoxel", personVoxel);
            if (detector != null && detector.Active && size > 0f)
            {
                detector.CopyTargets(people);
                foreach (var (ll, ur) in people)
                {
                    if (n >= MaxPeople) break;
                    var lo = Vector3.Min(ll, ur) - new Vector3(personDepthPad, 0.05f, personDepthPad);
                    var hi = Vector3.Max(ll, ur) + new Vector3(personDepthPad, 0.1f, personDepthPad);
                    personMin[n] = lo;
                    personMax[n++] = hi;
                }
            }
            material.SetVectorArray("_PersonMin", personMin);
            material.SetVectorArray("_PersonMax", personMax);
            material.SetFloat("_PersonCount", n);
            material.SetFloat("_PersonVoxel", size);
        }

        // Live cubes follow the room's grid and are smaller when the room layer carries the static scene; without a scan
        // they draw everything at the room's block size and the user is told how to get the full block world.
        void UpdateRoom()
        {
            // tune "noScan":1 simulates a missing room scan for testing the fallback.
            var forceNoScan = LiveTuning.Get("noScan", 0f) > 0.5f;
            if (room != null && room.gameObject.activeSelf == forceNoScan) room.gameObject.SetActive(!forceNoScan);
            var state = room != null && !forceNoScan ? room.Status : MinecraftRoom.State.NoScan;
            material.SetFloat("_RoomOn", state == MinecraftRoom.State.Ready ? 1f : 0f);
            if (state != MinecraftRoom.State.Ready)
            {
                material.SetMatrix("_GridToWorld", Matrix4x4.identity);
                material.SetMatrix("_WorldToGrid", Matrix4x4.identity);
            }
            if (state == MinecraftRoom.State.Ready)
            {
                material.SetMatrix("_GridToWorld", room.GridToWorld);
                material.SetMatrix("_WorldToGrid", room.GridToWorld.inverse);
                roomMaterial.SetVectorArray("_Lamps", room.Lamps);
            }
            if (state == roomState) return;
            roomState = state;
            var noScan = state == MinecraftRoom.State.NoScan;
            material.SetFloat("_Voxel", LiveTuning.Get("liveVoxel", noScan ? liveVoxelWithoutRoom : liveVoxelWithRoom));
            Debug.Log($"[HyperDream] Minecraft room state={state} liveVoxel={material.GetFloat("_Voxel")}");
            if (noScan) toast?.Show("Minecraft: set up your room (Space Setup) for a full block world", 6f);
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

            var on = haveRotation && haveIntrinsics ? 1f : 0f;
            foreach (var m in Materials())
            {
                m.SetTexture("_SceneTex", texture);
                m.SetMatrix("_CamRot", camRotation);
                m.SetVector("_CamPos", camPosition);
                m.SetFloat("_SceneOn", on);
            }
        }

        void SceneOff()
        {
            foreach (var m in Materials()) m.SetFloat("_SceneOn", 0f);
        }

        Material[] Materials() => materials ??= roomMaterial != null ? new[] { material, roomMaterial } : new[] { material };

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
            foreach (var m in Materials()) m.SetVector("_CamA", a);
            return true;
        }

        void OnDestroy()
        {
            if (depth != null) depth.enabled = false;
            if (material != null) Destroy(material);
            if (room != null) Destroy(room.gameObject);
            if (roomMaterial != null) Destroy(roomMaterial);
        }
    }
}
