using Meta.XR;
using Meta.XR.EnvironmentDepth;
using UnityEngine;
using UnityEngine.Android;

namespace HyperDream
{
    /// <summary>
    /// Overlay for the Dune filter (the Arrakis look beyond the colour grade): haze, carved sietch surfaces, indoor dust and
    /// outdoor wind sand, all drawn by the Floret/DuneSietch shader on an inside-out sphere that follows the head's position but
    /// not its rotation, so everything stays fixed to the room's directions.
    ///
    /// This component feeds the shader: the camera image and the pose it was taken at (lamp pools), the headset's environment
    /// depth (owned here while the filter is active, exactly as MatrixRain does for Matrix), the world wind direction (fixed
    /// when the filter starts) and the entering reveal. Without depth the grade, haze and grain still show and a notice names the
    /// reason; the carved surfaces, dust and sand need depth. Privacy: camera image and depth only reach the GPU.
    /// </summary>
    public class DuneSietch : MonoBehaviour
    {
        [Tooltip("Material with shader Floret/DuneSietch; instanced so each filter keeps its own settings.")]
        [SerializeField] Material template;
        [SerializeField] float radius = 2f;
        [SerializeField] float revealSeconds = 2.5f;
        [Tooltip("Wind direction relative to the starting view, degrees (90 = left to right). tune.json: windYaw")]
        [SerializeField] float windOffset = 90f;

        Material material;
        float started, bornAt, nextNotice, nextLog;
        CameraFrameDisplay display;
        Matrix4x4 camRotation = Matrix4x4.identity;
        bool haveRotation, haveIntrinsics;
        int tuningVersion = -1;

        static readonly int DepthTextureId = Shader.PropertyToID("_EnvironmentDepthTexture");
        EnvironmentDepthManager depth;
        FilterToast toast;
        MatrixSurfaceMode mode;
        float startYaw;
        float walk;
        Vector3 lastHead; float speed; bool haveHead;
        [Tooltip("Sun elevation above the horizon, degrees. tune.json: sunElev")]
        [SerializeField] float sunElevation = 18f;
        [Tooltip("Sun azimuth relative to the starting view, degrees (0 ahead, 90 right). tune.json: sunYaw")]
        [SerializeField] float sunAzimuth = 60f;

        // tune.json keys and the shader property each one drives (see LiveTuning).
        static readonly (string key, string property)[] Tunables =
        {
            ("panelSize", "_PanelSize"), ("relief", "_Relief"), ("carveGain", "_CarveGain"), ("lampGain", "_LampGain"),
            ("gridYaw", "_GridYaw"), ("weakCut", "_WeakCut"), ("edgeStep", "_EdgeStep"), ("far", "_FarDist"),
            ("haze", "_Haze"), ("grain", "_Grain"), ("vignette", "_Vignette"),
            ("sandDensity", "_SandDensity"), ("windSpeed", "_WindSpeed"), ("dustDensity", "_DustDensity"),
            ("sunGain", "_SunGain"), ("shadeFloor", "_ShadeFloor"), ("shadow", "_Shadow"), ("sandFloor", "_SandFloor"), ("rim", "_Rim"), ("sky", "_Sky"),
        };
        readonly float[] defaults = new float[Tunables.Length];

        void Awake()
        {
            var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(sphere.GetComponent<Collider>());
            sphere.name = "DuneSphere";
            sphere.transform.SetParent(transform, false);
            sphere.transform.localScale = Vector3.one * (radius * 2f);

            material = new Material(template) { name = template.name + " (instance)" };
            var r = sphere.GetComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;

            display = FindAnyObjectByType<CameraFrameDisplay>();
            toast = FindAnyObjectByType<FilterToast>();
            bornAt = Time.unscaledTime;

            // Real geometry: the headset's environment depth (needs the scene permission, asked once). Which headsets can do
            // this is decided by the Matrix device profile (Quest 3 and 3S), read only.
            mode = MatrixDeviceProfile.Resolve();
            if (mode == MatrixSurfaceMode.DepthSurface)
            {
                depth = FindAnyObjectByType<EnvironmentDepthManager>(FindObjectsInactive.Include);
                if (!Permission.HasUserAuthorizedPermission(OVRPermissionsRequester.ScenePermission))
                    Permission.RequestUserPermission(OVRPermissionsRequester.ScenePermission);
                if (depth != null) depth.enabled = true;
                else Debug.LogWarning("[Floret] Dune: no EnvironmentDepthManager in the scene; only the grade is drawn.");
            }
            material.SetFloat("_DepthOn", 0f);
            material.SetFloat("_SceneOn", 0f);

            for (var i = 0; i < Tunables.Length; i++) defaults[i] = material.GetFloat(Tunables[i].property);
            var intro = GetComponent<DuneIntro>();
            started = Time.unscaledTime + (intro != null ? intro.Seconds : 0f);   // the reveal starts when the intro is over
            material.SetFloat("_Reveal", 0f);

            // The wind is fixed for the session from the wearer's yaw at the start.
            var head = transform.parent != null ? transform.parent : Camera.main != null ? Camera.main.transform : null;
            startYaw = head != null ? head.eulerAngles.y : 0f;
            SetWind();
        }

        void SetWind()
        {
            WindDirection.FromStartYaw(startYaw, LiveTuning.Get("windYaw", windOffset), out var x, out var z);
            material.SetVector("_WindDir", new Vector4(x, 0f, z, 0f));
            SunDirection.Direction(startYaw, LiveTuning.Get("sunYaw", sunAzimuth), LiveTuning.Get("sunElev", sunElevation), out var sx, out var sy, out var sz);
            material.SetVector("_SunDir", new Vector4(sx, sy, sz, 0f));
        }

