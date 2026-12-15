using UnityEngine;
using UnityEngine.Video;

namespace HyperDream
{
    /// <summary>
    /// Entering intro of the Dune filter, once per switch. When a video clip is assigned (the 10 s DuneIntro clip: a sandworm
    /// bursting out of the dunes, then the title card DUNE FILTER / FOR QUEST 3) it plays over the whole field of view (head locked, edges cropped as needed);
    /// the wearer when the filter starts, with the surroundings dimmed; its sound is played by FilterAudio. Without a clip, a
    /// procedural intro of about 4 s plays instead: a sandworm bursts out of the dunes toward the wearer in a
    /// cream haze (2 s), then a dark title card with an orange flare and wide-tracked text (2 s). It is a small inside-out sphere
    /// locked to the head (drawn by Floret/DuneIntro) plus a TextMesh in front of the eyes. When it ends it fades out and removes
    /// itself, and DuneSietch / DuneCostume start their own reveal after it. Switching filters destroys the overlay, so the
    /// switch button skips it. tune.json key: intro (0 turns it off). Procedural: no video, no film footage.
    /// </summary>
    public class DuneIntro : MonoBehaviour
    {
        [Tooltip("Material with shader Floret/DuneIntro; instanced.")]
        [SerializeField] Material template;
        [SerializeField] string title = "D U N E    F I L T E R";
        [SerializeField] string subtitle = "F O R    Q U E S T    3";
        [SerializeField] float wormSeconds = 2f, cardSeconds = 2f, fadeSeconds = 0.5f;
        [Tooltip("Optional intro video (silent here: its sound is the entry clip of the filter). Empty: the procedural intro plays.")]
        [SerializeField] VideoClip clip;
        [Tooltip("Tangent of half the vertical field of view the video covers (0.85: the whole 16:9 picture, with its title, stays inside the view, and the edges are filled by extension); tune.json: introCover. Smaller crops the picture and fills more of the view with it.")]
        [SerializeField] float coverTanHalfHeight = 0.85f;
        [Tooltip("Pseudo 3D: how far the picture shifts per eye by its guessed depth (uv units); 0 = flat. tune.json: introDepth")]
        [SerializeField] float depthShift = 0.012f;

        public float Seconds => LiveTuning.Get("intro", 1f) < 0.5f ? 0f
            : clip != null ? (float)clip.length + 0.3f
            : template != null ? wormSeconds + cardSeconds + fadeSeconds : 0f;

        // video mode
        VideoPlayer player;
        RenderTexture rt;
        bool videoStarted;
        float videoClock;

        readonly System.Collections.Generic.Dictionary<TextMesh, float> widths = new System.Collections.Generic.Dictionary<TextMesh, float>();
        readonly System.Collections.Generic.List<TextMesh> unfitted = new System.Collections.Generic.List<TextMesh>();
        Material material;
        GameObject shell;
        TextMesh titleMesh, subtitleMesh;
        float startedAt;
        bool running;

        void Awake()
        {
            if (Seconds <= 0f) return;
            if (clip != null) { StartVideo(); return; }
            var head = transform.parent;
            shell = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(shell.GetComponent<Collider>());
            shell.name = "DuneIntroShell";
            shell.transform.SetParent(head != null ? head : transform, false);
            shell.transform.localPosition = Vector3.zero;
            shell.transform.localRotation = Quaternion.identity;
            shell.transform.localScale = Vector3.one * 2f;           // radius 1 m around the eyes
            material = new Material(template) { name = template.name + " (instance)" };
            var r = shell.GetComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;

            titleMesh = MakeText("Title", title, 0.50f, shell.transform);
            subtitleMesh = MakeText("Subtitle", subtitle, 0.30f, shell.transform);
            startedAt = Time.unscaledTime;
            unfitted.Add(titleMesh); unfitted.Add(subtitleMesh);
            running = true;
        }

        // Text width is not known until the mesh is built, so it is fitted to the wanted width (metres, at 0.9 m) on the first frames.
        TextMesh MakeText(string name, string text, float worldWidth, Transform shellT)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var tm = go.AddComponent<TextMesh>();
            tm.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.text = text;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontSize = 64;
            tm.characterSize = 0.01f;
            tm.color = new Color(0.93f, 0.84f, 0.68f, 0f);
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = tm.font.material;
            mr.material.renderQueue = 3100;
            mr.material.SetInt("unity_GUIZTestMode", (int)UnityEngine.Rendering.CompareFunction.Always);
            widths[tm] = worldWidth;
            return tm;
        }

