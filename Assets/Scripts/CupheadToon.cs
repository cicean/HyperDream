using Meta.XR;
using Meta.XR.EnvironmentDepth;
using UnityEngine.Android;
using UnityEngine;
using UnityEngine.Rendering;

namespace HyperDream
{
    /// <summary>
    /// Full-view overlay for the Cuphead filter (1930s hand-drawn cartoon). An inside-out sphere (2 m radius) around the
    /// head follows the head's position but not its rotation, so the room-fixed paper texture does not swim. The left
    /// camera image is passed to the HyperDream/CupheadToon shader with the pose it was captured at and the intrinsics, so
    /// each pixel can look up the real scene in its direction. The shader redraws it with flat cel fills, ink outlines,
    /// paper texture and old-film effects; this component also drives the stepped "boil" clock (about 12 Hz).
    /// Privacy: the camera image only goes to the GPU shader; nothing is stored or sent.
    /// </summary>
    public class CupheadToon : MonoBehaviour
    {
        [Tooltip("Material with shader HyperDream/CupheadToon; instanced so each filter keeps its own settings.")]
        [SerializeField] Material template;
        [SerializeField] float radius = 2f;
        [SerializeField] float revealSeconds = 1.5f;
        [Tooltip("Boil: how many times a second outlines, texture and grain are re-drawn (tune.json: boilHz).")]
        [SerializeField] float boilHz = 8f;
        [Tooltip("Only the old-film layer (grain, scratches, dust, vignette) over the whole view; colour bands and ink come from the system passthrough (colour LUT + edge rendering), so there is no camera picture and no frame.")]
        [SerializeField] bool filmOnly = false;

        Material material;
        float started = -1f;          // set when the camera picture is first usable; until then nothing is drawn
        CameraFrameDisplay display;
        Matrix4x4 camRotation = Matrix4x4.identity;
        bool haveRotation, haveIntrinsics;
        Matrix4x4 camRotationR = Matrix4x4.identity;
        bool haveRotationR, haveIntrinsicsR;
        RenderTexture pano;
        CommandBuffer panoCmd;
        int tuningVersion = -1;
        EnvironmentDepthManager depth;
        static readonly int DepthTextureId = Shader.PropertyToID("_EnvironmentDepthTexture");

        // tune.json keys and the shader property each one drives (see LiveTuning).
        static readonly (string key, string property)[] Tunables =
        {
            ("bands", "_Bands"), ("bandSoft", "_BandSoft"), ("sat", "_Sat"), ("gain", "_Gain"), ("gamma", "_Gamma"),
            ("lineGain", "_LineGain"), ("lineLo", "_LineLo"), ("lineHi", "_LineHi"), ("lineWidth", "_LineWidth"),
            ("chromaEdge", "_ChromaEdge"), ("toneGamma", "_ToneGamma"), ("toneFloor", "_ToneFloor"), ("wobble", "_Wobble"), ("gap", "_Gap"), ("paper", "_Paper"), ("grain", "_Grain"),
            ("cartoon", "_Cartoon"), ("cartoonLevels", "_CartoonLevels"), ("cartoonSat", "_CartoonSat"), ("cartoonHue", "_CartoonHue"), ("cartoonWarm", "_CartoonWarm"),
            ("depthToon", "_DepthToon"), ("toonLine", "_ToonLine"), ("toonLo", "_ToonLo"), ("toonHi", "_ToonHi"), ("toonCrease", "_ToonCrease"),
            ("toonShade", "_ToonShade"), ("toonLight", "_ToonLight"), ("toonRim", "_ToonRim"), ("toonFar", "_ToonFar"),
            ("scratch", "_Scratch"), ("scan", "_Scan"), ("dust", "_Dust"), ("flicker", "_Flicker"), ("vignette", "_Vignette"),
        };
        readonly float[] defaults = new float[Tunables.Length];

