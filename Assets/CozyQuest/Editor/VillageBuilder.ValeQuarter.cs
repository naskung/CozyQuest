using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace CozyQuest.Editor
{
    // ---- The green's quarter (Manas, 2026-10-02: "make the village bigger, and add more people"): the vale grown to the
    // north-east (ValeCore, ValeGround) and a lane on from the east house to a village green, an oak in its middle with
    // benches round it, and round the green the inn, the shop, the smithy, the bakery, the flower seller's cottage and a
    // family's house up a lane beyond the inn (ValeHouses), each with what stands outside it; ten more townsfolk live
    // there (VillageBuilder.ValeFolk.cs). The lanes are ValeLanePlan's; the trees round it BuildValeNature's.
    public static partial class VillageBuilder
    {
        /// <summary>The market round the well: the seed stall's and the kit stalls' bearings on the square (picture space, degrees
        /// from the right, between the lanes leaving it).</summary>
        const float ValeSeedStallDeg = 81f;
        static readonly (string what, float deg)[] ValeKitStalls = { ("fruit", 12f), ("bread", 232f), ("flowers", 285f) };
        /// <summary>A point round the square's middle (the well), picture bearing and radius, in the world.</summary>
        static Vector2 ValeRingAt(float deg, float r) => VW(Mathf.Cos(deg * Mathf.Deg2Rad) * r, Mathf.Sin(deg * Mathf.Deg2Rad) * r);
        /// <summary>The green's middle and the radius of the lane round it, picture space.</summary>
        const float ValeGreenU = 40f, ValeGreenV = -2f, ValeGreenRing = 5.6f;
        static Vector2 ValeGreenAt => VW(ValeGreenU, ValeGreenV);
        /// <summary>The quarter's clearing, picture space: the woods grown round the new ground stand back from it.</summary>
        static bool ValeQuarterClearing(Vector2 world)
        {
            Vector2 p = ToPlan(world.x, world.y);
            return p.x > 21f && p.x < 61f && p.y > -21f && p.y < 18f;
        }
        /// <summary>Trees round the quarter, picture space: the oak on the green first (BuildValeNature).</summary>
        static readonly (float u, float v)[] ValeQuarterTrees =
            { (57f, 3f), (59f, -8f), (55f, -19f), (44f, -21f), (31f, -20f), (35f, 13f), (46f, 17f), (59f, 18f), (61f, 9f), (25f, 10f) };
        static ValeHouse ValeHouseCalled(string id) => System.Array.Find(ValeHouses, x => x.id == id);
        /// <summary>The ways kept clear of bushes and trees (the people's and the wanderer's ways in and out): before every
        /// house's door, and from the watermill's door to its footbridge (a bush in flower once stood across it, and the mill's
        /// folk had no way home).</summary>
        static bool ValeKeptWay(Vector2 p, float r)
        {
            foreach (ValeHouse h in ValeHouses)
            {
                Vector3 rel = Quaternion.Euler(0f, -h.yaw, 0f) * new Vector3(p.x - h.At.x, 0f, p.y - h.At.y);
                if (Mathf.Abs(rel.x - h.doorX) < 1f + r && rel.z < -h.d * .5f + r && rel.z > -h.d * .5f - 3.4f - r) return true;
            }
            // The flights of steps, a step's room past their foot and their top (a bush once grew at the foot of the home's
            // terrace steps and shut the porch's benches off), and the way before the greenhouse's door.
            for (int i = 0; i < ValeStepList.Count; i++)
            {
                ValeStep(i, out Vector3 foot, out Vector3 top, out Vector3 down, out float width, out _);
                Vector2 head = new Vector2(top.x, top.z), dir = new Vector2(down.x, down.z).normalized, rel2 = p - head;
                float along = Vector2.Dot(rel2, dir), side = Mathf.Abs(Vector2.Dot(rel2, new Vector2(dir.y, -dir.x)));
                if (along > -2f - r && along < Vector2.Distance(new Vector2(foot.x, foot.z), head) + 2.2f + r && side < width * .5f + .9f + r) return true;
            }
            if (valeGlassAt != Vector2.zero && Vector2.Distance(p, valeGlassAt + new Vector2(0f, -3f)) < 2f + r) return true;
            ValeHouse mill = ValeHouses[3];
            Vector2 door = mill.Local(mill.doorX, -mill.d * .5f - 1.3f);
            ValeBridgeEnds(2, out Vector2 a, out Vector2 b);
            Vector2 end = Vector2.Distance(a, door) < Vector2.Distance(b, door) ? a : b;
            Vector2 way = end - door;
            float t = Mathf.Clamp01(Vector2.Dot(p - door, way) / Mathf.Max(way.sqrMagnitude, .01f));
            return Vector2.Distance(p, door + way * t) < 1.3f + r;
        }

        /// <summary>Where a lane runs under a house (Manas, 2026-10-02, a picture: "why is there a house on the path?"): every
        /// half metre of every lane, its flagstones' edge within a house's walls, but at the house's own door.</summary>
        static string ValeLanesUnderHouses()
        {
            var found = new List<string>();
            for (int i = 0; i < ValeLanes.Count; i++)
            {
                var (line, half) = ValeLanes[i];
                for (int k = 0; k + 1 < line.Count; k++)
                {
                    float length = Vector2.Distance(line[k], line[k + 1]);
                    for (float t = 0f; t < length; t += .5f)
                    {
                        Vector2 p = Vector2.Lerp(line[k], line[k + 1], t / length);
                        ValeHouse under = System.Array.Find(ValeHouses, h =>
                        {
                            Vector3 rel = Quaternion.Euler(0f, -h.yaw, 0f) * new Vector3(p.x - h.At.x, 0f, p.y - h.At.y);
                            return Mathf.Abs(rel.x) < h.w * .5f + half && Mathf.Abs(rel.z) < h.d * .5f + half && Vector2.Distance(p, h.Local(h.doorX, -h.d * .5f)) > 2.4f;
                        });
                        if (under != null) { found.Add("lane " + i + " under the " + under.id + " at " + ToPlan(p.x, p.y).ToString("F1")); k = line.Count; break; }
                    }
                }
            }
            return found.Count == 0 ? "Lanes: none under a house" : "LANES UNDER HOUSES: " + string.Join("; ", found);
        }

        static string BuildValeQuarter(Transform root, List<Bounds> keep)
        {
            Transform group = Node("The green's quarter", Vector3.zero, root);
            var props = new ValeProps(AssetDatabase.LoadAssetAtPath<FurnitureCatalog>(FurnitureCatalogPath), group);
            Vector2 green = ValeGreenAt;
            float Facing(Vector2 way) => Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg;
            Vector2 P(float u, float v) => VW(u, v);
            // ---- The green: benches round the oak (their seats outward), lanterns round the lane, the notice board where the
            // lane comes in, the flower seller's cart.
            ValeTake(green, new Vector2(1.6f, 1.6f));
            foreach (float a in new[]{ 210f, 330f, 90f })
            {
                Vector2 dir = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad));
                Vector2 at = P(ValeGreenU + dir.x * 2.9f, ValeGreenV + dir.y * 2.9f);
                props.Furnishing("Green", "long_bench", at, Facing(at - green));
            }
            foreach (float a in new[]{ 45f, 135f, 225f, 315f })
            {
                Vector2 at = P(ValeGreenU + Mathf.Cos(a * Mathf.Deg2Rad) * (ValeGreenRing + 1.6f), ValeGreenV + Mathf.Sin(a * Mathf.Deg2Rad) * (ValeGreenRing + 1.6f));
                VillageLantern(Flat3(ValeClearSpot("a green lantern", at, new Vector2(.5f, .5f))), group);
            }
            foreach (Vector2 at in new[]{ P(22f, -2.6f), P(46.4f, -16.2f), P(48.6f, 6.6f), P(61.2f, 1.6f), P(57.6f, -14.6f), P(33.2f, -27.6f) })
                VillageLantern(Flat3(ValeClearSpot("a quarter lantern", at, new Vector2(.5f, .5f))), group);
            props.Furnishing("Green", "notice_board", P(33.2f, -.2f), 135f);
            props.Furnishing("Green", "flower_cart", P(36f, -7.8f), Facing(green - P(36f, -7.8f)));
            // ---- What stands outside each house (in its own frame: front to -z).
            ValeHouse inn = ValeHouseCalled("Inn"), store = ValeHouseCalled("Store"), smithy = ValeHouseCalled("Smithy"), bakery = ValeHouseCalled("Bakery"),
                cottage = ValeHouseCalled("Flower cottage"), lane = ValeHouseCalled("Lane house");
            void Out(string cluster, string id, ValeHouse h, float x, float z, float turn = 180f) => props.Furnishing(cluster, id, h.Local(x, z), h.yaw + turn);
            void Kit(string cluster, string kit, ValeHouse h, float x, float z, float turn, bool solid = true)
            {
                string look = KitPropLook(kit, out Mesh mesh);
                props.Put(cluster + " " + kit, look, mesh, h.Local(x, z), h.yaw + turn, solid);
            }
            // The inn: its woodpile at the east end, barrels by the door, a bench out front.
            Out("Inn", "woodpile", inn, inn.w * .5f + .8f, .4f, 90f);
            Out("Inn", "rain_barrel", inn, -inn.w * .5f - .5f, -inn.d * .5f + .6f);
            Kit("Inn", "Barrel", inn, -inn.w * .5f - .55f, -inn.d * .5f + 1.5f, 0f);
            Out("Inn", "long_bench", inn, -3f, -inn.d * .5f - .75f);
            // The shop: crates and a basket by its door.
            Out("Store", "delivery_crate", store, -2f, -store.d * .5f - .7f);
            Out("Store", "harvest_basket", store, 2.2f, -store.d * .5f - .6f);
            Kit("Store", "Barrel_Apples", store, store.w * .5f + .5f, -store.d * .5f + .6f, 0f);
            // The smithy: its anvil on a log and its forge before the door, a whetstone and a rack of tools by the wall.
            Kit("Smithy", "Anvil_Log", smithy, -1.6f, -smithy.d * .5f - 1.3f, 0f);
            Out("Smithy", "small_forge", smithy, 1.8f, -smithy.d * .5f - 1f);
            Kit("Smithy", "Whetstone", smithy, 2.7f, -smithy.d * .5f - .3f, 180f);
            Kit("Smithy", "WeaponStand", smithy, -2.6f, -smithy.d * .5f - .35f, 180f);
            Kit("Smithy", "Barrel", smithy, -smithy.w * .5f - .5f, .6f, 0f);
            // The bakery: its stall by the door, sacks of flour, an oven outside at the west end.
            Out("Bakery", "market_stall", bakery, 2.4f, -bakery.d * .5f - 1.9f);
            Kit("Bakery", "Bag", bakery, -2.6f, -bakery.d * .5f - .5f, 20f);
            Kit("Bakery", "Bag", bakery, -3.2f, -bakery.d * .5f - .4f, -30f);
            Out("Bakery", "bread_oven", bakery, -bakery.w * .5f - 1.1f, .2f, 90f);
            // The flower seller's cottage: planters under its windows, a hanging basket by the door.
            Out("Flower cottage", "planter_box", cottage, -1.8f, -cottage.d * .5f - .55f);
            Out("Flower cottage", "planter_box", cottage, 1.9f, -cottage.d * .5f - .55f);
            Out("Flower cottage", "painted_planter", cottage, -cottage.w * .5f - .6f, -.6f, 90f);
            Out("Flower cottage", "flower_pot", cottage, cottage.w * .5f + .5f, -cottage.d * .5f + .4f);
            // The lane house: the washing line at its east end, a wheelbarrow, a planter by the door.
            Out("Lane house", "clothesline", lane, lane.w * .5f + 1.6f, .2f, 90f);
            Out("Lane house", "wheelbarrow", lane, -lane.w * .5f - .9f, -lane.d * .5f + .5f, 150f);
            Out("Lane house", "planter_box", lane, -1.4f, -lane.d * .5f - .55f);
            // ---- The craftsmen's workshops: each a stall by its door (its counter: VillageBuilder.Market.cs) and its trade about it.
            ValeHouse tailor = ValeHouseCalled("Tailor shop"), apothecary = ValeHouseCalled("Apothecary"), carpentry = ValeHouseCalled("Carpentry"), bowyer = ValeHouseCalled("Bowyer cabin");
            foreach (var (h, x) in ValeWorkshopStalls) Out(h, "market_stall", ValeHouseCalled(h), x, -ValeHouseCalled(h).d * .5f - 1.9f);
            // The tailor's: a bolt of cloth on a banner by the stall, a bag of wool.
            Kit("Tailor shop", "Banner_2_Cloth", tailor, tailor.w * .5f + .4f, -tailor.d * .5f + .3f, 90f);
            Kit("Tailor shop", "Bag", tailor, -tailor.w * .5f - .5f, -tailor.d * .5f + .5f, 20f);
            // The apothecary's: herbs in pots and a bed of them, the cauldron out by the wall.
            Out("Apothecary", "planter_box", apothecary, -2.4f, -apothecary.d * .5f - .55f);
            Out("Apothecary", "flower_pot", apothecary, apothecary.w * .5f + .5f, -apothecary.d * .5f + .4f);
            Kit("Apothecary", "Cauldron", apothecary, -apothecary.w * .5f - .7f, .2f, 0f);
            // The carpentry's lumber yard: the woodpile, a workbench and a crate at the west end.
            Out("Carpentry", "woodpile", carpentry, -carpentry.w * .5f - 1f, .6f, 90f);
            Kit("Carpentry", "Workbench", carpentry, -carpentry.w * .5f - 1.2f, -carpentry.d * .5f + .4f, 90f);
            Kit("Carpentry", "Crate_Wooden", carpentry, carpentry.w * .5f + .55f, -carpentry.d * .5f + .5f, 10f);
            // The bowyer's: bows on a stand by the door, a barrel of arrows, and the range before the cabin: two straw men to
            // shoot at (and to try a weapon on: TrainingDummy, VillageBuilder.Market.cs).
            Kit("Bowyer cabin", "WeaponStand", bowyer, -bowyer.w * .5f - .4f, -bowyer.d * .5f + .5f, 90f);
            Kit("Bowyer cabin", "Barrel", bowyer, bowyer.w * .5f + .5f, -bowyer.d * .5f + .5f, 0f);
            props.Finish();
            keep.AddRange(props.footprints);
            return "The green's quarter: a green with benches round its oak, the inn, the shop, the smithy, the bakery, the flower cottage and the lane house, " + props.count + " props outside them, 10 lanterns; the tailor's, the apothecary, the carpentry and the bowyer's cabin with their stalls";
        }
    }
}
