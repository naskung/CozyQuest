using UnityEngine;

namespace CozyQuest
{
    // One bed of soil. A raised bed in the kitchen garden is sown with E and ripens on its own clock. A meadow plot is
    // sown with seeds of any crop in the catalogue and grows in village time, only while its soil is wet: watering fills
    // the soil's moisture, which dries away over the day (faster in summer). Fertiliser makes it grow faster or better.
    // How well it was kept — watered, fertilised, in season — decides the harvest's quality, one to five stars.
    public sealed class FarmPlot : MonoBehaviour, IInteractable
    {
        [Tooltip("The crop growing here (a CropCatalog id). A raised bed keeps the one it was built with.")] public string cropId = CropCatalog.Default;
        [Tooltip("A raised bed: seconds from sowing to ripe. A meadow plot: village minutes, taken from its crop.")] public float growTime = 20f;
        public int harvest = 8;
        public bool needsSeeds;
        [Tooltip("One node per plant. Hidden while the bed is bare, and scaled up as the crop grows.")]
        public Transform[] plants = System.Array.Empty<Transform>();
        [Tooltip("The edible part of each plant. It swells only once the crop is nearly ripe.")]
        public Renderer[] vegetables = System.Array.Empty<Renderer>();
        [Tooltip("Leaf meshes from a sprout to the ripe plant, three to five of them.")]
        public Mesh[] stages = System.Array.Empty<Mesh>();
        [Tooltip("The leafy part of each plant, which takes the mesh for the current stage.")]
        public MeshFilter[] foliage = System.Array.Empty<MeshFilter>();
        [Range(.05f, 1f)] public float seedling = .22f;
        [Range(0f, 1f)] public float swells = .62f;
        [Header("Meadow plot")]
        public CropCatalog catalog;
        [Tooltip("Grows in village time, only while the soil is wet.")] public bool needsWater;
        [Tooltip("The soil, drawn darker while it is wet.")] public Renderer soil;
        [SerializeField] bool sown;
        [SerializeField, Range(0f, 1f)] float growth;
        [SerializeField, Range(0f, 1f)] float moisture;
        [SerializeField] FertiliserMix fertiliser;
        [SerializeField] float dryMinutes, grownMinutes;
        static readonly Color Wet = new Color(.56f, .52f, .52f);
        /// <summary>Soil wetter than this does not need the can.</summary>
        public const float WellWatered = .8f;
        MaterialPropertyBlock tint;
        float shownMoisture = -1f;
        public bool Sown => sown;
        public string CropId => cropId;
        public float Moisture => moisture;
        public bool Watered => moisture > 0f;
        /// <summary>Meadow soil, sown or bare, that the can would help: not ripe and not already well watered.</summary>
        public bool Thirsty => needsWater && !Ripe && moisture < WellWatered;
        public FertiliserMix Fertiliser => fertiliser;
        public float Growth => growth;
        public bool Ripe => sown && growth >= 1f;
        public int Stage => StageFor(growth, stages.Length);
        // Baked with the scene, so a half-grown vegetable can never be mistaken for a full-sized one.
        [SerializeField, HideInInspector] Vector3[] sizes;
        PlayerBag satchel;

