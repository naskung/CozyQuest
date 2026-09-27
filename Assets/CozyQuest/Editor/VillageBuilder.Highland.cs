using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static CozyQuest.Editor.Sculpt;
using Object = UnityEngine.Object;

namespace CozyQuest.Editor
{
    // The highland: the land steps up round the village's back. North, a grassy plateau 3 m up whose cliff the mine
    // is cut into and the spring falls from; west, a lower bench 1.5 m up under the woods. Each is a band that runs
    // along its cliff: the cliff face the village sees (the camera looks from the south-east, so these faces are the
    // ones in view), a level top, and a slope down behind that the wild forest grows past. Both fade into the ground at
    // their ends, and stone steps climb each against its face. The meadow in the middle stays level, so farming,
    // building and furniture are unchanged there. See Documentation/ART_DIRECTION.md, "Highland".
    public static partial class VillageBuilder
    {
        const string HighlandGroup = "Highland";
        sealed class Rise
        {
            public string name;
            // The cliff line as (along, across) pairs: for the north band along is x and across z, and the top lies to +z;
            // for the west band along is z and across x, and the top lies to -x.
            public Vector2[] edge;
            public bool north;
            public float height, top, slope, from, to, taper;
            float[] line; float lineFrom;
            public float Edge(float along)
            {
                if (line == null)
                {
                    List<Vector2> dense = Smooth(edge, .25f);
                    lineFrom = Mathf.Floor(edge[0].x);
                    line = new float[Mathf.CeilToInt(edge[edge.Length - 1].x - lineFrom) * 4 + 2];
                    int k = 0;
                    for (int i = 0; i < line.Length; i++)
                    {
                        float a = lineFrom + i * .25f;
                        while (k < dense.Count - 2 && dense[k + 1].x < a) k++;
                        Vector2 p = dense[k], q = dense[Mathf.Min(k + 1, dense.Count - 1)];
                        line[i] = Mathf.Lerp(p.y, q.y, Mathf.Clamp01((a - p.x) / Mathf.Max(q.x - p.x, 1e-4f)));
                    }
                }
                float f = Mathf.Clamp((along - lineFrom) / .25f, 0f, line.Length - 1.001f);
                int j = Mathf.FloorToInt(f);
                // A little wander, so the rim is never ruled.
                return Mathf.Lerp(line[j], line[j + 1], f - j) + (Mathf.PerlinNoise(along * .31f, north ? 3.1f : 7.7f) - .5f) * .45f;
            }
            /// <summary>How far up the cliff is here: its full height, fading to nothing over `taper` at each end.</summary>
            public float Tall(float along) => height * Ramp(from, from + taper, along) * Ramp(to, to - taper, along);
            /// <summary>The top's height at a distance d in from the rim: level, then rounding over into the slope behind.</summary>
            public float Profile(float d) => d < 0f ? 0f : d <= top ? 1f : 1f - Mathf.SmoothStep(0f, 1f, (d - top) / slope);
            public Vector3 At(float along, float d, float y) => north ? new Vector3(along, y, Edge(along) + d) : new Vector3(Edge(along) - d, y, along);
            public Vector3 Outward => north ? Vector3.back : Vector3.right;
            public void Locate(float x, float z, out float along, out float d) { along = north ? x : z; d = north ? z - Edge(x) : Edge(z) - x; }
        }
        static Rise[] rises;
        static Rise[] Rises => rises ??= new[]
        {
            new Rise { name = "North rise", north = true, height = 3f, top = 3.6f, slope = 7f, from = -31f, to = 31f, taper = 7f, edge = new[]
            {
                V(-31f, 19.6f), V(-24f, 19.7f), V(-18f, 19.9f), V(-12.5f, 19.4f), V(-7f, 19.6f), V(-2f, 20.4f), V(1.6f, 20.25f), V(4f, 19.4f),
                V(8f, 18.95f), V(12.2f, 19.5f), V(14.6f, 21.2f), V(16.4f, 22.15f), V(18.3f, 21.5f), V(21f, 20.7f), V(25f, 20.3f), V(31f, 20.5f),
            } },
            new Rise { name = "West bench", north = false, height = 1.5f, top = 3.8f, slope = 4.5f, from = -31f, to = 27f, taper = 6f, edge = new[]
            {
                V(-31f, -17.1f), V(-22f, -17.2f), V(-14f, -16.7f), V(-6f, -17.3f), V(2f, -16.9f), V(10f, -17.4f), V(16f, -17f), V(22f, -17.3f), V(27f, -17.1f),
            } },
        };
        // Stone steps built against each face: where the foot of the flight is (along the rim), which way along it the
        // flight climbs, and how wide it is. Each climbs away from the camera's side, so the risers face the view.
        static readonly (float foot, float up, float width)[] HighlandSteps =
        {
            (.6f, -1f, 1.3f),     // north: along the cliff behind the yard, climbing west
            (-10.8f, 1f, 1.15f),  // west: along the bench's face, climbing north
        };

