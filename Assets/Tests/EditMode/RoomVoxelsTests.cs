using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace HyperDream.Tests
{
    public class RoomVoxelsTests
    {
        const float V = 0.25f;

        [Test]
        public void LabelsMapToTheirBlocks()
        {
            Assert.AreEqual(BlockKind.Planks, BlockTiles.ForLabel("FLOOR"));
            Assert.AreEqual(BlockKind.StoneBricks, BlockTiles.ForLabel("WALL_FACE"));
            Assert.AreEqual(BlockKind.CraftingTable, BlockTiles.ForLabel("TABLE"));
            Assert.AreEqual(BlockKind.Chest, BlockTiles.ForLabel("STORAGE"));
            Assert.AreEqual(BlockKind.Glass, BlockTiles.ForLabel("WINDOW_FRAME"));
            Assert.AreEqual(BlockKind.None, BlockTiles.ForLabel("GLOBAL_MESH"));
            Assert.AreEqual(4, BlockTiles.Tile(BlockKind.CraftingTable, BlockTiles.Top));
            Assert.AreEqual(14, BlockTiles.Tile(BlockKind.CraftingTable, BlockTiles.Side));
        }

        [Test]
        public void MainWallAndFloorLieOnCellBoundaries()
        {
            // Wall at x = 1.37 facing -x (into the room), floor at y = -1.43, both rotated arbitrarily in yaw.
            var grid = RoomVoxels.GridFrame(-1.43f, new Vector3(1.37f, 0.2f, 0.6f), Vector3.left);
            var toGrid = grid.inverse;
            Assert.AreEqual(0f, toGrid.MultiplyPoint3x4(new Vector3(1.37f, -1.43f, 3f)).z, 1e-5f);
            Assert.AreEqual(0f, toGrid.MultiplyPoint3x4(new Vector3(0.2f, -1.43f, 3f)).y, 1e-5f);
            Assert.AreEqual(Vector3.forward.z, toGrid.MultiplyVector(Vector3.left).z, 1e-5f);
        }

        [Test]
        public void FloorSlabFillsTheRowJustBelowTheFloor()
        {
            var grid = RoomVoxels.GridFrame(0f, Vector3.zero, Vector3.forward);
            // Floor anchor: plane normal (+z local) points up, 1 m x 1 m centred at (0.5, 0, 0.5).
            var floor = Matrix4x4.TRS(new Vector3(0.5f, 0f, 0.5f), Quaternion.LookRotation(Vector3.up, Vector3.forward), Vector3.one);
            var piece = RoomVoxels.PlaneSlab(BlockKind.Planks, floor, new Rect(-0.5f, -0.5f, 1f, 1f), new Vector3(0.5f, 1f, 0.5f), V);
            var cells = RoomVoxels.Fill(new[] { piece }, grid, V);
            Assert.AreEqual(16, cells.Count);
            foreach (var c in cells.Keys) Assert.AreEqual(-1, c.y);
            Assert.IsTrue(cells.ContainsKey(new Vector3Int(0, -1, 0)));
            Assert.IsTrue(cells.ContainsKey(new Vector3Int(3, -1, 3)));
        }

        [Test]
        public void LaterPiecesOverwriteAndTinyPiecesStillGetABlock()
        {
            var grid = Matrix4x4.identity;
            var big = new RoomPiece { Kind = BlockKind.Planks, LocalToWorld = Matrix4x4.identity, Min = Vector3.zero, Max = Vector3.one * 0.5f };
            var table = new RoomPiece { Kind = BlockKind.CraftingTable, LocalToWorld = Matrix4x4.identity, Min = Vector3.zero, Max = Vector3.one * 0.25f };
            var lamp = new RoomPiece { Kind = BlockKind.Glowstone, LocalToWorld = Matrix4x4.Translate(new Vector3(2.01f, 0.01f, 0.01f)), Min = Vector3.zero, Max = Vector3.one * 0.05f };
            var cells = RoomVoxels.Fill(new[] { big, table, lamp }, grid, V);
            Assert.AreEqual(BlockKind.CraftingTable, cells[Vector3Int.zero]);
            Assert.AreEqual(BlockKind.Planks, cells[new Vector3Int(1, 1, 1)]);
            Assert.AreEqual(BlockKind.Glowstone, cells[new Vector3Int(8, 0, 0)]);
        }

        [Test]
        public void FloorOutlineCutsOutCellsOutsideTheRoomShape()
        {
            var piece = new RoomPiece
            {
                Kind = BlockKind.Planks, LocalToWorld = Matrix4x4.identity, Min = Vector3.zero, Max = new Vector3(1f, 1f, V),
                Outline = new[] { Vector2.zero, new Vector2(1f, 0f), new Vector2(0f, 1f) },   // lower-left triangle
            };
            var cells = RoomVoxels.Fill(new[] { piece }, Matrix4x4.identity, V);
            Assert.IsTrue(cells.ContainsKey(new Vector3Int(0, 0, 0)));
            Assert.IsFalse(cells.ContainsKey(new Vector3Int(3, 3, 0)));
        }

        [Test]
        public void MeshHasOnlyOutsideFacesWindingOutward()
        {
            var cells = new Dictionary<Vector3Int, BlockKind> { [Vector3Int.zero] = BlockKind.Planks, [Vector3Int.right] = BlockKind.StoneBricks };
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            RoomVoxels.BuildMesh(cells, V, v, n, uv, t);
            Assert.AreEqual(10 * 4, v.Count);
            for (var i = 0; i < t.Count; i += 3)
            {
                var face = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]).normalized;
                Assert.Greater(Vector3.Dot(face, n[t[i]]), 0.99f);
                var centre = (v[t[i]] + v[t[i + 1]] + v[t[i + 2]]) / 3f;
                Assert.Greater(Vector3.Dot(centre - new Vector3(0.25f, 0.125f, 0.125f), n[t[i]]), 0f);
            }
        }
    }
}