        void Awake()
        {
            var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(sphere.GetComponent<Collider>());
            sphere.name = "ToonSphere";
            sphere.transform.SetParent(transform, false);
            sphere.transform.localScale = Vector3.one * (radius * 2f);

            material = new Material(template) { name = template.name + " (instance)" };
            var r = sphere.GetComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;

            display = FindAnyObjectByType<CameraFrameDisplay>();
            for (var i = 0; i < Tunables.Length; i++) defaults[i] = material.GetFloat(Tunables[i].property);
            material.SetFloat("_Reveal", 0f);
            filmOnly = LiveTuning.Get("filmOnly", filmOnly ? 1f : 0f) > 0.5f;   // tune.json {"filmOnly":0} = camera cartoon mode
            material.SetFloat("_FilmOnly", filmOnly ? 1f : 0f);
            if (filmOnly) started = Time.unscaledTime;
            material.SetFloat("_SceneOn", 0f);
            material.SetFloat("_SceneOnR", 0f);
            material.SetFloat("_DepthOn", 0f);

            // Rubber-hose look: the headset's environment depth is available to both eyes (needs the scene permission).
            depth = FindAnyObjectByType<EnvironmentDepthManager>(FindObjectsInactive.Include);
            if (!Permission.HasUserAuthorizedPermission(OVRPermissionsRequester.ScenePermission))
                Permission.RequestUserPermission(OVRPermissionsRequester.ScenePermission);
            if (depth != null) depth.enabled = true;
        }

        void UpdateDepth()
        {
            if (depth == null) return;
            if (!depth.enabled) depth.enabled = true;
            var ready = depth.IsDepthAvailable;
            material.SetFloat("_DepthOn", ready ? 1f : 0f);
            if (!ready) return;
            var tex = Shader.GetGlobalTexture(DepthTextureId);
            if (tex != null && tex.filterMode != FilterMode.Point) tex.filterMode = FilterMode.Point;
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
                panoBoth = LiveTuning.Get("panoBoth", 0f) > 0.5f;
                material.SetFloat("_PanoOnly", LiveTuning.Get("panoOnly", 1f));
                if (LiveTuning.Get("panoDump", 0f) > 0.5f) DumpPano();
            }

            UpdateDepth();
            if (!filmOnly) UpdateScene();

            material.SetFloat("_BoilStep", BoilClock.Seed(Time.unscaledTime, LiveTuning.Get("boilHz", boilHz)));

            // Nothing is drawn (the styled passthrough shows) until the camera picture is usable; then the ink spreads in.
            if (started < 0f && (material.GetFloat("_SceneOn") > 0.5f || material.GetFloat("_SceneOnR") > 0.5f)) started = Time.unscaledTime;
            var t = started < 0f ? 0f : Mathf.Clamp01((Time.unscaledTime - started) / Mathf.Max(0.01f, revealSeconds));
            material.SetFloat("_Reveal", t);
        }

        // Camera image and the pose it was taken at; directions are mapped with the capture pose, not the head pose,
        // so the lookup stays glued to the room between camera frames.
        void UpdateScene()
        {
            EnsurePano();
            var okL = UpdateEye(display != null ? display.LeftCamera : null, false);
            var okR = UpdateEye(display != null ? display.RightCamera : null, true);
            material.SetFloat("_SceneOn", okL ? 1f : 0f);
            material.SetFloat("_SceneOnR", okR ? 1f : 0f);
        }