        // For the play check.
        internal static float HighlandAt(float x, float z) => HighlandHeight(x, z);
        internal static int HighlandStairs => HighlandSteps.Length;
        internal static void HighlandStair(int index, out Vector3 foot, out Vector3 top, out Vector3 outward) => StepFlight(index, out foot, out top, out outward, out _);
        /// <summary>A point on the meadow in front of a rise's cliff (d negative) or up on it (d positive), at ground height.</summary>
        internal static Vector3 HighlandPoint(int rise, float along, float d) { Vector3 p = Rises[rise].At(along, d, 0f); p.y = HighlandHeight(p.x, p.z); return p; }
        internal static Vector3 HighlandInward(int rise) => -Rises[rise].Outward;

        /// <summary>The highland's height at a point: 0 on the meadow.</summary>
        static float HighlandHeight(float x, float z)
        {
            float h = 0f;
            foreach (Rise rise in Rises)
            {
                rise.Locate(x, z, out float along, out float d);
                h = Mathf.Max(h, rise.Tall(along) * rise.Profile(d) + Swell(x, z) * Ramp(0f, 1.2f, d) * Ramp(rise.top + rise.slope, rise.top, d));
            }
            return h;
        }
        // A gentle roll in the top, laid flat round the spring's runnel so its water sits on the grass.
        static float Swell(float x, float z) => (Mathf.PerlinNoise(x * .21f + 11f, z * .21f + 5f) - .5f) * .16f
            * Ramp(.7f, 1.8f, FromLine(new Vector2(x, z), SpringLine, out _));
        /// <summary>How far a point is inside a highland's rim (negative outside), and that rise's full height there.</summary>
        static float IntoHighland(float x, float z, out float tall, out Rise which)
        {
            float best = float.MinValue; tall = 0f; which = null;
            foreach (Rise rise in Rises)
            {
                rise.Locate(x, z, out float along, out float d);
                if (rise.Tall(along) < .2f || d > rise.top + rise.slope) continue;
                if (d > best) { best = d; tall = rise.Tall(along); which = rise; }
            }
            return best;
        }
        // The steps: each a straight flight of stone treads; the rise and the run come from the cliff there.
        static void StepFlight(int index, out Vector3 foot, out Vector3 top, out Vector3 across, out int treads)
        {
            var plan = HighlandSteps[index];
            Rise rise = Rises[index];
            float along = plan.foot, height = rise.height;
            treads = Mathf.CeilToInt(height / .29f);
            float run = treads * .5f;
            // Against the face, climbing along it: the flight's inner side is tucked into the rock, its outer side is
            // out on the meadow. The rim wanders a little, so the treads reach a little further in than the walk.
            across = rise.Outward;
            // The flight is straight but the rim wanders, so it stands off from wherever the rim comes furthest out along
            // it: nowhere does the cliff reach into the walk.
            float outmost = float.MinValue;
            for (int i = 0; i <= 24; i++) outmost = Mathf.Max(outmost, Vector3.Dot(rise.At(along + plan.up * run * i / 24f, 0f, 0f), across));
            Vector3 rim = rise.At(along, 0f, 0f), rimTop = rise.At(along + plan.up * run, 0f, 0f);
            rim += across * (outmost - Vector3.Dot(rim, across)); rimTop += across * (outmost - Vector3.Dot(rimTop, across));
            foot = new Vector3(rim.x, 0f, rim.z) + across * (plan.width * .5f + .04f);
            top = new Vector3(rimTop.x, height, rimTop.z) + across * (plan.width * .5f + .04f);
        }

        static void BuildHighland(Transform root)
        {
            Transform group = Node(HighlandGroup, Vector3.zero, root);
            Material weave = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/Meadow weave.mat");
            palette["Meadow weave"] = weave ? weave : VertexMaterial("Meadow weave");
            foreach (string shade in new[]{ "Grass", "Grass light", "Moss" })
                if (!palette.ContainsKey(shade)) palette[shade] = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/" + shade + ".mat");
            var rng = new System.Random(3301);
            for (int r = 0; r < Rises.Length; r++)
            {
                Rise rise = Rises[r];
                Transform node = Node(rise.name, Vector3.zero, group);
                // In pieces of about 14 m, so each is culled on its own and the wild keeps out of each piece's own ground.
                int pieces = Mathf.CeilToInt((rise.to - rise.from) / 14f);
                for (int p = 0; p < pieces; p++)
                {
                    float a0 = Mathf.Lerp(rise.from, rise.to, p / (float)pieces), a1 = Mathf.Lerp(rise.from, rise.to, (p + 1) / (float)pieces);
                    string id = rise.name + " " + (p + 1);
                    NoShadow(MeshObject(id + " top", SaveMesh(id + " top", HighlandTop(rise, a0, a1)), Vector3.zero, Vector3.one, "Meadow weave", node));
                    var face = MeshObject(id + " cliff", SaveMesh(id + " cliff", HighlandFace(rise, a0, a1, rng)), Vector3.zero, Vector3.one, CraftMat, node);
                    face.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.TwoSided;
                    var ground = Node(id + " ground", Vector3.zero, node);
                    ground.gameObject.AddComponent<MeshCollider>().sharedMesh = SaveMesh(id + " ground", HighlandSolid(rise, a0, a1));
                    ground.gameObject.AddComponent<RaisedGround>();
                }
                HighlandDressing(rise, node, rng);
            }
            for (int i = 0; i < HighlandSteps.Length; i++) BuildSteps(i, group, rng);
            SpringStream(group);
        }

