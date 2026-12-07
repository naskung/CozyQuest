using UnityEngine;

namespace CozyQuest
{
    /// <summary>Makes dropped things. It keeps one hidden model of each kind of item, built with the village, and copies it.</summary>
    public sealed class GroundItems : MonoBehaviour
    {
        public GameObject hoe, axe, seeds, turnip, cabbage, beet, wood, sack, sickle, fibre, can, growthFertiliser, qualityFertiliser, rod, hammer, stone;
        public GameObject pickaxe, shovel, bugNet, lantern;
        [Tooltip("A harvested crop on the ground: its shape is swapped for that crop's own.")] public GameObject produce;
        [Tooltip("A weapon on the ground: its shape is swapped for the weapon's own (weaponLooks), laid flat.")] public GameObject weapon;
        public WeaponLooks weaponLooks;
        [Tooltip("A length of felled trunk, lying on its side: what a tree breaks into (one wood each).")] public GameObject log;
        [Tooltip("A lump of broken rock: what a rock breaks into (one stone each).")] public GameObject rubble;
        public CropCatalog crops;
        public static GroundItems Active { get; private set; }
        void OnEnable() => Active = this;
        void OnDisable() { if (Active == this) Active = null; }

        public GroundItem DropTool(ToolStack stack, VillagePlayer by)
        {
            GroundItem dropped = Spawn(Template(stack), by);
            if (dropped) { Fill(dropped, stack); Lay(dropped, stack); }
            return dropped;
        }
        public GroundItem DropMaterial(string item, int amount, VillagePlayer by)
        {
            GroundItem dropped = Spawn(Template(item, out Mesh crop), by);
            if (dropped) Fill(dropped, item, amount, crop);
            return dropped;
        }
        /// <summary>Puts a saved thing back where it lay, at rest.</summary>
        public GroundItem Place(SavedGround saved)
        {
            Mesh crop = null;
            var stack = saved.tool ? new ToolStack { kind = saved.kind, amount = saved.amount, crop = saved.crop, mix = saved.mix } : null;
            GameObject template = saved.tool ? Template(stack) : Piece(saved.look) ?? Template(saved.item, out crop);
            if (!template) return null;
            GroundItem thing = Copy(template, Quaternion.Euler(0f, saved.turn, 0f));
            thing.transform.position = saved.position;
            if (saved.tool) { Fill(thing, stack); Lay(thing, stack); } else Fill(thing, saved.item, saved.amount, crop);
            thing.look = saved.look; thing.gather = saved.gather;
            return thing;
        }
        /// <summary>One piece of what a felled tree or a broken rock breaks into (a log, a lump of stone): tossed from where
        /// it broke off to where it lands, lying turned to <paramref name="yaw"/>, and gathered by walking over it.</summary>
        public GroundItem Scatter(string item, string look, Vector3 from, Vector3 to, float yaw)
        {
            GameObject template = Piece(look) ?? Template(item, out _);
            if (!template) return null;
            to.y = GroundAt(to);
            GroundItem piece = Copy(template, Quaternion.Euler(0f, yaw, 0f));
            Fill(piece, item, 1, null);
            piece.look = look; piece.gather = true;
            piece.Toss(from, to);
            return piece;
        }
        GameObject Piece(string look) => look == "log" && log ? log : look == "rubble" && rubble ? rubble : null;
        // The top of whatever stands there (the meadow, a chunk's floor, a raised bank), or the height given.
        static float GroundAt(Vector3 at)
        {
            float top = float.NegativeInfinity;
            foreach (RaycastHit hit in Physics.RaycastAll(at + Vector3.up * 2.5f, Vector3.down, 5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (!hit.collider.GetComponentInParent<VillagePlayer>() && hit.collider.GetComponentInParent<IChoppable>() == null && !hit.collider.GetComponentInParent<BreakableRock>())
                    top = Mathf.Max(top, hit.point.y);
            return float.IsNegativeInfinity(top) ? at.y : top;
        }
        GameObject Template(ToolStack stack) => stack.kind == ToolKind.Weapon && weapon ? weapon : stack.kind == ToolKind.Hoe ? hoe : stack.kind == ToolKind.Axe ? axe : stack.kind == ToolKind.Sickle ? sickle
            : stack.kind == ToolKind.WateringCan && can ? can
            : stack.kind == ToolKind.FishingRod && rod ? rod : stack.kind == ToolKind.Hammer && hammer ? hammer
            : stack.kind == ToolKind.Pickaxe && pickaxe ? pickaxe : stack.kind == ToolKind.Shovel && shovel ? shovel
            : stack.kind == ToolKind.BugNet && bugNet ? bugNet : stack.kind == ToolKind.Lantern && lantern ? lantern
            : stack.kind == ToolKind.Fertiliser ? (stack.mix == FertiliserMix.Quality ? qualityFertiliser : growthFertiliser) ?? sack : seeds;
        GameObject Template(string item, out Mesh shape)
        {
            shape = null;
            if (crops && Items.IsCrop(item, out string id, out _)) { CropType crop = crops.Find(id); if (crop != null) shape = crop.single; }
            else if (Items.Fish && Items.IsFish(item, out string kind, out _)) { FishType fish = Items.Fish.Find(kind); if (fish != null) shape = fish.mesh; }
            else if (Items.Creatures && Items.IsBug(item, out string bug)) { CreatureType type = Items.Creatures.Find(bug); if (type != null && type.frames.Length > 0) shape = type.frames[0]; }
            if (shape && produce) return produce;
            shape = null;
            return Look(item);
        }
        static void Fill(GroundItem thing, ToolStack stack)
        {
            thing.isTool = true; thing.tool = stack.kind; thing.amount = stack.amount; thing.crop = stack.crop; thing.mix = stack.mix;
        }
        // A weapon lies there as itself: on its flat, its length along the ground, resting on it.
        void Lay(GroundItem thing, ToolStack stack)
        {
            Mesh mesh = stack.kind == ToolKind.Weapon && weaponLooks ? weaponLooks.Mesh(stack.crop) : null;
            var shape = mesh && thing.model ? thing.model.GetComponentInChildren<MeshFilter>() : null;
            if (!shape) return;
            shape.sharedMesh = mesh;
            Bounds b = mesh.bounds;
            Vector3 size = b.size;
            Vector3 longest = size.x >= size.y && size.x >= size.z ? Vector3.right : size.y >= size.z ? Vector3.up : Vector3.forward;
            Vector3 thinnest = size.x <= size.y && size.x <= size.z ? Vector3.right : size.y <= size.z ? Vector3.up : Vector3.forward;
            if (thinnest == longest) thinnest = longest == Vector3.up ? Vector3.forward : Vector3.up;
            Quaternion lie = Quaternion.Inverse(Quaternion.LookRotation(Vector3.Cross(longest, thinnest), thinnest));
            float low = float.MaxValue;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                low = Mathf.Min(low, (lie * corner).y);
            }
            Vector3 middle = lie * b.center;
            shape.transform.localRotation = lie;
            shape.transform.localPosition = new Vector3(-middle.x, -low, -middle.z);
        }
        // A crop or a fish from its catalogue lies there as itself, resting on the ground.
        static void Fill(GroundItem thing, string item, int amount, Mesh model)
        {
            thing.isTool = false; thing.item = item; thing.amount = amount;
            if (!model) return;
            var shape = thing.model.GetComponentInChildren<MeshFilter>();
            shape.sharedMesh = model;
            shape.transform.localPosition = new Vector3(-model.bounds.center.x, -model.bounds.min.y, -model.bounds.center.z);
        }
        GameObject Look(string item)
        {
            if (Items.IsCrop(item, out string id, out _))
                return id == "turnip" ? turnip : id == "cabbage" ? cabbage : id == "beet" ? beet : sack;
            if (item == Items.Wood) return wood;
            if (item == Items.Stone && stone) return stone;
            if (item == Items.Fibre) return fibre ? fibre : sack;
            return sack;
        }
        GroundItem Copy(GameObject template, Quaternion turn)
        {
            GameObject copy = Instantiate(template, transform);
            copy.name = template.name.Replace("template", "").Trim();
            copy.SetActive(true);
            copy.transform.rotation = turn;
            return copy.GetComponent<GroundItem>();
        }
        // Lands a step in front of the wanderer, on whatever is there, or at their feet if a wall is in the way.
        GroundItem Spawn(GameObject template, VillagePlayer by)
        {
            if (!template || !by) return null;
            Transform facing = by.model ? by.model : by.transform;
            Vector3 feet = by.transform.position, ahead = Vector3.ProjectOnPlane(facing.forward, Vector3.up).normalized;
            Vector3 spot = feet + ahead * .85f + Quaternion.Euler(0, Random.Range(-30f, 30f), 0) * ahead * Random.Range(0f, .2f);
            if (Physics.Raycast(feet + Vector3.up * .6f, ahead, .95f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) spot = feet + ahead * .25f;
            spot.y = feet.y;
            if (Physics.Raycast(spot + Vector3.up * 1.2f, Vector3.down, out RaycastHit hit, 2.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && !hit.collider.GetComponentInParent<VillagePlayer>())
                spot.y = hit.point.y;
            GroundItem dropped = Copy(template, Quaternion.Euler(0, Random.Range(0f, 360f), 0));
            dropped.Toss(feet + Vector3.up * .8f + ahead * .3f, spot);
            return dropped;
        }
    }
}
