using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static CozyQuest.Editor.Sculpt;

namespace CozyQuest.Editor
{
    // ---- The wide lands' abandoned houses (Manas, 2026-10-05: "abandoned houses"): twelve about the land, from
    // World/Wide lands.json — kit houses that have lost their roofs, their doors and the walls on the camera's side (so the
    // camera looks into their overturned rooms), weathered grey, grown over with vines and grass, rubble and broken crates
    // round them. Each is put away while the wanderer is far (FarPlace).
    public static partial class VillageBuilder
    {
        static readonly Dictionary<Material, Material> ruinLooks = new Dictionary<Material, Material>();
        /// <summary>A darker, mossier copy of a material (saved beside the others), for what has stood empty for years.</summary>
        static Material RuinLook(Material m)
        {
            if (!m) return m;
            if (ruinLooks.TryGetValue(m, out Material w) && w) return w;
            string path = Root + "/Materials/Weathered " + m.name.Replace("/", " ") + ".mat";
            w = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!w) { w = new Material(m); AssetDatabase.CreateAsset(w, path); }
            else w.CopyPropertiesFromMaterial(m);
            if (w.HasProperty("_BaseColor"))
            {
                Color c = m.GetColor("_BaseColor");
                w.SetColor("_BaseColor", new Color(c.r * .66f, c.g * .7f, c.b * .62f, c.a));
            }
            EditorUtility.SetDirty(w);
            ruinLooks[m] = w;
            return w;
        }
        /// <summary>A ruin's remains: the walls that faced the camera broken off low, timbers of the fallen roof leaning in,
        /// rubble and weeds on its floor.</summary>
        static void RuinRemains(ValeHouse h, Vector3 at, Transform parent, System.Random rng, int n)
        {
            Transform node = Node("Remains", Vector3.zero, parent); node.position = at; node.rotation = Quaternion.Euler(0f, h.yaw, 0f);
            var s = Crafted(9990 + n);
            float Rn(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            Color stone = Mix(ArtPalette.StoneCool, ArtPalette.StoneDark, .6f), moss = ArtPalette.StoneMoss, plaster = Mix(ArtPalette.StoneWarm, ArtPalette.StoneDark, .55f);
            Vector3 toCamera = Quaternion.Euler(0f, -h.yaw, 0f) * Vector3.ProjectOnPlane(DioramaOffset, Vector3.up).normalized;
            float hw = h.w * .5f, hd = h.d * .5f;
            // Each side whose outside faces the camera: stubs along it.
            foreach (var (outward, from, to) in new[]{ (Vector3.back, new Vector3(-hw, 0f, -hd), new Vector3(hw, 0f, -hd)), (Vector3.forward, new Vector3(-hw, 0f, hd), new Vector3(hw, 0f, hd)),
                (Vector3.left, new Vector3(-hw, 0f, -hd), new Vector3(-hw, 0f, hd)), (Vector3.right, new Vector3(hw, 0f, -hd), new Vector3(hw, 0f, hd)) })
            {
                if (Vector3.Dot(outward, toCamera) <= .25f) continue;
                float length = Vector3.Distance(from, to);
                // Uneven lumps of masonry overlapping along the line, higher toward the corners, with a gap or two.
                for (float t = 0f; t < length - .05f; t += Rn(.32f, .5f))
                {
                    Vector3 along = Vector3.Lerp(from, to, Mathf.Clamp01((t + .25f) / length));
                    if (Mathf.Abs(along.x - h.doorX) < .7f && outward == Vector3.back || rng.NextDouble() < .12) continue;
                    float corner = 1f - Mathf.Min(t, length - t) / (length * .5f);
                    float tall = h.plinth + Rn(.15f, .55f) + corner * Rn(.3f, 1.1f);
                    Vector3 c = along + Vector3.up * tall * .5f - outward * .12f;
                    bool alongX = Vector3.Dot(to - from, Vector3.right) != 0f;
                    float wide = Rn(.5f, .72f);
                    s.Block(c, new Vector3(alongX ? wide : .3f, tall, alongX ? .3f : wide), Quaternion.Euler(Rn(-4f, 4f), Rn(-6f, 6f), Rn(-4f, 4f)),
                        Mix(rng.NextDouble() < .7 ? stone : plaster, moss, Rn(.1f, .45f)));
                }
            }
            // The roof's timbers fallen in: leaning from the wall tops to the floor, one across.
            Color timber = Mix(ArtPalette.Weathered, ArtPalette.OakDark, .4f);
            for (int k = 0; k < 4; k++)
            {
                Vector3 top = new Vector3(Rn(-hw + .4f, hw - .4f), h.plinth + KitStorey - .2f, k % 2 == 0 ? hd - .2f : -hd + .2f);
                Vector3 foot = new Vector3(top.x + Rn(-1.2f, 1.2f), h.plinth + .1f, Rn(-hd * .5f, hd * .5f));
                Timber(s, foot, top, Rn(.14f, .2f), Shade(timber, Rn(.85f, 1.05f)));
            }
            Timber(s, new Vector3(-hw + .3f, h.plinth + .12f, Rn(-hd * .4f, hd * .4f)), new Vector3(hw - .5f, h.plinth + .2f, Rn(-hd * .4f, hd * .4f)), .2f, timber);
            MeshObject("Broken walls and fallen timbers", SaveMesh("Wide lands ruin remains " + n, s.Build("Wide lands ruin remains " + n)), Vector3.zero, Vector3.one, CraftMat, node);
            // Rubble and weeds on the floor.
            for (int k = 0; k < 5; k++)
                LandsBoulder(node, node.TransformPoint(new Vector3(Rn(-hw + .6f, hw - .6f), h.plinth - .05f, Rn(-hd + .6f, hd - .6f))), Rn(.25f, .45f), Rn(0f, 360f), k);
            var weeds = new List<(string model, float scale, Vector3 at, float yaw, float tilt)>();
            for (int k = 0; k < 14; k++)
            {
                var kind = k % 4 == 0 ? ("Fern_1", .24f) : KitGrassKinds[k % KitGrassKinds.Length];
                weeds.Add((kind.Item1, kind.Item2 * Rn(.9f, 1.3f), node.TransformPoint(new Vector3(Rn(-hw + .3f, hw - .3f), h.plinth + .02f, Rn(-hd + .3f, hd - .3f))), Rn(0f, 360f), 0f));
            }
            KitScatter("Ruin weeds " + n, weeds, parent);
        }
        static string BuildLandsRuins(Transform root, WideLandsPlaces places)
        {
            Transform group = Node("Abandoned houses", Vector3.zero, root);
            Material glow = ShaderMaterial("Window glow", "CozyQuest/Window glow"), puff = ShaderMaterial("Smoke puff", "CozyQuest/Smoke puff");
            var keep = new List<Bounds>();
            int vertices = 0, n = 0;
            foreach (WideLandsPlaces.Ruin ruin in places.ruins)
            {
                var rng = new System.Random(ruin.id.GetHashCode() & 0x7FFFFFFF);
                Vector2 at = new Vector2(ruin.x, ruin.z);
                Transform node = Node("Abandoned house " + (n + 1) + " (" + ruin.id + ")", new Vector3(at.x, WideLands.Height(at.x, at.y), at.y), group);
                Transform parts = Node("Ruin", Vector3.zero, node); parts.position = Vector3.zero;
                bool big = rng.NextDouble() < .5;
                Vector2 plan = ToPlan(at.x, at.y);
                var h = new ValeHouse
                {
                    id = "Ruin " + ruin.id, u = plan.x, v = plan.y, yaw = Mathf.Round(ruin.yaw / 15f) * 15f - 45f, w = big ? 8f : 6f, d = big ? 6f : 4f, storey = KitStorey, storeys = 1,
                    plinth = .25f, dormers = 0, doorX = 0f, chimneyX = 1.4f, seed = 9900 + n * 13, roof = ValeRoof.Shingle, stoneGround = rng.NextDouble() < .6,
                    plaster = Hex("C8BEA8"), timber = Mix(ArtPalette.Weathered, ArtPalette.Timber, .5f), vines = true, ruin = true, awning = false, porch = false,
                };
                float floor = float.MinValue;
                foreach (Vector2 corner in new[]{ h.Local(-h.w * .5f, -h.d * .5f), h.Local(h.w * .5f, -h.d * .5f), h.Local(-h.w * .5f, h.d * .5f), h.Local(h.w * .5f, h.d * .5f), at })
                    floor = Mathf.Max(floor, WideLands.Height(corner.x, corner.y));
                GameObject shell = BuildKitHouse(h, new Vector3(at.x, floor, at.y), parts, glow, puff, parts, keep, ref vertices);
                // Weathered: every kit material a darker, mossier grey of itself.
                foreach (Renderer r in shell.GetComponentsInChildren<Renderer>(true))
                {
                    var mats = r.sharedMaterials;
                    for (int k = 0; k < mats.Length; k++) mats[k] = RuinLook(mats[k]);
                    r.sharedMaterials = mats;
                }
                // What is left of the walls on the camera's side (stubs of stone and plaster, broken off at uneven heights),
                // the roof's timbers fallen in, rubble and weeds on the floor.
                RuinRemains(h, new Vector3(at.x, floor, at.y), parts, rng, n);
                // Fallen stone and timbers about it, a broken crate, a cracked pot.
                for (int k = 0; k < 6; k++)
                {
                    float a = (float)rng.NextDouble() * Mathf.PI * 2f, r = h.w * .5f + .4f + (float)rng.NextDouble() * 2.2f;
                    Vector2 p = at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                    if (k < 3) LandsBoulder(parts, new Vector3(p.x, WideLands.Height(p.x, p.y) - .15f, p.y), .5f + (float)rng.NextDouble() * .5f, (float)rng.NextDouble() * 360f, k);
                    else LandsProp(k == 3 ? "Vase_Rubble_Medium" : "Crate_Wooden", parts, p, (float)rng.NextDouble() * 360f, k != 3).transform.rotation *= Quaternion.Euler((float)rng.NextDouble() * 20f - 10f, 0f, (float)rng.NextDouble() * 24f - 12f);
                }
                var far = node.gameObject.AddComponent<FarPlace>();
                far.parts = new[]{ parts.gameObject }; far.reach = 90f;
                n++;
            }
            return "Abandoned houses: " + n + " (roofless, doorless, grown over; rubble round them; " + vertices + " points)";
        }
    }
}