        CropType Crop => catalog ? catalog.Find(cropId) : null;
        string Name => Items.CropName(cropId, catalog);
        public string Prompt
        {
            get
            {
                if (!sown)
                {
                    if (!needsSeeds) return Lang.F("plot.sow", Name);
                    return Lang.T("plot.bare") + Soil();
                }
                if (!Ripe) return Lang.F("plot.growing", Name, Mathf.RoundToInt(growth * 100f)) + Soil();
                if (satchel && satchel.Space < harvest) return Lang.F("plot.bag_full", Name);
                return Lang.F("plot.pick", Name, harvest);
            }
        }
        // For meadow soil: how wet, and what fertiliser it has.
        string Soil()
        {
            if (!needsWater) return "";
            string wet = moisture <= 0f ? Lang.T("plot.dry") : Lang.F("plot.moisture", Mathf.RoundToInt(moisture * 100f));
            if (fertiliser != FertiliserMix.None) wet += "  ·  " + Items.MixName(fertiliser);
            return "  ·  " + wet;
        }
        // The interactor asks this every frame before it reads the prompt, so the satchel is always current.
        public bool CanInteract(VillagePlayer player)
        {
            satchel = player ? player.Bag : null;
            return player;
        }
        public void Interact(VillagePlayer player)
        {
            if (!sown) { if (!needsSeeds) Sow(); return; }
            if (!Ripe) return;
            PlayerBag bag = player ? player.Bag : null;
            int picked = harvest + (needsWater && FurnitureWorld.Near(Area.Pollinate, transform.position) ? 1 : 0);
            if (!bag || bag.Space < picked) return;
            int stars = needsWater ? Quality() : 1;
            if (bag.Add(Items.Crop(cropId, stars), picked) == 0) return;
            LastHarvest = Items.Crop(cropId, stars);
            // Roots pulled from the soil, their leaves shaking, then into the satchel.
            VillageSounds.Play(Sfx.Harvest); VillageSounds.Play(Sfx.Leaves, .45f, 1.1f); VillageSounds.PlayLater(Sfx.BagRustle, .25f, .5f);
            player.GetComponent<PlayerToolbelt>()?.Say(Lang.F("plot.picked", Name, picked, Items.StarText(stars)));
            sown = false; growth = 0f; fertiliser = FertiliserMix.None; dryMinutes = grownMinutes = 0f; Show();
            // One seed of the same crop comes back with every harvest.
            if (needsSeeds) player.GetComponent<PlayerToolbelt>()?.GiveSeeds(cropId, 1);
        }
        /// <summary>The key of the last thing picked here, for the checks.</summary>
        public string LastHarvest { get; private set; }
        public bool Sow() => Sow(null);
        /// <summary>Sows this soil with a crop from the catalogue (the one it had when none is given).</summary>
        public bool Sow(CropType crop)
        {
            if (sown) return false;
            if (crop == null && catalog) crop = catalog.Find(cropId);
            if (crop != null) Take(crop);
            VillageSounds.Play(Sfx.Sow);
            sown = true; growth = 0f; dryMinutes = grownMinutes = 0f; Show(); return true;
        }
        // Takes on a crop: its time and yield, and its plants and produce for this plot.
        void Take(CropType crop)
        {
            cropId = crop.id; harvest = crop.harvest;
            if (needsWater) growTime = crop.growDays * VillageClock.DayLength;
            if (crop.stages != null && crop.stages.Length > 0) stages = crop.stages;
            if (crop.produce)
                foreach (Renderer vegetable in vegetables)
                {
                    var filter = vegetable ? vegetable.GetComponent<MeshFilter>() : null;
                    if (filter) filter.sharedMesh = crop.produce;
                }
        }
        /// <summary>Fills the soil with water. False when it is ripe, or wet enough already.</summary>
        public bool Water()
        {
            if (!needsWater || Ripe || moisture >= WellWatered) return false;
            moisture = 1f; ShowSoil(); return true;
        }
        /// <summary>Works fertiliser into the soil, sown or not; it lasts until the crop is picked. One at a time.</summary>
        public bool Fertilise(FertiliserMix mix)
        {
            if (!needsWater || mix == FertiliserMix.None || fertiliser != FertiliserMix.None || Ripe) return false;
            fertiliser = mix; VillageSounds.Play(Sfx.Sow, .7f, .85f); return true;
        }
        // Used by the village builder to bake a bed's starting state into the scene.
        public void Prime(bool ripe) { sown = ripe; growth = ripe ? 1f : 0f; moisture = 0f; fertiliser = FertiliserMix.None; dryMinutes = grownMinutes = 0f; Show(); }
        /// <summary>Shows a sown crop part-grown, for the reviews.</summary>
        public void GrowTo(float amount) { if (!sown) return; growth = Mathf.Clamp01(amount); Show(); }
        /// <summary>Puts back a saved plot exactly as it was.</summary>
        public void Restore(bool isSown, string crop, float grown, float wet, FertiliserMix mix, float dry, float grownFor)
        {
            if (catalog && isSown) Take(catalog.Find(crop));
            cropId = string.IsNullOrEmpty(crop) ? cropId : crop;
            sown = isSown; growth = Mathf.Clamp01(grown); moisture = Mathf.Clamp01(wet); fertiliser = mix; dryMinutes = dry; grownMinutes = grownFor;
            shownMoisture = -1f; Show();
        }
        public void Saved(out bool isSown, out float grown, out float wet, out FertiliserMix mix, out float dry, out float grownFor)
        { isSown = sown; grown = growth; wet = moisture; mix = fertiliser; dry = dryMinutes; grownFor = grownMinutes; }