        bool UpdateEye(PassthroughCameraAccess cam, bool right)
        {
            if (cam == null || !cam.enabled || !cam.IsPlaying) return false;
            var texture = cam.GetTexture();
            if (texture == null) return false;

            if (cam.IsUpdatedThisFrame)
            {
                var pose = cam.GetCameraPose();
                if (pose.rotation != default)
                {
                    var m = Matrix4x4.Rotate(Quaternion.Inverse(pose.rotation));
                    if (right) { camRotationR = m; haveRotationR = true; }
                    else { camRotation = m; haveRotation = true; }
                }
            }
            if (right)
            {
                if (!haveIntrinsicsR) haveIntrinsicsR = SetIntrinsics(cam, "_CamAR");
                material.SetTexture("_SceneTexR", texture); lastTexR = texture;
                material.SetMatrix("_CamRotR", camRotationR);
                if (panoBoth && cam.IsUpdatedThisFrame && haveRotationR && haveIntrinsicsR) WritePano(texture, camRotationR, material.GetVector("_CamAR"));
                return haveRotationR && haveIntrinsicsR;
            }
            if (!haveIntrinsics) haveIntrinsics = SetIntrinsics(cam, "_CamA");
            material.SetTexture("_SceneTex", texture); lastTexL = texture;
            material.SetMatrix("_CamRot", camRotation);
            if (cam.IsUpdatedThisFrame && haveRotation && haveIntrinsics) WritePano(texture, camRotation, material.GetVector("_CamA"));
            return haveRotation && haveIntrinsics;
        }

        // Debug (tune.json {"panoDump":1}): save the room-memory panorama (colour and alpha) to the app's files folder.
        Texture lastTexL, lastTexR;
        bool panoBoth;

        void DumpPano()
        {
            DumpTexture(pano, "pano.png", 2);
            DumpTexture(lastTexL, "camL.png", 1);
            DumpTexture(lastTexR, "camR.png", 1);
            Debug.Log("[HyperDream] pano dumped");
        }

        static void DumpTexture(Texture src, string file, int shrink)
        {
            if (src == null) return;
            var tmp = RenderTexture.GetTemporary(src.width / shrink, src.height / shrink, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(src, tmp);
            var prev = RenderTexture.active;
            RenderTexture.active = tmp;
            var t = new Texture2D(tmp.width, tmp.height, TextureFormat.RGBA32, false);
            t.ReadPixels(new Rect(0, 0, tmp.width, tmp.height), 0, 0);
            t.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(tmp);
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.persistentDataPath, file), t.EncodeToPNG());
            Destroy(t);
        }

        void EnsurePano()
        {
            if (pano != null) return;
            pano = new RenderTexture(3072, 1536, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear)
            {
                wrapModeU = TextureWrapMode.Repeat, wrapModeV = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "CupheadPano"
            };
            pano.Create();
            var prev = RenderTexture.active;
            RenderTexture.active = pano;
            GL.Clear(false, true, Color.clear);
            RenderTexture.active = prev;
            panoCmd = new CommandBuffer { name = "CupheadPanoWrite" };
            material.SetTexture("_PanoTex", pano);
        }

        // Accumulate this camera picture into the room-memory panorama at the pose it was captured at (shader pass 1).
        void WritePano(Texture texture, Matrix4x4 rotation, Vector4 a)
        {
            material.SetTexture("_WTex", texture);
            material.SetMatrix("_WRot", rotation);
            material.SetVector("_WA", a);
            panoCmd.Clear();
            panoCmd.SetRenderTarget(pano, RenderBufferLoadAction.Load, RenderBufferStoreAction.Store);
            panoCmd.DrawProcedural(Matrix4x4.identity, material, 1, MeshTopology.Triangles, 3);
            Graphics.ExecuteCommandBuffer(panoCmd);
            material.SetFloat("_PanoOn", 1f);
        }

        // Same geometry as MatrixRain.SetIntrinsics (inverse of CameraFrameDisplay.HeadPoint).
        bool SetIntrinsics(PassthroughCameraAccess cam, string property)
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

            material.SetVector(property, new Vector4(
                (pp.x - crop.x) / crop.width, k.FocalLength.x / crop.width,
                (pp.y - crop.y) / crop.height, k.FocalLength.y / crop.height));
            return true;
        }

        void OnDestroy()
        {
            if (material != null) Destroy(material);
            if (pano != null) pano.Release();
            panoCmd?.Release();
        }
    }
}
