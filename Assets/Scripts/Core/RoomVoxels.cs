using System.Collections.Generic;
using UnityEngine;

namespace HyperDream
{
    /// <summary>A scanned anchor as a box in its own space (planes are given one block of thickness).</summary>
    public struct RoomPiece
    {
        public BlockKind Kind;
        public Matrix4x4 LocalToWorld;
        public Vector3 Min, Max;
        /// <summary>Optional outline in the anchor's x/y plane (floor and ceiling shape); null keeps the whole box.</summary>
        public Vector2[] Outline;
    }

    /// <summary>
    /// Turns scanned room anchors into blocks on a room-fixed grid and builds the visible faces as one mesh.
    /// Grid space: y up, cells of `voxel` metres, cell (x, y, z) spans [x, x+1) * voxel on each axis.
    /// </summary>
    public static class RoomVoxels
    {
        public const int MaxCellsPerPiece = 200000;

        /// <summary>
        /// Grid frame (grid -> world): y up, grid +z along the given wall's normal, with the wall surface and the floor on
        /// cell boundaries, so the main wall and the floor come out flat and exactly in place.
        /// </summary>
        public static Matrix4x4 GridFrame(float floorY, Vector3 wallPoint, Vector3 wallNormal)
        {
            var n = new Vector3(wallNormal.x, 0f, wallNormal.z);
            var rotation = n.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(n.normalized, Vector3.up) : Quaternion.identity;
            return Matrix4x4.TRS(new Vector3(wallPoint.x, floorY, wallPoint.z), rotation, Vector3.one);
        }

        /// <summary>A plane anchor (rect in its x/y, normal +z) as a slab one block thick on the side away from `inside`.</summary>
        public static RoomPiece PlaneSlab(BlockKind kind, Matrix4x4 localToWorld, Rect rect, Vector3 inside, float voxel, Vector2[] outline = null)
        {
            var normal = localToWorld.MultiplyVector(Vector3.forward);
            var origin = localToWorld.MultiplyPoint3x4(Vector3.zero);
            var facesInside = Vector3.Dot(normal, inside - origin) >= 0f;
            return new RoomPiece
            {
                Kind = kind, LocalToWorld = localToWorld, Outline = outline,
                Min = new Vector3(rect.xMin, rect.yMin, facesInside ? -voxel : 0f),
                Max = new Vector3(rect.xMax, rect.yMax, facesInside ? 0f : voxel),
            };
        }

        /// <summary>
        /// Cells whose centre lies inside a piece get its block; later pieces overwrite earlier ones. A piece too small to
        /// contain any cell centre still gets the cell at its centre.
        /// </summary>
        public static Dictionary<Vector3Int, BlockKind> Fill(IList<RoomPiece> pieces, Matrix4x4 gridToWorld, float voxel)
        {
            var cells = new Dictionary<Vector3Int, BlockKind>();
            var worldToGrid = gridToWorld.inverse;
            foreach (var p in pieces)
            {
                if (p.Kind == BlockKind.None) continue;
                var toGrid = worldToGrid * p.LocalToWorld;
                var toLocal = toGrid.inverse;
                var lo = Vector3.positiveInfinity;
                var hi = Vector3.negativeInfinity;
                for (var i = 0; i < 8; i++)
                {
                    var corner = new Vector3((i & 1) == 0 ? p.Min.x : p.Max.x, (i & 2) == 0 ? p.Min.y : p.Max.y, (i & 4) == 0 ? p.Min.z : p.Max.z);
                    var g = toGrid.MultiplyPoint3x4(corner);
                    lo = Vector3.Min(lo, g);
                    hi = Vector3.Max(hi, g);
                }
                var a = Cell(lo, voxel);
                var b = Cell(hi, voxel);
                var any = false;
                if ((long)(b.x - a.x + 1) * (b.y - a.y + 1) * (b.z - a.z + 1) <= MaxCellsPerPiece)
                {
                    for (var x = a.x; x <= b.x; x++)
                    for (var y = a.y; y <= b.y; y++)
                    for (var z = a.z; z <= b.z; z++)
                    {
                        var local = toLocal.MultiplyPoint3x4(new Vector3(x + 0.5f, y + 0.5f, z + 0.5f) * voxel);
                        if (!Inside(local, p)) continue;
                        cells[new Vector3Int(x, y, z)] = p.Kind;
                        any = true;
                    }
                }
                if (!any) cells[Cell(toGrid.MultiplyPoint3x4((p.Min + p.Max) * 0.5f), voxel)] = p.Kind;
            }
            return cells;
        }

        public static Vector3Int Cell(Vector3 gridPoint, float voxel) =>
            new Vector3Int(Mathf.FloorToInt(gridPoint.x / voxel), Mathf.FloorToInt(gridPoint.y / voxel), Mathf.FloorToInt(gridPoint.z / voxel));

        static bool Inside(Vector3 l, in RoomPiece p)
        {
            const float eps = 1e-4f;
            if (l.x < p.Min.x - eps || l.x > p.Max.x + eps || l.y < p.Min.y - eps || l.y > p.Max.y + eps ||
                l.z < p.Min.z - eps || l.z > p.Max.z + eps) return false;
            return p.Outline == null || p.Outline.Length < 3 || InPolygon(new Vector2(l.x, l.y), p.Outline);
        }

        static bool InPolygon(Vector2 q, Vector2[] poly)
        {
            var inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                if ((poly[i].y > q.y) != (poly[j].y > q.y) &&
                    q.x < (poly[j].x - poly[i].x) * (q.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                    inside = !inside;
            }
            return inside;
        }

        static readonly Vector3Int[] Directions =
        {
            Vector3Int.up, Vector3Int.down, Vector3Int.right, Vector3Int.left, new Vector3Int(0, 0, 1), new Vector3Int(0, 0, -1),
        };

        /// <summary>
        /// Faces between a block and empty space, in grid space (metres), front side outward. uv.x carries the atlas
        /// tile; the shader takes the texel position from the grid position.
        /// </summary>
        public static void BuildMesh(Dictionary<Vector3Int, BlockKind> cells, float voxel,
            List<Vector3> vertices, List<Vector3> normals, List<Vector2> uvs, List<int> triangles)
        {
            foreach (var kv in cells)
            {
                foreach (var dir in Directions)
                {
                    if (cells.ContainsKey(kv.Key + dir)) continue;
                    var n = (Vector3)dir;
                    var u = dir.y != 0 ? Vector3.right : Vector3.up;
                    var w = Vector3.Cross(n, u);          // u x w = n, so (0, 2, 1) and (0, 3, 2) face along n
                    var c = ((Vector3)kv.Key + Vector3.one * 0.5f + n * 0.5f) * voxel;
                    var h = voxel * 0.5f;
                    var tile = BlockTiles.Tile(kv.Value, dir.y > 0 ? BlockTiles.Top : dir.y < 0 ? BlockTiles.Bottom : BlockTiles.Side);
                    var start = vertices.Count;
                    vertices.Add(c + (-u - w) * h);
                    vertices.Add(c + (-u + w) * h);
                    vertices.Add(c + (u + w) * h);
                    vertices.Add(c + (u - w) * h);
                    for (var i = 0; i < 4; i++)
                    {
                        normals.Add(n);
                        uvs.Add(new Vector2(tile, 0f));
                    }
                    triangles.Add(start); triangles.Add(start + 2); triangles.Add(start + 1);
                    triangles.Add(start); triangles.Add(start + 3); triangles.Add(start + 2);
                }
            }
        }
    }
}
