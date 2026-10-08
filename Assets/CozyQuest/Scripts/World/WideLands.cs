using System;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>What kind of land a place is (Documentation/Tools/make_wide_lands.py names them in the same order).</summary>
    public enum Biome : byte { Meadow, Forest, Pine, Autumn, Lakeshore, Marsh, Steppe, Rock, Snow, Hills, Vale }

    /// <summary>What else is true of a place: a path on it, kept clear of anything growing, water, a cliff, a shore, a hamlet's
    /// ground, a ruin's, a bridge's.</summary>
    [Flags] public enum LandFlag : byte { None = 0, Path = 1, Clear = 2, Water = 4, Cliff = 8, Shore = 16, Settle = 32, Ruin = 64, Bridge = 128 }

    /// <summary>The wide lands (Manas, 2026-10-05: "make the map bigger, about 1000 … mountains, waterfalls, different kinds of
    /// land, natural"): the 1000 × 1000 m map round the vale as it was designed and baked by
    /// Documentation/Tools/make_wide_lands.py into World/Wide lands.bytes — the ground's height every metre, and every two
    /// metres its biome, the level of any water on it and its flags — and its places (World/Wide lands.json: hamlets, ruins,
    /// falls, rivers, lakes, paths, bridges). The streamed chunks read it for their ground, colliders, colour, water and what
    /// grows (<see cref="ChunkLayout"/>, <see cref="WorldChunk"/>); nothing is generated at game start. Loaded by the
    /// <see cref="EnvironmentSystem"/> from its <c>lands</c> asset, in the editor too.</summary>
    public static class WideLands
    {
        public static bool Loaded { get; private set; }
        /// <summary>The south-west corner of the map and its size, world metres.</summary>
        public static float OriginX { get; private set; }
        public static float OriginZ { get; private set; }
        public static float Span => (heightRes - 1) * heightStep;
        public static Rect Area => new Rect(OriginX, OriginZ, Span, Span);
        public static int Version { get; private set; }
        static int heightRes, cellRes;
        static float heightStep = 1f, cellStep = 2f;
        static ushort[] heights, water;
        static byte[] biomes, flags;
        static int loadedFrom;

        /// <summary>Reads the baked map (once for the same asset). False with nothing loaded when the asset is missing or bad.</summary>
        public static bool Load(TextAsset asset)
        {
            if (!asset) { Unload(); return false; }
            if (Loaded && loadedFrom == asset.GetInstanceID()) return true;
            byte[] data = asset.bytes;
            try
            {
                if (data.Length < 36 || data[0] != 'C' || data[1] != 'Q' || data[2] != 'W' || data[3] != 'L') { Unload(); return false; }
                int at = 4;
                int I() { int v = BitConverter.ToInt32(data, at); at += 4; return v; }
                float F() { float v = BitConverter.ToSingle(data, at); at += 4; return v; }
                Version = I(); OriginX = F(); OriginZ = F(); heightRes = I(); I(); heightStep = F(); cellRes = I(); cellStep = F();
                heights = new ushort[heightRes * heightRes];
                Buffer.BlockCopy(data, at, heights, 0, heights.Length * 2); at += heights.Length * 2;
                biomes = new byte[cellRes * cellRes];
                Buffer.BlockCopy(data, at, biomes, 0, biomes.Length); at += biomes.Length;
                water = new ushort[cellRes * cellRes];
                Buffer.BlockCopy(data, at, water, 0, water.Length * 2); at += water.Length * 2;
                flags = new byte[cellRes * cellRes];
                Buffer.BlockCopy(data, at, flags, 0, flags.Length);
            }
            catch (Exception e) { Debug.LogWarning("CozyQuest: the wide lands could not be read: " + e.Message); Unload(); return false; }
            Loaded = true; loadedFrom = asset.GetInstanceID();
            return true;
        }
        public static void Unload() { Loaded = false; heights = water = null; biomes = flags = null; loadedFrom = 0; Places = null; placesFrom = 0; }
        // Read afresh at the start of every play (the baked map may have been made again since the editor read it).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetForPlay() => Unload();
        /// <summary>The lands' places (hamlets, ruins, falls…), read with the map.</summary>
        public static WideLandsPlaces Places { get; private set; }
        static int placesFrom;
        public static void LoadPlaces(TextAsset json)
        {
            if (!json) { Places = null; placesFrom = 0; return; }
            if (Places != null && placesFrom == json.GetInstanceID()) return;
            Places = WideLandsPlaces.Read(json); placesFrom = json.GetInstanceID();
        }
        /// <summary>What the place a point is in is called (a key in the language files): a hamlet, an abandoned house, a
        /// waterfall, the mere or the tarn, else the kind of land; null off the lands (the vale names its own places).</summary>
        public static string PlaceKey(Vector3 p)
        {
            if (!Loaded || !Inside(p.x, p.z)) return null;
            if (Places != null)
            {
                foreach (WideLandsPlaces.Hamlet h in Places.hamlets) if (Flat(p, h.x, h.z) < h.r + 12f) return "place." + h.id;
                foreach (WideLandsPlaces.Ruin r in Places.ruins) if (Flat(p, r.x, r.z) < 12f) return "place.ruin";
                foreach (WideLandsPlaces.Fall f in Places.falls) if (Flat(p, f.x, f.z) < 14f) return "place.falls";
                foreach (WideLandsPlaces.Lake l in Places.lakes)
                    if ((l.id == "mere" || l.id == "tarn") && Flat(p, l.x, l.z) < l.r + 14f) return "place." + l.id;
            }
            return "land." + BiomeAt(p.x, p.z).ToString().ToLowerInvariant();
        }
        static float Flat(Vector3 p, float x, float z) { float dx = p.x - x, dz = p.z - z; return Mathf.Sqrt(dx * dx + dz * dz); }

        /// <summary>Whether a point is on the map.</summary>
        public static bool Inside(float x, float z) => Loaded && x >= OriginX && z >= OriginZ && x <= OriginX + Span && z <= OriginZ + Span;

        static float H(int i, int k) => heights[Mathf.Clamp(k, 0, heightRes - 1) * heightRes + Mathf.Clamp(i, 0, heightRes - 1)] * .01f - 20f;
        /// <summary>The ground's height (bilinear between the metres; the edge's height past the map).</summary>
        public static float Height(float x, float z)
        {
            if (!Loaded) return 0f;
            float fx = (x - OriginX) / heightStep, fz = (z - OriginZ) / heightStep;
            fx = Mathf.Clamp(fx, 0f, heightRes - 1.001f); fz = Mathf.Clamp(fz, 0f, heightRes - 1.001f);
            int i = (int)fx, k = (int)fz; float u = fx - i, v = fz - k;
            return Mathf.Lerp(Mathf.Lerp(H(i, k), H(i + 1, k), u), Mathf.Lerp(H(i, k + 1), H(i + 1, k + 1), u), v);
        }
        /// <summary>The ground's normal, the same on both sides of a chunk's border.</summary>
        public static Vector3 Normal(float x, float z)
        {
            const float e = .5f;
            float dx = Height(x + e, z) - Height(x - e, z), dz = Height(x, z + e) - Height(x, z - e);
            return new Vector3(-dx, 2f * e, -dz).normalized;
        }
        /// <summary>How steep the ground is: 0 level, 1 at 45°.</summary>
        public static float Slope(float x, float z)
        {
            Vector3 n = Normal(x, z);
            return Mathf.Sqrt(Mathf.Max(0f, 1f - n.y * n.y)) / Mathf.Max(n.y, .05f);
        }

        static int Cell(float x, float z)
        {
            int i = Mathf.Clamp(Mathf.RoundToInt((x - OriginX) / cellStep), 0, cellRes - 1), k = Mathf.Clamp(Mathf.RoundToInt((z - OriginZ) / cellStep), 0, cellRes - 1);
            return k * cellRes + i;
        }
        public static Biome BiomeAt(float x, float z) => Loaded ? (Biome)biomes[Cell(x, z)] : Biome.Meadow;
        public static LandFlag FlagsAt(float x, float z) => Loaded && Inside(x, z) ? (LandFlag)flags[Cell(x, z)] : LandFlag.None;
        public static bool Has(float x, float z, LandFlag flag) => (FlagsAt(x, z) & flag) != 0;
        /// <summary>The biomes of the four cells round a point and how much each counts there (for colours that blend).</summary>
        public static void Blend(float x, float z, Biome[] kinds, float[] weights)
        {
            float fx = Mathf.Clamp((x - OriginX) / cellStep, 0f, cellRes - 1.001f), fz = Mathf.Clamp((z - OriginZ) / cellStep, 0f, cellRes - 1.001f);
            int i = (int)fx, k = (int)fz; float u = fx - i, v = fz - k;
            kinds[0] = (Biome)biomes[k * cellRes + i]; weights[0] = (1 - u) * (1 - v);
            kinds[1] = (Biome)biomes[k * cellRes + i + 1]; weights[1] = u * (1 - v);
            kinds[2] = (Biome)biomes[(k + 1) * cellRes + i]; weights[2] = (1 - u) * v;
            kinds[3] = (Biome)biomes[(k + 1) * cellRes + i + 1]; weights[3] = u * v;
        }
        /// <summary>How much of a flag is round a point, 0–1, blended between the cells (a path's soft edge).</summary>
        public static float FlagShare(float x, float z, LandFlag flag)
        {
            if (!Loaded || !Inside(x, z)) return 0f;
            float fx = Mathf.Clamp((x - OriginX) / cellStep, 0f, cellRes - 1.001f), fz = Mathf.Clamp((z - OriginZ) / cellStep, 0f, cellRes - 1.001f);
            int i = (int)fx, k = (int)fz; float u = fx - i, v = fz - k;
            float F(int a, int b) => (flags[b * cellRes + a] & (byte)flag) != 0 ? 1f : 0f;
            return Mathf.Lerp(Mathf.Lerp(F(i, k), F(i + 1, k), u), Mathf.Lerp(F(i, k + 1), F(i + 1, k + 1), u), v);
        }

        /// <summary>Whether there is water over this cell, and its surface's height.</summary>
        public static bool Water(float x, float z, out float level)
        {
            level = 0f;
            if (!Loaded || !Inside(x, z)) return false;
            ushort w = water[Cell(x, z)];
            if (w == 0) return false;
            level = w * .01f - 20f;
            return true;
        }
        /// <summary>The water of a cell by its grid index (for the chunks' water meshes): false when none.</summary>
        public static bool WaterCell(int i, int k, out float level)
        {
            level = 0f;
            if (!Loaded || i < 0 || k < 0 || i >= cellRes || k >= cellRes) return false;
            ushort w = water[k * cellRes + i];
            if (w == 0) return false;
            level = w * .01f - 20f;
            return true;
        }
        public static float CellStep => cellStep;
        public static int CellRes => cellRes;
        /// <summary>The cell a point falls in (its grid index), for the chunks' water meshes.</summary>
        public static Vector2Int CellOf(float x, float z) => new Vector2Int(Mathf.RoundToInt((x - OriginX) / cellStep), Mathf.RoundToInt((z - OriginZ) / cellStep));
        public static Vector2 CellCentre(int i, int k) => new Vector2(OriginX + i * cellStep, OriginZ + k * cellStep);
        /// <summary>How deep the water is here (0 on dry land).</summary>
        public static float Depth(float x, float z) => Water(x, z, out float level) ? Mathf.Max(0f, level - Height(x, z)) : 0f;
        /// <summary>Water a float can lie on: water here and all round within half a metre, deep enough to swim a fish.</summary>
        public static bool Fishable(Vector3 at, out float surface)
        {
            surface = 0f;
            if (!Water(at.x, at.z, out surface) || surface - Height(at.x, at.z) < .45f) return false;
            for (int a = 0; a < 8; a++)
            {
                float t = a * Mathf.PI * .25f;
                if (!Water(at.x + Mathf.Cos(t) * .7f, at.z + Mathf.Sin(t) * .7f, out _)) return false;
            }
            return true;
        }
    }

    /// <summary>The wide lands' places as the generator wrote them (World/Wide lands.json); points are flat lists of x, z,
    /// height.</summary>
    [Serializable]
    public sealed class WideLandsPlaces
    {
        [Serializable] public sealed class Hamlet { public string id, kind; public float x, z, y, r; }
        [Serializable] public sealed class Ruin { public string id; public float x, z, y, yaw; }
        [Serializable] public sealed class Fall { public string river; public float x, z, top, bottom, dirx, dirz, width; }
        [Serializable] public sealed class Line { public string id; public float width; public float[] points; }
        [Serializable] public sealed class Lake { public string id; public float x, z, level, r; }
        [Serializable] public sealed class Bridge { public float x, z, y, yaw, length; public string path, river; }
        [Serializable] public sealed class Tor { public float x, z, h; }
        public int version;
        public Hamlet[] hamlets = Array.Empty<Hamlet>();
        public Ruin[] ruins = Array.Empty<Ruin>();
        public Fall[] falls = Array.Empty<Fall>();
        public Line[] rivers = Array.Empty<Line>(), paths = Array.Empty<Line>();
        public Lake[] lakes = Array.Empty<Lake>();
        public Bridge[] bridges = Array.Empty<Bridge>();
        public Tor[] tors = Array.Empty<Tor>();
        public static WideLandsPlaces Read(TextAsset json) => json ? JsonUtility.FromJson<WideLandsPlaces>(json.text) : null;
    }
}
