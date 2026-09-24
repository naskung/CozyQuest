using UnityEngine;

namespace CozyQuest
{
    // One bed of soil. A raised bed is sown with E and ripens on its own clock. A meadow plot is sown with seeds of
    // any crop in the catalogue, and only grows while watered: it dries out again at each stage and waits for the
    // watering can. E puts the ripe crop in the bag and leaves the soil bare, ready to be sown again.
    public sealed class FarmPlot : MonoBehaviour, IInteractable
    {
        public string cropName = "Golden turnip";
        public string cropPlural = "golden turnips";
        public float growTime = 20f;
        public int harvest = 8;
        public bool needsSeeds;
        [Tooltip("One node per plant. Hidden while the bed is bare, and scaled up as the crop grows.")]
        public Transform[] plants = System.Array.Empty<Transform>();
        [Tooltip("The edible part of each plant. It swells only once the crop is nearly ripe.")]
        public Renderer[] vegetables = System.Array.Empty<Renderer>();
        [Tooltip("Leaf meshes for a sprout, a young plant and a ripe one. Leave empty to only scale one mesh.")]
        public Mesh[] stages = System.Array.Empty<Mesh>();
        [Tooltip("The leafy part of each plant, which takes the mesh for the current stage.")]
        public MeshFilter[] foliage = System.Array.Empty<MeshFilter>();
        [Range(.05f, 1f)] public float seedling = .22f;
        [Range(0f, 1f)] public float swells = .62f;
        [Header("Meadow plot")]
        public CropCatalog catalog;
        [Tooltip("Grows only while watered, and dries out again at each stage.")] public bool needsWater;
        [Tooltip("The soil, drawn darker while it is wet.")] public Renderer soil;
        [SerializeField] bool sown;
        [SerializeField, Range(0f, 1f)] float growth;
        [SerializeField] string cropId;
        [SerializeField] bool watered;
        static readonly Color Wet = new Color(.58f, .54f, .54f);
        MaterialPropertyBlock tint;
        public bool Sown => sown;
        public string CropId => cropId;
        public bool Watered => watered;
        /// <summary>Sown or tilled soil that is dry and still has growing to do.</summary>
        public bool Thirsty => needsWater && !watered && !Ripe;
        public float Growth => growth;
        public bool Ripe => sown && growth >= 1f;
        // Baked with the scene, so a half-grown vegetable can never be mistaken for a full-sized one.
        [SerializeField, HideInInspector] Vector3[] sizes;
        PlayerBag satchel;

        public string Prompt
        {
            get
            {
                if (!sown) return needsSeeds ? "Hold the seeds · face this soil · {Tool} to plant" : "Press {Use} to sow " + cropPlural;
                if (!Ripe && needsWater && !watered) return Capitalised(cropPlural) + " need water  ·  " + Mathf.RoundToInt(growth * 100f) + "%  ·  water them with the can";
                if (!Ripe) return Capitalised(cropPlural) + " are growing  ·  " + Mathf.RoundToInt(growth * 100f) + "%" + (needsWater ? "  ·  watered" : "");
                if (satchel && satchel.Space < harvest) return "Your satchel is too full for " + cropPlural;
                return "Press {Use} to pick " + harvest + " " + cropPlural;
            }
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
            if (!bag || bag.Space < harvest || bag.Add(cropName, harvest) == 0) return;
            // Roots pulled from the soil, their leaves shaking, then into the satchel.
            VillageSounds.Play(Sfx.Harvest); VillageSounds.Play(Sfx.Leaves, .45f, 1.1f); VillageSounds.PlayLater(Sfx.BagRustle, .25f, .5f);
            sown = false; growth = 0f; watered = false; Show();
            // One seed of the same crop comes back with every harvest.
            if (needsSeeds) player.GetComponent<PlayerToolbelt>()?.GiveSeeds(cropId, 1);
        }
        public bool Sow() => Sow(null);
        /// <summary>Sows this soil with a crop from the catalogue (the default crop when none is given).</summary>
        public bool Sow(CropType crop)
        {
            if (sown) return false;
            if (crop == null && catalog) crop = catalog.Find(cropId);
            if (crop != null) Take(crop);
            VillageSounds.Play(Sfx.Sow);
            sown = true; growth = 0f; Show(); return true;
        }
        // Takes on a crop: its name, its time and yield, and its plants and produce for this plot.
        void Take(CropType crop)
        {
            cropId = crop.id; cropName = crop.title; cropPlural = crop.plural;
            growTime = crop.growTime; harvest = crop.harvest;
            if (crop.stages != null && crop.stages.Length > 0) stages = crop.stages;
            if (crop.produce)
                foreach (Renderer vegetable in vegetables)
                {
                    var filter = vegetable ? vegetable.GetComponent<MeshFilter>() : null;
                    if (filter) filter.sharedMesh = crop.produce;
                }
        }
        /// <summary>Waters the soil: sown or bare, it stays wet until the crop has grown through its next stage.</summary>
        public bool Water()
        {
            if (!needsWater || watered || Ripe) return false;
            watered = true; ShowSoil(); return true;
        }
        // Used by the village builder to bake a bed's starting state into the scene.
        public void Prime(bool ripe) { sown = ripe; growth = ripe ? 1f : 0f; watered = false; Show(); }
        /// <summary>Shows a sown crop part-grown, for the reviews.</summary>
        public void GrowTo(float amount) { if (!sown) return; growth = Mathf.Clamp01(amount); Show(); }
        void Awake() { Show(); }
        void Update()
        {
            if (!sown || growth >= 1f) return;
            if (needsWater && !watered) return;
            float before = growth;
            growth = Mathf.Clamp01(growth + Time.deltaTime / Mathf.Max(growTime, .01f));
            // Each stage drinks the soil dry; the crop waits for water before the next.
            if (needsWater && growth < 1f && (Crossed(before, growth, .34f) || Crossed(before, growth, .7f))) { watered = false; ShowSoil(); }
            Show();
        }
        static bool Crossed(float before, float after, float mark) => before < mark && after >= mark;
        void ShowSoil()
        {
            if (!soil) return;
            tint ??= new MaterialPropertyBlock();
            soil.GetPropertyBlock(tint);
            tint.SetColor("_BaseColor", watered ? Wet : Color.white);
            soil.SetPropertyBlock(tint);
        }
        void Show()
        {
            Cache();
            ShowSoil();
            float size = Mathf.Lerp(seedling, 1f, Mathf.SmoothStep(0f, 1f, growth));
            foreach (Transform plant in plants)
            {
                if (!plant) continue;
                if (plant.gameObject.activeSelf != sown) plant.gameObject.SetActive(sown);
                if (sown) plant.localScale = Vector3.one * size;
            }
            // Three silhouettes, not just one mesh growing: the plant reads as sprout, young or ripe from the camera.
            if (sown && stages.Length > 0)
            {
                Mesh stage = stages[Mathf.Min(stages.Length - 1, growth < .34f ? 0 : growth < .7f ? 1 : 2)];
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
        static string Capitalised(string word) => string.IsNullOrEmpty(word) ? word : char.ToUpperInvariant(word[0]) + word.Substring(1);
    }
}
