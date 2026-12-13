namespace HyperDream
{
    /// <summary>Minecraft block kinds used for the scanned room.</summary>
    public enum BlockKind : byte
    {
        None = 0, Planks, StoneBricks, Log, CraftingTable, Wool, Chest, BlackGlass, Glass, Door, Glowstone, Leaves, Cobblestone,
    }

    /// <summary>
    /// Scanned room label -> block kind, and block kind + face -> tile in Assets/Textures/MinecraftBlocks.png (8 x 2 tiles).
    /// </summary>
    public static class BlockTiles
    {
        public const int Columns = 8, Rows = 2;
        public const int Top = 0, Side = 1, Bottom = 2;

        /// <summary>Default block for a room-scan label (MRUK SceneLabels name); None for labels that are not built.</summary>
        public static BlockKind ForLabel(string label)
        {
            switch (label)
            {
                case "FLOOR": return BlockKind.Planks;
                case "CEILING": return BlockKind.Log;
                case "WALL_FACE":
                case "INVISIBLE_WALL_FACE":
                case "INNER_WALL_FACE": return BlockKind.StoneBricks;
                case "TABLE": return BlockKind.CraftingTable;
                case "COUCH":
                case "BED": return BlockKind.Wool;
                case "STORAGE": return BlockKind.Chest;
                case "SCREEN": return BlockKind.BlackGlass;
                case "WINDOW_FRAME": return BlockKind.Glass;
                case "DOOR_FRAME": return BlockKind.Door;
                case "WALL_ART": return BlockKind.Planks;
                case "LAMP": return BlockKind.Glowstone;
                case "PLANT": return BlockKind.Leaves;
                case "OTHER": return BlockKind.Cobblestone;
                default: return BlockKind.None;
            }
        }

        /// <summary>Atlas tile for a face (Top, Side or Bottom) of a block.</summary>
        public static int Tile(BlockKind kind, int face)
        {
            switch (kind)
            {
                case BlockKind.Planks: return 0;
                case BlockKind.StoneBricks: return 1;
                case BlockKind.Log: return face == Side ? 3 : 2;
                case BlockKind.CraftingTable: return face == Top ? 4 : face == Side ? 14 : 0;
                case BlockKind.Wool: return 5;
                case BlockKind.Chest: return face == Side ? 6 : 7;
                case BlockKind.BlackGlass: return 8;
                case BlockKind.Glass: return 9;
                case BlockKind.Door: return 10;
                case BlockKind.Glowstone: return 11;
                case BlockKind.Leaves: return 12;
                case BlockKind.Cobblestone: return 13;
                default: return 15;
            }
        }
    }
}
