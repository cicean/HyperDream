using System.Collections.Generic;
using UnityEngine;

namespace HyperDream
{
    /// <summary>
    /// Desert costume for people in the Dune filter: a hood round the head, a chain veil hanging from the face (only for a person
    /// the pose model found a face on), and a thin gold line along the silhouette. Drawn as one dynamic mesh in the person
    /// detector's box space, so it sits on the same pixels as the target boxes. The veil chains are damped Verlet chains
    /// (ChainSim) anchored at the face, so they sway when the person turns or walks; the person mask lags 0.3 to 0.7 s, which
    /// is why nothing here is a filled figure. The faint linen texture of the plan is not drawn yet (see the change's tasks).
    /// tune.json keys: trim (0..1 gold line opacity), veilSway (chain damping multiplier, below 1 = looser), costume (0 hides it).
    /// </summary>
    public class DuneCostume : MonoBehaviour
    {
        [SerializeField] float revealDelay = 1f;      // after the filter starts, the costume fades in over a second
        [SerializeField] float revealSeconds = 1f;
        const int Chains = 5;
        const int Nodes = 6;
        const float Link = 0.014f;                    // metres between beads on the feed plane

        static readonly Color Gold = new Color(0.86f, 0.68f, 0.44f, 1f);
        static readonly Color Cloth = new Color(0.12f, 0.08f, 0.045f, 1f);

        class Veil { public ChainSim[] chains = new ChainSim[Chains]; public float lastSeen; public bool primed; }

        PersonDetector detector;
        Transform space;
        Mesh mesh;
        Material material;
        float startedAt;
        readonly List<PersonDetector.PersonSnapshot> people = new List<PersonDetector.PersonSnapshot>();
        readonly Dictionary<int, Veil> veils = new Dictionary<int, Veil>();
        readonly List<int> stale = new List<int>();
        readonly List<Vector3> v = new List<Vector3>();
        readonly List<Color32> c = new List<Color32>();
        readonly List<int> t = new List<int>();

        void OnEnable()
        {
            var intro = GetComponent<DuneIntro>();
            startedAt = Time.unscaledTime + (intro != null ? intro.Seconds : 0f);
            if (mesh == null)
            {
                mesh = new Mesh { name = "DuneCostume" };
                mesh.MarkDynamic();
                var go = new GameObject("Costume");
                go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                material = new Material(Shader.Find("Sprites/Default")) { renderQueue = 3020 };
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = material;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                meshObject = go;
            }
            meshObject.SetActive(true);
        }

        GameObject meshObject;

        void OnDisable()
        {
            if (meshObject != null) meshObject.SetActive(false);
            veils.Clear();
        }

        void OnDestroy()
        {
            if (material != null) Destroy(material);
            if (mesh != null) Destroy(mesh);
        }

        void LateUpdate()
        {
            if (detector == null) detector = FindAnyObjectByType<PersonDetector>();
            mesh.Clear();
            if (detector == null || !detector.Active || detector.BoxParent == null) return;
            space = detector.BoxParent;
            // The mesh lives under this overlay; draw it in the box space by matching that transform.
            meshObject.transform.SetPositionAndRotation(space.position, space.rotation);
            meshObject.transform.localScale = space.lossyScale;

            var reveal = Mathf.Clamp01((Time.unscaledTime - startedAt - revealDelay) / Mathf.Max(0.1f, revealSeconds));
            var show = LiveTuning.Get("costume", 1f);
            if (reveal <= 0f || show <= 0f) return;
            var alpha = reveal * show;
            var trim = Mathf.Clamp01(LiveTuning.Get("trim", 0.8f));
            var damping = Mathf.Clamp(LiveTuning.Get("veilSway", 1f), 0.2f, 3f);
            var dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);

            v.Clear(); c.Clear(); t.Clear();
            detector.CopyPeople(people);
            foreach (var p in people)
            {
                var w = p.UpperRight.x - p.LowerLeft.x;
                var h = p.UpperRight.y - p.LowerLeft.y;
                if (w <= 0.02f || h <= 0.05f) continue;
                var z = (p.LowerLeft.z + p.UpperRight.z) * 0.5f - 0.003f;

                // Head: from the pose face when known, else the top of the box.
                Vector2 head; float headW;
                if (p.HasFace)
                {
                    head = new Vector2(p.LowerLeft.x + p.Face.x * w, p.LowerLeft.y + p.Face.y * h);
                    headW = Mathf.Clamp(p.Face.z * w, 0.03f, 0.5f * w + 0.05f);
                }
                else
                {
                    headW = Mathf.Min(0.5f * w, 0.26f * h);
                    head = new Vector2((p.LowerLeft.x + p.UpperRight.x) * 0.5f, p.UpperRight.y - headW * 0.675f - 0.02f * h);
                }
                var headH = headW * 1.35f;

                Hood(head, headW, headH, z, alpha * 0.75f);
                if (trim > 0f && p.Contour != null) Trim(p, w, h, z - 0.001f, alpha * trim);
                if (p.HasFace) DrawVeil(p.Id, head, headW, headH, z - 0.002f, alpha, dt, damping);
            }

            stale.Clear();
            foreach (var kv in veils) if (Time.unscaledTime - kv.Value.lastSeen > 1f) stale.Add(kv.Key);
            foreach (var id in stale) veils.Remove(id);

