using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static CozyQuest.Editor.Sculpt;
using Object = UnityEngine.Object;

namespace CozyQuest.Editor
{
    // The village's props in their crafted forms: trees of four kinds with carved trunks, wildflowers, split-rail fences,
    // signposts, the bench, the boulders, the lanterns, the market stall and the mine's rocky hillside. Each keeps the
    // node, the colliders and the gameplay parts its old primitive version had, so everything that finds them still does.
    public static partial class VillageBuilder
    {
        /// <summary>Draws with the furniture's modelling kit (FBox, FPlank, FLamp, FCask…) into a sculpt, from a frame in
        /// the parent's space. Returns where its lamps glow, in that space.</summary>
        static List<Vector3> Kit(Sculpt s, Matrix4x4 at, int seed, Action draw)
        {
            Sculpt keptFx = fx; System.Random keptFr = fr; Matrix4x4 keptRoot = fRoot; bool unlit = fUnlit, bare = fBare, open = fOpen;
            var keptGlows = new List<Vector3>(fGlows);
            fx = s; fr = new System.Random(seed); fRoot = at; fUnlit = fBare = fOpen = false; fGlows.Clear();
            try { draw(); return new List<Vector3>(fGlows); }
            finally { fx = keptFx; fr = keptFr; fRoot = keptRoot; fUnlit = unlit; fBare = bare; fOpen = open; fGlows.Clear(); fGlows.AddRange(keptGlows); s.place = Matrix4x4.identity; }
        }
        static readonly Dictionary<string, Mesh> propMeshes = new Dictionary<string, Mesh>();
        // Shared meshes are made once a run and saved once.
        static Mesh PropMesh(string name, Func<Mesh> make)
        {
            if (propMeshes.TryGetValue(name, out Mesh mesh) && mesh) return mesh;
            return propMeshes[name] = SaveMesh(name, make());
        }
        static int Spot(Vector3 at) => Mathf.Abs(Mathf.RoundToInt(at.x * 13f + at.z * 29f));
        static Light Glow(string name, Vector3 at, Transform p, float range, float intensity)
        {
            var go = new GameObject(name, typeof(Light)); go.transform.SetParent(p, false); go.transform.localPosition = at;
            var light = go.GetComponent<Light>(); light.type = LightType.Point; light.color = ArtPalette.LampGlow; light.range = range; light.intensity = intensity; light.shadows = LightShadows.None;
            return light;
        }