        // Walking mode: the head's speed (position change, low-passed) decides how much the decoration fades; the relight, floor edges
        // and rim light do not depend on it. tune.json key walk = 0 turns the mode off.
        void UpdateWalking()
        {
            var head = transform.parent;
            if (head == null) return;
            var dt = Mathf.Max(Time.unscaledDeltaTime, 1e-4f);
            if (haveHead)
            {
                var v = (head.position - lastHead).magnitude / dt;
                speed = Mathf.Lerp(speed, v, 1f - Mathf.Exp(-dt / 0.2f));
            }
            lastHead = head.position;
            haveHead = true;
            walk = LiveTuning.Get("walk", 1f) > 0.5f ? WalkingStrength.Next(speed, walk, dt) : 0f;
            material.SetFloat("_Walk", walk);
        }

        void LateUpdate()
        {
            // Follow the head position (the parent is the centre eye anchor) but keep world orientation.
            var head = transform.parent;
            if (head != null)
            {
                transform.position = head.position;
                transform.rotation = Quaternion.identity;
            }

            var t = Mathf.Clamp01((Time.unscaledTime - started) / Mathf.Max(0.01f, revealSeconds));
            material.SetFloat("_Reveal", Mathf.SmoothStep(0f, 1f, t));

            if (tuningVersion != LiveTuning.Version)
            {
                tuningVersion = LiveTuning.Version;
                for (var i = 0; i < Tunables.Length; i++)
                    material.SetFloat(Tunables[i].property, LiveTuning.Get(Tunables[i].key, defaults[i]));
                SetWind();
            }

            UpdateWalking();
            UpdateDepth();
            UpdateScene();
        }

        // Depth on or off for the shader, depth texture point-filtered (blending near and far would invent a surface), and a
        // notice naming the reason while the surface layers are not available (repeated until they are).
        void UpdateDepth()
        {
            if (mode != MatrixSurfaceMode.DepthSurface)
            {
                material.SetFloat("_DepthOn", 0f);
                Notify("Dune: carved walls and sand need a Quest 3 or Quest 3S", 2f);
                return;
            }
            // Another overlay's OnDestroy turns depth off when the filter is re-applied: switch it back on while this one lives.
            if (depth != null && !depth.enabled) depth.enabled = true;
            var ready = depth != null && depth.enabled && depth.IsDepthAvailable;
            material.SetFloat("_DepthOn", ready ? 1f : 0f);
            if (Time.unscaledTime >= nextLog)
            {
                nextLog = Time.unscaledTime + 5f;
                Debug.Log("[Floret] dune depth: ready=" + ready + " mgr=" + (depth != null) + " enabled=" + (depth != null && depth.enabled) + " avail=" + (depth != null && depth.IsDepthAvailable) + " tex=" + (Shader.GetGlobalTexture(DepthTextureId) != null));
            }
            if (ready)
            {
                var depthTexture = Shader.GetGlobalTexture(DepthTextureId);
                if (depthTexture != null && depthTexture.filterMode != FilterMode.Point) depthTexture.filterMode = FilterMode.Point;
                return;
            }
            var granted = Permission.HasUserAuthorizedPermission(OVRPermissionsRequester.ScenePermission);
            Notify(!EnvironmentDepthManager.IsSupported ? "Dune: depth is not available on this device, only the grade is drawn"
                : !granted ? "Dune: allow the scene (spatial data) permission for carved walls and sand"
                : "Dune: waiting for depth...", 4f);
        }

        void Notify(string text, float afterSeconds)
        {
            if (Time.unscaledTime - bornAt > afterSeconds && Time.unscaledTime >= nextNotice)
            {
                toast?.Show(text, 5f);
                nextNotice = Time.unscaledTime + 20f;
            }
        }

        // Camera image and the pose it was taken at. Directions are mapped with the capture pose (not the current head pose), so
        // the lookup stays glued to the room while the head moves between camera frames.
        void UpdateScene()
        {
            var cam = display != null ? display.LeftCamera : null;
            if (cam == null || !cam.enabled || !cam.IsPlaying) { material.SetFloat("_SceneOn", 0f); return; }
            var texture = cam.GetTexture();
            if (texture == null) { material.SetFloat("_SceneOn", 0f); return; }

            if (cam.IsUpdatedThisFrame)
            {
                var pose = cam.GetCameraPose();
                if (pose.rotation != default)
                {
                    camRotation = Matrix4x4.Rotate(Quaternion.Inverse(pose.rotation));
                    haveRotation = true;
                }
            }
            if (!haveIntrinsics) haveIntrinsics = SetIntrinsics(cam);

            material.SetTexture("_SceneTex", texture);
            material.SetMatrix("_CamRot", camRotation);
            material.SetFloat("_SceneOn", haveRotation && haveIntrinsics ? 1f : 0f);
        }

        // Same geometry as CameraFrameDisplay.HeadPoint, inverted: a direction in camera space to a point in the delivered image
        // (the image is a centred crop of the sensor; the API mirrors the principal point's Y).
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

            material.SetVector("_CamA", new Vector4(
                (pp.x - crop.x) / crop.width, k.FocalLength.x / crop.width,
                (pp.y - crop.y) / crop.height, k.FocalLength.y / crop.height));
            return true;
        }

        void OnDestroy()
        {
            if (depth != null) depth.enabled = false;
            if (material != null) Destroy(material);
        }
    }
}