            if (v.Count == 0) return;
            mesh.SetVertices(v);
            mesh.SetColors(c);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
        }

        void Quad(Vector3 a, Vector3 b, Vector3 d, Vector3 e, Color col, float alpha)
        {
            var k = v.Count;
            v.Add(a); v.Add(b); v.Add(d); v.Add(e);
            var q = (Color32)new Color(col.r, col.g, col.b, alpha);
            c.Add(q); c.Add(q); c.Add(q); c.Add(q);
            t.Add(k); t.Add(k + 2); t.Add(k + 1); t.Add(k + 1); t.Add(k + 2); t.Add(k + 3);
        }

        void Segment(Vector2 a, Vector2 b, float half, float z, Color col, float alpha)
        {
            var d = b - a;
            if (d.sqrMagnitude < 1e-12f) return;
            d.Normalize();
            var n = new Vector2(-d.y, d.x) * half;
            Quad(new Vector3(a.x + n.x, a.y + n.y, z), new Vector3(a.x - n.x, a.y - n.y, z),
                 new Vector3(b.x + n.x, b.y + n.y, z), new Vector3(b.x - n.x, b.y - n.y, z), col, alpha);
        }

        // The hood: a cloth band round the top and sides of the head, open at the face.
        void Hood(Vector2 head, float headW, float headH, float z, float alpha)
        {
            const int steps = 14;
            float rx0 = headW * 0.52f, ry0 = headH * 0.52f, rx1 = headW * 0.80f, ry1 = headH * 0.74f;
            for (var i = 0; i < steps; i++)
            {
                var a0 = Mathf.Lerp(-0.35f, Mathf.PI + 0.35f, i / (float)steps);
                var a1 = Mathf.Lerp(-0.35f, Mathf.PI + 0.35f, (i + 1) / (float)steps);
                Vector3 P(float a, float rx, float ry) => new Vector3(head.x + Mathf.Cos(a) * rx, head.y + Mathf.Sin(a) * ry * 1.05f - headH * 0.04f, z);
                Quad(P(a0, rx0, ry0), P(a0, rx1, ry1), P(a1, rx0, ry0), P(a1, rx1, ry1), Cloth, alpha);
            }
            // thin gold edge on the inner rim of the hood
            for (var i = 0; i < steps; i++)
            {
                var a0 = Mathf.Lerp(-0.35f, Mathf.PI + 0.35f, i / (float)steps);
                var a1 = Mathf.Lerp(-0.35f, Mathf.PI + 0.35f, (i + 1) / (float)steps);
                Segment(new Vector2(head.x + Mathf.Cos(a0) * rx0, head.y + Mathf.Sin(a0) * ry0 * 1.05f - headH * 0.04f),
                        new Vector2(head.x + Mathf.Cos(a1) * rx0, head.y + Mathf.Sin(a1) * ry0 * 1.05f - headH * 0.04f),
                        0.0009f, z - 0.0005f, Gold, alpha * 0.8f);
            }
        }

        // The gold line along the (already smoothed) silhouette.
        void Trim(PersonDetector.PersonSnapshot p, float w, float h, float z, float alpha)
        {
            var pts = p.Contour;
            var n = pts.Length / 2;
            for (var i = 0; i < n; i++)
            {
                var j = (i + 1) % n;
                Segment(new Vector2(p.LowerLeft.x + pts[i * 2] * w, p.LowerLeft.y + pts[i * 2 + 1] * h),
                        new Vector2(p.LowerLeft.x + pts[j * 2] * w, p.LowerLeft.y + pts[j * 2 + 1] * h),
                        0.0011f, z, Gold, alpha);
            }
        }

        // Five hanging chains from a line just under the eyes, beads gold, swaying with the head.
        void DrawVeil(int id, Vector2 head, float headW, float headH, float z, float alpha, float dt, float damping)
        {
            if (!veils.TryGetValue(id, out var veil)) { veil = new Veil(); veils[id] = veil; }
            veil.lastSeen = Time.unscaledTime;
            for (var i = 0; i < Chains; i++)
            {
                if (veil.chains[i] == null) veil.chains[i] = new ChainSim(Nodes, Link) { DampingPerSecond = ChainSim.DefaultDamping * damping };
                var ch = veil.chains[i];
                var f = (i / (float)(Chains - 1) - 0.5f) * 0.8f;
                var ax = head.x + f * headW;
                var ay = head.y - headH * (0.10f + 0.10f * (1f - Mathf.Abs(f) * 2f));
                if (!veil.primed) ch.Reset(ax, ay, 0f);
                ch.DampingPerSecond = ChainSim.DefaultDamping * damping;
                ch.Step(dt, ax, ay, 0f);
                for (var k = 0; k < Nodes - 1; k++)
                    Segment(new Vector2(ch.X(k), ch.Y(k)), new Vector2(ch.X(k + 1), ch.Y(k + 1)), 0.0005f, z, Gold, alpha * 0.7f);
                for (var k = 1; k < Nodes; k++)
                {
                    var r = 0.0022f;
                    var pos = new Vector3(ch.X(k), ch.Y(k), z - 0.0005f);
                    Quad(pos + new Vector3(-r, -r, 0), pos + new Vector3(-r, r, 0), pos + new Vector3(r, -r, 0), pos + new Vector3(r, r, 0), Gold, alpha);
                }
            }
            veil.primed = true;
        }
    }
}
