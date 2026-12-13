using System.Collections.Generic;
using System.Text;
using Meta.XR.MRUtilityKit;
using UnityEngine;
using UnityEngine.Android;

namespace HyperDream
{
    /// <summary>
    /// The static part of the Minecraft world: the user's scanned room (Space Setup, read through MRUK) as blocks on a
    /// grid fixed to the room. Lives in world space (not under the head), so walls stay straight and still. The grid is
    /// turned so the longest wall and the floor lie on cell boundaries.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class MinecraftRoom : MonoBehaviour
    {
        public enum State { Waiting, Loading, Ready, NoScan }

        public State Status { get; private set; } = State.Waiting;
        public Matrix4x4 GridToWorld { get; private set; } = Matrix4x4.identity;
        /// <summary>Lamp centres (xyz) with w = 1 for a lamp, 0 for an empty slot.</summary>
        public readonly Vector4[] Lamps = new Vector4[4];

        MinecraftBlockTable table;
        float voxel = 0.25f;
        float nextTry;
        int tries;
        Mesh mesh;
        MRUKRoom builtFrom;

        public void Init(MinecraftBlockTable blockTable, Material material, float roomVoxel)
        {
            table = blockTable;
            voxel = roomVoxel;
            var r = GetComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        public void SetVoxel(float roomVoxel)
        {
            if (Mathf.Approximately(roomVoxel, voxel) || roomVoxel < 0.05f) return;
            voxel = roomVoxel;
            if (builtFrom != null) Build(builtFrom);
        }

        void Update()
        {
            if (Status != State.Waiting || Time.unscaledTime < nextTry) return;
            nextTry = Time.unscaledTime + 2f;
            var mruk = MRUK.Instance;
            if (mruk == null)
            {
                Debug.LogWarning("[HyperDream] Minecraft room: no MRUK in the scene");
                Status = State.NoScan;
                return;
            }
            var room = mruk.GetCurrentRoom() ?? (mruk.Rooms.Count > 0 ? mruk.Rooms[0] : null);
            if (room != null) { Build(room); return; }
            if (!Permission.HasUserAuthorizedPermission(OVRPermissionsRequester.ScenePermission))
            {
                // The permission is asked for by MinecraftWorld; give the user time to answer before falling back.
                if (++tries > 15) Status = State.NoScan;
                return;
            }
            Load(mruk);
        }

        async void Load(MRUK mruk)
        {
            Status = State.Loading;
            MRUK.LoadDeviceResult result;
            try { result = await mruk.LoadSceneFromDevice(false, true); }
            catch (System.Exception e)
            {
                Debug.LogWarning("[HyperDream] Minecraft room: load failed: " + e.Message);
                Status = State.NoScan;
                return;
            }
            if (this == null) return;
            var room = mruk.GetCurrentRoom() ?? (mruk.Rooms.Count > 0 ? mruk.Rooms[0] : null);
            Debug.Log($"[HyperDream] Minecraft room: load {result}, rooms={mruk.Rooms.Count}");
            if (room == null) { Status = State.NoScan; return; }
            Build(room);
        }

        void Build(MRUKRoom room)
        {
            builtFrom = room;
            var log = new StringBuilder($"[HyperDream] Minecraft room: {room.Anchors.Count} anchors");
            MRUKAnchor floor = null, longestWall = null;
            float floorY = float.MaxValue, ceilingY = float.MinValue, wallWidth = 0f;
            foreach (var a in room.Anchors)
            {
                var label = LabelOf(a);
                log.Append($"\n  {label} pos={a.transform.position:F2} fwd={a.transform.forward:F2} rect={a.PlaneRect?.size:F2} box={a.VolumeBounds?.size:F2}");
                if (label == "FLOOR") { floor = a; floorY = Mathf.Min(floorY, a.transform.position.y); }
                if (label == "CEILING") ceilingY = Mathf.Max(ceilingY, a.transform.position.y);
                if (label == "WALL_FACE" && a.PlaneRect.HasValue && a.PlaneRect.Value.width > wallWidth)
                {
                    wallWidth = a.PlaneRect.Value.width;
                    longestWall = a;
                }
            }
            Debug.Log(log.ToString());
            if (floor == null) floorY = 0f;
            if (ceilingY < floorY) ceilingY = floorY + 2.5f;
            var centre = floor != null ? floor.transform.position : (longestWall != null ? longestWall.transform.position : Vector3.zero);
            centre.y = (floorY + ceilingY) * 0.5f;

            GridToWorld = longestWall != null
                ? RoomVoxels.GridFrame(floorY, longestWall.transform.position, longestWall.transform.forward)
                : RoomVoxels.GridFrame(floorY, centre, Vector3.forward);
            transform.SetPositionAndRotation(GridToWorld.GetColumn(3), GridToWorld.rotation);
            transform.localScale = Vector3.one;

            // Order matters: later pieces overwrite earlier cells (frames replace the wall blocks they sit in).
            var pieces = new List<RoomPiece>();
            for (var pass = 0; pass < 4; pass++)
            {
                foreach (var a in room.Anchors)
                {
                    var label = LabelOf(a);
                    var order = label == "FLOOR" || label == "CEILING" ? 0
                        : label.EndsWith("WALL_FACE") ? 1
                        : a.VolumeBounds.HasValue ? 3 : 2;
                    if (order != pass) continue;
                    var kind = table != null ? table.For(label) : BlockTiles.ForLabel(label);
                    if (kind == BlockKind.None) continue;
                    var m = a.transform.localToWorldMatrix;
                    if (a.VolumeBounds.HasValue)
                    {
                        var b = a.VolumeBounds.Value;
                        pieces.Add(new RoomPiece { Kind = kind, LocalToWorld = m, Min = b.min, Max = b.max });
                    }
                    else if (a.PlaneRect.HasValue)
                    {
                        var outline = order == 0 && a.PlaneBoundary2D != null && a.PlaneBoundary2D.Count >= 3 ? a.PlaneBoundary2D.ToArray() : null;
                        pieces.Add(RoomVoxels.PlaneSlab(kind, m, a.PlaneRect.Value, centre, voxel, outline));
                    }
                }
            }

            var cells = RoomVoxels.Fill(pieces, GridToWorld, voxel);
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            RoomVoxels.BuildMesh(cells, voxel, vertices, normals, uvs, triangles);
            if (mesh == null) mesh = new Mesh { name = "MinecraftRoom", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            GetComponent<MeshFilter>().sharedMesh = mesh;

            var lamp = 0;
            System.Array.Clear(Lamps, 0, Lamps.Length);
            foreach (var a in room.Anchors)
            {
                if (lamp >= Lamps.Length || LabelOf(a) != "LAMP") continue;
                var p = a.VolumeBounds.HasValue ? a.transform.TransformPoint(a.VolumeBounds.Value.center) : a.transform.position;
                Lamps[lamp++] = new Vector4(p.x, p.y, p.z, 1f);
            }
            Debug.Log($"[HyperDream] Minecraft room: voxel={voxel} blocks={cells.Count} faces={vertices.Count / 4} lamps={lamp} grid={GridToWorld.GetColumn(3):F2} yaw={GridToWorld.rotation.eulerAngles.y:F1}");
            Status = State.Ready;
        }

        static string LabelOf(MRUKAnchor a)
        {
            var label = a.Label.ToString();
            int sep = label.IndexOf(',');
            return sep >= 0 ? label.Substring(0, sep).Trim() : label;
        }

        void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
        }
    }
}