        // ---- Trees: broadleaves in the six crowns, firs, silver birches, and willows by the water.
        enum TreeKind { Broadleaf, Pine, Birch, Willow }
        static bool NearWater(float x, float z) =>
            FromLine(new Vector2(x, z), BrookLine, out float along) < BrookHalf(along) + 2.6f || PondBounds(1f).Contains(new Vector3(x, .5f, z));
        static TreeKind KindOfTree(Vector3 at)
        {
            // Willows lean over the water, though not every tree there is one; the woods mix broadleaves, firs and birches.
            if (NearWater(at.x, at.z) && Spot(at) % 3 != 0) return TreeKind.Willow;
            int pick = Spot(at) % 20;
            return pick < 5 ? TreeKind.Pine : pick < 8 ? TreeKind.Birch : TreeKind.Broadleaf;
        }
        static Mesh[] orchardCrowns;
        static Mesh[] OrchardCrowns()
        {
            if (orchardCrowns != null && Array.TrueForAll(orchardCrowns, m => m)) return orchardCrowns;
            orchardCrowns = new Mesh[6];
            for (int i = 0; i < orchardCrowns.Length; i++) orchardCrowns[i] = SaveMesh("Orchard crown " + i, OrchardCrown(i * 71 + 9, i));
            return orchardCrowns;
        }
        static Mesh CrownOf(TreeKind kind, int index) =>
            kind == TreeKind.Pine ? PineCrown(index % 2) : kind == TreeKind.Birch ? BirchCrown(index % 2) : kind == TreeKind.Willow ? WillowCrown(index % 2) : OrchardCrowns()[index % 6];
        /// <summary>Gives every village tree its kind's crown and trunk, in the materials that thin out between the camera
        /// and the wanderer. The trunk's collider and the crown's node (its sway, its fall, the birds' perches) are kept.</summary>
        static void DressVillageTrees()
        {
            Material foliage = VertexMaterial("Orchard foliage");
            Material bark = VertexMaterial("Orchard bark");
            foreach (Transform node in parent.GetComponentsInChildren<Transform>(true))
            {
                if (node.name != "Tree crown") continue;
                TreeKind kind = KindOfTree(node.position);
                Mesh crown = CrownOf(kind, Mathf.Abs(Mathf.RoundToInt(node.position.x * 11 + node.position.z * 7)));
                foreach (Transform child in node)
                {
                    if (child.name == "Felled trunk") continue;
                    var filter = child.GetComponent<MeshFilter>();
                    if (!filter) continue;
                    filter.sharedMesh = crown; child.GetComponent<Renderer>().sharedMaterial = foliage;
                }
                foreach (Transform sibling in node.parent)
                    if (sibling.name == "Tree trunk" && Vector3.ProjectOnPlane(sibling.position - node.position, Vector3.up).sqrMagnitude < .01f)
                    {
                        var filter = sibling.GetComponent<MeshFilter>();
                        if (filter) { filter.sharedMesh = TrunkMesh(kind); sibling.GetComponent<Renderer>().sharedMaterial = bark; }
                    }
            }
            // With Kenney's Nature Kit in the project, the village's trees (and bushes, grass, flowers and rocks) are its.
            if (NatureReady()) KenneyVillage();
        }
        // In the unit cylinder the old primitive filled (y -1 to 1, radius .5), roots flaring at the foot and the cut
        // heartwood on top, which is what a stump shows once the tree is felled.
        static Mesh TrunkMesh(TreeKind kind) => PropMesh("Tree trunk " + kind, () =>
        {
            var s = Crafted(631);
            float r = kind == TreeKind.Birch ? .34f : kind == TreeKind.Pine ? .42f : kind == TreeKind.Willow ? .56f : .5f;
            Color bark = kind == TreeKind.Pine ? Mix(ArtPalette.Bark, ArtPalette.ClayAged, .3f) : kind == TreeKind.Willow ? Mix(ArtPalette.Bark, ArtPalette.StoneDark, .35f) : ArtPalette.Bark;
            Color heart = Hex("D4AE78"), ring = Hex("B48A58");
            const int rows = 16;
            var profile = new Vector2[rows + 2];
            for (int i = 0; i < rows; i++)
            {
                float t = i / (rows - 1f), y = -1f + t * 1.97f;
                float flare = 1f + .55f * Mathf.Pow(1f - Mathf.Clamp01(t / .16f), 2f);
                profile[i] = V(r * flare * Mathf.Lerp(1f, .8f, t), y);
            }
            profile[rows] = V(r * .5f, 1f); profile[rows + 1] = V(0f, 1.002f);
            s.Lathe(profile, 11, (t, a) => t > .95f ? (t > .98f ? heart : ring)
                : kind == TreeKind.Birch ? BirchBarkAt(t, a) : Mix(bark, ArtPalette.BarkLight, .45f + .45f * Mathf.Sin(a * 5f + t * 3f)), .07f, 11);
            return s.Build("Tree trunk " + kind);
        });
        static Color BirchBarkAt(float t, float a)
        {
            float band = Mathf.Repeat(t * 6.3f + Mathf.Sin(a * 2f) * .12f, 1f);
            if (t < .1f) return Mix(ArtPalette.BirchMark, ArtPalette.BirchBark, .45f + t * 4f);
            return band < .16f && Mathf.Sin(a * 3f + t * 17f) > -.3f ? ArtPalette.BirchMark : ArtPalette.BirchBark;
        }
        // In the crown's space: the trunk stands from 0.1 to 2.1 under it.
        static Mesh PineCrown(int variant) => PropMesh("Pine crown " + variant, () =>
        {
            var s = Crafted(813); var rng = new System.Random(4201 + variant * 31);
            Color deep = variant == 1 ? Shade(ArtPalette.NeedleDeep, .86f) : ArtPalette.NeedleDeep, light = variant == 1 ? Mix(ArtPalette.NeedleLight, ArtPalette.NeedleDeep, .25f) : ArtPalette.NeedleLight;
            float tall = variant == 1 ? 1.15f : 1f;
            s.Lathe(new[]{ V(.16f, 1.5f), V(.1f, 5.2f * tall), V(0f, 5.6f * tall) }, 7, (t, a) => Mix(ArtPalette.Bark, ArtPalette.ClayAged, .3f));
            const int tiers = 6;
            for (int k = 0; k < tiers; k++)
            {
                float t = k / (float)(tiers - 1), y = (1.25f + t * 3.9f) * tall, r = Mathf.Lerp(1.8f, .45f, t) * Range(rng, .92f, 1.06f), droop = Mathf.Lerp(.34f, .12f, t);
                s.Lathe(new[]{ V(0f, y + .1f), V(r * .45f, y - .08f), V(r, y - droop), V(r * .9f, y - droop + .12f), V(r * .58f, y + .48f), V(r * .24f, y + .95f * tall), V(0f, y + 1.25f * tall) }, 12,
                    (q, a) => Mix(Shade(deep, q < .35f ? .78f : 1f), light, Mathf.Clamp01(q * .75f + .12f * Mathf.Sin(a * 5f + k))), .16f, rng.Next());
            }
            return s.Build("Pine crown " + variant);
        });
        static Mesh BirchCrown(int variant) => PropMesh("Birch crown " + variant, () =>
        {
            var s = Crafted(918); var rng = new System.Random(5303 + variant * 17);
            // The second birch is turning gold.
            Color leaf = variant == 1 ? Mix(ArtPalette.BirchLeaf, ArtPalette.Crowns[5][1], .6f) : ArtPalette.BirchLeaf;
            Color tip = variant == 1 ? ArtPalette.Crowns[5][2] : ArtPalette.BirchLeafLight, shade = Shade(leaf, .72f);
            // The white stem carries on up through the crown and forks into thin branches.
            s.Tube(new[]{ new Vector3(0f, 1.9f, 0f), new Vector3(.06f, 3.2f, .03f), new Vector3(-.04f, 4.6f, .05f), new Vector3(.02f, 5.3f, 0f) }, t => Mathf.Lerp(.085f, .025f, t), 7, t => BirchBarkAt(.3f + t * .7f, t * 9f));
            var tips = new List<Vector3>();
            for (int i = 0; i < 6; i++)
            {
                float angle = i * 2.4f + Range(rng, -.3f, .3f), h = Range(rng, 2.5f, 4.4f), reach = Range(rng, .55f, 1.05f);
                Vector3 from = new Vector3(0f, h, 0f), to = new Vector3(Mathf.Cos(angle) * reach, h + Range(rng, .35f, .8f), Mathf.Sin(angle) * reach);
                s.Tube(new[]{ from, Vector3.Lerp(from, to, .5f) + Vector3.up * .1f, to }, t => Mathf.Lerp(.035f, .012f, t), 5, t => ArtPalette.BirchBark, false);
                tips.Add(to);
            }
            tips.Add(new Vector3(0f, 5.1f, 0f));
            // Loose clumps round the branch tips and small ones scattered through, so light shows between them.
            foreach (Vector3 at in tips)
                s.Blob(at, new Vector3(Range(rng, .45f, .62f), Range(rng, .4f, .55f), Range(rng, .45f, .62f)), 10, 6, rng, d => Mix(shade, Mix(leaf, tip, Mathf.Clamp01(d.y)), Mathf.Clamp01(d.y * .6f + .55f)), .14f);
            for (int i = 0; i < 30; i++)
            {
                Vector3 near = tips[rng.Next(tips.Count)];
                var dir = new Vector3(Range(rng, -1f, 1f), Range(rng, -.4f, 1f), Range(rng, -1f, 1f)).normalized;
                s.Blob(near + dir * Range(rng, .45f, .75f), Vector3.one * Range(rng, .14f, .24f), 7, 4, rng, d => Mix(leaf, tip, Mathf.Clamp01(d.y * .7f + .4f)), .18f);
            }
            return s.Build("Birch crown " + variant);
        });
        static Mesh WillowCrown(int variant) => PropMesh("Willow crown " + variant, () =>
        {
            var s = Crafted(1114); var rng = new System.Random(6607 + variant * 23);
            Color deep = variant == 1 ? Mix(ArtPalette.WillowDeep, ArtPalette.Crowns[2][0], .4f) : ArtPalette.WillowDeep, light = ArtPalette.WillowLight, shade = Shade(deep, .78f);
            Color bark = Mix(ArtPalette.Bark, ArtPalette.StoneDark, .35f);
            // A short trunk forks into three limbs under a broad, low dome...
            foreach (float angle in new[]{ .4f, 2.5f, 4.4f })
            {
                var to = new Vector3(Mathf.Cos(angle) * .8f, 3.1f, Mathf.Sin(angle) * .8f);
                s.Tube(new[]{ new Vector3(0f, 1.8f, 0f), new Vector3(to.x * .4f, 2.5f, to.z * .4f), to }, t => Mathf.Lerp(.16f, .07f, t), 6, t => bark, false);
            }
            // A rounded head of a few lobes...
            for (int i = 0; i < 6; i++)
            {
                float angle = i * 2.4f, reach = i == 0 ? 0f : Range(rng, .5f, .95f);
                var c = new Vector3(Mathf.Cos(angle) * reach, 3.7f + Range(rng, -.2f, .3f) + (i == 0 ? .45f : 0f), Mathf.Sin(angle) * reach);
                s.Blob(c, new Vector3(Range(rng, .85f, 1.05f), Range(rng, .7f, .9f), Range(rng, .85f, 1.05f)), 11, 7, rng,
                    d => d.y > .2f ? Mix(deep, light, (d.y - .2f) * 1.1f) : Mix(shade, deep, d.y + .8f), .12f);
            }
            // ...ringed by drooping lobes that hang down its sides, so its outline weeps...
            const int drapes = 11;
            for (int i = 0; i < drapes; i++)
            {
                float angle = i * Mathf.PI * 2f / drapes + Range(rng, -.15f, .15f), reach = Range(rng, 1.25f, 1.55f);
                var c = new Vector3(Mathf.Cos(angle) * reach, Range(rng, 2.55f, 3.05f), Mathf.Sin(angle) * reach);
                s.Blob(c, new Vector3(Range(rng, .5f, .66f), Range(rng, .95f, 1.25f), Range(rng, .5f, .66f)), 9, 7, rng,
                    d => d.y > 0f ? Mix(deep, light, d.y * .7f) : Mix(shade, deep, d.y + 1f), .14f);
            }
            // ...and long, soft curtains of leaves fall from under them almost to the ground.
            const int strands = 90;
            for (int i = 0; i < strands; i++)
            {
                float angle = i * Mathf.PI * 2f / strands + Range(rng, -.04f, .04f), reach = Range(rng, 1.35f, 1.85f), top = Range(rng, 2.2f, 2.8f), drop = Range(rng, .9f, 1.8f);
                var outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Vector3 a = outward * reach + Vector3.up * top, b = outward * (reach + .1f) + Vector3.up * (top - drop * .5f), c = outward * (reach + .05f) + Vector3.up * (top - drop);
                Color tipColor = Mix(light, ArtPalette.GrassSun, Range(rng, 0f, .25f));
                s.Leaf(Curve(a, b, c, 6), outward, t => Mathf.Lerp(.12f, .05f, t), .35f, (t, e) => Mix(Mix(deep, light, .3f + t * .5f), tipColor, t * t));
            }
            return s.Build("Willow crown " + variant);
        });
        // New trees beside the brook, the spring and the workshop, where the old ones had to make way.
        static void PlantHomesteadTrees(Transform woods)
        {
            Transform p = Node("Homestead trees", Vector3.zero, woods);
            var trunks = new List<Vector3>();
            foreach (Transform node in parent.GetComponentsInChildren<Transform>(true)) if (node.name == "Tree trunk") trunks.Add(node.position);
            foreach (Vector4 t in new[]{ new Vector4(11.2f, 0f, 11.5f, 1.05f), new Vector4(17.5f, 0f, 11.4f, 1.1f), new Vector4(18.9f, 0f, 19.3f, 1f), new Vector4(14f, 0f, 22.7f, .95f),
                new Vector4(-12.6f, 0f, 17.9f, 1.05f), new Vector4(-10.2f, 0f, 19.6f, 1.15f), new Vector4(2.8f, 0f, 19.4f, .9f), new Vector4(10.4f, 0f, 3.6f, .9f) })
            {
                var at = new Vector3(t.x, 0f, t.z);
                if (trunks.Exists(o => Vector2.Distance(new Vector2(o.x, o.z), new Vector2(at.x, at.z)) < 2.4f)) continue;
                if (HomesteadFeature(at.x, at.z, .5f) || InYard(at.x, at.z, .8f) || NearPath(at.x, at.z, .6f) || PondBounds(.4f).Contains(new Vector3(at.x, .5f, at.z))) continue;
                Tree(at, t.w, p, true);
                trunks.Add(at);
            }
        }