        // ---- The top: a level lawn in the meadow's own colours, rounding over into the slope behind.
        static readonly float[] TopRows = { -.06f, .12f, .4f, .8f, 1.3f, 1.9f, 2.6f, 3.2f, 3.6f };
        static IEnumerable<float> TopRowsOf(Rise rise)
        {
            foreach (float d in TopRows) if (d < rise.top) yield return d;
            yield return rise.top;
            for (int k = 1; k <= 6; k++) yield return rise.top + rise.slope * k / 6f;
            yield return rise.top + rise.slope + .6f;
        }
        static Mesh HighlandTop(Rise rise, float a0, float a1)
        {
            var s = new Sculpt();
            var rows = new List<float>(TopRowsOf(rise));
            int columns = Mathf.CeilToInt((a1 - a0) / .5f) + 1;
            var ids = new int[columns, rows.Count];
            for (int c = 0; c < columns; c++)
            {
                float along = Mathf.Lerp(a0, a1, c / (columns - 1f)), tall = rise.Tall(along);
                for (int k = 0; k < rows.Count; k++)
                {
                    float d = rows[k];
                    Vector3 flat = rise.At(along, d, 0f);
                    float y = tall * rise.Profile(Mathf.Max(d, 0f)) + Swell(flat.x, flat.z) * Ramp(0f, 1.2f, d) * Ramp(rise.top + rise.slope, rise.top, d);
                    if (d > rise.top + rise.slope) y = -.04f;
                    // Sunlit along the rim, a little mossier towards the back.
                    Color c0 = MeadowTone(flat.x, flat.z);
                    c0 = Mix(c0, ArtPalette.GrassSun, .18f * Ramp(.8f, 0f, d));
                    c0 = Mix(c0, ArtPalette.GrassMoss, .2f * Ramp(rise.top, rise.top + rise.slope, d));
                    ids[c, k] = s.Point(new Vector3(flat.x, y, flat.z), c0);
                }
            }
            // (along, inward) is the same turn of (x, z) for both bands, so one winding faces up for both.
            for (int c = 0; c < columns - 1; c++)
                for (int k = 0; k < rows.Count - 1; k++) s.Quad(ids[c, k], ids[c, k + 1], ids[c + 1, k + 1], ids[c + 1, k]);
            return s.Build("Highland top");
        }

