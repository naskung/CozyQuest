using System;
using System.Collections.Generic;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>How a block sits in its cell and how it is walked into. Saved as numbers: new shapes go on the end.</summary>
    public enum BlockShape { Cube, Slab, Wedge, Ridge, Stairs, Door, Fence, Post, Lantern, Boxes, Gate }
    /// <summary>The tabs of the hammer's palette. Saved as numbers: new tabs go on the end.</summary>
    public enum BuildCategory { Floors, Walls, Openings, Roofs, Frame, Stairs, Fences, Fixtures, Landscape }

    /// <summary>One kind of block the hammer builds: its cost, its shape, its model and its picture.</summary>
    [Serializable]
    public sealed class BlockType
    {
        public string id;
        public BlockShape shape;
        [Tooltip("Cells it stands in, upwards: a door is two.")] public int height = 1;
        public string[] costItems = Array.Empty<string>();
        public int[] costCounts = Array.Empty<int>();
        [Tooltip("The block in its cell, centred on it, facing +z unturned.")] public Mesh mesh;
        [Tooltip("For a slope or steps: the convex shape the wanderer walks on.")] public Mesh collider;
        public Sprite icon;
        [Tooltip("What it is (a wall, an arched window) and what it is made of (plank, brick): each material a design comes in is a block of its own.")]
        public string design, material;
        public BuildCategory category;
        [Tooltip("For a block drawn from boxes: each box, in the cell's space.")] public Bounds[] boxes = Array.Empty<Bounds>();
        [Tooltip("It faces a way, so turning it shows.")] public bool faces;
        [Tooltip("Where its lamp or fire glows after dark, in the cell's space; nowhere when zero.")] public Vector3 glow;
        [Tooltip("Metres it spans across and deep: 3 for the town kit's pieces (Kenney's Fantasy Town Kit), which stand on a "
            + "three-metre lattice, their origin the middle cell of the nine.")] public int span = 1;
        [Tooltip("The cells it fills, from its origin cell, unturned: a town kit wall only the strip along its edge, a floor only "
            + "its middle, so a floor, walls and more share one three-metre square. Empty: its column, height cells tall.")]
        public Vector3Int[] fills = Array.Empty<Vector3Int>();
        [Tooltip("A town kit door's hinge, in the block's space: its leaf (the collider mesh) swings about it.")] public Vector3 hinge;
        [Tooltip("Kept so older saves still load, but no longer in the palette (the first 1 m kit, retired 2026-09-29).")] public bool retired;
        /// <summary>The cells it fills from its origin, turned by quarter turns.</summary>
        public IEnumerable<Vector3Int> Cells(int turn)
        {
            if (fills.Length == 0) { for (int up = 0; up < height; up++) yield return new Vector3Int(0, up, 0); yield break; }
            foreach (Vector3Int at in fills) yield return BlockCatalog.Turned(at, turn);
        }
        /// <summary>Slopes, steps, doors, windows and fences face a way; the rest look the same all round.</summary>
        public bool Turns => faces || shape == BlockShape.Wedge || shape == BlockShape.Ridge || shape == BlockShape.Stairs || shape == BlockShape.Door
            || shape == BlockShape.Fence || shape == BlockShape.Gate || id == "window" || id == "log_wall" || id == "plank_wall";
    }
    [Serializable]
    public sealed class BlueprintCell
    {
        public Vector3Int at;
        public string block;
        [Range(0, 3)] public int turn;
    }
    /// <summary>A whole building, placed in one go: every block, where it goes, and which way it faces.</summary>
    [Serializable]
    public sealed class Blueprint
    {
        public string id;
        public Vector3Int size;
        public BlueprintCell[] cells = Array.Empty<BlueprintCell>();
        public Sprite icon;
    }

    /// <summary>Every block the hammer can place and every ready-made plan.</summary>
    [CreateAssetMenu(menuName = "CozyQuest/Block catalogue")]
    public sealed class BlockCatalog : ScriptableObject
    {
        public BlockType[] blocks = Array.Empty<BlockType>();
        public Blueprint[] blueprints = Array.Empty<Blueprint>();
        public BlockType Find(string id) { foreach (BlockType b in blocks) if (b.id == id) return b; return null; }
        public int IndexOf(BlockType block) => Array.IndexOf(blocks, block);

        // The blocks by design and the designs by tab, worked out once from the blocks as they are.
        [NonSerialized] BlockType[] sorted;
        [NonSerialized] Dictionary<string, List<BlockType>> byDesign;
        [NonSerialized] List<string>[] byCategory;
        void Sort()
        {
            if (sorted == blocks && byDesign != null) return;
            sorted = blocks;
            byDesign = new Dictionary<string, List<BlockType>>();
            byCategory = new List<string>[Enum.GetValues(typeof(BuildCategory)).Length];
            for (int i = 0; i < byCategory.Length; i++) byCategory[i] = new List<string>();
            foreach (BlockType b in blocks)
            {
                if (b.retired) continue;
                string design = string.IsNullOrEmpty(b.design) ? b.id : b.design;
                if (!byDesign.TryGetValue(design, out List<BlockType> list)) { byDesign[design] = list = new List<BlockType>(); byCategory[(int)b.category].Add(design); }
                list.Add(b);
            }
        }
        static readonly List<string> none = new List<string>();
        static readonly List<BlockType> noBlocks = new List<BlockType>();
        /// <summary>The designs in a tab of the palette, in order.</summary>
        public List<string> Designs(BuildCategory category) { Sort(); return (int)category < byCategory.Length ? byCategory[(int)category] : none; }
        /// <summary>Every material a design comes in, the first the one it starts in.</summary>
        public List<BlockType> Variants(string design) { Sort(); return design != null && byDesign.TryGetValue(design, out List<BlockType> list) ? list : noBlocks; }
        /// <summary>The design in that material, or in its first when it does not come in it (or none is asked for).</summary>
        public BlockType Variant(string design, string material)
        {
            List<BlockType> list = Variants(design);
            foreach (BlockType b in list) if (b.material == material) return b;
            return material == null && list.Count > 0 ? list[0] : null;
        }
        public BlockType First(BuildCategory category) { List<string> designs = Designs(category); return designs.Count > 0 ? Variant(designs[0], null) : null; }
        /// <summary>What a block is called: the design, and its material when it comes in more than one.</summary>
        public string Name(BlockType block)
        {
            if (block == null) return "";
            if (string.IsNullOrEmpty(block.design)) return Lang.T("block." + block.id);
            string design = Lang.T("design." + block.design);
            return Variants(block.design).Count > 1 ? Lang.F("build.named", design, Lang.T("material." + block.material)) : design;
        }
        public Blueprint Plan(string id) { foreach (Blueprint b in blueprints) if (b.id == id) return b; return null; }
        /// <summary>Whether a plan is laid on the town kit's three-metre lattice.</summary>
        public bool OnLattice(Blueprint plan)
        {
            if (plan == null) return false;
            foreach (BlueprintCell cell in plan.cells) { BlockType b = Find(cell.block); if (b != null && b.span > 1) return true; }
            return false;
        }
        /// <summary>What a whole plan costs, item by item.</summary>
        public Dictionary<string, int> Cost(Blueprint plan)
        {
            var total = new Dictionary<string, int>();
            foreach (BlueprintCell cell in plan.cells)
            {
                BlockType block = Find(cell.block);
                if (block == null) continue;
                for (int i = 0; i < block.costItems.Length; i++)
                    total[block.costItems[i]] = (total.TryGetValue(block.costItems[i], out int n) ? n : 0) + block.costCounts[i];
            }
            return total;
        }
        public static Dictionary<string, int> Cost(BlockType block)
        {
            var total = new Dictionary<string, int>();
            for (int i = 0; i < block.costItems.Length; i++) total[block.costItems[i]] = block.costCounts[i];
            return total;
        }
        /// <summary>A plan's cell turned about its origin by quarter turns.</summary>
        public static Vector3Int Turned(Vector3Int at, int turn)
        {
            for (int i = 0; i < (turn & 3); i++) at = new Vector3Int(at.z, at.y, -at.x);
            return at;
        }
    }
}