        void Awake() { Show(); }
        void Update()
        {
            if (!needsWater)
            {
                if (!sown || growth >= 1f) return;
                growth = Mathf.Clamp01(growth + Time.deltaTime / Mathf.Max(growTime, .01f));
                Show();
                return;
            }
            float minutes = VillageClock.Minutes(Time.deltaTime);
            if (minutes <= 0f) return;
            float before = growth;
            // A long stretch (a night asleep) is taken in steps, so the soil dries and the crop grows in the right order.
            while (minutes > 0f)
            {
                float step = Mathf.Min(minutes, 20f);
                Tick(step);
                minutes -= step;
            }
            if (growth != before) ShowPlants();
            if (Mathf.Abs(shownMoisture - moisture) > .02f) ShowSoil();
        }
        // A sun awning nearby keeps the soil wet longer; looked up once a village hour.
        float shade = 1f, shadeChecked = -1f;
        void Tick(float minutes)
        {
            if (Mathf.Abs(Time.time - shadeChecked) > 5f) { shadeChecked = Time.time; shade = FurnitureWorld.Near(Area.Shade, transform.position) ? .6f : 1f; }
            bool growing = sown && growth < 1f;
            if (growing && moisture > 0f)
            {
                float speed = (fertiliser is FertiliserMix.Growth or FertiliserMix.Rich ? 1.5f : 1f) * SeasonSpeed();
                growth = Mathf.Min(1f, growth + minutes / Mathf.Max(growTime, .01f) * speed);
                grownMinutes += minutes;
            }
            else if (growing) dryMinutes += minutes;
            if (!Ripe) moisture = Mathf.Max(0f, moisture - minutes * shade / (60f * VillageClock.CurrentDryHours));
        }
        float SeasonSpeed()
        {
            CropType crop = Crop;
            if (crop == null || crop.InSeason(VillageClock.CurrentSeason)) return 1f;
            return VillageClock.CurrentSeason == Season.Winter ? .25f : .5f;
        }
        /// <summary>How good the harvest is: cared for (never left dry), fertilised for quality, in its season, and a
        /// little luck.</summary>
        public int Quality()
        {
            CropType crop = Crop;
            float care = Mathf.Clamp01(1f - dryMinutes / Mathf.Max(1f, growTime * .5f));
            float score = 1f + 2f * care;
            if (fertiliser is FertiliserMix.Quality or FertiliserMix.Rich) score += 1.5f;
            // A scarecrow or a wind spinner nearby keeps the birds off the seedlings.
            if (FurnitureWorld.Near(Area.Guard, transform.position)) score += .75f;
            if (crop != null) score += crop.InSeason(VillageClock.CurrentSeason) ? .5f : -1f;
            score += Random.Range(-.6f, .6f);
            return Mathf.Clamp(Mathf.RoundToInt(score) + PlayerBuffs.HarvestStars, 1, Items.MaxStars);
        }
        /// <summary>Which of <paramref name="count"/> stages a crop this far grown shows; the last is ripe.</summary>
        public static int StageFor(float growth, int count)
        {
            if (count <= 1) return 0;
            if (growth >= 1f) return count - 1;
            return Mathf.Min(count - 2, Mathf.FloorToInt(growth * (count - 1)));
        }
        void ShowSoil()
        {
            shownMoisture = moisture;
            if (!soil) return;
            tint ??= new MaterialPropertyBlock();
            soil.GetPropertyBlock(tint);
            tint.SetColor("_BaseColor", Color.Lerp(Color.white, Wet, Mathf.SmoothStep(0f, 1f, moisture)));
            soil.SetPropertyBlock(tint);
        }
        void Show() { ShowSoil(); ShowPlants(); }
        void ShowPlants()
        {
            Cache();
            float size = Mathf.Lerp(seedling, 1f, Mathf.SmoothStep(0f, 1f, growth));
            foreach (Transform plant in plants)
            {
                if (!plant) continue;
                if (plant.gameObject.activeSelf != sown) plant.gameObject.SetActive(sown);
                if (sown) plant.localScale = Vector3.one * size;
            }
            // Separate silhouettes, not just one mesh growing: the plant reads as sprout, young, flowering or ripe.
            if (sown && stages.Length > 0)
            {
                Mesh stage = stages[Stage];
                foreach (MeshFilter leaves in foliage) if (leaves && leaves.sharedMesh != stage) leaves.sharedMesh = stage;
            }
            float swell = Mathf.InverseLerp(swells, 1f, growth);
            for (int i = 0; i < vegetables.Length; i++)
            {
                Renderer vegetable = vegetables[i];
                if (!vegetable) continue;
                bool showing = sown && swell > 0f;
                if (vegetable.enabled != showing) vegetable.enabled = showing;
                if (showing) vegetable.transform.localScale = sizes[i] * Mathf.Lerp(.3f, 1f, swell);
            }
        }
        void Cache()
        {
            if (sizes != null && sizes.Length == vegetables.Length) return;
            sizes = new Vector3[vegetables.Length];
            for (int i = 0; i < vegetables.Length; i++) sizes[i] = vegetables[i] ? vegetables[i].transform.localScale : Vector3.one;
        }
    }
}
