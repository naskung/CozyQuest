using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static CozyQuest.Editor.Sculpt;

namespace CozyQuest.Editor
{
    // Hand-modelled, vertex-coloured crops, tools and garden joinery. Each is one mesh and one draw call.
    public static partial class VillageBuilder
    {
        public const string CraftMat = "Storybook craft", FoliageMat = "Storybook foliage";
        static void CraftMaterials()
        {
            palette[CraftMat] = StorybookMaterial(CraftMat, .28f, .14f, 0f);
            palette[FoliageMat] = StorybookMaterial(FoliageMat, .45f, .2f, .35f);
        }
        static Material StorybookMaterial(string name, float wrap, float rim, float glow)
        {
            string path = Root + "/Materials/" + name + ".mat";
            var shader = Shader.Find("CozyQuest/Storybook lit");
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material) { material = new Material(shader); AssetDatabase.CreateAsset(material, path); }
            material.shader = shader;
            material.SetColor("_BaseColor", Color.white); material.SetFloat("_Gloss", 1f);
            material.SetFloat("_Wrap", wrap); material.SetFloat("_Rim", rim); material.SetFloat("_Glow", glow);
            EditorUtility.SetDirty(material); return material;
        }

        // ---- Tools, in the look of the KayKit adventurers who carry them (Documentation/FREE_CHARACTER_ASSETS.md): thick,
        // soft-edged shapes in the pack's own colours. The axe is the pack's own; the others are made here to go with it.
        // Each piece is authored in the held tool's space (the fist closes at y 0.06 with the handle running up +y; the
        // hoe, sickle, pickaxe, shovel and net lead along +z, the axe and hammer along +x) and kept in the unit box of its
        // own bounds (ToolPiece), so the play check's per-piece probe measures the piece and not the air round it.
        // The KayKit adventurers' colours, read from the very swatches of the Barbarian's atlas the pack's axe is painted
        // from (steel 11 and 4, its bright edge 10, wood 13, the grip's blue-grey leather 18), and its gold.
        // The alpha is the gloss.
        static readonly Color KitSteel = Hex("98A5AA", .35f), KitSteelMid = Hex("7F898E", .3f), KitSteelDark = Hex("596064", .25f), KitEdge = Hex("D4DBDE", .5f),
            KitWood = Hex("A4624A", .06f), KitWoodMid = Hex("9B5A45", .05f), KitWoodDark = Hex("824130", .04f),
            KitGrip = Hex("587A96", .08f), KitGripDark = Hex("446174", .06f), KitGold = Hex("F5CB60", .45f), KitGoldDark = Hex("D09745", .35f);
        /// <summary>A grip bound in the pack's blue-grey leather: turns from `low` to `high`, each a little proud of a stave of
        /// radius `r`.</summary>
        static void KitWrap(Sculpt s, float r, float low, float high, int turns, int sides = 8)
        {
            float step = (high - low) / turns;
            for (int i = 0; i < turns; i++)
            {
                float a = low + i * step, b = a + step;
                s.Lathe(new[]{ V(r, a), V(r + .005f, a + step * .12f), V(r + .006f, a + step * .5f), V(r + .005f, b - step * .12f), V(r, b) }, sides, (t, _) => i % 2 == 0 ? KitGrip : KitGripDark);
            }
        }
        // The sickle: a short, thick wooden handle bound in the blue-grey leather with a steel collar, and a crescent of
        // steel that leaves it forward and curls back over, its inner edge bright. Two pieces, each in its own box, so the
        // swing check measures the short handle and the thin crescent separately rather than the empty space between them.
        public static readonly Vector3 SickleHandleAt = new Vector3(0, .078f, 0), SickleHandleScale = new Vector3(.062f, .31f, .062f);
        public static readonly Vector3 SickleBladeAt = new Vector3(0, .39f, .14f), SickleBladeScale = new Vector3(.03f, .36f, .3f);
        static Mesh SickleMesh(Matrix4x4 place, bool handle, bool blade)
        {
            var s = new Sculpt { place = place };
            if (handle)
            {
                s.Lathe(new[]{ V(0, -.075f), V(.024f, -.074f), V(.031f, -.064f), V(.03f, -.05f), V(.024f, -.042f), V(.024f, .1f), V(.022f, .19f), V(0, .2f) }, 8,
                    (t, a) => t < .3f ? KitWoodDark : KitWood);
                KitWrap(s, .024f, -.035f, .1f, 3);
                s.Lathe(new[]{ V(.022f, .175f), V(.028f, .182f), V(.029f, .222f), V(.02f, .231f), V(0, .233f) }, 8, (t, a) => t > .6f ? KitSteel : KitSteelDark);
            }
            if (blade)
            {
                var spine = new List<Vector3>(Curve(new Vector3(0, .22f, 0), new Vector3(0, .25f, .22f), new Vector3(0, .4f, .26f), 7));
                spine.AddRange(Curve(new Vector3(0, .4f, .26f), new Vector3(0, .55f, .28f), new Vector3(0, .53f, .08f), 7).Skip(1));
                s.Leaf(spine.ToArray(), Vector3.right, t => .042f * (1f - t) + .005f, 0f, (t, e) => e > .65f ? KitEdge : e > .3f ? KitSteel : KitSteelMid);
            }
            return s.Build(handle && blade ? "Sickle" : handle ? "Sickle handle" : "Sickle blade");
        }
        // A bundle of cut grass, tied round the middle with twine: what the sickle gives.
        static Mesh FibreMesh()
        {
            var s = new Sculpt(); var rng = new System.Random(31);
            Color straw = Hex("B9B45A", .06f), green = Hex("7FA34A", .06f), dry = Hex("D2C27A", .06f), twine = Hex("8A6440", .1f);
            for (int i = 0; i < 26; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, r = (float)rng.NextDouble() * .05f;
                Vector3 mid = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                Vector3 splay = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (.05f + (float)rng.NextDouble() * .05f);
                Color c = i % 3 == 0 ? dry : i % 3 == 1 ? straw : green;
                float lift = .14f + (float)rng.NextDouble() * .04f;
                s.Tube(Curve(mid - Vector3.up * lift + splay, mid, mid + Vector3.up * lift + splay * 1.3f, 5), t => .007f * (1f - Mathf.Abs(t - .5f)), 4, t => c, false);
            }
            s.Lathe(new[]{ V(.058f, -.02f), V(.064f, -.012f), V(.064f, .012f), V(.058f, .02f) }, 12, (t, a) => twine);
            return s.Build("Fibre bundle");
        }
        // The long shaft the hoe, the pickaxe and the shovel share: a thick, soft eight-sided stave of warm wood, bound in the
        // blue-grey leather where both hands close on it, with a round knob at the foot.
        static Mesh ToolHandleMesh()
        {
            var s = new Sculpt();
            s.Lathe(new[]{ V(0, -.158f), V(.03f, -.156f), V(.041f, -.145f), V(.042f, -.13f), V(.034f, -.118f), V(.034f, .2f), V(.032f, .5f), V(.031f, .66f), V(.027f, .69f), V(0, .695f) }, 8,
                (t, a) => t < .35f ? KitWoodDark : Mix(KitWood, KitWoodMid, Mathf.InverseLerp(.35f, 1f, t) * .6f));
            KitWrap(s, .034f, -.112f, .128f, 4);
            return s.Build("Tool handle");
        }
        // The hoe: a steel collar round the top of the shaft, a short thick neck and a broad, soft-cornered blade that leads
        // forward (+z), tipped a little down, its front edge bright. Set a little outboard, where it swings past the sleeve.
        static Mesh HoeHeadMesh()
        {
            var s = new Sculpt();
            s.At(new Vector3(0, .6f, 0)).Lathe(new[]{ V(.034f, 0f), V(.045f, .012f), V(.046f, .082f), V(.04f, .098f), V(.02f, .106f), V(0, .108f) }, 8, (t, a) => t > .55f ? KitSteel : KitSteelDark);
            s.At(Matrix4x4.identity).Tube(Curve(new Vector3(.01f, .665f, .03f), new Vector3(.018f, .668f, .08f), new Vector3(.02f, .658f, .12f), 5), t => Mathf.Lerp(.026f, .02f, t), 8, t => KitSteelDark, false);
            s.At(new Vector3(.02f, .646f, .2f), Quaternion.Euler(16f, 0f, 0f)).Pillow(Vector3.zero, new Vector3(.11f, .012f, .09f), 4f, 16, 8,
                d => d.z > .7f ? KitEdge : d.y > .4f ? KitSteel : KitSteelMid);
            s.At(Matrix4x4.identity);
            return s.Build("Hoe head");
        }

