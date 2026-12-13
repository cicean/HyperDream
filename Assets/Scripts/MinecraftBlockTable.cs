using System;
using UnityEngine;

namespace HyperDream
{
    /// <summary>Scanned room label -> Minecraft block. Labels not listed use BlockTiles.ForLabel.</summary>
    [CreateAssetMenu(menuName = "HyperDream/Minecraft Block Table")]
    public class MinecraftBlockTable : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            [Tooltip("Room-scan label, e.g. FLOOR, WALL_FACE, TABLE, COUCH, STORAGE, LAMP")]
            public string label;
            public BlockKind block;
        }

        public Entry[] entries = Array.Empty<Entry>();

        public BlockKind For(string label)
        {
            foreach (var e in entries)
                if (e.label == label) return e.block;
            return BlockTiles.ForLabel(label);
        }

        /// <summary>Fills the table with the defaults from BlockTiles (used by the scene builder).</summary>
        public void ResetToDefaults()
        {
            string[] labels =
            {
                "FLOOR", "CEILING", "WALL_FACE", "INVISIBLE_WALL_FACE", "INNER_WALL_FACE", "TABLE", "COUCH", "BED", "STORAGE",
                "SCREEN", "WINDOW_FRAME", "DOOR_FRAME", "WALL_ART", "LAMP", "PLANT", "OTHER",
            };
            entries = new Entry[labels.Length];
            for (var i = 0; i < labels.Length; i++) entries[i] = new Entry { label = labels[i], block = BlockTiles.ForLabel(labels[i]) };
        }
    }
}