        // ---- Wildflowers: a small clump of one kind each, stems, leaves and blooms in one mesh.
        static readonly Color[] FlowerPetals = { ArtPalette.Buttercup, ArtPalette.Lavender, ArtPalette.Daisy, ArtPalette.Campion, ArtPalette.Cornflower };
        static Mesh FlowerMesh(int variant) => PropMesh("Wildflower cluster " + variant, () =>
        {
            var s = new Sculpt(); var rng = new System.Random(8101 + variant * 13);
            Color petal = FlowerPetals[variant], heart = variant == 2 || variant == 0 ? ArtPalette.FlowerHeart : Mix(petal, ArtPalette.Daisy, .5f);
            for (int i = 0; i < 5; i++)
            {
                float turn = i * 1.26f + Range(rng, -.2f, .2f);
                var dir = new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn));
                s.Leaf(Curve(Vector3.zero, dir * .06f + Vector3.up * .07f, dir * .15f + Vector3.up * .04f, 4), Vector3.up, t => .026f * Arch(t, .7f), .3f, (t, e) => Mix(ArtPalette.Stem, ArtPalette.StemLeaf, t));
            }
            int stems = 3 + rng.Next(3);
            for (int i = 0; i < stems; i++)
            {
                var foot = new Vector3(Range(rng, -.07f, .07f), 0f, Range(rng, -.07f, .07f));
                Vector3 top = foot + new Vector3(Range(rng, -.08f, .08f), Range(rng, .24f, .42f), Range(rng, -.08f, .08f));
                s.Tube(Curve(foot, (foot + top) * .5f + new Vector3(Range(rng, -.02f, .02f), 0f, Range(rng, -.02f, .02f)), top, 4), t => .01f * (1f - t * .4f), 4, t => ArtPalette.Stem, false);
                if (variant == 1)
                {
                    // Lavender: a spike of small buds.
                    for (int k = 0; k < 7; k++) s.Blob(top + Vector3.down * k * .024f, Vector3.one * (.022f - k * .0012f), 5, 3, rng, d => Shade(petal, 1.05f - k * .04f), .1f);
                    continue;
                }
                float size = variant == 2 ? .075f : .058f;
                int count = variant == 4 ? 8 : variant == 3 ? 5 : 6;
                float spin = Range(rng, 0f, 6.28f);
                for (int k = 0; k < count; k++)
                {
                    float angle = spin + k * Mathf.PI * 2f / count;
                    var dir = new Vector3(Mathf.Cos(angle), .22f, Mathf.Sin(angle));
                    s.Leaf(new[]{ top, top + dir * size * .5f, top + dir * size }, Vector3.up, t => size * .34f * Arch(t, .6f), .2f, (t, e) => Mix(Shade(petal, .92f), petal, t));
                }
                s.Blob(top + Vector3.up * .008f, Vector3.one * .018f, 6, 3, rng, d => heart, 0f);
            }
            return SoftNormals(s.Build("Wildflower cluster " + variant), .6f);
        });
        static void DressWildflower(Transform stalk, int variant)
        {
            var stale = new List<GameObject>();
            foreach (Transform child in stalk) stale.Add(child.gameObject);
            foreach (GameObject go in stale) Object.DestroyImmediate(go);
            var bloom = NoShadow(MeshObject("Wildflower cluster " + variant, FlowerMesh(variant), Vector3.zero, Vector3.one, FoliageMat, stalk));
            bloom.transform.localRotation = Quaternion.Euler(0f, Spot(stalk.position) * 37 % 360, 0f);
        }
        /// <summary>The old stem-and-ball flowers under a group, redrawn as clumps; their nodes and sway are kept.</summary>
        static void ResculptWildflowers(Transform group)
        {
            foreach (Transform node in group.GetComponentsInChildren<Transform>(true))
            {
                if (!node || node.name != "Wildflower") continue;
                int variant = -1;
                foreach (Transform child in node)
                    if (child.name.StartsWith("Wildflower cluster ")) int.TryParse(child.name.Substring("Wildflower cluster ".Length), out variant);
                if (variant < 0)
                {
                    bool lavender = false;
                    foreach (Renderer r in node.GetComponentsInChildren<Renderer>(true)) if (r.sharedMaterial && r.sharedMaterial.name == "Lavender") lavender = true;
                    variant = FlowerVariant(node.position, lavender);
                }
                DressWildflower(node, variant);
            }
        }
        static int FlowerVariant(Vector3 at, bool lavender) => lavender ? (Spot(at) % 3 == 0 ? 4 : 1) : new[]{ 0, 2, 3, 0 }[Spot(at) % 4];

        // ---- A split-rail fence: weathered posts with rounded tops, two rails between each pair. The colliders are the
        // old posts' and rails' boxes, so the garden fence still stops the wanderer where it did.
        static void SplitRailFence(Vector3 a, Vector3 b, Transform p)
        {
            int count = Mathf.CeilToInt(Vector3.Distance(a, b) / 1.8f); Vector3 step = (b - a) / count;
            var s = Crafted(1989); var rng = new System.Random(Mathf.RoundToInt(a.x * 31f + a.z * 17f + b.x * 7f + b.z * 3f));
            Color post = Mix(ArtPalette.Weathered, ArtPalette.Oak, .45f).Gloss(.06f), rail = Mix(ArtPalette.Oak, ArtPalette.Weathered, .25f).Gloss(.08f);
            for (int i = 0; i <= count; i++)
            {
                Vector3 at = a + step * i;
                s.At(Matrix4x4.TRS(at, Quaternion.Euler(Range(rng, -2f, 2f), Range(rng, 0f, 90f), Range(rng, -2f, 2f)), Vector3.one));
                s.Lathe(new[]{ V(.1f, -.05f), V(.095f, .9f), V(.09f, 1.08f), V(.06f, 1.16f), V(0f, 1.19f) }, 7, (t, q) => t > .8f ? Shade(post, 1.1f) : Shade(post, .92f + .1f * Mathf.Sin(q * 3f)), .1f, rng.Next());
                var node = Node("Fence post", at + Vector3.up * .57f, p); node.gameObject.AddComponent<BoxCollider>().size = new Vector3(.18f, 1.14f, .18f);
            }
            s.At(Matrix4x4.identity);
            for (int i = 0; i < count; i++)
                foreach (float y in new[]{ .4f, .85f })
                {
                    Vector3 from = a + step * i + Vector3.up * y, to = a + step * (i + 1) + Vector3.up * (y + Range(rng, -.03f, .03f));
                    Vector3 sag = (from + to) * .5f + Vector3.down * Range(rng, .01f, .035f);
                    Color c = Shade(rail, Range(rng, .9f, 1.06f));
                    s.Tube(Curve(from, sag, to, 5), t => .052f, 6, t => c);
                    var node = Node("Fence rail", (from + to) * .5f, p); node.localRotation = Quaternion.LookRotation(step);
                    node.gameObject.AddComponent<BoxCollider>().size = new Vector3(.13f, .14f, step.magnitude);
                }
            string name = "Split-rail fence " + Mathf.RoundToInt(a.x) + "," + Mathf.RoundToInt(a.z) + " to " + Mathf.RoundToInt(b.x) + "," + Mathf.RoundToInt(b.z);
            var go = MeshObject("Split-rail fence", SaveMesh(name, s.Build(name)), Vector3.zero, Vector3.one, CraftMat, p);
            go.name = "Split-rail fence";
        }

        // ---- A signpost: a stout post and a carved board; the name stays a TextMesh on its face.
        static void Signpost(Vector3 pos, string title, Transform p)
        {
            var s = Crafted(2185);
            Kit(s, Matrix4x4.Translate(pos), title.Length * 7, () =>
            {
                FPlank(new Vector3(0f, .78f, .08f), new Vector3(.17f, 1.56f, .17f), FP.OakDark);
                FBox(new Vector3(0f, 1.5f, 0f), new Vector3(1.9f, .62f, .1f), FP.Oak, 0f, 5f);
                foreach (float y in new[]{ 1.2f, 1.8f }) FPlank(new Vector3(0f, y, .01f), new Vector3(1.98f, .06f, .12f), FP.OakDark);
                FBox(new Vector3(0f, 1.9f, .06f), new Vector3(.22f, .08f, .22f), FP.OakDark, 0f, 3f);
            });
            MeshObject(title + " sign", SaveMesh(title + " sign", s.Build(title + " sign")), Vector3.zero, Vector3.one, CraftMat, p);
            var post = Node("Signpost", pos + Vector3.up * .7f, p); post.gameObject.AddComponent<BoxCollider>().size = new Vector3(.18f, 1.4f, .18f);
            var go = new GameObject(title); go.transform.SetParent(p); go.transform.position = pos + new Vector3(0, 1.5f, -.062f); go.transform.rotation = Quaternion.identity;
            var text = go.AddComponent<TextMesh>(); text.text = title; text.fontSize = 48; text.characterSize = .05f; text.anchor = TextAnchor.MiddleCenter; text.color = ColorHex("FFF0CE");
        }

        // ---- The green's bench, boulders and lanterns.
        static void VillageBench(Vector3 at, Transform p)
        {
            var s = Crafted(2304);
            Kit(s, Matrix4x4.Translate(at), 41, () => FBench(2.4f, .52f, .66f, FP.Oak, true));
            MeshObject("Village bench", SaveMesh("Village bench", s.Build("Village bench")), Vector3.zero, Vector3.one, CraftMat, p);
            var seat = Node("Bench seat", at + new Vector3(0f, .6f, 0f), p); seat.gameObject.AddComponent<BoxCollider>().size = new Vector3(2.4f, .18f, .8f);
            var back = Node("Bench back", at + new Vector3(0f, 1.0f, .28f), p); back.gameObject.AddComponent<BoxCollider>().size = new Vector3(2.4f, .5f, .15f);
            foreach (float x in new[]{ -.85f, .85f }) { var leg = Node("Bench leg", at + new Vector3(x, .3f, 0f), p); leg.gameObject.AddComponent<BoxCollider>().size = new Vector3(.2f, .6f, .65f); }
        }
        /// <summary>A rounded, low-poly rock filling a box: two or three lumps, cool grey with warm flecks and moss on top.</summary>
        // lumps: how many rocks fill the box; a cliff is many smaller ones, a boulder two or three.
        static void Boulder(Sculpt s, Vector3 centre, Vector3 size, Quaternion turn, System.Random rng, float moss = .55f, int lumps = 0)
        {
            Color grey = Mix(Mix(ArtPalette.StoneCool, ArtPalette.StoneDark, .3f), ArtPalette.StoneWarm, Range(rng, 0f, .25f)).Gloss(.12f);
            Color dark = Shade(ArtPalette.StoneDark, .85f).Gloss(.08f), light = Mix(grey, ArtPalette.StonePale, .3f), green = ArtPalette.StoneMoss.Gloss(.03f);
            bool cliff = lumps > 3;
            if (lumps <= 0) lumps = 2 + rng.Next(2);
            for (int i = 0; i < lumps; i++)
            {
                Vector3 spread = cliff ? new Vector3(.32f, .34f, .3f) : new Vector3(.22f, .12f, .22f);
                Vector3 off = turn * Vector3.Scale(size, new Vector3(Range(rng, -spread.x, spread.x), Range(rng, -spread.y, spread.y) - (!cliff && i > 0 ? .12f : 0f), Range(rng, -spread.z, spread.z)));
                Vector3 r = Vector3.Scale(size, cliff ? new Vector3(Range(rng, .24f, .36f), Range(rng, .2f, .32f), Range(rng, .26f, .38f))
                    : new Vector3(Range(rng, .38f, .52f), Range(rng, .42f, .55f), Range(rng, .38f, .52f)) * (i == 0 ? 1f : .8f));
                Color tone = Shade(grey, Range(rng, .88f, 1.08f));
                s.At(Matrix4x4.TRS(centre + off, turn * Quaternion.Euler(Range(rng, -12f, 12f), Range(rng, 0f, 360f), Range(rng, -12f, 12f)), Vector3.one));
                s.Blob(Vector3.zero, r, 8, 5, rng, d => d.y > moss ? Mix(light, green, Mathf.InverseLerp(moss, 1f, d.y)) : d.y < -.3f ? dark : Mix(tone, light, Mathf.Clamp01(d.y * .6f + .15f)), .2f);
            }
            s.At(Matrix4x4.identity);
        }
        static void MeadowBoulders(Transform p)
        {
            var rng = new System.Random(7031);
            ParticleSystem chips = parent.Find("Meadow rocks/Rock chips")?.GetComponent<ParticleSystem>();
            for (int i = 0; i < 5; i++)
            {
                var at = new Vector3(10 + i * 1.1f, .32f, -7 + Mathf.Sin(i) * .6f);
                var turn = Quaternion.Euler(10, i * 31, 15);
                var sculpt = Crafted(2507 + i);
                Boulder(sculpt, Vector3.zero, new Vector3(.95f, .8f, .9f), turn, rng);
                var node = Node("Meadow rock", at, p);
                MeshObject("Rock", SaveMesh("Village meadow rock " + (i + 1), sculpt.Build("Village meadow rock")), Vector3.zero, Vector3.one, CraftMat, node);
                var solid = node.gameObject.AddComponent<SphereCollider>(); solid.center = new Vector3(0f, .35f, 0f); solid.radius = .68f;
                var resource = node.gameObject.AddComponent<BreakableRock>(); resource.chips = chips;
                SetWorldId(resource, "rock", at);
            }
        }
        static Mesh lanternMesh;
        static void VillageLantern(Vector3 at, Transform p)
        {
            Transform lantern = Node("Village lantern", at, p);
            if (!lanternMesh)
            {
                var s = Crafted(2619);
                Kit(s, Matrix4x4.identity, 83, () =>
                {
                    FBox(new Vector3(0f, .06f, 0f), new Vector3(.26f, .12f, .26f), FP.Stone, 0f, 3f);
                    FCyl(new Vector3(0f, .1f, 0f), 2.1f, .06f, FP.OakDark, 8, .8f);
                    FBox(new Vector3(.24f, 2.05f, 0f), new Vector3(.5f, .07f, .07f), FP.OakDark, 0f, 5f);
                    FRod(new Vector3(.02f, 1.8f, 0f), new Vector3(.24f, 2.02f, 0f), .02f, FP.IronDark);
                    FLamp(new Vector3(.53f, 1.56f, 0f), .36f, FP.IronDark);
                });
                lanternMesh = SaveMesh("Village lantern", s.Build("Village lantern"));
            }
            NoShadow(MeshObject("Lantern post", lanternMesh, Vector3.zero, Vector3.one, CraftMat, lantern));
            Glow("Lantern glow", new Vector3(.53f, 1.72f, 0f), lantern, 3.6f, .42f);
        }

        // ---- The market stall: posts, a planked counter, a striped awning with a scalloped edge, crates and baskets of
        // the garden's produce, and the order board hanging at the front. The seed rack is added by the crop install.
        static void CraftedMarketStall(Vector3 at, Transform p)
        {
            Transform stall = Node("Village market stall", at, p);
            var s = Crafted(2759); var rng = new System.Random(64);
            Kit(s, Matrix4x4.identity, 64, () =>
            {
                FCloth(new Vector3(0f, .015f, .05f), new Vector3(3.5f, .03f, 2f), FP.Straw, FP.Hay, 9f);
                foreach (float x in new[]{ -1.55f, 1.55f }) foreach (float z in new[]{ -.78f, .78f })
                    FPlank(new Vector3(x, (z < 0 ? 2.72f : 2.95f) * .5f, z), new Vector3(.13f, z < 0 ? 2.72f : 2.95f, .13f), FP.OakDark);
                foreach (float z in new[]{ -.78f, .78f }) FPlank(new Vector3(0f, z < 0 ? 2.68f : 2.9f, z), new Vector3(3.3f, .1f, .1f), FP.Oak);
                FTop(new Vector3(0f, .95f, -.55f), 3.2f, .72f, .06f, FP.Oak, 5);
                for (int i = 0; i < 5; i++) FPlank(new Vector3(-1.24f + i * .62f, .47f, -.88f), new Vector3(.6f, .86f, .04f), i % 2 == 0 ? FP.Pine : FP.Oak);
                for (int i = 0; i < 8; i++)
                    FBox(new Vector3(-1.66f + i * .474f, 2.9f, 0f), new Vector3(.47f, .045f, 2.2f), (i % 2 == 0 ? ArtPalette.Canvas : ArtPalette.CanvasStripe).Gloss(.04f), 0f, 6f, -6f);
                for (int i = 0; i < 12; i++)
                {
                    float x = -1.72f + i * .313f;
                    FBox(new Vector3(x, 2.66f, -1.1f), new Vector3(.3f, .2f, .03f), i % 2 == 0 ? ArtPalette.CanvasStripe.Gloss(.04f) : ArtPalette.Canvas.Gloss(.04f), 0f, 2.4f);
                }
                foreach (float x in new[]{ .55f, .9f, 1.25f }) FBundle(new Vector3(x, 2.62f, -.78f), .22f, x > 1f ? FP.Lilac : FP.Sage);
            });
            Crate(s, Matrix4x4.TRS(new Vector3(-1.18f, 0f, .1f), Quaternion.Euler(0f, 4f, 0f), Vector3.one * 1.15f), Crop.Cabbage, rng);
            Crate(s, Matrix4x4.TRS(new Vector3(0f, 0f, .15f), Quaternion.Euler(0f, -6f, 0f), Vector3.one * 1.15f), Crop.Turnip, rng);
            Crate(s, Matrix4x4.TRS(new Vector3(1.18f, 0f, .1f), Quaternion.Euler(0f, 8f, 0f), Vector3.one * 1.15f), Crop.Beet, rng);
            Basket(s, Matrix4x4.TRS(new Vector3(-.45f, .98f, -.45f), Quaternion.identity, Vector3.one * .85f), Crop.Turnip, rng);
            Basket(s, Matrix4x4.TRS(new Vector3(.62f, .98f, -.42f), Quaternion.identity, Vector3.one * .85f), Crop.Beet, rng);
            MeshObject("Market stall crafted", SaveMesh("Market stall crafted", s.Build("Market stall crafted")), Vector3.zero, Vector3.one, CraftMat, stall);
            // The order board hangs on two cords from the front beam.
            var board = Crafted(2934);
            Kit(board, Matrix4x4.identity, 65, () =>
            {
                FBox(Vector3.zero, new Vector3(.72f, .48f, .04f), Hex("2F3B38", .1f), 0f, 6f);
                foreach (float y in new[]{ -.26f, .26f }) FPlank(new Vector3(0f, y, 0f), new Vector3(.82f, .06f, .06f), FP.Oak);
                foreach (float x in new[]{ -.39f, .39f }) FPlank(new Vector3(x, 0f, 0f), new Vector3(.06f, .56f, .06f), FP.Oak);
                for (int i = 0; i < 4; i++) FBox(new Vector3(Range(fr, -.2f, .05f), .14f - i * .09f, -.025f), new Vector3(Range(fr, .2f, .42f), .018f, .005f), Hex("E8E4D2", .02f), 0f, 6f);
                foreach (float x in new[]{ -.3f, .3f }) FRod(new Vector3(x, .28f, 0f), new Vector3(x, 1.22f, 0f), .008f, FP.Twine);
            });
            var orders = NoShadow(MeshObject("Market order board", SaveMesh("Market order board", board.Build("Market order board")), new Vector3(-1.18f, 1.58f, -.48f), Vector3.one, CraftMat, stall));
            orders.AddComponent<MarketOrders>();
        }

        // ---- Inside the cottage: the catalogue's own dining table, bench, cupboard and fireplace and a woven rug stand
        // where the old boxes stood, a pendant lamp hangs over the table, and the front door is planked. The old pieces keep
        // their colliders (and so their footprint); only their boxes stop being drawn.
        static void FurnishCottage(Transform cottage)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<FurnitureCatalog>(FurnitureCatalogPath);
            if (!cottage || !catalog) return;
            const float floor = .56f;
            var s = new Sculpt { crease = FurnitureCrease };
            void Place(string part, string id, float yaw, Vector3 offset, Vector2 fit = default)
            {
                Transform at = cottage.Find(part);
                FurnitureCatalog.Entry entry = catalog.Find(id);
                if (!at || entry == null || !entry.mesh) return;
                Vector3 size = entry.mesh.bounds.size;
                Vector3 scale = fit == default ? Vector3.one : new Vector3(fit.x / Mathf.Max(size.x, .1f), 1f, fit.y / Mathf.Max(size.z, .1f));
                s.At(Matrix4x4.TRS(new Vector3(at.position.x, floor, at.position.z) + offset, Quaternion.Euler(0f, yaw, 0f), scale));
                AppendMesh(s, entry.mesh);
                s.At(Matrix4x4.identity);
            }
            Transform table = cottage.Find("Dining table"), bench = cottage.Find("Bench");
            Place("Dining table", "dining_table", 0f, Vector3.zero);
            Place("Bench", "long_bench", table && bench && bench.position.z < table.position.z ? 180f : 0f, Vector3.zero);
            Place("Kitchen shelf", "kitchen_cupboard", -90f, new Vector3(.12f, 0f, 0f));
            Place("Hearth", "indoor_fireplace", 0f, new Vector3(0f, 0f, -.08f));
            Place("Woven rug", "cloth_rug", 0f, new Vector3(0f, .005f, 0f), new Vector2(2.4f, 2.1f));
            Transform lamp = cottage.Find("Amber lamp");
            if (lamp)
                Kit(s, Matrix4x4.Translate(new Vector3(lamp.position.x, 0f, lamp.position.z)), 1201, () =>
                {
                    FLamp(new Vector3(0f, 2.6f, 0f), .34f, FP.Brass);
                    FRod(new Vector3(0f, 3f, 0f), new Vector3(0f, 3.46f, 0f), .012f, FP.IronDark);
                });
            Transform stale = cottage.Find("Cottage furnishings");
            if (stale) Object.DestroyImmediate(stale.gameObject);
            MeshObject("Cottage furnishings", SaveMesh("Cottage furnishings", s.Build("Cottage furnishings")), Vector3.zero, Vector3.one, CraftMat, cottage);
            foreach (Transform child in cottage)
                if (child.name is "Dining table" or "Table leg" or "Bench" or "Bench leg" or "Kitchen shelf" or "Shelf" or "Hearth" or "Hearth opening" or "Hearth mantle" or "Woven rug" or "Amber lamp" or "Lamp cord")
                    Undraw(child.gameObject);
            // The front door: vertical oak planks on two ledges, iron strap hinges and a ring handle, on the old leaf.
            Transform leaf = cottage.Find("Cottage door/Door leaf");
            if (!leaf) return;
            var door = new Sculpt { crease = FurnitureCrease };
            Kit(door, Matrix4x4.identity, 1202, () =>
            {
                for (int i = 0; i < 5; i++) FPlank(new Vector3(.1f + i * .205f, 1.05f, 0f), new Vector3(.2f, 2.08f, .1f), FP.Oak);
                foreach (float y in new[]{ .42f, 1.68f }) FPlank(new Vector3(.51f, y, .07f), new Vector3(.94f, .14f, .05f), FP.OakDark);
                foreach (float y in new[]{ .42f, 1.68f }) FBox(new Vector3(.3f, y, -.065f), new Vector3(.58f, .06f, .015f), FP.IronDark, 0f, 5f);
                FLathe(new Vector3(.86f, 1.02f, -.07f), new[]{ V(0f, 0f), V(.035f, 0f), V(.035f, .02f), V(0f, .02f) }, FP.Brass, 10, null, Quaternion.Euler(-90f, 0f, 0f));
                FCurve(Curve(new Vector3(.83f, 1f, -.1f), new Vector3(.86f, .9f, -.12f), new Vector3(.89f, 1f, -.1f), 6), .008f, FP.Brass);
            });
            Transform old = leaf.Find("Plank door");
            if (old) Object.DestroyImmediate(old.gameObject);
            MeshObject("Plank door", SaveMesh("Cottage plank door", door.Build("Cottage plank door")), Vector3.zero, Vector3.one, CraftMat, leaf);
            foreach (Transform child in leaf) if (child.name is "Oak front door" or "Brass doorknob") Undraw(child.gameObject);
        }
        /// <summary>Stops a primitive being drawn and keeps its collider.</summary>
        static void Undraw(GameObject go)
        {
            var renderer = go.GetComponent<MeshRenderer>(); if (renderer) Object.DestroyImmediate(renderer);
            var filter = go.GetComponent<MeshFilter>(); if (filter) Object.DestroyImmediate(filter);
        }

        // ---- The old mine: a rocky hillside of rounded boulders with grass and ferns on top, round a timber-framed
        // mouth with two lanterns. The colliders are the old cliffs' boxes; the dark inside and the threshold keep their names.
        static void CraftedMine(Transform p)
        {
            var rock = Crafted(3494, true); var green = Crafted(3507, false); var rng = new System.Random(1717);
            void Solid(string name, Vector3 centre, Vector3 size, Quaternion turn)
            {
                var node = Node(name, centre, p); node.localRotation = turn; node.gameObject.AddComponent<BoxCollider>().size = size;
            }
            void Tufts(Vector3 top, float spread, int count)
            {
                for (int k = 0; k < count; k++)
                {
                    var foot = top + new Vector3(Range(rng, -spread, spread), 0f, Range(rng, -spread, spread));
                    for (int b = 0; b < 5; b++)
                    {
                        float turn = Range(rng, 0f, 6.28f), h = Range(rng, .25f, .5f);
                        var dir = new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn));
                        green.Leaf(Curve(foot, foot + Vector3.up * h * .6f + dir * .05f, foot + Vector3.up * h + dir * h * .4f, 4), dir, t => .03f * (1f - t * .8f), .15f,
                            (t, e) => Mix(ArtPalette.GrassDeep, Mix(ArtPalette.GrassLight, ArtPalette.GrassDry, k % 3 == 0 ? .6f : 0f), t));
                    }
                }
            }
            for (int side = -1; side <= 1; side += 2) for (int i = 0; i < 3; i++)
            {
                var centre = new Vector3(8 + side * (2.3f + i * 1.05f), 1.75f, 17.2f + i * .65f);
                var size = new Vector3(2.3f, 3.6f + i * .5f, 3.5f);
                var turn = Quaternion.Euler(0, side * (i * 8 + 8), side * 8);
                Solid("Faceted cliff", centre, size, turn);
                Boulder(rock, centre + Vector3.down * .15f, size * 1.08f, turn, rng, .5f, 7);
                Tufts(centre + Vector3.up * (size.y * .5f - .05f), .6f, 3);
            }
            var capTurn = Quaternion.Euler(0, 0, 5);
            Solid("Arch capstone", new Vector3(8, 3.65f, 17.35f), new Vector3(5.5f, 1.4f, 3.5f), capTurn);
            Boulder(rock, new Vector3(8, 3.75f, 17.45f), new Vector3(5.6f, 1.6f, 3.4f), capTurn, rng, .35f, 8);
            Tufts(new Vector3(8, 4.5f, 17.6f), 1.4f, 5);
            // Loose rocks at the foot of the hill.
            foreach (Vector3 at in new[]{ new Vector3(3.2f, .2f, 16.4f), new Vector3(12.6f, .22f, 16.2f), new Vector3(4.1f, .16f, 15.4f), new Vector3(11.8f, .15f, 15.2f), new Vector3(13.4f, .2f, 17.9f) })
                Boulder(rock, at, Vector3.one * Range(rng, .45f, .7f), Quaternion.Euler(0, Range(rng, 0, 360), 0), rng);
            // The mouth's timbers and its lanterns.
            var glows = Kit(rock, Matrix4x4.identity, 1718, () =>
            {
                foreach (float x in new[]{ 6.5f, 9.5f }) FPlank(new Vector3(x, 1.45f, 16f), new Vector3(.28f, 2.9f, .36f), FP.OakDark, 0f, 0f, x < 8f ? -2f : 2f);
                FPlank(new Vector3(8f, 2.98f, 16f), new Vector3(3.6f, .34f, .42f), FP.Oak);
                foreach (float x in new[]{ 6.95f, 9.05f }) FPlank(new Vector3(x, 2.62f, 15.98f), new Vector3(.12f, .6f, .12f), FP.OakDark, 0f, 0f, x < 8f ? -40f : 40f);
                foreach (float x in new[]{ 6.15f, 9.85f })
                {
                    FPlank(new Vector3(x, 1.95f, 15.72f), new Vector3(.1f, .1f, .55f), FP.OakDark);
                    FLamp(new Vector3(x, 1.42f, 15.5f), .34f, FP.IronDark);
                }
            });
            foreach (float x in new[]{ 6.5f, 9.5f }) Solid("Mine timber support", new Vector3(x, 1.45f, 16), new Vector3(.27f, 2.9f, .35f), Quaternion.identity);
            Solid("Mine timber lintel", new Vector3(8, 2.95f, 16), new Vector3(3.4f, .35f, .4f), Quaternion.identity);
            MeshObject("Mine hillside", SaveMesh("Mine hillside", rock.Build("Mine hillside")), Vector3.zero, Vector3.one, CraftMat, p);
            NoShadow(MeshObject("Mine hillside grass", SaveMesh("Mine hillside grass", green.Build("Mine hillside grass")), Vector3.zero, Vector3.one, FoliageMat, p));
            foreach (Vector3 glow in glows) Glow("Lantern glow", glow, p, 3.2f, .45f);
            // The threshold: trodden gravel, flat, the same footprint as before.
            var apron = Crafted(3865, false);
            apron.Pillow(Vector3.zero, new Vector3(1.8f, .07f, 1.8f), 3.2f, 16, 5, d => Mix(ArtPalette.EarthDamp, ArtPalette.EarthPath, d.y * .5f + .5f));
            for (int i = 0; i < 40; i++)
            {
                float size = Range(rng, .04f, .09f);
                Color c = Mix(ArtPalette.StoneCool, ArtPalette.StoneDark, (float)rng.NextDouble()).Gloss(.08f);
                apron.Blob(new Vector3(Range(rng, -1.6f, 1.6f), .06f, Range(rng, -1.6f, 1.6f)), new Vector3(size, size * .5f, size), 6, 3, rng, d => c, .1f);
            }
            NoShadow(MeshObject("Mine threshold", SaveMesh("Mine threshold", apron.Build("Mine threshold")), new Vector3(8, .07f, 16.8f), Vector3.one, CraftMat, p));
        }
    }
}