        // ---- The cliff: a grass lip that curls over, a band of dark soil and roots, then rock in strata down to the
        // meadow. Each stratum has a lit ledge on top, a stone front and a shadowed undercut, and juts out or sits back
        // along the face; now and then a crack runs down it. Mossy ledges, a damp foot.
        static Mesh HighlandFace(Rise rise, float a0, float a1, System.Random rng)
        {
            var s = new Sculpt { crease = 50f }; // Cozy Crafted: the ledges shade crisply, the faces softly.
            int columns = Mathf.CeilToInt((a1 - a0) / .3f) + 1;
            int layers = rise.north ? 5 : 3, rows = 3 + layers * 4 + 1;
            float seed = rise.north ? 0f : 40f;
            var ids = new int[columns, rows];
            for (int c = 0; c < columns; c++)
            {
                float along = Mathf.Lerp(a0, a1, c / (columns - 1f)), h = rise.Tall(along);
                Vector3 rim = rise.At(along, 0f, 0f);
                Color grass = MeadowTone(rim.x, rim.z);
                float lip = Mathf.Min(.24f, h * .5f), layer = (h - lip) / layers;
                float crack = Ramp(.72f, .84f, Mathf.PerlinNoise(along * 1.3f + seed, 2.7f)) * .09f;
                int k = 0;
                void Row(float d, float y, Color col) => ids[c, k++] = s.Point(rise.At(along, d, y), col);
                Row(-.06f, h, Mix(grass, ArtPalette.GrassSun, .18f));
                Row(-.17f, h - Mathf.Min(.06f, h * .2f), Mix(grass, ArtPalette.GrassDeep, .35f));
                Row(-.1f, h - Mathf.Min(.15f, h * .4f), Mix(ArtPalette.Soil, ArtPalette.EarthDamp, .3f));
                for (int i = 0; i < layers; i++)
                {
                    float top = h - lip - i * layer, bottom = top - layer;
                    float jut = (Mathf.PerlinNoise(along * .33f + i * 5.1f + seed, i * 2.3f) - .5f) * .34f + (Mathf.PerlinNoise(along * 1.4f + seed, i * 3.7f) - .5f) * .08f - crack;
                    // Grey stone like the boulders', each stratum its own shade; warmer and paler on the ledges.
                    Color stone = Mix(Mix(ArtPalette.StoneCool, ArtPalette.StoneDark, .25f), ArtPalette.StoneWarm, Mathf.PerlinNoise(along * .18f + i * 1.9f, i * .7f + seed) * .6f);
                    stone = Shade(stone, .9f + .14f * Mathf.PerlinNoise(along * .9f, i * 4.1f + seed));
                    Color ledge = Mix(Mix(stone, ArtPalette.StonePale, .35f), ArtPalette.StoneMoss, Ramp(.4f, .65f, Mathf.PerlinNoise(along * .8f + seed, i * 1.3f)) * .75f);
                    Color under = Shade(Mix(stone, ArtPalette.StoneDark, .5f), .8f);
                    if (bottom < .4f) { stone = Mix(stone, ArtPalette.GrassMoss, .25f); under = Mix(under, ArtPalette.GrassMoss, .2f); }
                    Row(-.04f + jut * .4f, top, ledge.Gloss(.06f));
                    Row(-.1f + jut, top - Mathf.Min(.035f, layer * .1f), Mix(ledge, stone, .5f).Gloss(.1f));
                    Row(-.08f + jut * .9f, bottom + Mathf.Min(.07f, layer * .2f), stone.Gloss(.12f));
                    Row(-.02f + jut * .3f - crack * .5f, bottom + Mathf.Min(.012f, layer * .05f), under.Gloss(.05f));
                }
                Row(-.2f - Range(rng, 0f, .05f), -.1f, Mix(ArtPalette.StoneDark, ArtPalette.GrassMoss, .35f));
            }
            for (int c = 0; c < columns - 1; c++)
                for (int k = 0; k < rows - 1; k++) s.Quad(ids[c, k], ids[c + 1, k], ids[c + 1, k + 1], ids[c, k + 1]);
            // Fallen rocks at the foot, and now and then an outcrop standing out of the face.
            for (float along = a0 + Range(rng, .5f, 2f); along < a1 - .5f; along += Range(rng, 1.4f, 3f))
            {
                float h = rise.Tall(along);
                if (h < .4f) continue;
                Vector3 at = rise.At(along, -.35f - Range(rng, 0f, .5f), .12f);
                if (NearSteps(at, .8f) || InBrook(at.x, at.z, .2f) || NearPath(at.x, at.z, .2f)) continue;
                float size = Range(rng, .35f, .8f) * Mathf.Lerp(.7f, 1f, h / 3f);
                Boulder(s, at + Vector3.up * size * .2f, new Vector3(size, size * .75f, size), Quaternion.Euler(0f, Range(rng, 0f, 360f), 0f), rng, .45f);
                if (rng.NextDouble() < .3 && h > 1.4f)
                {
                    Vector3 crag = rise.At(along + Range(rng, -.6f, .6f), -.2f, Range(rng, .5f, h - .7f));
                    if (!NearSteps(crag, .6f)) Boulder(s, crag, new Vector3(.9f, .55f, .5f) * Range(rng, .8f, 1.2f), Quaternion.LookRotation(rise.Outward), rng, .4f);
                }
            }
            return s.Build("Highland cliff");
        }

