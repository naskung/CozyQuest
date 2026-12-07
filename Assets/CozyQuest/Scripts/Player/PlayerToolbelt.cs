using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CozyQuest
{
    public enum ToolKind { Hoe, Axe, Seeds, Sickle, WateringCan, Fertiliser, FishingRod, Hammer, Pickaxe, Shovel, BugNet, Lantern, Weapon }
    [System.Serializable]
    public sealed class ToolStack
    {
        public ToolKind kind;
        /// <summary>How many seeds, or how much water is in the can; 1 for other tools.</summary>
        public int amount = 1;
        [Tooltip("For seeds: the crop they grow (a CropCatalog id). For a weapon: which (Weapons), so it is saved, dropped and "
            + "moved with it as seeds are.")] public string crop;
        [Tooltip("For fertiliser: what it does for the soil.")] public FertiliserMix mix;
        /// <summary>Seeds of one crop, or fertiliser of one mix: things that pile up in one slot.</summary>
        public bool Pouch => kind == ToolKind.Seeds || kind == ToolKind.Fertiliser;
    }
    [RequireComponent(typeof(VillagePlayer))]
    public sealed class PlayerToolbelt : MonoBehaviour
    {
        public const int QuickSlotCount = 10;
        /// <summary>How many plots a full watering can waters.</summary>
        public const int CanCapacity = 20;
        /// <summary>The most backpack slots any bag gives. How many are open depends on the bag worn.</summary>
        public const int MaxBackpack = 24;
        public ToolStack[] items = { new ToolStack { kind = ToolKind.Hoe }, new ToolStack { kind = ToolKind.Axe }, new ToolStack { kind = ToolKind.Seeds, amount = 24 }, new ToolStack { kind = ToolKind.Sickle }, new ToolStack { kind = ToolKind.WateringCan, amount = CanCapacity } };
        // Stored tools are owned, but cannot be used until moved into a quick slot at the bottom of the bag UI.
        public ToolStack[] backpackItems = new ToolStack[MaxBackpack];
        [SerializeField] int backpackSchemaVersion;
        public MeadowFarming field;
        public Transform tool;
        public GameObject hoeHead;
        [Tooltip("The axe (the KayKit adventurers' own): its steel head, and its handle with the grip.")] public GameObject axeHead, axeHandle;
        [Tooltip("The long shaft the hoe, the pickaxe and the shovel share; the sickle and the axe have their own.")] public GameObject handle;
        public GameObject sickleHead, sickleHandle;
        [Tooltip("The watering can in the hand: its body, its spout with the rose, and the handle at its back.")]
        public GameObject canBody, canSpout, canHandle;
        [Tooltip("The hammer in the hand: its short handle and its iron head.")] public GameObject hammerHandle, hammerHead;
        [Tooltip("The fishing rod in the hand: the cork butt with its reel, and the long thin rod.")] public GameObject rodButt, rodShaft;
        [Tooltip("On the long shaft: the pickaxe's iron head, and the shovel's blade.")] public GameObject pickHead, shovelBlade;
        [Tooltip("The bug net: its thin handle, and the hoop with the net.")] public GameObject netHandle, netHoop;
        [Tooltip("The hand lantern, hanging from the fist, with its light on it.")] public GameObject lanternBody;
        [Tooltip("A weapon in the hand: one piece, its mesh the weapon's own (weaponLooks).")] public GameObject weaponPiece;
        public WeaponLooks weaponLooks;
        [Tooltip("Water running from the rose while the can is tipped. Kept outside the held tool, so the tool is only solid pieces.")]
        public ParticleSystem water;
        public Renderer marker;
        public Material readyMaterial;
        public Material blockedMaterial;
        [Header("Carried on the body while not in hand")]
        [Tooltip("A long tool, slung across the back.")] public GameObject hoeHolster;
        [Tooltip("A short tool, tucked in the belt at the hip.")] public GameObject axeHolster;
        [Tooltip("The seed pouch on its shoulder strap.")] public GameObject seedHolster;
        /// <summary>Where the hand takes each tool when fetching it from the body or putting it back, in the tool's own
        /// space: the hoe high on the handle behind the right shoulder, the axe just under its head at the belt (the KayKit
        /// axe's head starts 0.35 m up its handle).</summary>
        public static readonly Vector3 HoeGrab = new Vector3(0, .55f, 0), AxeGrab = new Vector3(0, .3f, 0), SickleGrab = new Vector3(0, .06f, 0), CanGrab = new Vector3(0, .06f, 0);
        /// <summary>The sickle is too short for the back and would catch a swinging arm at the hip, so it is kept in the
        /// bag: taken out and put away through the top of whichever bag is worn.</summary>
        public const string FibreItem = Items.Fibre;
        /// <summary>The odds a tilled square turns up a worm, and a cut square a cricket.</summary>
        public const float WormChance = .3f, CricketChance = .2f;
        Transform pocket;
        /// <summary>The top of the seed pouch, in body space, where the hand goes for a handful.</summary>
        public static readonly Vector3 PouchGrab = new Vector3(.2f, .72f, .2f);
        public ToolKind Selected { get; private set; }
        public int SelectedSlot { get; private set; }
        public Vector3 TargetPoint { get; private set; }
        public string Message { get; private set; } = "";
        /// <summary>Something the wanderer tried could not be done, and why: shown small and red by them for a moment
        /// (RefusalText).</summary>
        public event System.Action<string> Refused;
        /// <summary>Worth telling the player: shown for a moment above the minimap with what was picked up (PickupFeed).</summary>
        public event System.Action<string> Notified;
        public float Swing { get; private set; }
        public event System.Action Changed;
        VillagePlayer player;
        VillageHud hud;
        InputAction use;
        InputAction empty;
        InputAction drop;
        InputAction rows;
        InputAction pattern;
        /// <summary>The hoe, the seeds, the sickle or the can are in hand: the tools the rows switch and the farming
        /// patterns apply to.</summary>
        public bool Farming { get { ToolStack stack = StackAt(SelectedSlot); return stack != null && stack.kind is ToolKind.Hoe or ToolKind.Seeds or ToolKind.Sickle or ToolKind.WateringCan or ToolKind.Fertiliser; } }
        /// <summary>The hand lantern is lit (while it is in hand).</summary>
        public bool LanternOn { get; private set; } = true;
        /// <summary>Squares dug with the shovel, and the day each was dug: each gives up its finds once a day.</summary>
        public IReadOnlyDictionary<Vector2Int, int> Dug => dug;
        readonly Dictionary<Vector2Int, int> dug = new Dictionary<Vector2Int, int>();
        public void RestoreDug(IEnumerable<Vector3Int> cells) { dug.Clear(); if (cells != null) foreach (Vector3Int c in cells) dug[new Vector2Int(c.x, c.y)] = c.z; }
        /// <summary>The odds of a dig turning up worms, a stone, or a few old coins.</summary>
        public const float DigWorms = .6f, DigStone = .22f, DigCoins = .08f;
        /// <summary>The kind of tool in the selected slot, if any.</summary>
        public bool Holding(ToolKind kind) { ToolStack stack = StackAt(SelectedSlot); return stack != null && stack.kind == kind; }
        /// <summary>A free quick slot or backpack slot for something new.</summary>
        public bool HasRoom()
        {
            EnsureQuickSlots(); EnsureBackpackSlots();
            foreach (ToolStack item in items) if (item == null) return true;
            for (int i = 0; i < BackpackSlots; i++) if (backpackItems[i] == null) return true;
            return false;
        }
        InputAction[] select;
        float nextUse;
        float messageUntil;
        // The tool line only names the tool for a moment after it is taken in hand.
        int namedSlot = -2; ToolKind namedKind; float namedAt = -99f;
        const float NameShown = 1.3f, NameFade = .5f;
        Vector3 toolAnchor;
        VillageToolAudio toolAudio;
        Wardrobe wardrobe;
        public VillageToolAudio ToolAudio => toolAudio;

        public int Count(ToolKind kind)
        {
            int total = 0;
            foreach (var item in items) if (item != null && item.kind == kind) total += item.amount;
            return total;
        }
        public ToolStack StackAt(int slot) => slot >= 0 && slot < items.Length ? items[slot] : null;
        public ToolStack BackpackAt(int slot)
        {
            EnsureBackpackSlots();
            return slot >= 0 && slot < backpackItems.Length ? backpackItems[slot] : null;
        }
        public bool HasSelectedTool => StackAt(SelectedSlot) != null;
        /// <summary>Tidy rows: tilling snaps to the grid of the plots nearby, so new soil lines up with the old and
        /// plots side by side join into one bed. Kept for next time.</summary>
        public bool SnapRows { get; private set; } = true;
        public void SetSnapRows(bool on, bool save = true)
        {
            SnapRows = on;
            if (save) { PlayerPrefs.SetInt("CozyQuest.SnapRows", on ? 1 : 0); PlayerPrefs.Save(); }
            Changed?.Invoke();
        }
        /// <summary>Farming patterns: how many plots the hoe tills, or the seeds sow, at once — so many across and so
        /// many ahead of the wanderer.</summary>
        public static readonly Vector2Int[] Patterns =
        {
            new Vector2Int(1, 1), new Vector2Int(2, 1), new Vector2Int(1, 2), new Vector2Int(2, 2), new Vector2Int(4, 1), new Vector2Int(1, 4),
            new Vector2Int(4, 2), new Vector2Int(2, 4), new Vector2Int(6, 2), new Vector2Int(2, 6), new Vector2Int(4, 3), new Vector2Int(3, 4),
        };
        public int PatternIndex { get; private set; }
        public Vector2Int Pattern => Patterns[PatternIndex];
        /// <summary>The squares the current pattern covers, the first being the one right in front.</summary>
        public IReadOnlyList<Vector3> Block => block;
        readonly List<Vector3> block = new List<Vector3>();
        readonly List<Renderer> markers = new List<Renderer>();
        public void SetPattern(int index, bool save = true)
        {
            PatternIndex = (index % Patterns.Length + Patterns.Length) % Patterns.Length;
            if (save) { PlayerPrefs.SetInt("CozyQuest.Pattern", PatternIndex); PlayerPrefs.Save(); }
            Changed?.Invoke();
        }
        public void NextPattern()
        {
            SetPattern(PatternIndex + 1);
            Say(PatternName(Pattern));
            VillageSounds.Play(Sfx.BagRustle, .35f, 1.3f);
        }
        public static string PatternName(Vector2Int pattern)
        {
            int count = pattern.x * pattern.y;
            if (count == 1) return Lang.T("pattern.one");
            if (pattern.y == 1) return Lang.F("pattern.across", count);
            if (pattern.x == 1) return Lang.F("pattern.ahead", count);
            return Lang.F("pattern.block", count, pattern.x, pattern.y);
        }
        // The pattern laid out from the square in front: rows run along whichever grid direction the wanderer faces
        // most, and a pattern wider than one is centred on that square (leaning right when it cannot be).
        void Lay(Vector3 anchor, Vector3 facing)
        {
            block.Clear();
            Vector3 ahead = Mathf.Abs(facing.x) > Mathf.Abs(facing.z) ? new Vector3(Mathf.Sign(facing.x), 0, 0) : new Vector3(0, 0, Mathf.Sign(facing.z));
            Vector3 right = Vector3.Cross(Vector3.up, ahead);
            Vector2Int size = Pattern;
            int left = (size.x - 1) / 2;
            for (int d = 0; d < size.y; d++)
                for (int w = 0; w < size.x; w++)
                {
                    Vector3 square = anchor + (ahead * d + right * (w - left)) * MeadowFarming.TileSize;
                    if (field && field.GroundAt(square, out float y)) square.y = y;
                    block.Add(square);
                }
            // The square right in front first, so it is the one that has to be within reach.
            int first = left;
            if (first > 0) { Vector3 swap = block[0]; block[0] = block[first]; block[first] = swap; }
        }
        Renderer Marker(int index)
        {
            while (markers.Count <= index)
            {
                if (markers.Count == 0) { markers.Add(marker); continue; }
                var copy = Instantiate(marker.gameObject, marker.transform.parent);
                copy.name = marker.name + " " + (markers.Count + 1);
                markers.Add(copy.GetComponent<Renderer>());
            }
            return markers[index];
        }
        void ShowMarkers(int count)
        {
            if (!marker) return;
            if (count > 0) Marker(count - 1);
            for (int i = 0; i < markers.Count; i++) if (markers[i]) markers[i].gameObject.SetActive(i < count);
        }
        public void ToggleRows()
        {
            SetSnapRows(!SnapRows);
            Say(Lang.T(SnapRows ? "rows.on" : "rows.off"));
            VillageSounds.Play(Sfx.Equip, .45f, SnapRows ? 1.25f : 1.05f);
        }
        /// <summary>The tool that belongs in the hand for the selected slot; seeds and an empty slot leave it empty.</summary>
        public ToolKind? Held { get { ToolStack stack = StackAt(SelectedSlot); return stack != null && !stack.Pouch ? stack.kind : (ToolKind?)null; } }
        /// <summary>Backpack slots the worn bag opens.</summary>
        public int BackpackSlots => wardrobe ? Mathf.Min(MaxBackpack, wardrobe.BagSlots) : Wardrobe.DefaultSlots;
        public int StoredTools { get { int count = 0; foreach (ToolStack item in backpackItems) if (item != null) count++; return count; } }
        /// <summary>Whether a tool is stored in a slot a bag with this many slots would not have.</summary>
        public bool StoredBeyond(int slots)
        {
            for (int i = slots; i < backpackItems.Length; i++) if (backpackItems[i] != null) return true;
            return false;
        }
        bool InQuickSlots(ToolKind kind)
        {
            foreach (ToolStack item in items) if (item != null && item.kind == kind) return true;
            return false;
        }
        /// <summary>Remembers a short message (the last thing said, for the bridge and the checks); nothing is shown.</summary>
        public void Say(string message) { Message = message; messageUntil = Time.time + 3f; }
        /// <summary>Something the wanderer tried cannot be done: says why, in red by the wanderer.</summary>
        public void Refuse(string message) { Say(message); if (!string.IsNullOrEmpty(message)) Refused?.Invoke(message); }
        /// <summary>Something worth telling: shown for a moment above the minimap.</summary>
        public void Notify(string message) { Say(message); if (!string.IsNullOrEmpty(message)) Notified?.Invoke(message); }
        /// <summary>Beside the well, or at the edge of the pond: somewhere to fill the can.</summary>
        public bool AtWater => field && (field.NearWell(player) || FishingWater.Distance(transform.position) < 1.4f || WildWaterNear(transform.position));
        // The wide lands' water within a step and a half (a river's or a lake's edge).
        static bool WildWaterNear(Vector3 at)
        {
            if (!WideLands.Loaded) return false;
            for (int a = 0; a < 8; a++)
            {
                float t = a * Mathf.PI * .25f;
                if (WideLands.Water(at.x + Mathf.Cos(t) * 1.4f, at.z + Mathf.Sin(t) * 1.4f, out float level) && level > at.y - 1.2f) return true;
            }
            return false;
        }

        /// <summary>Takes a tool or the seed pouch back from the ground: seeds join the seeds already carried, anything
        /// else goes in the first free quick slot, then the first free backpack slot.</summary>
        public bool Receive(ToolStack stack) => Receive(stack, out _);
        /// <summary>The same; <paramref name="onBody"/> says whether it went to a quick slot (so it rides on the body)
        /// rather than into the backpack.</summary>
        public bool Receive(ToolStack stack, out bool onBody)
        {
            onBody = false;
            if (stack == null) return false;
            EnsureQuickSlots(); EnsureBackpackSlots();
            if (stack.Pouch)
                foreach (ToolStack item in items) if (Stackable(item, stack)) { item.amount += stack.amount; onBody = true; Changed?.Invoke(); return true; }
            for (int i = 0; i < items.Length; i++) if (items[i] == null) { items[i] = stack; onBody = true; Changed?.Invoke(); return true; }
            for (int i = 0; i < BackpackSlots; i++) if (backpackItems[i] == null) { backpackItems[i] = stack; Changed?.Invoke(); return true; }
            return false;
        }
        /// <summary>Where a tool rides on the body and the point on it a hand takes; for seeds, the pouch at the hip.</summary>
        public Transform StashFor(ToolKind kind, out Vector3 grab)
        {
            grab = kind == ToolKind.Seeds ? PouchGrab : Grab(kind);
            return kind == ToolKind.Seeds ? (seedHolster ? seedHolster.transform : null) : Stash(kind);
        }
        /// <summary>Drops what is in hand in front of the wanderer (the key set for Drop, G at first).</summary>
        public bool DropSelected()
        {
            if (StackAt(SelectedSlot) == null) { Say(Lang.T("drop.nothing")); return false; }
            return DropQuick(SelectedSlot);
        }
        /// <summary>Drops a quick slot's tool or seeds on the ground.</summary>
        public bool DropQuick(int slot)
        {
            ToolStack stack = StackAt(slot);
            if (stack == null || !GroundItems.Active) return false;
            items[slot] = null;
            if (slot == SelectedSlot) SelectedSlot = -1;
            SyncHand();
            Changed?.Invoke();
            GroundItems.Active.DropTool(stack, player);
            Say(Lang.F("drop.done", ItemLabel(stack)));
            VillageSounds.Play(Sfx.BagRustle, .5f, .9f);
            return true;
        }
        /// <summary>Drops a tool kept in the backpack on the ground.</summary>
        public bool DropStored(int slot)
        {
            ToolStack stack = BackpackAt(slot);
            if (stack == null || !GroundItems.Active) return false;
            backpackItems[slot] = null;
            Changed?.Invoke();
            GroundItems.Active.DropTool(stack, player);
            Say(Lang.F("drop.done", ItemLabel(stack)));
            VillageSounds.Play(Sfx.BagRustle, .5f, .9f);
            return true;
        }
        /// <summary>Fertiliser of one mix: it joins a bag of the same mix, or takes a free slot of its own.</summary>
        public bool GiveFertiliser(FertiliserMix mix, int amount)
        {
            if (amount <= 0 || mix == FertiliserMix.None) return false;
            var stack = new ToolStack { kind = ToolKind.Fertiliser, amount = amount, mix = mix };
            EnsureQuickSlots(); EnsureBackpackSlots();
            foreach (ToolStack item in items) if (Stackable(item, stack)) { item.amount += amount; Changed?.Invoke(); return true; }
            foreach (ToolStack item in backpackItems) if (Stackable(item, stack)) { item.amount += amount; Changed?.Invoke(); return true; }
            return Receive(stack);
        }
        public int CountFertiliser(FertiliserMix mix)
        {
            int total = 0;
            foreach (ToolStack item in items) if (item != null && item.kind == ToolKind.Fertiliser && item.mix == mix) total += item.amount;
            foreach (ToolStack item in backpackItems) if (item != null && item.kind == ToolKind.Fertiliser && item.mix == mix) total += item.amount;
            return total;
        }
        static bool Stackable(ToolStack item, ToolStack other) => item != null && other != null && item.kind == other.kind
            && (item.kind == ToolKind.Seeds ? Same(item.crop, other.crop) : item.kind == ToolKind.Fertiliser && item.mix == other.mix);
        /// <summary>A weapon (Weapons) into a free quick slot, else the backpack.</summary>
        public bool GiveWeapon(string id) => Weapons.Find(id) != null && Receive(new ToolStack { kind = ToolKind.Weapon, amount = 1, crop = id });
        /// <summary>The weapon in the selected slot, if one is.</summary>
        public WeaponType SelectedWeapon { get { ToolStack s = StackAt(SelectedSlot); return s != null && s.kind == ToolKind.Weapon ? Weapons.Find(s.crop) : null; } }
        /// <summary>Seeds of one crop: they join a pouch of the same crop, or take a free slot of their own.</summary>
        public bool GiveSeeds(string crop, int amount)
        {
            if (amount <= 0) return false;
            if (string.IsNullOrEmpty(crop)) crop = CropCatalog.Default;
            EnsureQuickSlots(); EnsureBackpackSlots();
            foreach (ToolStack item in items) if (item != null && item.kind == ToolKind.Seeds && Same(item.crop, crop)) { item.amount += amount; Changed?.Invoke(); return true; }
            foreach (ToolStack item in backpackItems) if (item != null && item.kind == ToolKind.Seeds && Same(item.crop, crop)) { item.amount += amount; Changed?.Invoke(); return true; }
            return Receive(new ToolStack { kind = ToolKind.Seeds, amount = amount, crop = crop });
        }
        public int CountSeeds(string crop)
        {
            int total = 0;
            foreach (ToolStack item in items) if (item != null && item.kind == ToolKind.Seeds && Same(item.crop, crop)) total += item.amount;
            foreach (ToolStack item in backpackItems) if (item != null && item.kind == ToolKind.Seeds && Same(item.crop, crop)) total += item.amount;
            return total;
        }
        // A pouch saved before seeds had crops holds the default crop, turnips.
        static bool Same(string a, string b) => (string.IsNullOrEmpty(a) ? CropCatalog.Default : a) == (string.IsNullOrEmpty(b) ? CropCatalog.Default : b);
        /// <summary>The crop catalogue, through the meadow.</summary>
        public CropCatalog Crops => field ? field.crops : null;
        /// <summary>The watering can in hand, else the first one carried in the quick slots or the bag.</summary>
        public ToolStack Can
        {
            get
            {
                ToolStack held = StackAt(SelectedSlot);
                if (held != null && held.kind == ToolKind.WateringCan) return held;
                foreach (ToolStack item in items) if (item != null && item.kind == ToolKind.WateringCan) return item;
                if (backpackItems != null) foreach (ToolStack item in backpackItems) if (item != null && item.kind == ToolKind.WateringCan) return item;
                return null;
            }
        }
        /// <summary>Fills the watering can to the brim.</summary>
        public bool FillCan()
        {
            ToolStack can = Can;
            if (can == null) return false;
            can.amount = CanCapacity;
            Say(Lang.F("can.full", CanCapacity));
            VillageSounds.Play(Sfx.Fill, .9f);
            Changed?.Invoke();
            return true;
        }
        /// <summary>Puts saved quick slots, backpack and the tool in hand back, for loading a save.</summary>
        public void Restore(ToolStack[] quick, ToolStack[] backpack, int selected)
        {
            items = quick ?? new ToolStack[0]; backpackItems = backpack ?? new ToolStack[0];
            EnsureQuickSlots(); EnsureBackpackSlots();
            if (!SelectSlot(selected)) { SelectedSlot = -1; SyncHand(); }
            Changed?.Invoke();
        }
        public void Give(ToolKind kind, int amount)
        {
            foreach (var item in items) if (item != null && item.kind == kind)
            {
                item.amount = Mathf.Max(0, item.amount + amount);
                Changed?.Invoke();
                return;
            }
        }
        public bool Select(ToolKind kind)
        {
            for (int i = 0; i < items.Length; i++) if (items[i] != null && items[i].kind == kind) return SelectSlot(i);
            return false;
        }
        public bool SelectSlot(int slot)
        {
            ToolStack stack = StackAt(slot);
            if (stack == null || (stack.amount <= 0 && stack.kind != ToolKind.Seeds && stack.kind != ToolKind.WateringCan)) return false;
            SelectedSlot = slot;
            Selected = stack.kind;
            SyncHand();
            Changed?.Invoke();
            return true;
        }
        /// <summary>Empties the hands. With <paramref name="animate"/> the tool is put back where it rides on the body.</summary>
        public void Stow(bool animate = false)
        {
            if (SelectedSlot < 0) return;
            if (player) player.FinishSwitch();
            ToolKind? from = player ? player.InHand : null;
            SelectedSlot = -1;
            if (animate) Animate(from, null); else SyncHand();
            Changed?.Invoke();
        }
        // A number key takes that slot's tool out, putting away the one in hand; the same key again empties the hands.
        public void PressSlot(int slot)
        {
            if (slot == SelectedSlot)
            {
                if (Held.HasValue) VillageSounds.Play(Sfx.Equip, .55f, .9f);
                Stow(true);
                return;
            }
            if (player) { player.FinishSwitch(); player.FinishPickup(); }
            ToolKind? from = player ? player.InHand : null;
            if (!SelectSlot(slot)) return;
            Animate(from, Held);
            VillageSounds.Play(Selected == ToolKind.Seeds ? Sfx.BagRustle : Sfx.Equip, .8f);
        }
        void Animate(ToolKind? from, ToolKind? to)
        {
            if (!player) return;
            // Seeds are not held; the hand dips into the pouch at the hip instead.
            bool pouch = !to.HasValue && SelectedSlot >= 0 && Selected == ToolKind.Seeds && seedHolster;
            Transform toAt = pouch ? seedHolster.transform : Stash(to);
            player.SwitchTool(from, Stash(from), Grab(from), to, toAt, pouch ? PouchGrab : Grab(to));
        }
        Transform Stash(ToolKind? kind) => kind == ToolKind.Hoe && hoeHolster ? hoeHolster.transform : kind == ToolKind.Axe && axeHolster ? axeHolster.transform
            : kind is ToolKind.Sickle or ToolKind.WateringCan or ToolKind.FishingRod or ToolKind.Hammer or ToolKind.Pickaxe or ToolKind.Shovel or ToolKind.BugNet or ToolKind.Lantern or ToolKind.Weapon ? Pocket() : null;
        static Vector3 Grab(ToolKind? kind) => kind is ToolKind.Axe or ToolKind.Weapon ? AxeGrab : kind is ToolKind.Sickle or ToolKind.FishingRod or ToolKind.Hammer or ToolKind.Pickaxe or ToolKind.Shovel or ToolKind.BugNet ? SickleGrab
            : kind is ToolKind.WateringCan or ToolKind.Lantern ? CanGrab : HoeGrab;
        // The top of the worn bag, as a place a tool can go: blade first, shrinking away as it goes in.
        Transform Pocket()
        {
            Transform satchel = null;
            if (player && player.model) foreach (Transform part in player.model.GetComponentsInChildren<Transform>(true)) if (part.name == "Satchel") { satchel = part; break; }
            if (!satchel) return null;
            if (!pocket)
            {
                pocket = new GameObject("Bag pocket").transform;
                pocket.SetParent(satchel.parent, false);
            }
            var filter = satchel.GetComponent<MeshFilter>();
            Bounds b = filter && filter.sharedMesh ? filter.sharedMesh.bounds : new Bounds(Vector3.zero, Vector3.one);
            Vector3 mouth = satchel.TransformPoint(new Vector3(b.center.x + b.extents.x * .4f, b.max.y, b.center.z));
            pocket.SetPositionAndRotation(mouth, satchel.parent.rotation * Quaternion.LookRotation(Vector3.forward, Vector3.down));
            pocket.localScale = Vector3.one * .2f;
            return pocket;
        }
        // Shows the selected tool in the hand at once, cutting short any change in progress. Only a key press plays
        // the change; the bag, the wardrobe and the game itself select straight away.
        void SyncHand()
        {
            if (!player) return;
            player.FinishSwitch();
            player.SetInHand(Held);
        }
        public bool SwapSlots(int first, int second)
        {
            if (first < 0 || second < 0 || first >= items.Length || second >= items.Length || first == second) return false;
            ToolStack selected = StackAt(SelectedSlot);
            ToolStack swap = items[first];
            items[first] = items[second];
            items[second] = swap;
            RestoreSelectedTool(selected);
            Changed?.Invoke();
            return true;
        }
        public bool MoveEquipmentToBackpack(int equipmentSlot, int backpackSlot)
        {
            EnsureBackpackSlots();
            if (StackAt(equipmentSlot) == null || backpackSlot < 0 || backpackSlot >= BackpackSlots) return false;
            ToolStack selected = StackAt(SelectedSlot);
            ToolStack swap = backpackItems[backpackSlot];
            backpackItems[backpackSlot] = items[equipmentSlot];
            items[equipmentSlot] = swap;
            RestoreSelectedTool(selected);
            Changed?.Invoke();
            return true;
        }
        public bool MoveBackpackToEquipment(int backpackSlot, int equipmentSlot)
        {
            EnsureBackpackSlots();
            if (BackpackAt(backpackSlot) == null || backpackSlot >= BackpackSlots || equipmentSlot < 0 || equipmentSlot >= items.Length) return false;
            ToolStack swap = items[equipmentSlot];
            items[equipmentSlot] = backpackItems[backpackSlot];
            backpackItems[backpackSlot] = swap;
            SelectedSlot = equipmentSlot;
            Selected = items[equipmentSlot].kind;
            SyncHand();
            Changed?.Invoke();
            return true;
        }
        public bool MoveBackpackSlots(int first, int second)
        {
            EnsureBackpackSlots();
            if (first < 0 || second < 0 || first >= BackpackSlots || second >= BackpackSlots || backpackItems[first] == null || first == second) return false;
            ToolStack swap = backpackItems[first];
            backpackItems[first] = backpackItems[second];
            backpackItems[second] = swap;
            Changed?.Invoke();
            return true;
        }
        /// <summary>Takes a tool out of a quick slot (to put it in a store). The hands empty if it was in them.</summary>
        public ToolStack TakeQuick(int slot)
        {
            ToolStack stack = StackAt(slot);
            if (stack == null) return null;
            items[slot] = null;
            if (slot == SelectedSlot) { SelectedSlot = -1; SyncHand(); }
            Changed?.Invoke();
            return stack;
        }
        /// <summary>Takes a tool out of a backpack slot (to put it in a store).</summary>
        public ToolStack TakeStored(int slot)
        {
            ToolStack stack = BackpackAt(slot);
            if (stack == null) return null;
            backpackItems[slot] = null;
            Changed?.Invoke();
            return stack;
        }
        /// <summary>Tells the bag and the hotbar that a stack changed in place (seeds sown, water poured).</summary>
        public void Touch() => Changed?.Invoke();
        void RestoreSelectedTool(ToolStack selected)
        {
            if (selected != null)
                for (int i = 0; i < items.Length; i++) if (items[i] == selected)
                {
                    SelectedSlot = i;
                    Selected = selected.kind;
                    SyncHand();
                    return;
                }
            SelectedSlot = -1;
            Selected = ToolKind.Hoe;
            SyncHand();
        }
        void EnsureBackpackSlots()
        {
            if (backpackItems == null) backpackItems = new ToolStack[MaxBackpack];
            else if (backpackItems.Length != MaxBackpack) System.Array.Resize(ref backpackItems, MaxBackpack);
        }
        void EnsureQuickSlots()
        {
            if (items == null) items = new ToolStack[QuickSlotCount];
            else if (items.Length != QuickSlotCount) System.Array.Resize(ref items, QuickSlotCount);
        }
        void MigrateBackpackSlots()
        {
            // Unity serializes a newly introduced ToolStack[] into old scenes as default Hoe entries.
            // This first-run migration makes those placeholders empty, rather than cloning starter hoes.
            if (backpackSchemaVersion < 1)
            {
                backpackItems = new ToolStack[MaxBackpack];
                backpackSchemaVersion = 1;
            }
            else EnsureBackpackSlots();
        }
        void Awake()
        {
            player = GetComponent<VillagePlayer>(); hud = FindAnyObjectByType<VillageHud>(); wardrobe = GetComponent<Wardrobe>();
            toolAudio = GetComponent<VillageToolAudio>();
            if (!toolAudio) toolAudio = gameObject.AddComponent<VillageToolAudio>();
            MigrateBackpackSlots();
            // Old scenes started with three tools. Preserve those exact items, then add seven empty
            // quick slots so a player can organize their whole working set instead of just three tools.
            EnsureQuickSlots();
            if (items.Length > 0 && items[0] != null) { SelectedSlot = 0; Selected = items[0].kind; }
            if (tool && tool.parent && tool.parent.name != VillageWalkAnimation.GripName) toolAnchor = tool.localPosition;
            use = VillageKeys.Button("Use tool", Control.Tool);
            use.performed += OnUse;
            // The left mouse button fights (Manas: "basic attacks by left click only"): the weapon in hand, or the fists.
            attack = new InputAction("Attack", InputActionType.Button, "<Mouse>/leftButton");
            attack.performed += OnAttack;
            drop = VillageKeys.Button("Drop", Control.Drop);
            drop.performed += _ => { if (!player.InputLocked && !VillageKeys.Listening) DropSelected(); };
            select = new InputAction[items.Length];
            for (int i = 0; i < items.Length; i++)
            {
                int slot = i;
                string key = i == 9 ? "0" : (i + 1).ToString();
                select[i] = new InputAction("Select tool slot " + (i + 1), InputActionType.Button, "<Keyboard>/" + key);
                select[i].performed += _ => { if (!VillageKeys.Listening) PressSlot(slot); };
            }
            SnapRows = PlayerPrefs.GetInt("CozyQuest.SnapRows", 1) == 1;
            PatternIndex = Mathf.Clamp(PlayerPrefs.GetInt("CozyQuest.Pattern", 0), 0, Patterns.Length - 1);
            pattern = VillageKeys.Button("Next pattern", Control.Pattern);
            pattern.performed += _ =>
            {
                if (player.InputLocked || VillageKeys.Listening) return;
                if (Farming) NextPattern();
                else if (Holding(ToolKind.Hammer)) GetComponent<BuildTool>()?.Next();
                else if (Holding(ToolKind.FishingRod)) GetComponent<FishingRod>()?.NextBait();
            };
            rows = VillageKeys.Button("Tidy rows", Control.Rows);
            rows.performed += _ =>
            {
                if (player.InputLocked || VillageKeys.Listening) return;
                if (Holding(ToolKind.Hammer)) GetComponent<BuildTool>()?.Turn();
                else ToggleRows();
            };
            empty = VillageKeys.Button("Empty hands", Control.EmptyHands);
            empty.performed += _ =>
            {
                if (VillageKeys.Listening) return;
                if (Held.HasValue) VillageSounds.Play(Sfx.Equip, .55f, .9f);
                Stow(true);
            };
        }
        void OnEnable() { use.Enable(); attack.Enable(); empty.Enable(); drop.Enable(); rows.Enable(); pattern.Enable(); foreach (var action in select) action.Enable(); }
        void OnDisable() { use.Disable(); attack.Disable(); empty.Disable(); drop.Disable(); rows.Disable(); pattern.Disable(); foreach (var action in select) action.Disable(); ShowMarkers(0); }
        void OnDestroy() { use.Dispose(); attack.Dispose(); empty.Dispose(); drop.Dispose(); rows.Dispose(); pattern.Dispose(); foreach (var action in select) action.Dispose(); }
        // {Tool}: a weapon's move turns to the pointer as a click's does (Manas: "attacking should face where the mouse is").
        void OnUse(InputAction.CallbackContext _)
        {
            if (player.InputLocked || VillageKeys.Listening) return;
            var combat = SelectedWeapon != null ? GetComponent<PlayerCombat>() : null;
            pointedAt = combat ? combat.Pointer() : null;
            UseSelected(); pointedAt = null;
        }
        InputAction attack;
        Vector3? pointedAt;
        // A click: the weapon in hand plays its next move, turned to the pointer; bare hands throw a punch. Over a window
        // or the tool belt, or holding anything else, the click is not a blow.
        void OnAttack(InputAction.CallbackContext _)
        {
            if (player.InputLocked || VillageKeys.Listening || PlayerCombat.OverUi()) return;
            var combat = GetComponent<PlayerCombat>();
            if (!combat) return;
            ToolStack stack = StackAt(SelectedSlot);
            if (stack != null && stack.kind != ToolKind.Weapon) return;
            if (stack != null) { pointedAt = combat.Pointer(); UseSelected(); pointedAt = null; return; }
            if (player.PickingUp || player.Seated || player.Fishing) return;
            string why = combat.Attack(Weapons.Fists, combat.Pointer());
            if (why != null) { Say(why); Refused?.Invoke(why); }
        }
        Vector3 Aim()
        {
            Vector3 facing = player.model ? Vector3.ProjectOnPlane(player.model.forward, Vector3.up).normalized : transform.forward;
            Vector3 at = transform.position + facing * 1.35f;
            // The ground in front, wherever it lies (the wide lands rise and fall); the meadow's level where none is found.
            at.y = field && field.GroundAt(at, out float ground) ? ground : field && field.meadow ? field.meadow.bounds.max.y : 0f;
            // With the hoe or the seeds and tidy rows on, the square jumps onto the grid of the plots nearby.
            if (SnapRows && field && Farming) { at = field.Snap(at, transform.position, facing); if (field.GroundAt(at, out float snapped)) at.y = snapped; }
            Lay(at, facing);
            return at;
        }
        /// <summary>How much further than <paramref name="usual"/> a round collider reaches out from its middle.</summary>
        static float Beyond(Collider hit, float usual)
        {
            Vector3 scale = hit.transform.lossyScale;
            float reach = hit is CapsuleCollider capsule ? capsule.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z))
                : hit is SphereCollider sphere ? sphere.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z)) : 0f;
            return Mathf.Max(0f, reach - usual);
        }
        // A village tree or one grown by a chunk (with stumps: only a stump still in the ground, for the shovel).
        IChoppable FindTree() => FindTree(false);
        /// <summary>The tree the axe would strike now (for the checks).</summary>
        public IChoppable AxeTarget => FindTree(false);
        IChoppable FindTree(bool stumps)
        {
            IChoppable nearest = null; float distance = 2.1f;
            foreach (var hit in Physics.OverlapSphere(transform.position + Vector3.up * .7f, 2.1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                var tree = hit.GetComponent<IChoppable>(); if (tree == null || stumps && (!tree.IsStump || tree.DugOut)) continue;
                Vector3 delta = Vector3.ProjectOnPlane(tree.transform.position-transform.position, Vector3.up);
                // A fir's low skirts keep the woodcutter further from its trunk: the axe reaches that much further.
                float near = delta.magnitude - Beyond(hit, .3f);
                if (near >= distance || Vector3.Dot(delta.normalized, Vector3.ProjectOnPlane(player.model.forward, Vector3.up).normalized) < .55f) continue;
                Vector3 basePoint = tree.transform.position; basePoint.y = transform.position.y;
                if (!MeadowFarming.ClearReach(player, basePoint, hit)) continue;
                nearest = tree; distance = near;
            }
            return nearest;
        }
        BreakableRock FindRock()
        {
            BreakableRock nearest = null; float distance = 2.2f;
            Vector3 facing = Vector3.ProjectOnPlane(player.model.forward, Vector3.up).normalized;
            foreach (var hit in Physics.OverlapSphere(transform.position + Vector3.up * .5f, 2.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                var rock = hit.GetComponentInParent<BreakableRock>();
                if (!rock || rock.Broken) continue;
                Vector3 delta = Vector3.ProjectOnPlane(rock.transform.position - transform.position, Vector3.up);
                float near = delta.magnitude - Beyond(hit, .72f * rock.transform.lossyScale.x);
                if (near >= distance || Vector3.Dot(delta.normalized, facing) < .5f) continue;
                nearest = rock; distance = near;
            }
            return nearest;
        }
        // The shovel: a square of open meadow in front, once a day.
        bool Dig(Vector3 at, out string said)
        {
            if (!field.CanTill(player, at, out string reason, MeadowFarming.Reach, false)) { said = reason; return false; }
            var square = new Vector2Int(Mathf.RoundToInt(at.x / MeadowFarming.TileSize), Mathf.RoundToInt(at.z / MeadowFarming.TileSize));
            int today = VillageClock.Active ? VillageClock.Active.DayNumber : 0;
            if (dug.TryGetValue(square, out int day) && day == today) { said = Lang.T("dig.done_today"); return false; }
            dug[square] = today;
            said = "";
            StartCoroutine(DigAtContact(at));
            return true;
        }
        // Soil thrown up where the blade bites.
        void Dirt(Vector3 at, int count)
        {
            if (!field || !field.clippings) return;
            var burst = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                burst.position = at + new Vector3(Random.Range(-.25f, .25f), .1f, Random.Range(-.25f, .25f));
                burst.velocity = new Vector3(Random.Range(-.8f, .8f), Random.Range(1f, 2f), Random.Range(-.8f, .8f));
                burst.startColor = Color.Lerp(new Color(.36f, .26f, .16f), new Color(.52f, .4f, .26f), Random.value);
                burst.startSize = Random.Range(.05f, .1f);
                field.clippings.Emit(burst, 1);
            }
        }
        System.Collections.IEnumerator DirtAtContact(Vector3 at, int count)
        {
            yield return new WaitForSeconds(VillageWalkAnimation.ToolTime * VillageWalkAnimation.StrikeAt);
            Dirt(at, count);
        }
        System.Collections.IEnumerator DigAtContact(Vector3 at)
        {
            yield return new WaitForSeconds(VillageWalkAnimation.ToolTime * VillageWalkAnimation.StrikeAt);
            Dirt(at, 10);
            float roll = Random.value;
            var wallet = GetComponent<PlayerWallet>();
            if (roll < DigCoins && wallet) { int coins = Random.Range(3, 9); wallet.Earn(coins); Say(Lang.F("dig.coins", coins)); }
            else if (roll < DigCoins + DigStone) Say(player.Bag.Add(Items.Stone, 1) > 0 ? Lang.T("dig.stone") : Lang.T("bag.full"));
            else if (roll < DigCoins + DigStone + DigWorms)
            {
                int kept = player.Bag.Add(Items.Bait("worm"), Random.Range(1, 4));
                Say(kept > 0 ? Lang.F("dig.worms", kept) : Lang.T("bag.full"));
            }
            else Say(Lang.T("dig.nothing"));
            string also = Homestead.Dig(at, player);
            if (also != null) Say(Message.Length > 0 && Message != Lang.T("dig.nothing") ? Message + "   " + also : also);
        }
        // The net sweeps through the air in front and closes on the nearest insect.
        System.Collections.IEnumerator NetAtContact()
        {
            yield return new WaitForSeconds(VillageWalkAnimation.ToolTime * VillageWalkAnimation.StrikeAt);
            Vector3 facing = Vector3.ProjectOnPlane(player.model.forward, Vector3.up).normalized;
            CreatureType bug = Wildlife.Active ? Wildlife.Active.Catch(transform.position + facing * 1.2f + Vector3.up * .6f, 1.5f) : null;
            if (bug == null) { Say(Lang.T("net.missed")); yield break; }
            string name = Items.CreatureName(bug.id);
            Say(player.Bag.Add(Items.Bug(bug.id), 1) > 0 ? Lang.F("net.caught", name) : Lang.F("net.bag_full", name));
            VillageSounds.Play(Sfx.BagRustle, .5f, 1.3f);
        }
        public bool UseSelected()
        {
            ToolStack selected = StackAt(SelectedSlot);
            if (selected == null || Time.time < nextUse || !field || GetComponent<InventoryWindow>()?.IsOpen == true) return false;
            // Using a tool mid-change finishes the change first; bent down picking something up, the tool waits.
            if (player.PickingUp) return false;
            if (player.Switching) { player.FinishSwitch(); SyncHand(); }
            nextUse = Time.time + VillageWalkAnimation.Duration(selected.kind); TargetPoint = Aim();
            bool success = false;
            if (selected.kind == ToolKind.Hoe && selected.amount > 0)
            {
                int made = field.TillBlock(player, block, out string result);
                success = made > 0; Message = result;
                // Turned soil now and then brings up a worm, for bait.
                int worms = 0;
                for (int i = 0; i < made; i++) if (Random.value < WormChance) worms++;
                worms = worms > 0 && player.Bag ? player.Bag.Add(Items.Bait("worm"), worms) : 0;
                if (worms > 0) Message += "\n" + Lang.F("till.worms", worms);
            }
            else if (selected.kind == ToolKind.Seeds)
            {
                // Every bare plot the pattern covers is sown, one seed each, as far as the seeds go.
                int sown = 0; string refused = null;
                for (int i = 0; i < block.Count; i++)
                {
                    FarmPlot plot = field.PlotAt(block[i]);
                    if (!plot) { refused ??= Lang.T("seeds.need_till"); continue; }
                    if (i == 0 && !MeadowFarming.ClearReach(player, block[i], null)) { refused ??= Lang.T("reach.closer"); continue; }
                    if (plot.Sown) { refused ??= Lang.T("seeds.occupied"); continue; }
                    if (selected.amount == 0) { refused = Lang.T("seeds.none"); break; }
                    if (plot.Sow(Crops ? Crops.Find(selected.crop) : null)) { selected.amount--; sown++; }
                }
                success = sown > 0;
                Message = sown == 0 ? refused ?? Lang.T("seeds.face") : Lang.F("seeds.planted", CropTitle(selected), sown);
                if (sown > 0) { EmptyPouch(selected); Changed?.Invoke(); }
            }
            else if (selected.kind == ToolKind.Fertiliser)
            {
                // Worked into every plot of the pattern that has none yet, sown or bare, a handful each.
                int fed = 0; string refused = null;
                for (int i = 0; i < block.Count; i++)
                {
                    FarmPlot plot = field.PlotAt(block[i]);
                    if (!plot) { refused ??= Lang.T("fert.face"); continue; }
                    if (i == 0 && !MeadowFarming.ClearReach(player, block[i], null)) { refused ??= Lang.T("reach.closer"); continue; }
                    if (selected.amount == 0) { refused = Lang.T("fert.none"); break; }
                    if (plot.Fertilise(selected.mix)) { selected.amount--; fed++; }
                    else refused ??= Lang.T(plot.Ripe ? "can.ripe" : "fert.already");
                }
                success = fed > 0;
                Message = fed == 0 ? refused ?? Lang.T("fert.face") : Lang.F("fert.done", Items.MixName(selected.mix), fed);
                if (fed > 0) { EmptyPouch(selected); Changed?.Invoke(); }
            }
            else if (selected.kind == ToolKind.Sickle)
            {
                // The grass falls when the blade reaches it, not when the stroke begins.
                var squares = new List<Vector3>();
                string refused = null;
                for (int i = 0; i < block.Count; i++)
                    if (field.CanCut(player, block[i], out string reason, i == 0 ? MeadowFarming.Reach : MeadowFarming.BlockReach)) squares.Add(block[i]);
                    else refused ??= reason;
                success = squares.Count > 0;
                if (success) StartCoroutine(CutAtContact(squares));
                else Message = refused ?? Lang.T("sickle.face");
            }
            else if (selected.kind == ToolKind.WateringCan)
            {
                // At the well the can is filled; anywhere else it waters every thirsty plot in the pattern, as far as the
                // water goes, when the water reaches the soil.
                if (AtWater) { FillCan(); nextUse = Time.time + .4f; return true; }
                var plots = new List<FarmPlot>();
                string refused = null;
                for (int i = 0; i < block.Count && plots.Count < selected.amount; i++)
                {
                    FarmPlot plot = field.PlotAt(block[i]);
                    if (!plot) refused ??= Lang.T("can.face");
                    else if (!plot.Thirsty) refused ??= Lang.T(plot.Ripe ? "can.ripe" : "can.wet");
                    else if (i == 0 && !MeadowFarming.ClearReach(player, block[i], null)) refused ??= Lang.T("reach.closer");
                    else plots.Add(plot);
                }
                if (selected.amount == 0) refused = Lang.T("can.empty");
                success = plots.Count > 0 && selected.amount > 0;
                if (success) { selected.amount -= plots.Count; Changed?.Invoke(); StartCoroutine(WaterAtContact(plots)); }
                else Message = refused ?? Lang.T("can.face");
            }
            else if (selected.kind == ToolKind.Hammer)
            {
                // The hammer builds, or breaks a rock for stone; the build tool says which, and why not.
                var build = GetComponent<BuildTool>();
                string said = "";
                success = build && build.Use(out said);
                if (!success) Message = said;
            }
            else if (selected.kind == ToolKind.FishingRod)
            {
                var rod = GetComponent<FishingRod>();
                if (rod) rod.Use();
                nextUse = Time.time + .2f;
                messageUntil = Time.time + 3f; return true;
            }
            else if (selected.kind == ToolKind.Pickaxe)
            {
                // The pickaxe breaks rocks for stone: a few blows each.
                BreakableRock rock = FindRock();
                if (!rock) Message = Lang.T("pick.face_rock");
                else { int before = rock.Left; Message = rock.Strike(player.Bag); success = rock.Broken || rock.Left < before; }
            }
            else if (selected.kind == ToolKind.Shovel)
            {
                // A stump in front is dug out (for good inside a homestead's claim); otherwise the ground is dug for finds.
                IChoppable stump = FindTree(true);
                if (stump != null)
                {
                    Message = stump.DigStump(player.Bag, HomesteadClaim.Claimed(stump.transform.position), out bool done);
                    success = true;
                    StartCoroutine(DirtAtContact(stump.transform.position, done ? 18 : 8));
                    if (done) Notify(Message);
                }
                else { success = Dig(TargetPoint, out string said); Message = said; }
            }
            else if (selected.kind == ToolKind.BugNet) { success = true; Message = ""; StartCoroutine(NetAtContact()); }
            else if (selected.kind == ToolKind.Lantern)
            {
                LanternOn = !LanternOn; PoseTool();
                VillageSounds.Play(Sfx.Equip, .45f, 1.4f);
                Say(Lang.T(LanternOn ? "lantern.on" : "lantern.off")); nextUse = Time.time + .3f; return true;
            }
            else if (selected.kind == ToolKind.Weapon)
            {
                // The weapon's next move (PlayerCombat), turned to the pointer when it was a click; a move it is whether or not
                // it lands. The fight keeps its own time (a click in the middle of a move is kept for the next).
                WeaponType weapon = Weapons.Find(selected.crop);
                var combat = GetComponent<PlayerCombat>();
                if (weapon != null && combat)
                {
                    string why = combat.Attack(weapon, pointedAt);
                    success = why == null; Message = why ?? "";
                    nextUse = Time.time + .05f;
                }
            }
            else if (selected.kind == ToolKind.Axe && selected.amount > 0)
            {
                var tree = FindTree();
                if (tree == null) Message = Lang.T("axe.face");
                else { int before = tree.Hits; Message = tree.Chop(player.Bag); success = tree.Hits < before; }
            }
            if (success && selected.kind != ToolKind.Weapon)
            {
                Swing = 1f;
                player.PlayToolAction(selected.kind);
                toolAudio?.PlaySwing(selected.kind);
                StartCoroutine(PlayImpactAtContact(selected.kind));
            }
            // Nothing done, nothing to wait for but a short pause, so the next press is not lost; and why, in red.
            else if (!success) nextUse = Time.time + .25f;
            messageUntil = Time.time + 3f;
            if (!success && !string.IsNullOrEmpty(Message)) Refused?.Invoke(Message);
            return success;
        }
        // A pouch of seeds or fertiliser that is used up leaves its slot free.
        void EmptyPouch(ToolStack stack)
        {
            if (stack == null || stack.amount > 0 || !stack.Pouch) return;
            for (int i = 0; i < items.Length; i++) if (items[i] == stack) { items[i] = null; if (SelectedSlot == i) SelectedSlot = -1; }
            SyncHand();
        }
        System.Collections.IEnumerator WaterAtContact(List<FarmPlot> plots)
        {
            yield return new WaitForSeconds(VillageWalkAnimation.PourTime * (VillageWalkAnimation.PourStart + .12f));
            int watered = 0;
            foreach (FarmPlot plot in plots) if (plot && plot.Water()) watered++;
            ToolStack can = StackAt(SelectedSlot);
            int left = can != null && can.kind == ToolKind.WateringCan ? can.amount : 0;
            Say(Lang.F("can.watered", watered, left, CanCapacity));
        }
        System.Collections.IEnumerator CutAtContact(List<Vector3> squares)
        {
            yield return new WaitForSeconds(VillageWalkAnimation.ToolTime * VillageWalkAnimation.StrikeAt);
            int fibre = 0;
            foreach (Vector3 square in squares) fibre += field.Cut(square);
            int kept = fibre > 0 && player.Bag ? player.Bag.Add(FibreItem, fibre) : 0;
            // A cricket jumps out of the long grass now and then, for bait.
            int crickets = 0;
            foreach (Vector3 _ in squares) if (Random.value < CricketChance) crickets++;
            crickets = crickets > 0 && player.Bag ? player.Bag.Add(Items.Bait("cricket"), crickets) : 0;
            Say(Lang.F("sickle.cut", squares.Count, kept) + (crickets > 0 ? "\n" + Lang.F("sickle.crickets", crickets) : ""));
            if (kept < fibre) Say(Lang.F("sickle.bag_full", fibre - kept));
        }
        System.Collections.IEnumerator PlayImpactAtContact(ToolKind kind)
        {
            // The sound lands on the frame the head meets the soil or the trunk, or as the water starts to run.
            yield return new WaitForSeconds(kind == ToolKind.WateringCan ? VillageWalkAnimation.PourTime * VillageWalkAnimation.PourStart : VillageWalkAnimation.ToolTime * VillageWalkAnimation.StrikeAt);
            toolAudio?.PlayImpact(kind);
        }
        // The hand grip carries the tool's whole orientation; the rig turns it for walking and for every
        // point of a swing. Here the tool only sits in the fist and shows the right head.
        public void PoseTool()
        {
            ToolKind? hand = player ? player.InHand : Held;
            if (hoeHead) hoeHead.SetActive(hand == ToolKind.Hoe);
            if (handle) handle.SetActive(hand is ToolKind.Hoe or ToolKind.Pickaxe or ToolKind.Shovel);
            if (pickHead) pickHead.SetActive(hand == ToolKind.Pickaxe);
            if (shovelBlade) shovelBlade.SetActive(hand == ToolKind.Shovel);
            if (netHandle) netHandle.SetActive(hand == ToolKind.BugNet);
            if (netHoop) netHoop.SetActive(hand == ToolKind.BugNet);
            if (lanternBody)
            {
                lanternBody.SetActive(hand == ToolKind.Lantern);
                var light = lanternBody.GetComponent<Light>();
                if (light) light.enabled = hand == ToolKind.Lantern && LanternOn;
                // A glow by day, a real light after dark.
                if (light && light.enabled) light.intensity = Mathf.Lerp(.35f, 2.2f, VillageClock.Active ? VillageClock.Active.Night : 1f);
            }
            if (hammerHandle) hammerHandle.SetActive(hand == ToolKind.Hammer);
            if (hammerHead) hammerHead.SetActive(hand == ToolKind.Hammer);
            if (rodButt) rodButt.SetActive(hand == ToolKind.FishingRod);
            if (rodShaft) rodShaft.SetActive(hand == ToolKind.FishingRod);
            bool can = hand == ToolKind.WateringCan;
            if (canBody) canBody.SetActive(can);
            if (canSpout) canSpout.SetActive(can);
            if (canHandle) canHandle.SetActive(can);
            if (sickleHead) sickleHead.SetActive(hand == ToolKind.Sickle);
            if (sickleHandle) sickleHandle.SetActive(hand == ToolKind.Sickle);
            if (axeHead) axeHead.SetActive(hand == ToolKind.Axe);
            if (weaponPiece)
            {
                bool armed = hand == ToolKind.Weapon;
                if (armed && weaponLooks)
                {
                    ToolStack held = StackAt(SelectedSlot);
                    Mesh look = held != null && held.kind == ToolKind.Weapon ? weaponLooks.Mesh(held.crop) : null;
                    var filter = weaponPiece.GetComponent<MeshFilter>();
                    if (filter && look && filter.sharedMesh != look) filter.sharedMesh = look;
                    armed = look;
                }
                weaponPiece.SetActive(armed);
            }
            if (axeHandle) axeHandle.SetActive(hand == ToolKind.Axe);
            if (!tool || !hand.HasValue) return;
            // The grip point slides along the handle while a tool is drawn or put away, and a tool that rides smaller on
            // the body grows back to full size.
            float scale = player ? player.ToolScale : 1f;
            tool.localScale = Vector3.one * scale;
            tool.SetLocalPositionAndRotation(toolAnchor - (player ? player.GripOnTool : VillageWalkAnimation.ToolGripPoint) * scale, Quaternion.identity);
        }
        // Water runs from the rose while the can is tipped, out along the spout and down onto the soil ahead.
        void Pour()
        {
            if (!water) return;
            bool on = player.Pouring && canSpout && canSpout.activeInHierarchy;
            if (on)
            {
                Transform spout = canSpout.transform;
                water.transform.SetPositionAndRotation(spout.TransformPoint(new Vector3(0, .5f, 0)), Quaternion.LookRotation(spout.up));
                if (!water.isEmitting) water.Play();
            }
            else if (water.isEmitting) water.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
        public bool PouringWater => water && water.isEmitting;
        void LateUpdate()
        {
            TargetPoint = Aim();
            Swing = Mathf.MoveTowards(Swing, 0f, Time.deltaTime / VillageWalkAnimation.ToolTime);
            Pour();
            ToolStack selected = StackAt(SelectedSlot);
            // What shows in the hand follows the hand, which may be part-way through changing tools.
            if (!player.Switching && player.InHand != Held) player.SetInHand(Held);
            ToolKind? hand = player.InHand;
            bool holding = hand.HasValue;
            player.Carrying = holding;
            if (holding) player.CarriedTool = hand.Value;
            if (tool) tool.gameObject.SetActive(holding);
            // Tools in the quick bar but not in hand ride on the body: long ones across the back, short ones at the belt.
            // A tool being carried up from the ground appears where it rides only once the hand has put it there.
            ToolKind? arriving = player.PickupKind;
            if (hoeHolster) hoeHolster.SetActive(InQuickSlots(ToolKind.Hoe) && hand != ToolKind.Hoe && arriving != ToolKind.Hoe);
            if (axeHolster) axeHolster.SetActive(InQuickSlots(ToolKind.Axe) && hand != ToolKind.Axe && arriving != ToolKind.Axe);
            if (seedHolster) seedHolster.SetActive(InQuickSlots(ToolKind.Seeds));
            PoseTool();
            NameTool(selected);
            if (selected == null) { ShowMarkers(0); return; }
            string hint = "";
            if (field && Farming)
            {
                // One outline per square of the pattern: cream where it can be done, terracotta where it cannot.
                bool hoe = selected.kind == ToolKind.Hoe, sickle = selected.kind == ToolKind.Sickle, can = selected.kind == ToolKind.WateringCan, feed = selected.kind == ToolKind.Fertiliser;
                bool atWell = can && AtWater;
                int ready = 0; string first = null;
                ShowMarkers(block.Count);
                for (int i = 0; i < block.Count; i++)
                {
                    bool ok; string reason;
                    float reach = i == 0 ? MeadowFarming.Reach : MeadowFarming.BlockReach;
                    if (hoe) ok = field.CanTill(player, block[i], out reason, reach);
                    else if (sickle) ok = field.CanCut(player, block[i], out reason, reach);
                    else if (can)
                    {
                        var plot = field.PlotAt(block[i]);
                        ok = !atWell && plot && plot.Thirsty && selected.amount > ready;
                        reason = Lang.T(selected.amount == 0 ? "can.empty" : "hint.dry");
                    }
                    else if (feed)
                    {
                        var plot = field.PlotAt(block[i]);
                        ok = plot && plot.Fertiliser == FertiliserMix.None && !plot.Ripe && selected.amount > ready;
                        reason = Lang.T(selected.amount == 0 ? "fert.none" : "hint.unfed");
                    }
                    else
                    {
                        var plot = field.PlotAt(block[i]);
                        ok = plot && !plot.Sown && selected.amount > ready && (i > 0 || MeadowFarming.ClearReach(player, block[i], null));
                        reason = Lang.T("hint.bare");
                    }
                    if (ok) ready++; else first ??= reason;
                    Renderer outline = Marker(i);
                    outline.transform.position = block[i] + Vector3.up * .10f;
                    outline.sharedMaterial = ok ? readyMaterial : blockedMaterial;
                }
                string action = Lang.T(hoe ? "hint.till" : sickle ? "hint.cut" : can ? "hint.water" : feed ? "hint.feed" : "hint.plant");
                if (atWell) { ShowMarkers(0); hint = Lang.T("hint.fill"); }
                else if (block.Count == 1) hint = ready > 0 ? action : first;
                else hint = ready == 0 ? first : action + "  ×" + (ready == block.Count ? block.Count.ToString() : ready + " / " + block.Count);
                hint += "   ·   " + Lang.F("hint.pattern", Pattern.x + "×" + Pattern.y, Lang.T(SnapRows ? "common.on" : "common.off"));
            }
            else
            {
                ShowMarkers(0);
                if (selected.kind == ToolKind.Axe) { var tree = FindTree(); hint = Lang.T(tree != null && !tree.IsStump ? "hint.chop" : "hint.face_tree"); }
                else if (selected.kind == ToolKind.Hammer) hint = GetComponent<BuildTool>()?.Hint ?? "";
                else if (selected.kind == ToolKind.FishingRod) hint = GetComponent<FishingRod>()?.Hint ?? "";
                else if (selected.kind == ToolKind.Pickaxe) hint = Lang.T(FindRock() ? "hint.mine" : "hint.face_rock");
                else if (selected.kind == ToolKind.Shovel) hint = Lang.T(FindTree(true) != null ? "hint.dig_stump" : "hint.dig");
                else if (selected.kind == ToolKind.BugNet) hint = Lang.T("hint.net");
                else if (selected.kind == ToolKind.Lantern) hint = Lang.T(LanternOn ? "hint.lantern_off" : "hint.lantern_on");
                else if (selected.kind == ToolKind.Weapon) hint = Lang.T("hint.attack");
            }
            Hint = hint;
        }
        /// <summary>What the tool in hand would do here ("Chop the tree", "Face a rock…"); no longer shown on screen.</summary>
        public string Hint { get; private set; } = "";
        // The tool's name over the hotbar for a moment when it is taken in hand, then gone.
        void NameTool(ToolStack selected)
        {
            if (!hud || !hud.tools) return;
            if (SelectedSlot != namedSlot || selected != null && selected.kind != namedKind)
            {
                namedSlot = SelectedSlot; namedKind = selected != null ? selected.kind : default; namedAt = Time.time;
            }
            Lang.Show(hud.tools, selected != null ? ToolName(selected) : Lang.T("hud.empty_hands_short"));
            float age = Time.time - namedAt;
            Color c = hud.tools.color;
            c.a = age < NameShown ? 1f : Mathf.Clamp01(1f - (age - NameShown) / NameFade);
            if (!Mathf.Approximately(hud.tools.color.a, c.a)) hud.tools.color = c;
        }
        /// <summary>A stack with how much of it there is, for the tool line: "Carrot seeds ×5", "Watering can 12/20".</summary>
        public string ToolName(ToolStack stack) => stack.kind == ToolKind.WateringCan ? Lang.F("tool.can_count", stack.amount, CanCapacity)
            : stack.Pouch ? ItemLabel(stack) + " ×" + stack.amount : ItemLabel(stack);
        /// <summary>A stack as the messages name it: "Carrot seeds", "Watering can", "Hoe".</summary>
        public string ItemLabel(ToolStack stack) => stack.kind switch
        {
            ToolKind.Seeds => Lang.F("tool.seeds", CropTitle(stack)),
            ToolKind.Fertiliser => Items.MixName(stack.mix),
            ToolKind.WateringCan => Lang.T("tool.can"),
            ToolKind.Weapon => Weapons.Name(stack.crop),
            _ => Lang.T("tool." + stack.kind.ToString().ToLowerInvariant()),
        };
        /// <summary>What a seed pouch grows, as the crop is called in the language being played.</summary>
        public string CropTitle(ToolStack stack) => Items.CropName(string.IsNullOrEmpty(stack?.crop) ? CropCatalog.Default : stack.crop, Crops);
    }
}