        void StartVideo()
        {
            rt = new RenderTexture(1280, 720, 0) { name = "DuneIntroVideo", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            player = gameObject.AddComponent<VideoPlayer>();
            player.playOnAwake = false;
            player.source = VideoSource.VideoClip;
            player.clip = clip;
            player.renderMode = VideoRenderMode.RenderTexture;
            player.targetTexture = rt;
            player.audioOutputMode = VideoAudioOutputMode.None;
            player.isLooping = false;
            player.skipOnDrop = true;
            player.prepareCompleted += _ => { player.Play(); videoStarted = true; videoClock = Time.unscaledTime; };
            player.Prepare();

            // A head-locked inside-out sphere (radius 1 m) that fills the whole field of view; the video is mapped by view direction.
            var head = transform.parent;
            shell = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(shell.GetComponent<Collider>());
            shell.name = "DuneIntroShell";
            shell.transform.SetParent(head != null ? head : transform, false);
            shell.transform.localScale = Vector3.one * 2f;
            material = new Material(template) { name = template.name + " (instance)" };
            material.SetTexture("_VideoTex", rt);
            material.SetFloat("_UseVideo", 1f);
            material.SetFloat("_CoverH", LiveTuning.Get("introCover", coverTanHalfHeight));
            material.SetFloat("_Depth", LiveTuning.Get("introDepth", depthShift));
            material.SetFloat("_Fade", 0f);
            var r = shell.GetComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            running = true;
        }

        void UpdateVideo()
        {
            if (!videoStarted) return;
            var t = Time.unscaledTime - videoClock;
            var len = (float)clip.length;
            var fade = Mathf.Clamp01(t / 0.4f) * (1f - Mathf.Clamp01((t - (len - 0.6f)) / 0.6f));
            material.SetFloat("_Fade", fade);
            if (t > len + 0.1f || (t > 1f && !player.isPlaying)) FinishVideo();
        }

        void FinishVideo()
        {
            running = false;
            if (player != null) player.Stop();
            if (shell != null) Destroy(shell);
            if (rt != null) rt.Release();
        }

        void LateUpdate()
        {
            if (!running) return;
            if (clip != null) { UpdateVideo(); return; }
            var head = transform.parent;
            if (head != null)
            {
                // The text objects live under this overlay (world-fixed orientation parent); keep them in front of the eyes.
                titleMesh.transform.SetPositionAndRotation(head.position + head.forward * 0.9f + head.up * 0.0f, head.rotation);
                subtitleMesh.transform.SetPositionAndRotation(head.position + head.forward * 0.9f - head.up * 0.075f, head.rotation);
            }
            for (var i = unfitted.Count - 1; i >= 0; i--)
            {
                var tm = unfitted[i];
                var w = tm.GetComponent<MeshRenderer>().bounds.size.x;
                if (w < 1e-4f) continue;
                tm.transform.localScale = tm.transform.localScale * (widths[tm] / w);
                unfitted.RemoveAt(i);
            }
            var t = Time.unscaledTime - startedAt;
            material.SetFloat("_T", Mathf.Min(t, wormSeconds + cardSeconds));
            var fade = 1f - Mathf.Clamp01((t - wormSeconds - cardSeconds) / Mathf.Max(0.01f, fadeSeconds));
            material.SetFloat("_Fade", fade);

            // Text: fades in during the card (0.3 s after its start), fades out with the shell.
            var card = Mathf.Clamp01((t - wormSeconds - 0.35f) / 0.7f) * fade;
            SetAlpha(titleMesh, card);
            SetAlpha(subtitleMesh, Mathf.Clamp01((t - wormSeconds - 0.75f) / 0.7f) * fade);

            if (t >= wormSeconds + cardSeconds + fadeSeconds) Finish();
        }

        static void SetAlpha(TextMesh tm, float a) { var c = tm.color; c.a = a * 0.95f; tm.color = c; }

        void Finish()
        {
            running = false;
            if (shell != null) Destroy(shell);
            if (titleMesh != null) Destroy(titleMesh.gameObject);
            if (subtitleMesh != null) Destroy(subtitleMesh.gameObject);
            if (material != null) Destroy(material);
        }

        void OnDestroy()
        {
            if (rt != null) { rt.Release(); Destroy(rt); }
            if (shell != null) Destroy(shell);
            if (material != null) Destroy(material);
        }
    }
}