        // ---- What the player walks on: the top, and a wall straight down the face to below the meadow.
        static Mesh HighlandSolid(Rise rise, float a0, float a1)
        {
            var vertices = new List<Vector3>(); var triangles = new List<int>();
            var rows = new List<float> { -1f };
            rows.AddRange(TopRowsOf(rise));
            int columns = Mathf.CeilToInt((a1 - a0) / 1f) + 1;
            for (int c = 0; c < columns; c++)
            {
                float along = Mathf.Lerp(a0, a1, c / (columns - 1f)), tall = rise.Tall(along);
                foreach (float d in rows)
                {
                    Vector3 flat = rise.At(along, Mathf.Max(d, 0f), 0f);
                    float y = d < 0f ? -.3f : d > rise.top + rise.slope ? -.04f
                        : tall * rise.Profile(d) + Swell(flat.x, flat.z) * Ramp(0f, 1.2f, d) * Ramp(rise.top + rise.slope, rise.top, d);
                    vertices.Add(new Vector3(flat.x, y, flat.z));
                }
            }
            int n = rows.Count;
            for (int c = 0; c < columns - 1; c++)
                for (int k = 0; k < n - 1; k++)
                {
                    int a = c * n + k, b = a + n;
                    triangles.AddRange(new[]{ a, a + 1, b + 1, a, b + 1, b });
                }
            var mesh = new Mesh { name = "Highland ground" };
            mesh.SetVertices(vertices); mesh.SetTriangles(triangles, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }

        // ---- On top: grass blades and wildflowers like the meadow's, grass hanging over the rim, a few stones.
        static void HighlandDressing(Rise rise, Transform node, System.Random rng)
        {
            var blades = new List<Vector3>[3]; var bladeTris = new List<int>[3];
            for (int i = 0; i < 3; i++) { blades[i] = new List<Vector3>(); bladeTris[i] = new List<int>(); }
            var plants = Crafted(2059); var stones = Crafted(2072);
            float length = rise.to - rise.from, deep = rise.top + rise.slope;
            int count = Mathf.RoundToInt(length * deep * 2.4f);
            for (int i = 0; i < count; i++)
            {
                float along = Range(rng, rise.from, rise.to), d = Range(rng, .05f, deep - .3f);
                if (rise.Tall(along) < .15f) continue;
                Vector3 at = rise.At(along, d, 0f); at.y = HighlandHeight(at.x, at.z);
                if (at.y < .1f || OnSteps(at, .2f) || InSpringStream(at.x, at.z, .3f)) continue;
                int tone = rng.Next(3);
                GroundBlades(blades[tone], bladeTris[tone], at, Range(rng, 0f, 360f), .14f + Range(rng, 0f, .2f), rng);
            }
            // Tufts spilling over the rim.
            for (float along = rise.from + 1f; along < rise.to - 1f; along += Range(rng, .25f, .6f))
            {
                float h = rise.Tall(along);
                if (h < .3f) continue;
                Vector3 lip = rise.At(along, -.1f, h - .03f);
                if (NearSteps(lip, .4f) || InSpringStream(lip.x, lip.z, .4f)) continue;
                for (int b = 0; b < 3; b++)
                {
                    Vector3 dir = (rise.Outward + new Vector3(Range(rng, -.5f, .5f), 0f, Range(rng, -.5f, .5f))).normalized;
                    float len = Range(rng, .18f, .38f);
                    plants.Leaf(Curve(lip, lip + dir * len * .5f + Vector3.up * .06f, lip + dir * len * .75f - Vector3.up * len * .55f, 4), dir, t => .024f * (1f - t * .8f), .1f,
                        (t, e) => Mix(ArtPalette.GrassDeep, Mix(ArtPalette.GrassLight, ArtPalette.GrassDry, b == 2 ? .5f : 0f), t));
                }
            }
            // Wildflowers in drifts and a few stones.
            for (int i = 0; i < length * .9f; i++)
            {
                float along = Range(rng, rise.from + 2f, rise.to - 2f), d = Range(rng, .4f, rise.top + rise.slope * .6f);
                if (Mathf.PerlinNoise(along * .2f, d * .2f + (rise.north ? 0f : 9f)) < .45f || rise.Tall(along) < .5f) continue;
                Vector3 at = rise.At(along, d, 0f); at.y = HighlandHeight(at.x, at.z);
                if (OnSteps(at, .5f) || InSpringStream(at.x, at.z, .6f)) continue;
                plants.At(Matrix4x4.TRS(at, Quaternion.Euler(0f, Range(rng, 0f, 360f), 0f), Vector3.one * Range(rng, .8f, 1.1f)));
                AppendMesh(plants, FlowerMesh(rng.Next(5)));
                plants.At(Matrix4x4.identity);
            }
            for (int i = 0; i < length * .25f; i++)
            {
                float along = Range(rng, rise.from + 3f, rise.to - 3f), d = Range(rng, .3f, rise.top);
                Vector3 at = rise.At(along, d, 0f); at.y = HighlandHeight(at.x, at.z);
                if (rise.Tall(along) < .8f || OnSteps(at, .6f) || InSpringStream(at.x, at.z, .6f)) continue;
                float size = Range(rng, .22f, .45f);
                Boulder(stones, at + Vector3.up * size * .15f, new Vector3(size, size * .7f, size), Quaternion.Euler(0f, Range(rng, 0f, 360f), 0f), rng, .4f);
            }
            string[] shade = { "Grass", "Grass light", "Moss" };
            for (int i = 0; i < 3; i++)
                NoShadow(MeshObject(rise.name + " grass", SaveMesh(rise.name + " grass " + shade[i], MeshFrom(blades[i], bladeTris[i])), Vector3.zero, Vector3.one, shade[i], node));
            NoShadow(MeshObject(rise.name + " plants", SaveMesh(rise.name + " plants", plants.Build("Highland plants")), Vector3.zero, Vector3.one, FoliageMat, node));
            MeshObject(rise.name + " stones", SaveMesh(rise.name + " stones", stones.Build("Highland stones")), Vector3.zero, Vector3.one, CraftMat, node);
        }

        // ---- Steps: fitted stone treads, each block standing on the one below, against the cliff; a ramp collider under
        // them is what the wanderer walks up (a riser is no taller than the controller's step).
        static void BuildSteps(int index, Transform group, System.Random rng)
        {
            StepFlight(index, out Vector3 foot, out Vector3 top, out Vector3 across, out int treads);
            float width = HighlandSteps[index].width;
            Vector3 run = top - foot; run.y = 0f;
            Vector3 dir = run.normalized;
            var s = Crafted(2486);
            Quaternion turn = Quaternion.LookRotation(dir);
            // Which way the treads reach into the rock, in their own space.
            float inward = -Mathf.Sign(Vector3.Dot(turn * Vector3.right, across)) * .3f;
            for (int k = 0; k < treads; k++)
            {
                float y = top.y * (k + 1) / treads, from = run.magnitude * k / treads, to = run.magnitude * (k + 1) / treads + .03f;
                // The last tread runs on as the landing.
                if (k == treads - 1) to += .6f;
                Vector3 centre = foot + dir * (from + to) * .5f;
                Color tread = Mix(ArtPalette.StoneWarm, ArtPalette.StonePale, Range(rng, .15f, .45f)).Gloss(.12f);
                Color fill = Shade(Mix(ArtPalette.StoneDark, ArtPalette.StoneCool, Range(rng, .3f, .6f)), Range(rng, .78f, .9f)).Gloss(.08f);
                Color moss = ArtPalette.StoneMoss.Gloss(.03f);
                float wobble = Range(rng, -.025f, .025f), half = width * .5f + .3f;
                Quaternion lay = turn * Quaternion.Euler(0f, wobble * 20f, 0f);
                // Laid stone under the tread, then the tread slab, a little proud of the riser.
                s.At(Matrix4x4.TRS(centre + Vector3.up * (y - .1f) * .5f, lay, Vector3.one));
                s.Pillow(new Vector3(inward, 0f, -.02f), new Vector3(half - .03f, (y - .1f) * .5f + .01f, (to - from) * .5f - .02f), 6f, 12, 8,
                    d => Mathf.Abs(d.y) > .8f ? Shade(fill, .85f) : Mix(fill, Shade(fill, .82f), Mathf.Repeat(d.y * 3f + (float)k * .37f, 1f) < .12f ? 1f : 0f));
                s.At(Matrix4x4.TRS(centre + Vector3.up * (y - .055f), lay, Vector3.one));
                s.Pillow(new Vector3(inward, 0f, .02f), new Vector3(half + wobble, .055f, (to - from) * .5f + .03f), 7f, 14, 6,
                    d => d.y > .5f ? (Mathf.Abs(d.x) > .82f && rng.NextDouble() < .45 ? moss : tread) : Shade(tread, .86f));
            }
            s.At(Matrix4x4.identity);
            // Stones heaped at the foot and along the open side.
            for (int k = 0; k < treads; k += 2)
            {
                Vector3 at = foot + dir * (run.magnitude * (k + .5f) / treads) + across * (width * .5f + .12f);
                float size = Range(rng, .2f, .34f);
                Boulder(s, at + Vector3.up * size * .3f, Vector3.one * size, Quaternion.Euler(0f, Range(rng, 0f, 360f), 0f), rng, .5f);
            }
            var steps = MeshObject("Stone steps", SaveMesh("Highland steps " + (index + 1), s.Build("Highland steps")), Vector3.zero, Vector3.one, CraftMat, group);
            // The ramp: a slab whose top runs from the foot of the first tread to the top of the last, and a landing at the
            // top where the flight meets the rim, so the wanderer can turn onto the plateau.
            // It runs through the middle of each tread, half a riser up at the foot, so feet neither sink nor float far.
            Vector3 low = foot + Vector3.up * top.y * .5f / treads, high = top - dir * run.magnitude * .5f / treads;
            Vector3 slope = high - low;
            var ramp = Node("Stone steps ramp", (low + high) * .5f, steps.transform);
            ramp.rotation = Quaternion.LookRotation(slope.normalized, Vector3.up);
            var box = ramp.gameObject.AddComponent<BoxCollider>();
            box.size = new Vector3(width, .6f, slope.magnitude); box.center = new Vector3(0f, -.3f, 0f);
            ramp.gameObject.AddComponent<RaisedGround>();
            // The landing reaches back into the rock, over any gap where the rim sits back from the flight.
            var landing = Node("Stone steps landing", top + dir * .3f - across * .45f - Vector3.up * .3f, steps.transform);
            landing.rotation = Quaternion.LookRotation(dir);
            landing.gameObject.AddComponent<BoxCollider>().size = new Vector3(width + .9f, .6f, .6f);
            landing.gameObject.AddComponent<RaisedGround>();
        }
        static bool OnSteps(Vector3 at, float margin)
        {
            for (int i = 0; i < HighlandSteps.Length; i++)
            {
                StepFlight(i, out Vector3 foot, out Vector3 top, out Vector3 across, out _);
                Vector3 run = top - foot; run.y = 0f;
                Vector3 p = at - foot; p.y = 0f;
                float t = Vector3.Dot(p, run.normalized), side = Mathf.Abs(Vector3.Dot(p, across));
                if (t > -margin - .6f && t < run.magnitude + margin + .6f && side < HighlandSteps[i].width * .5f + margin + .1f) return true;
            }
            return false;
        }
        static bool NearSteps(Vector3 at, float margin) => OnSteps(at, margin);

        // ---- The spring now rises on the plateau and runs a few metres to the rim, where it falls into the pool below.
        static readonly Vector2[] SpringStreamPlan = { V(17.4f, 25.6f), V(17f, 24.3f), V(16.6f, 23.1f), V(16.45f, 21.9f) };
        static List<Vector2> springLine;
        static List<Vector2> SpringLine => springLine ??= Smooth(SpringStreamPlan, .3f);
        static bool InSpringStream(float x, float z, float margin) => FromLine(new Vector2(x, z), SpringLine, out _) < .55f + margin
            || Vector2.Distance(new Vector2(x, z), SpringStreamPlan[0]) < 1.1f + margin;
        static void SpringStream(Transform group)
        {
            List<Vector2> line = SpringLine;
            Rise north = Rises[0];
            var bank = Crafted(2990); var rng = new System.Random(4409);
            var vertices = new List<Vector3>(); var colors = new List<Color>(); var flow = new List<Vector2>(); var foam = new List<Vector2>(); var tris = new List<int>();
            const int across = 5;
            float down = 0f;
            for (int i = 0; i < line.Count; i++)
            {
                Vector2 c = line[i], side = Across(line, i);
                if (i > 0) down += Vector2.Distance(line[i], line[i - 1]);
                float along = i / (line.Count - 1f), w = Mathf.Lerp(.35f, .3f, along);
                // Level with the top (the roll is laid flat here) all the way out over the lip, where the fall takes it.
                float ground = north.Tall(c.x);
                // A pool at the head, then a shallow runnel with mossy stones along it.
                for (int k = 0; k < across; k++)
                {
                    float u = k / (across - 1f) * 2f - 1f;
                    Vector2 p = c + side * u * w;
                    Color col = Color.Lerp(ArtPalette.WaterShallow, ArtPalette.WaterDeep, 1f - u * u);
                    vertices.Add(new Vector3(p.x, ground + .04f, p.y)); colors.Add(col.linear); flow.Add(new Vector2(u, down)); foam.Add(new Vector2(along > .85f ? .6f : .1f, w));
                }
                if (i % 2 == 0 && i < line.Count - 3)
                    foreach (float sign in new[]{ -1f, 1f })
                    {
                        Vector2 p = c + side * sign * (w + Range(rng, .02f, .12f));
                        float size = Range(rng, .1f, .19f);
                        bank.Blob(new Vector3(p.x, ground + .03f, p.y), new Vector3(size, size * .6f, size), 8, 5, rng,
                            d => d.y > .45f ? ArtPalette.StoneMoss.Gloss(.04f) : Mix(ArtPalette.StoneCool, ArtPalette.StonePale, .3f).Gloss(.25f), .15f);
                    }
            }
            for (int i = 0; i < line.Count - 1; i++) for (int k = 0; k < across - 1; k++)
            {
                int a = i * across + k;
                tris.Add(a); tris.Add(a + across); tris.Add(a + across + 1); tris.Add(a); tris.Add(a + across + 1); tris.Add(a + 1);
            }
            // The head pool, ringed with stones and ferns.
            Vector2 head = SpringStreamPlan[0];
            float headY = north.Tall(head.x);
            int centre = vertices.Count;
            vertices.Add(new Vector3(head.x, headY + .04f, head.y)); colors.Add(ArtPalette.WaterDeep.linear); flow.Add(new Vector2(0f, -1f)); foam.Add(new Vector2(0f, 1f));
            for (int k = 0; k <= 16; k++)
            {
                float a = k * Mathf.PI * 2f / 16f;
                Vector2 p = head + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * .95f;
                vertices.Add(new Vector3(p.x, headY + .04f, p.y)); colors.Add(ArtPalette.WaterShallow.linear); flow.Add(new Vector2(Mathf.Cos(a), -1f)); foam.Add(new Vector2(.2f, .9f));
                if (k > 0) { tris.Add(centre); tris.Add(centre + k + 1); tris.Add(centre + k); }
                if (k % 2 == 0)
                {
                    Vector2 q = head + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Range(rng, 1f, 1.2f);
                    float size = Range(rng, .16f, .3f);
                    bank.Blob(new Vector3(q.x, headY + .05f, q.y), new Vector3(size, size * .65f, size), 8, 5, rng,
                        d => d.y > .4f ? ArtPalette.StoneMoss.Gloss(.04f) : Mix(ArtPalette.StoneCool, ArtPalette.StoneWarm, .4f).Gloss(.2f), .15f);
                }
            }
            var plants = Crafted(3354);
            foreach (Vector2 at in new[]{ head + V(-1.3f, .4f), head + V(1.2f, .6f), head + V(.2f, 1.4f) })
                Fern(plants, new Vector3(at.x, HighlandHeight(at.x, at.y), at.y), rng);
            var water = new Mesh { name = "Spring runnel" };
            water.SetVertices(vertices); water.SetColors(colors); water.SetUVs(0, flow); water.SetUVs(1, foam); water.SetTriangles(tris, 0);
            water.RecalculateNormals(); water.RecalculateBounds();
            var surface = MeshObject("Spring runnel", SaveMesh("Spring runnel", water), Vector3.zero, Vector3.one, "Brook water", group);
            NoShadow(surface); surface.GetComponent<Renderer>().receiveShadows = false;
            MeshObject("Spring runnel stones", SaveMesh("Spring runnel stones", bank.Build("Spring runnel stones")), Vector3.zero, Vector3.one, CraftMat, group);
            NoShadow(MeshObject("Spring runnel ferns", SaveMesh("Spring runnel ferns", plants.Build("Spring runnel ferns")), Vector3.zero, Vector3.one, FoliageMat, group));
        }

        // ---- Everything that already stood where the land now rises: trees go up onto it (a tree right on the rim steps
        // back onto the top), and loose ground dressing that the rise now buries is cleared away.
        static void RaiseOntoHighland(Transform woods)
        {
            if (!woods) return;
            var trunks = new List<Transform>(); var crowns = new List<Transform>(); var buried = new List<GameObject>();
            foreach (Transform node in woods.GetComponentsInChildren<Transform>(true))
            {
                if (node.name == "Tree trunk") trunks.Add(node);
                else if (node.name == "Tree crown") crowns.Add(node);
            }
            foreach (Transform trunk in trunks)
            {
                Vector3 at = trunk.position;
                float into = IntoHighland(at.x, at.z, out float tall, out Rise rise);
                Transform crown = crowns.Find(c => Vector2.Distance(new Vector2(c.position.x, c.position.z), new Vector2(at.x, at.z)) < .1f);
                Vector3 shift = Vector3.zero;
                // On the rim, or in the way of the steps: moved back onto the top.
                if (rise != null && into > -1.1f && into < 1.2f && tall > .4f)
                {
                    rise.Locate(at.x, at.z, out float along, out float d);
                    Vector3 onTop = rise.At(along, 1.4f, 0f);
                    shift = new Vector3(onTop.x - at.x, 0f, onTop.z - at.z);
                }
                if (OnSteps(at + shift, .9f) && rise != null)
                {
                    rise.Locate(at.x, at.z, out float along, out _);
                    Vector3 onTop = rise.At(along, 2.2f, 0f);
                    shift = new Vector3(onTop.x - at.x, 0f, onTop.z - at.z);
                }
                Vector3 moved = at + shift;
                float foot = trunk.position.y - trunk.localScale.y, ground = HighlandHeight(moved.x, moved.z);
                Vector3 delta = shift + Vector3.up * (ground - foot);
                trunk.position += delta;
                if (crown) crown.position += delta;
            }
            // Bushes, flowers and the like the land has swallowed.
            foreach (Transform child in woods)
            {
                if (child.name == "Tree trunk" || child.name == "Tree crown" || child.name == "Homestead trees") continue;
                if (child.GetComponentInChildren<Collider>(true) || child.GetComponentInChildren<MonoBehaviour>(true)) continue;
                var shapes = child.GetComponentsInChildren<Renderer>(true);
                if (shapes.Length == 0) continue;
                Bounds size = shapes[0].bounds;
                foreach (Renderer shape in shapes) size.Encapsulate(shape.bounds);
                if (size.size.x > 3f || size.size.z > 3f) continue;
                if (HighlandHeight(size.center.x, size.center.z) > .25f || OnSteps(size.center, .4f)) buried.Add(child.gameObject);
            }
            foreach (GameObject go in buried) Object.DestroyImmediate(go);
        }
        /// <summary>Boxes over the highland and its steps, for what must not be tilled or built there.</summary>
        static List<Bounds> HighlandBounds()
        {
            var boxes = new List<Bounds>();
            foreach (Rise rise in Rises)
                for (float along = rise.from; along <= rise.to; along += 1.5f)
                {
                    if (rise.Tall(along) < .2f) continue;
                    float deep = rise.top + rise.slope + .3f;
                    Vector3 near = rise.At(along, -.4f, 0f), far = rise.At(along, deep, 0f);
                    var b = new Bounds(near, Vector3.zero);
                    b.Encapsulate(far); b.Expand(new Vector3(1.6f, 0f, 1.6f));
                    boxes.Add(new Bounds(new Vector3(b.center.x, .5f, b.center.z), new Vector3(b.size.x, 2f, b.size.z)));
                }
            for (int i = 0; i < HighlandSteps.Length; i++)
            {
                StepFlight(i, out Vector3 foot, out Vector3 top, out Vector3 across, out _);
                var b = new Bounds(foot, Vector3.zero);
                b.Encapsulate(top); b.Encapsulate(foot + across * HighlandSteps[i].width * .5f); b.Encapsulate(top - across * HighlandSteps[i].width * .5f);
                b.Expand(new Vector3(1.2f, 0f, 1.2f));
                boxes.Add(new Bounds(new Vector3(b.center.x, .5f, b.center.z), new Vector3(b.size.x, 2f, b.size.z)));
            }
            return boxes;
        }
    }
}