        // ---- The axe: the KayKit adventurers' own one-handed axe, the one the Woodcutter carries, taken from the pack's
        // accessory with its colours read from the Barbarian's atlas into the mesh, at the villagers' scale, the fist where
        // the pack's hand slot holds it. The accessory leads with its blade along +x, as the axe does here. Two pieces: the
        // steel head, and the handle with its grip.
        const string KayKitAxe = "axe_1handed", KayKitAxeAtlas = "barbarian";
        /// <summary>Where the pack's hand slots hold a one-handed weapon's origin (the same for the Barbarian's axe).</summary>
        static readonly Vector3 KayKitWeaponInSlot = new Vector3(0f, .033f, 0f);
        /// <summary>The swatch of the Barbarian's atlas the axe head is painted from.</summary>
        const int KayKitAxeSteel = 11;
        static Mesh KayKitAxeMesh(bool head, bool handle)
        {
            string path = KayKitAccessories + "/" + KayKitAxe + ".fbx";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            MeshFilter filter = prefab ? prefab.GetComponentInChildren<MeshFilter>(true) : null;
            var mesh = new Mesh { name = head && handle ? "Axe" : head ? "Axe head" : "Axe handle" };
            if (!filter || !filter.sharedMesh) { Debug.LogError("CozyQuest: the KayKit axe is missing from " + path + "."); return mesh; }
            Mesh source = filter.sharedMesh;
            // Laid under the hand slot as the pack lays it: the accessory's own root replaced by the slot.
            Matrix4x4 place = Matrix4x4.TRS(VillageWalkAnimation.ToolGripPoint, Quaternion.identity, Vector3.one * PuppetScale) * Matrix4x4.Translate(KayKitWeaponInSlot)
                * prefab.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
            var atlas = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            atlas.LoadImage(System.IO.File.ReadAllBytes(KayKitCharacters + "/" + KayKitAxeAtlas + "_texture.png"));
            Vector3[] points = source.vertices, normals = source.normals; Vector2[] uv = source.uv; int[] triangles = source.triangles;
            var vertices = new List<Vector3>(); var turned = new List<Vector3>(); var colours = new List<Color>(); var kept = new List<int>(); var made = new Dictionary<int, int>();
            static int Swatch(Vector2 at) => Mathf.Clamp(Mathf.FloorToInt((1f - at.y) * 4f), 0, 3) * 8 + Mathf.Clamp(Mathf.FloorToInt(at.x * 8f), 0, 7);
            for (int i = 0; i < triangles.Length; i += 3)
            {
                bool steel = Swatch((uv[triangles[i]] + uv[triangles[i + 1]] + uv[triangles[i + 2]]) / 3f) == KayKitAxeSteel;
                if (steel ? !head : !handle) continue;
                for (int k = 0; k < 3; k++)
                {
                    int j = triangles[i + k];
                    if (!made.TryGetValue(j, out int at))
                    {
                        at = made[j] = vertices.Count;
                        vertices.Add(place.MultiplyPoint3x4(points[j]));
                        turned.Add(place.MultiplyVector(normals[j]).normalized);
                        // The atlas is sRGB; the craft material takes linear colours, as Sculpt gives it.
                        Color c = atlas.GetPixelBilinear(uv[j].x, uv[j].y).linear;
                        c.a = steel ? .3f : .05f;
                        colours.Add(c);
                    }
                    kept.Add(at);
                }
            }
            UnityEngine.Object.DestroyImmediate(atlas);
            mesh.SetVertices(vertices); mesh.SetNormals(turned); mesh.SetColors(colours); mesh.SetTriangles(kept, 0); mesh.RecalculateBounds();
            return mesh;
        }
        static Mesh AxeHeadMesh() => KayKitAxeMesh(true, false);
        static Mesh AxeHandleMesh() => KayKitAxeMesh(false, true);
        /// <summary>The middle of the axe head, up the handle, in the tool's space (where a tucked axe hangs from).</summary>
        static float AxeHeadHeight { get { Mesh head = AxeHeadMesh(); float y = head.bounds.center.y; UnityEngine.Object.DestroyImmediate(head); return y; } }
        // ---- Crops. Plant nodes sit six centimetres above the soil, so local y -0.06 is the soil line.
        public enum Crop { Turnip, Cabbage, Beet }
        static Mesh CropRoot(Crop crop)
        {
            var s = new Sculpt();
            if (crop == Crop.Cabbage)
            {
                Color heart = Hex("D3E59B", .3f), body = Hex("B2D077", .3f), vein = Hex("E4EFBF", .3f), rim = Hex("93BE62", .3f);
                var centre = new Vector3(0, .07f, 0);
                s.Blob(centre, new Vector3(.108f, .096f, .108f), 16, 10, new System.Random(11), d => Mix(body, heart, Mathf.Clamp01(d.y)), .05f);
                for (int i = 0; i < 6; i++)
                {
                    float a = i * Mathf.PI * 2f / 6f + .3f; var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    var spine = Curve(centre + dir * .1f + Vector3.down * .06f, centre + dir * .145f + Vector3.up * .07f, centre + dir * .03f + Vector3.up * .118f, 8);
                    s.Leaf(spine, (dir + Vector3.up * .5f).normalized, t => .085f * Arch(t * .92f + .04f, .55f), -.42f,
                        (t, e) => e < .16f ? vein : Mix(body, rim, e));
                }
                return s.Build("Garden cabbage head");
            }
            Color low = crop == Crop.Turnip ? Hex("F2E6C6", .35f) : Hex("8A2B55", .45f);
            Color high = crop == Crop.Turnip ? Hex("E3972F", .4f) : Hex("6E1B43", .5f);
            Color crown = crop == Crop.Turnip ? Hex("C86F26", .4f) : Hex("A23A68", .5f);
            var profile = crop == Crop.Turnip
                ? new[]{ new Vector2(0,-.25f), new Vector2(.004f,-.22f), new Vector2(.009f,-.18f), new Vector2(.02f,-.14f), new Vector2(.036f,-.1f), new Vector2(.06f,-.065f),
                         new Vector2(.081f,-.035f), new Vector2(.093f,-.005f), new Vector2(.094f,.02f), new Vector2(.085f,.045f), new Vector2(.064f,.068f), new Vector2(.036f,.085f), new Vector2(.014f,.093f), new Vector2(0,.096f) }
                : new[]{ new Vector2(0,-.27f), new Vector2(.004f,-.23f), new Vector2(.01f,-.17f), new Vector2(.024f,-.115f), new Vector2(.05f,-.075f), new Vector2(.074f,-.04f),
                         new Vector2(.086f,-.005f), new Vector2(.084f,.028f), new Vector2(.068f,.054f), new Vector2(.042f,.072f), new Vector2(.017f,.08f), new Vector2(0,.082f) };
            float top = profile[profile.Length - 1].y;
            s.Lathe(profile, 14, (t, a) =>
            {
                float h = Mathf.InverseLerp(-.07f, top, profile[Mathf.RoundToInt(t * (profile.Length - 1))].y);
                Color c = Mix(low, high, Mathf.SmoothStep(0, 1, crop == Crop.Turnip ? Mathf.InverseLerp(.35f, .85f, h) : h));
                if (h > .88f) c = Mix(c, crown, (h - .88f) / .12f);
                return Shade(c, 1f + .045f * Mathf.Sin(a * 7f));
            }, .035f, (int)crop + 5);
            Color stub = crop == Crop.Turnip ? Hex("9DBE5E", .2f) : Hex("B3285A", .3f);
            s.Lathe(new[]{ new Vector2(.022f, top - .01f), new Vector2(.013f, top + .012f), new Vector2(0, top + .016f) }, 8, (t, a) => stub);
            return s.Build(crop == Crop.Turnip ? "Golden turnip root" : "Purple beet root");
        }
        // Three leafy silhouettes per crop: a sprout, a young plant and a ripe one.
        static Mesh CropLeaves(Crop crop, int stage, int seed = 0)
        {
            var s = new Sculpt(); AddCropLeaves(s, crop, stage, seed);
            return s.Build(crop + " leaves " + (stage + 1) + (seed > 0 ? " " + seed : ""));
        }
        static void AddCropLeaves(Sculpt s, Crop crop, int stage, int seed)
        {
            var rng = new System.Random((int)crop * 31 + stage * 7 + seed);
            Color stem, vein, body, rim, tip;
            if (crop == Crop.Turnip) { stem = Hex("C6D98F", .2f); vein = Hex("B4D878", .25f); body = Hex("5C9E3F", .25f); rim = Hex("417F33", .25f); tip = Hex("3C7430", .25f); }
            else if (crop == Crop.Cabbage) { stem = Hex("CFE3A4", .2f); vein = Hex("D9E9B5", .2f); body = Hex("7DAE69", .2f); rim = Hex("5B8F5A", .2f); tip = Hex("55875A", .2f); }
            else { stem = Hex("B8295C", .35f); vein = Hex("A52C5B", .4f); body = Hex("3F7A45", .4f); rim = Hex("2F6036", .4f); tip = Hex("2C5A33", .4f); }
            Func<float, float, Color> paint(float petiole) => (t, e) =>
                t < petiole ? stem : e < .14f ? Mix(vein, body, (t - petiole) * .6f) : Mix(Mix(body, rim, e * e), tip, Mathf.Pow(t, 3f) * .6f);
            float Rand(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            if (stage == 0)
            {
                // Two round seed leaves on a short stalk, and the first true leaf just showing.
                var foot = new Vector3(0, -.06f, 0); var head = new Vector3(0, -.005f, 0);
                s.Tube(new[]{ foot, (foot + head) * .5f + Vector3.right * .004f, head }, t => .0055f, 5, t => stem, false);
                for (int i = 0; i < 2; i++)
                {
                    float a = i * Mathf.PI + Rand(-.3f, .3f); var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    s.Leaf(Curve(head, head + dir * .03f + Vector3.up * .025f, head + dir * .095f + Vector3.up * .02f, 6), Vector3.up,
                        t => .034f * Arch(t, .6f), .3f, paint(0f));
                }
                s.Leaf(Curve(head, head + Vector3.up * .04f, head + new Vector3(.015f, .075f, .02f), 5), Vector3.forward, t => .016f * Mathf.Sin(Mathf.PI * t), .2f, paint(.2f));
                return;
            }
            bool ripe = stage == 2;
            int leaves = crop == Crop.Cabbage ? (ripe ? 8 : 5) : (ripe ? 7 : 4);
            float length = crop == Crop.Cabbage ? (ripe ? .3f : .19f) : (ripe ? .38f : .25f);
            float baseY = crop == Crop.Cabbage ? -.03f : ripe ? .075f : -.02f;
            float spin = Rand(0, 6.3f);
            if (crop != Crop.Cabbage && baseY > -.05f)
                for (int i = 0; i < 3; i++)
                    s.Tube(new[]{ new Vector3(Rand(-.01f,.01f), -.06f, Rand(-.01f,.01f)), new Vector3(0, (baseY - .06f) * .5f, 0), new Vector3(0, baseY + .01f, 0) }, t => .008f, 5, t => stem, false);
            for (int i = 0; i < leaves; i++)
            {
                float a = spin + i * Mathf.PI * 2f / leaves + Rand(-.25f, .25f), l = length * Rand(.82f, 1.1f);
                var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var foot = new Vector3(0, baseY, 0) + dir * .012f;
                if (crop == Crop.Cabbage)
                {
                    // Broad, cupped wrapper leaves that flare out and lie back under the head.
                    float lift = ripe ? Rand(.08f, .14f) : Rand(.12f, .17f);
                    var spine = Curve(foot, foot + dir * (l * .45f) + Vector3.up * lift, foot + dir * l + Vector3.up * (lift * (ripe ? .55f : .9f)), 9);
                    s.Leaf(spine, Vector3.up, t => l * .42f * Arch(t * .95f + .05f, .7f) * (1f + .07f * Mathf.Sin(t * 31f)), .5f, paint(.05f), .05f);
                    continue;
                }
                float petiole = crop == Crop.Beet ? .36f : .26f;
                float rise = ripe ? Rand(.6f, .78f) : Rand(.72f, .9f), reach = ripe ? Rand(.5f, .66f) : Rand(.36f, .48f);
                var arc = Curve(foot, foot + Vector3.up * (l * rise * .78f) + dir * (l * .1f), foot + Vector3.up * (l * rise) + dir * (l * reach), 10);
                if (crop == Crop.Beet)
                    s.Leaf(arc, (Vector3.up - dir * .4f).normalized, t => t < petiole ? .007f : .007f + l * .17f * Arch((t - petiole) / (1 - petiole), .75f), .28f, paint(petiole), -.04f);
                else
                    s.Leaf(arc, (Vector3.up - dir * .4f).normalized, t => t < petiole ? .006f : .006f + l * .135f * Arch((t - petiole) / (1 - petiole), .8f) * (1f + .24f * Mathf.Sin((t - petiole) * 29f)), .34f, paint(petiole));
            }
        }
        // Four plants on one meadow tile, baked together so a whole tile is two draw calls.
        static Mesh MeadowCluster(int stage, bool roots)
        {
            var s = new Sculpt(); int n = 0;
            foreach (float x in new[]{ -.28f, .28f }) foreach (float z in new[]{ -.28f, .28f })
            {
                var at = Matrix4x4.TRS(new Vector3(x, 0, z), Quaternion.Euler(0, n * 83f, 0), Vector3.one * (.92f + .05f * n));
                if (roots) { s.place = at; AppendRoot(s); }
                else
                {
                    var part = new Sculpt(); AddCropLeaves(part, Crop.Turnip, stage, n + 1);
                    Mesh built = part.Build("part"); s.place = at; AppendMesh(s, built); UnityEngine.Object.DestroyImmediate(built);
                }
                n++;
            }
            return s.Build(roots ? "Meadow turnips" : "Meadow crop leaves " + (stage + 1));
        }
        static Mesh turnipRootCache;
        static void AppendRoot(Sculpt s) { if (!turnipRootCache) turnipRootCache = CropRoot(Crop.Turnip); AppendMesh(s, turnipRootCache); }
        static void AppendMesh(Sculpt s, Mesh mesh)
        {
            var points = mesh.vertices; var colors = mesh.colors; var tris = mesh.triangles; int start = s.VertexCount;
            for (int i = 0; i < points.Length; i++) s.Point(points[i], colors[i].gamma);
            for (int i = 0; i < tris.Length; i += 3) s.Triangle(start + tris[i], start + tris[i + 1], start + tris[i + 2]);
        }
        // Tilled soil that joins its neighbours. mask: 1 north, 2 east, 4 south, 8 west have a plot against them. Open
        // sides round down under the grass; joined sides run flat to the edge, and the two furrowed rows, 0.6 m apart,
        // carry straight on across the join, so a block of plots reads as one bed.
        static Mesh TilledSoilMesh(int mask)
        {
            var s = new Sculpt(); var rng = new System.Random(93);
            Color soil = Hex("6B452C"), crest = Hex("84603F"), furrow = Hex("54361F"), rim = Hex("5E4A2E");
            bool north = (mask & 1) != 0, east = (mask & 2) != 0, south = (mask & 4) != 0, west = (mask & 8) != 0;
            const int n = 25; const float half = MeadowFarming.TileSize * .5f;
            float Edge(float d) => Mathf.SmoothStep(0f, 1f, d / .14f);
            float Open(float x, float z) => (east ? 1f : Edge(half - x)) * (west ? 1f : Edge(half + x)) * (north ? 1f : Edge(half - z)) * (south ? 1f : Edge(half + z));
            float Ridge(float x) => .5f + .5f * Mathf.Cos((x - .3f) / .6f * Mathf.PI * 2f);
            float Height(float x, float z) { float open = Open(x, z); return Mathf.Lerp(-.035f, .012f, open) + Ridge(x) * .04f * open; }
            var ids = new int[n, n];
            for (int i = 0; i < n; i++) for (int j = 0; j < n; j++)
            {
                float x = -half + i * 2f * half / (n - 1), z = -half + j * 2f * half / (n - 1), open = Open(x, z);
                Color c = Mix(Mix(furrow, crest, Ridge(x)), soil, .35f);
                ids[i, j] = s.Point(new Vector3(x, Height(x, z), z), Mix(rim, c, open));
            }
            for (int i = 0; i < n - 1; i++) for (int j = 0; j < n - 1; j++) s.Quad(ids[i, j], ids[i, j + 1], ids[i + 1, j + 1], ids[i + 1, j]);
            for (int i = 0; i < 14; i++)
            {
                float x = (float)rng.NextDouble() * 1f - .5f, z = (float)rng.NextDouble() * 1f - .5f;
                s.Blob(new Vector3(x, Height(x, z) + .008f, z), Vector3.one * (.018f + (float)rng.NextDouble() * .02f), 6, 4, rng, d => crest, .2f);
            }
            return s.Build("Tilled soil " + mask);
        }
        // Re-dresses every meadow tile already in the scene, so an existing save keeps its plots and gets the new crops.
        static void RefreshMeadowCrops(MeadowFarming field)
        {
            field.soilShapes = new Mesh[16];
            for (int mask = 0; mask < 16; mask++) field.soilShapes[mask] = SaveMesh("Tilled soil " + mask, TilledSoilMesh(mask));
            Mesh soil = field.soilShapes[0], roots = SaveMesh("Meadow turnips", MeadowCluster(0, true));
            var stages = new Mesh[3];
            for (int i = 0; i < stages.Length; i++) stages[i] = SaveMesh("Meadow crop leaves " + (i + 1), MeadowCluster(i, false));
            AssetDatabase.DeleteAsset(Root + "/Meshes/Meadow crop leaves.asset");
            foreach (var plot in field.plots)
            {
                if (!plot) continue;
                Transform bed = plot.transform.Find("Furrowed soil"), cluster = plot.transform.Find("Turnip cluster");
                if (bed) { bed.GetComponent<MeshFilter>().sharedMesh = soil; bed.GetComponent<Renderer>().sharedMaterial = palette[CraftMat]; }
                var leaves = cluster ? cluster.Find("Leaves")?.GetComponent<MeshFilter>() : null;
                var root = cluster ? cluster.Find("Roots")?.GetComponent<MeshFilter>() : null;
                if (leaves) { leaves.sharedMesh = stages[2]; leaves.GetComponent<Renderer>().sharedMaterial = palette[FoliageMat]; }
                if (root) { root.sharedMesh = roots; root.GetComponent<Renderer>().sharedMaterial = palette[CraftMat]; }
                plot.stages = stages; plot.foliage = leaves ? new[]{ leaves } : Array.Empty<MeshFilter>(); plot.seedling = .5f;
                EditorUtility.SetDirty(plot);
            }
            EditorUtility.SetDirty(field);
        }
        // A raised bed's planks, corner posts and planted rows, in the bed's own space.
        static Mesh RaisedBedMesh(int seed)
        {
            var s = new Sculpt(); var rng = new System.Random(seed);
            Color[] planks = { Hex("A97445", .12f), Hex("9A683C", .12f), Hex("B3804F", .12f), Hex("8E5F37", .12f) };
            Color post = Hex("6F4A30", .1f), soil = Hex("5B3B26"), crest = Hex("7D5537"), clod = Hex("8A6444");
            Color Plank() => Shade(planks[rng.Next(planks.Length)], .94f + (float)rng.NextDouble() * .1f);
            foreach (float y in new[]{ .085f, .245f })
            {
                foreach (float side in new[]{ -1f, 1f })
                {
                    s.Block(new Vector3(side * 1.02f, y, 0), new Vector3(.12f, .15f, 2.72f), Plank());
                    s.Block(new Vector3(0, y, side * 1.4f), new Vector3(1.94f, .15f, .11f), Plank());
                }
            }
            foreach (float x in new[]{ -1.02f, 1.02f }) foreach (float z in new[]{ -1.4f, 1.4f })
            {
                s.Block(new Vector3(x, .19f, z), new Vector3(.17f, .38f, .17f), post);
                s.Block(new Vector3(x, .39f, z), new Vector3(.13f, .03f, .13f), Shade(post, 1.15f));
            }
            s.Block(new Vector3(0, .12f, 0), new Vector3(1.92f, .2f, 2.7f), soil);
            foreach (float x in new[]{ -.48f, .46f })
                s.Blob(new Vector3(x, .215f, 0), new Vector3(.33f, .075f, 1.24f), 16, 8, rng, d => Mix(soil, crest, Mathf.Clamp01(d.y * 1.4f)), .08f);
            for (int i = 0; i < 24; i++)
                s.Blob(new Vector3((float)rng.NextDouble() * 1.7f - .85f, .235f, (float)rng.NextDouble() * 2.5f - 1.25f), Vector3.one * (.02f + (float)rng.NextDouble() * .025f), 6, 4, rng, d => clod, .2f);
            return s.Build("Raised bed " + seed);
        }
    }
}
