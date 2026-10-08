using System;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>A villager's garden or field, growing (Manas, 2026-10-08: "add vegetables — why is it just dug and bare — and
    /// have the NPCs pick them, take them to sell themselves and sow again, a cycle, so it looks natural"): beds of crops from
    /// the crop catalogue, one bed picked and sown again each day, so the beds stand at every stage from sprouts to ripe.
    /// Its keeper (<see cref="Townsfolk.garden"/>) picks the day's bed into a basket of a morning, takes it to the market,
    /// where the pick lies on the stall's counter and sells down through the day, and sows the bed again once it is sold
    /// (<see cref="TownActivity.Garden"/>, <see cref="TownActivity.Sell"/>). Everything follows the village clock: the keeper
    /// picks and sows plant by plant, and whatever is not done by its hour is done then (a night's sleep, a loaded game, the
    /// keeper kept away), so nothing is saved and a day replays the same. Drawn with Graphics.RenderMesh; nothing to bump into.</summary>
    public sealed class FolkGarden : MonoBehaviour
    {
        /// <summary>One bed: a row of tiles (the catalogue's tile of plants each) along a ridge, picked every
        /// <see cref="Cycle"/> days, this many days into the cycle.</summary>
        [Serializable]
        public struct Bed
        {
            [Tooltip("The first and the last tile's middle, on the ridge.")] public Vector3 from, to;
            public int tiles;
            [Tooltip("Days into the cycle (each bed its own, so one bed is picked each day).")] public int offset;
            [Tooltip("Which sides the keeper may stand on to work it: 1 south (-z side), 2 north, 3 both.")] public int sides;
        }

        public CropCatalog catalog;
        public Material leaves, produce;
        [Tooltip("What it grows, by catalogue id: each sowing takes one of those in season.")] public string[] crops = Array.Empty<string>();
        public Bed[] beds = Array.Empty<Bed>();
        [Tooltip("A tile's depth across its bed: its plants pressed a little closer to sit on the ridge.")] public float across = .78f;
        [Tooltip("How big the plants are drawn: the catalogue's tile is two plants a side for a 1.2 m plot, so tiles further "
            + "apart along a bed draw them bigger, evenly spaced (Manas, 2026-10-08: at the plots' size the beds read as bare).")] public float plantScale = 1f;
        [Tooltip("How far from a bed's line the keeper stands to work it (in the furrow beside it).")] public float reach = .5f;
        [Tooltip("The townsfolk who keeps it (npc id).")] public string keeper;
        [Header("The day (village hours)")]
        [Tooltip("The day's bed is all picked by then.")] public float pickedBy = 8.5f;
        [Tooltip("The pick is at the market by then.")] public float deliveredBy = 9.5f;
        [Tooltip("The bed is all sown again by then.")] public float sownBy = 11.5f;
        [Tooltip("The market's heap is sold by then.")] public float soldBy = 18f;
        [Header("The market")]
        [Tooltip("Where the pick lies for sale: a stall's counter top or the crate beside it, +z its front.")] public Transform market;
        [Tooltip("How many of the pick lie there, at most.")] public int heap = 8;
        [Tooltip("The room they are laid out in (across, deep), metres: heaped in layers when it is full.")] public Vector2 heapArea = new Vector2(.6f, .3f);

        /// <summary>Every bed is picked once in this many days: as many as there are beds.</summary>
        public int Cycle => Mathf.Max(1, beds.Length);
        public static readonly System.Collections.Generic.List<FolkGarden> All = new System.Collections.Generic.List<FolkGarden>();
        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        // Today's bed, plant by plant: picked, and sown again (the keeper's doing; the clock's past its hours).
        int stateDay = int.MinValue, due = -1;
        bool[] picked = Array.Empty<bool>(), sown = Array.Empty<bool>(), skipped = Array.Empty<bool>();
        bool delivered;
        RenderParams leafDraw, foodDraw;
        bool drawReady;

        static int Mod(int a, int n) => ((a % n) + n) % n;
        static Season SeasonOf(int day) => (Season)Mod(day / VillageClock.DaysPerSeason, 4);
        static int Day => VillageClock.Active ? VillageClock.Active.DayNumber : 0;
        static float Hour => VillageClock.Active ? VillageClock.Active.Hour : 12f;
        float Now => Day * 24f + Hour;

        /// <summary>The bed picked and sown again on a day.</summary>
        public int DueOn(int day)
        {
            for (int b = 0; b < beds.Length; b++) if (Mod(day + beds[b].offset, Cycle) == 0) return b;
            return -1;
        }
        /// <summary>The crop of a bed's sowing (the cycle number), one of those in season on the day it is sown.</summary>
        public CropType CropOf(int bed, int cycle)
        {
            if (!catalog || crops.Length == 0) return null;
            int sownOn = cycle * Cycle - beds[bed].offset;
            Seasons now = VillageClock.Flag(SeasonOf(sownOn));
            int fits = 0;
            foreach (string id in crops) { CropType c = catalog.Has(id) ? catalog.Find(id) : null; if (c != null && (c.seasons & now) != 0) fits++; }
            int pick = Mod(Townsfolk.Hash(name) + bed * 7919 + cycle * 104729, Mathf.Max(1, fits));
            foreach (string id in crops)
            {
                CropType c = catalog.Has(id) ? catalog.Find(id) : null;
                if (c == null || fits > 0 && (c.seasons & now) == 0) continue;
                if (pick-- == 0) return c;
            }
            return catalog.Find(crops[0]);
        }
        int CycleOn(int bed, int day) => Mathf.FloorToInt((day + beds[bed].offset) / (float)Cycle);
        /// <summary>How far a bed's crop of this cycle has grown at an hour (in hours from the start of day 0): from its sowing
        /// (the sown-by hour of its day) to ripe three fifths of the way to its next picking.</summary>
        float GrowthOf(int bed, int cycle, float now)
        {
            // Ripe three fifths of the way round, so a good part of the garden stands full.
            float sownAt = (cycle * Cycle - beds[bed].offset) * 24f + sownBy, ripeAt = sownAt + Mathf.Max(12f, Cycle * 24f * .6f);
            return Mathf.Clamp01((now - sownAt) / (ripeAt - sownAt));
        }

        void Today()
        {
            int day = Day;
            if (day == stateDay) return;
            stateDay = day; due = DueOn(day); delivered = false;
            int n = due >= 0 ? beds[due].tiles : 0;
            picked = new bool[n]; sown = new bool[n]; skipped = new bool[n];
        }
        bool Picked(int tile) => picked[tile] || Hour >= pickedBy;
        bool Sown(int tile) => sown[tile] || Hour >= sownBy;
        /// <summary>The pick is at the market (the keeper has sold it, or its hour has come): only then is the bed sown.</summary>
        public bool Delivered { get { Today(); return delivered || Hour >= deliveredBy; } }

        /// <summary>Today's crop being picked (what the basket and the stall hold).</summary>
        public CropType Picking { get { Today(); return due >= 0 ? CropOf(due, CycleOn(due, Day) - 1) : null; } }
        /// <summary>How many of today's bed are picked.</summary>
        public int PickedToday { get { Today(); int n = 0; for (int t = 0; t < picked.Length; t++) if (Picked(t)) n++; return n; } }
        public int SownToday { get { Today(); int n = 0; for (int t = 0; t < sown.Length; t++) if (Sown(t)) n++; return n; } }
        public int DueBed { get { Today(); return due; } }

        /// <summary>The next of today's plants to pick, or (with <paramref name="sow"/>, once the pick is sold) bare soil to
        /// sow, nearest to a point (with <paramref name="can"/>, the nearest it allows); -1 when there is none.</summary>
        public int Next(bool sow, Vector3 from, Predicate<int> can = null)
        {
            Today();
            if (due < 0 || sow && !Delivered) return -1;
            order.Clear();
            for (int t = 0; t < picked.Length; t++) if (!skipped[t] && (sow ? Picked(t) && !Sown(t) : !Picked(t))) order.Add(t);
            order.Sort((a, b) => (TileAt(due, a) - from).sqrMagnitude.CompareTo((TileAt(due, b) - from).sqrMagnitude));
            foreach (int t in order) if (can == null || can(t)) return t;
            return -1;
        }
        static readonly System.Collections.Generic.List<int> order = new System.Collections.Generic.List<int>();
        /// <summary>What is left of today's work that the keeper cannot get to is left to the clock.</summary>
        public void SkipAll() { Today(); for (int t = 0; t < skipped.Length; t++) skipped[t] = true; }
        /// <summary>Picks one of today's plants; false when it was picked already.</summary>
        public bool Pick(int tile)
        {
            Today();
            if (tile < 0 || tile >= picked.Length || Picked(tile)) return false;
            picked[tile] = true;
            if (Near(TileAt(due, tile))) { VillageSounds.PlayAt(Sfx.Harvest, TileAt(due, tile), .45f); VillageSounds.PlayAt(Sfx.Leaves, TileAt(due, tile), .3f); }
            return true;
        }
        /// <summary>Sows one tile of today's bed again.</summary>
        public bool Sow(int tile)
        {
            Today();
            if (tile < 0 || tile >= sown.Length || !Picked(tile) || Sown(tile)) return false;
            sown[tile] = true;
            if (Near(TileAt(due, tile))) VillageSounds.PlayAt(Sfx.Sow, TileAt(due, tile), .4f);
            return true;
        }
        /// <summary>A tile the keeper cannot get to is left to the clock.</summary>
        public void Skip(int tile) { Today(); if (tile >= 0 && tile < skipped.Length) skipped[tile] = true; }
        /// <summary>The pick has reached the market: on the counter from now, and the bed may be sown.</summary>
        public void Deliver() { Today(); delivered = true; }
        static bool Near(Vector3 at)
        {
            Camera view = Camera.main;
            return view && (view.transform.position - at).sqrMagnitude < 70f * 70f;
        }

        /// <summary>A tile's middle on its ridge.</summary>
        public Vector3 TileAt(int bed, int tile)
        {
            Bed b = beds[bed];
            return b.tiles <= 1 ? b.from : Vector3.Lerp(b.from, b.to, tile / (b.tiles - 1f));
        }
        /// <summary>Where the keeper stands to work a tile from one side of its bed (-1 south, +1 north), in the furrow beside
        /// it, and the way they face it; false when that side is not stood on (against the fence).</summary>
        public bool Stand(int bed, int tile, int side, out Vector3 at, out float yaw)
        {
            at = Vector3.zero; yaw = 0f;
            if (bed < 0 || bed >= beds.Length) return false;
            Bed b = beds[bed];
            if ((b.sides & (side < 0 ? 1 : 2)) == 0) return false;
            Vector3 along = b.to - b.from; along.y = 0f;
            Vector3 north = Vector3.Cross(along.sqrMagnitude > 1e-4f ? along.normalized : Vector3.right, Vector3.up);
            if (north.z < 0f) north = -north;
            at = TileAt(bed, tile) + north * reach * side;
            yaw = Mathf.Atan2(-north.x * side, -north.z * side) * Mathf.Rad2Deg;
            return true;
        }

        // ---- Drawing: every tile its crop's plants at their stage (the meadow plots' meshes), the produce swelling as they
        // ripen; the day's pick on the stall's counter.
        void LateUpdate()
        {
            if (!catalog || beds.Length == 0) return;
            Today(); Ready();
            int day = Day; float now = Now;
            for (int b = 0; b < beds.Length; b++)
            {
                int cycle = CycleOn(b, day);
                bool today = b == due;
                CropType growing = CropOf(b, cycle), ripe = today ? CropOf(b, cycle - 1) : null;
                float growth = GrowthOf(b, cycle, now);
                for (int t = 0; t < beds[b].tiles; t++)
                {
                    if (today)
                    {
                        if (!Picked(t)) { DrawTile(ripe, 1f, b, t); continue; }
                        if (!Sown(t)) continue;
                    }
                    DrawTile(growing, growth, b, t);
                }
            }
            DrawHeap();
        }
        void DrawTile(CropType crop, float growth, int bed, int tile)
        {
            if (crop == null || crop.stages == null || crop.stages.Length == 0) return;
            // A seedling from the moment it is sown (the catalogue's first stage is a few leaves too small to be seen from the
            // high view: a sown bed read as bare).
            Mesh stage = crop.stages[Mathf.Max(FarmPlot.StageFor(growth, crop.stages.Length), Mathf.Min(1, crop.stages.Length - 1))];
            // Sprouts already a row of green, the ripe plants full-sized.
            float size = Mathf.Lerp(.4f, 1f, Mathf.SmoothStep(0f, 1f, growth)) * plantScale;
            Bed b = beds[bed];
            Vector3 along = b.to - b.from; along.y = 0f;
            float yaw = along.sqrMagnitude > 1e-4f ? Mathf.Atan2(along.x, along.z) * Mathf.Rad2Deg - 90f : 0f;
            // Each tile turned a little its own way (a quarter turn at most, so it keeps to its ridge).
            float turn = (Mod(Townsfolk.Hash(name) + bed * 31 + tile * 17, 4) - 1.5f) * 6f;
            Matrix4x4 place = Matrix4x4.TRS(TileAt(bed, tile), Quaternion.Euler(0f, yaw + turn, 0f), new Vector3(size, size, size * across));
            if (stage) Graphics.RenderMesh(leafDraw, stage, 0, place);
            float swell = Mathf.InverseLerp(.62f, 1f, growth);
            if (crop.produce && swell > 0f) Graphics.RenderMesh(foodDraw, crop.produce, 0, place * Matrix4x4.Scale(Vector3.one * Mathf.Lerp(.3f, 1f, swell)));
        }
        /// <summary>How many of the day's pick lie on the counter now: all of it once it is there, fewer through the day.</summary>
        public int OnCounter
        {
            get
            {
                Today();
                float hour = Hour;
                if (due < 0 || !market || !Delivered || hour >= soldBy) return 0;
                float from = Mathf.Min(deliveredBy, hour), left = Mathf.Clamp01((soldBy - hour) / Mathf.Max(.5f, soldBy - from));
                return Mathf.Clamp(Mathf.CeilToInt(Mathf.Min(heap, beds[due].tiles * 2) * left), 0, heap);
            }
        }
        void DrawHeap()
        {
            int count = OnCounter;
            CropType crop = count > 0 ? Picking : null;
            if (crop == null || !One(crop)) return;
            // Side by side over the room there is, the front row first, then a layer on top; each turned its own way, big enough
            // to be told from the high view (a handful of the first-modelled crops bigger still: it is several).
            float size = crop.single ? .2f : .3f, pitch = size * .85f;
            int cols = Mathf.Max(1, Mathf.FloorToInt(heapArea.x / pitch)), rows = Mathf.Max(1, Mathf.FloorToInt(heapArea.y / pitch)), per = cols * rows;
            for (int i = 0; i < count; i++)
            {
                int layer = i / per, k = i % per, col = k % cols, row = k / cols;
                Vector3 at = new Vector3((col - (cols - 1) * .5f) * heapArea.x / cols + layer * .05f, layer * size * .45f, ((rows - 1) * .5f - row) * heapArea.y / rows + layer * .03f);
                Draw(crop, market.localToWorldMatrix, at, i * 73f + 20f, size, foodDraw);
            }
        }
        /// <summary>One of a crop as it is picked: its own model, or for the three first modelled (turnip, beet, cabbage), which
        /// have none, its plot's handful.</summary>
        public static Mesh One(CropType crop) => crop == null ? null : crop.single ? crop.single : crop.produce;
        /// <summary>Draws one of a crop, its longest side this long, standing on a point in a frame.</summary>
        public static void Draw(CropType crop, Matrix4x4 frame, Vector3 at, float yaw, float longest, RenderParams how)
        {
            Mesh one = One(crop);
            if (!one) return;
            Bounds size = one.bounds;
            float s = longest / Mathf.Max(.01f, Mathf.Max(size.size.x, Mathf.Max(size.size.y, size.size.z)));
            Matrix4x4 m = frame * Matrix4x4.TRS(at + Vector3.up * size.extents.y * s, Quaternion.Euler(0f, yaw, 0f), Vector3.one * s) * Matrix4x4.Translate(-size.center);
            Graphics.RenderMesh(how, one, 0, m);
        }
        /// <summary>How the crops' produce is drawn (for the keeper's basket).</summary>
        public RenderParams FoodDraw { get { Ready(); return foodDraw; } }
        void Ready()
        {
            if (drawReady) return;
            leafDraw = new RenderParams(leaves ? leaves : produce) { shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off, receiveShadows = true, layer = gameObject.layer };
            foodDraw = new RenderParams(produce ? produce : leaves) { shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off, receiveShadows = true, layer = gameObject.layer };
            drawReady = true;
        }
    }
}
