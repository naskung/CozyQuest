using UnityEngine;

namespace CozyQuest
{
    /// <summary>Makes dropped things. It keeps one hidden model of each kind of item, built with the village, and copies it.</summary>
    public sealed class GroundItems : MonoBehaviour
    {
        public GameObject hoe, axe, seeds, turnip, cabbage, beet, wood, sack, sickle, fibre, can;
        [Tooltip("A harvested crop on the ground: its shape is swapped for that crop's own.")] public GameObject produce;
        public CropCatalog crops;
        public static GroundItems Active { get; private set; }
        void OnEnable() => Active = this;
        void OnDisable() { if (Active == this) Active = null; }

        public GroundItem DropTool(ToolStack stack, VillagePlayer by)
        {
            GameObject template = stack.kind == ToolKind.Hoe ? hoe : stack.kind == ToolKind.Axe ? axe : stack.kind == ToolKind.Sickle ? sickle
                : stack.kind == ToolKind.WateringCan && can ? can : seeds;
            GroundItem dropped = Spawn(template, by);
            if (!dropped) return null;
            dropped.isTool = true; dropped.tool = stack.kind; dropped.amount = stack.amount;
            if (stack.kind == ToolKind.Seeds) { dropped.crop = stack.crop; dropped.cropTitle = crops ? crops.Find(stack.crop)?.title : null; }
            return dropped;
        }
        public GroundItem DropMaterial(string item, int amount, VillagePlayer by)
        {
            CropType crop = crops ? crops.ByTitle(item) : null;
            bool own = crop != null && crop.single && produce;
            GroundItem dropped = Spawn(own ? produce : Look(item), by);
            if (!dropped) return null;
            dropped.isTool = false; dropped.item = item; dropped.amount = amount;
            // A crop from the catalogue lies there as itself, resting on the ground.
            if (own)
            {
                var shape = dropped.model.GetComponentInChildren<MeshFilter>();
                shape.sharedMesh = crop.single;
                shape.transform.localPosition = new Vector3(-crop.single.bounds.center.x, -crop.single.bounds.min.y, -crop.single.bounds.center.z);
            }
            return dropped;
        }
        GameObject Look(string item)
        {
            string lower = item.ToLowerInvariant();
            if (lower.Contains("turnip")) return turnip;
            if (lower.Contains("cabbage")) return cabbage;
            if (lower.Contains("beet")) return beet;
            if (lower.Contains("wood") || lower.Contains("log")) return wood;
            if (lower.Contains("fibre") || lower.Contains("fiber")) return fibre ? fibre : sack;
            return sack;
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
            GameObject copy = Instantiate(template, transform);
            copy.name = template.name.Replace("template", "").Trim();
            copy.SetActive(true);
            copy.transform.rotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
            var dropped = copy.GetComponent<GroundItem>();
            dropped.Toss(feet + Vector3.up * .8f + ahead * .3f, spot);
            return dropped;
        }
    }
}
