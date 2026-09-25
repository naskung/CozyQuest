using System;
using System.Collections.Generic;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>How a block sits in its cell and how it is walked into.</summary>
    public enum BlockShape { Cube, Slab, Wedge, Ridge, Stairs, Door, Fence, Post, Lantern }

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
        /// <summary>Slopes, steps, doors, windows and fences face a way; the rest look the same all round.</summary>
        public bool Turns => shape == BlockShape.Wedge || shape == BlockShape.Ridge || shape == BlockShape.Stairs || shape == BlockShape.Door
            || shape == BlockShape.Fence || id == "window" || id == "log_wall" || id == "plank_wall";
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
        public Blueprint Plan(string id) { foreach (Blueprint b in blueprints) if (b.id == id) return b; return null; }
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
