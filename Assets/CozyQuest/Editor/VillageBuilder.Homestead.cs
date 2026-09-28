using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static CozyQuest.Editor.Sculpt;
using Object = UnityEngine.Object;

namespace CozyQuest.Editor
{
    // The starter homestead: the cottage and its garden, a small workshop, a brook from a spring by the mine down to the
    // pond with a footbridge on the east path, trodden flagstone paths with soft verges, the woods round it all, and an
    // open yard left clear for the player's own furniture. The plan below is the one place these are laid out; paths,
    // scatter, trees, farming and the hammer all read it. See Documentation/ART_DIRECTION.md, "Starter homestead".
    public static partial class VillageBuilder
    {
        const string HomesteadGroup = "Starter homestead";

        // ---- The plan, in world metres (x east, z north).
        // Each path is a spine and a half width. The village lane follows the old stepping stones: the south gate, the
        // green, then up to the mine. The east path is cut where the footbridge carries it over the brook.
        static readonly (string name, float half, Vector2[] spine)[] PathPlan =
        {
            ("Village lane", 1f, new[]{ V(.1f, -19f), V(.3f, -14.5f), V(-.2f, -9.5f), V(.25f, -4.5f), V(0f, .5f), V(.15f, 5.5f), V(.75f, 9f), V(2.9f, 11.9f), V(5.2f, 15.2f), V(6.9f, 16.7f) }),
            ("Cottage path", .62f, new[]{ V(-.6f, 1f), V(-3.3f, 1.2f), V(-5.9f, .9f), V(-8f, 1.1f) }),
            ("Garden path", .6f, new[]{ V(-.7f, -6f), V(-2.9f, -5.85f), V(-4.9f, -6.05f) }),
            ("East path", .75f, new[]{ V(.7f, 5f), V(3.4f, 4.85f), V(6.1f, 5.2f), V(8.8f, 5.75f), V(11.8f, 6.05f) }),
            ("East path", .75f, new[]{ V(15.8f, 6.2f), V(18.4f, 6.55f), V(21f, 6.95f), V(23.3f, 7.1f) }),
            ("Workshop path", .7f, new[]{ V(.9f, 9.7f), V(-1.9f, 11.1f), V(-4.8f, 12.1f), V(-7.9f, 12.45f) }),
        };
        // The brook rises in a rocky spring under the northern trees and runs south into the pond.
        static readonly Vector2[] BrookPlan = { V(16.45f, 21.25f), V(16.4f, 20.2f), V(16f, 18.2f), V(15f, 16f), V(15.5f, 13.4f), V(14.6f, 10.8f), V(13.7f, 8.4f), V(13.8f, 6.1f), V(13.1f, 4.1f), V(12.45f, 2.2f) };
        const float BrookBank = .8f, SpringRadius = 1.05f;
        static readonly Vector2 SpringAt = new Vector2(16.4f, 20.2f);
        // The footbridge on the east path, from its west foot to its east foot.
        static readonly Vector2 BridgeFrom = new Vector2(11.8f, 6.05f), BridgeTo = new Vector2(15.8f, 6.2f);
        const float BridgeWidth = 1.5f, BridgeRise = .42f;
        // The workshop: an open-fronted timber shed facing the yard, and its work yard round it.
        static readonly Vector3 WorkshopAt = new Vector3(-8f, 0f, 15.1f);
        const float WorkshopWidth = 4.8f, WorkshopDepth = 3.4f;
        static readonly Rect WorkshopGrounds = Rect.MinMaxRect(-11.3f, 12.9f, -4.4f, 17.7f);
        // Open, level meadow between the workshop and the lane, left clear for the player's furniture.
        static readonly Rect HomesteadYard = Rect.MinMaxRect(-4.3f, 12.8f, 1.6f, 18.8f);

        static List<Vector2>[] pathLines;
        static List<Vector2> brookLine;
        static List<Vector2>[] PathLines
        {
            get
            {
                if (pathLines != null) return pathLines;
                pathLines = new List<Vector2>[PathPlan.Length];
                for (int i = 0; i < PathPlan.Length; i++) pathLines[i] = Smooth(PathPlan[i].spine, .3f);
                return pathLines;
            }
        }
        static List<Vector2> BrookLine => brookLine ??= Smooth(BrookPlan, .3f);
        /// <summary>Half the brook's water across, 0 at the spring to 1 at the pond: it widens as it goes, and pools at the spring.</summary>
        static float BrookHalf(float along)
        {
            // The pool is a circle round the spring, a spring's radius down the line from its head.
            float metres = along * (BrookLine.Count - 1) * .3f, off = metres - SpringRadius;
            float pool = Mathf.Abs(off) < SpringRadius ? Mathf.Sqrt(SpringRadius * SpringRadius - off * off) : 0f;
            return Mathf.Max(Mathf.Lerp(.45f, .78f, along), pool);
        }

        // Catmull-Rom through the points, then resampled every `step` metres.
        static List<Vector2> Smooth(Vector2[] points, float step)
        {
            var dense = new List<Vector2>();
            for (int i = 0; i < points.Length - 1; i++)
            {
                Vector2 p0 = points[Mathf.Max(i - 1, 0)], p1 = points[i], p2 = points[i + 1], p3 = points[Mathf.Min(i + 2, points.Length - 1)];
                for (int k = 0; k < 20; k++)
                {
                    float t = k / 20f, t2 = t * t, t3 = t2 * t;
                    dense.Add(.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (3f * p1 - p0 - 3f * p2 + p3) * t3));
                }
            }
            dense.Add(points[points.Length - 1]);
            var even = new List<Vector2> { dense[0] };
            float carried = 0f;
            for (int i = 1; i < dense.Count; i++)
            {
                Vector2 a = dense[i - 1], b = dense[i];
                float length = Vector2.Distance(a, b);
                while (length > 0f && carried + length >= step)
                {
                    a = Vector2.Lerp(a, b, (step - carried) / length); even.Add(a);
                    length = Vector2.Distance(a, b); carried = 0f;
                }
                carried += length;
            }
            if (Vector2.Distance(even[even.Count - 1], points[points.Length - 1]) > step * .4f) even.Add(points[points.Length - 1]);
            else even[even.Count - 1] = points[points.Length - 1];
            return even;
        }
        /// <summary>How far p is from the line, and how far along it (0 to 1) the nearest point is.</summary>
        static float FromLine(Vector2 p, IList<Vector2> line, out float along)
        {
            float best = float.MaxValue; along = 0f;
            for (int i = 0; i < line.Count - 1; i++)
            {
                Vector2 a = line[i], ab = line[i + 1] - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
                float d = Vector2.Distance(p, a + ab * t);
                if (d < best) { best = d; along = (i + t) / (line.Count - 1); }
            }
            return best;
        }
        static Vector2 Across(IList<Vector2> line, int i)
        {
            Vector2 d = (line[Mathf.Min(i + 1, line.Count - 1)] - line[Mathf.Max(i - 1, 0)]).normalized;
            return new Vector2(d.y, -d.x);
        }
        // extra is added to each path's half width: negative lets ground detail crowd onto the verge.
        static bool NearPath(float x, float z, float extra)
        {
            var p = new Vector2(x, z);
            for (int i = 0; i < PathPlan.Length; i++) if (FromLine(p, PathLines[i], out _) < PathPlan[i].half + extra) return true;
            return false;
        }
        static bool InBrook(float x, float z, float margin)
        {
            var p = new Vector2(x, z);
            if (Vector2.Distance(p, SpringAt) < SpringRadius + BrookBank + 1.2f + margin) return true;
            return FromLine(p, BrookLine, out float along) < BrookHalf(along) + BrookBank + margin;
        }
        static bool OnBridge(float x, float z, float margin)
        {
            Vector2 along = BridgeTo - BridgeFrom, p = new Vector2(x, z) - BridgeFrom;
            float t = Vector2.Dot(p, along.normalized), side = Mathf.Abs(Vector2.Dot(p, new Vector2(along.y, -along.x).normalized));
            return t > -margin && t < along.magnitude + margin && side < BridgeWidth * .5f + .2f + margin;
        }
        /// <summary>Boxes over the stone band of every path, a little under a metre apart, for what must not be dug or built there.</summary>
        static List<Bounds> PathBounds(float grow)
        {
            var boxes = new List<Bounds>();
            for (int n = 0; n < PathPlan.Length; n++)
            {
                List<Vector2> line = PathLines[n];
                float reach = (PathPlan[n].half + grow) * 2f;
                for (int i = 0; i < line.Count; i += 3) boxes.Add(new Bounds(new Vector3(line[i].x, .5f, line[i].y), new Vector3(reach, 2f, reach)));
                boxes.Add(new Bounds(new Vector3(line[line.Count - 1].x, .5f, line[line.Count - 1].y), new Vector3(reach, 2f, reach)));
            }
            return boxes;
        }
        static bool Inside(Rect area, float x, float z, float margin) => x > area.xMin - margin && x < area.xMax + margin && z > area.yMin - margin && z < area.yMax + margin;
        /// <summary>The homestead's built and watery ground: the brook and its spring, the bridge and the workshop.</summary>
        static bool HomesteadFeature(float x, float z, float margin) => InBrook(x, z, margin) || OnBridge(x, z, margin) || Inside(WorkshopGrounds, x, z, margin);
        static bool InYard(float x, float z, float margin) => Inside(HomesteadYard, x, z, margin);

        // ---- Applying it. The golden-hour pass (and Build) call these in order; the menu runs that pass.
        [MenuItem("CozyQuest/Build starter homestead")]
        public static void ApplyStarterHomestead()
        {
            ApplyGoldenHourArt();
            File.WriteAllText("Library/CozyQuestHomestead.result", "PASS: Starter homestead applied to SampleScene.\n");
        }
        /// <summary>Before the gameplay install steps: the lanes, the village's props, the mine and the fences in their
        /// crafted forms, so the farming, the hammer and the ground map measure the new shapes.</summary>
        static void ReshapeHomestead()
        {
            pathLines = null; brookLine = null; rises = null; springLine = null;
            Transform lanes = parent.Find("Stone lanes");
            if (lanes) Object.DestroyImmediate(lanes.gameObject);
            Transform verges = parent.Find("Lane verges");
            if (verges) Object.DestroyImmediate(verges.gameObject);
            BuildPaths();
            Transform details = parent.Find("Village details");
            if (details) Object.DestroyImmediate(details.gameObject);
            BuildDetails();
            Transform mine = parent.Find("Old forest mine");
            if (mine) Object.DestroyImmediate(mine.gameObject);
            BuildCave();
            Transform cottage = parent.Find("Timber cottage");
            if (cottage)
            {
                var stale = new List<GameObject>();
                foreach (Transform child in cottage) if (child.name == "Fence post" || child.name == "Fence rail" || child.name == "Split-rail fence") stale.Add(child.gameObject);
                foreach (GameObject go in stale) Object.DestroyImmediate(go);
                Fence(new Vector3(-12, 0, 0), new Vector3(-12, 0, 9), cottage);
                Fence(new Vector3(-12, 0, 9), new Vector3(-4, 0, 9), cottage);
                ResculptWildflowers(cottage);
                FurnishCottage(cottage);
            }
            // A default cube an earlier pass left at the scene's root, half sunk in the village lane (commit 026a752).
            foreach (GameObject top in SceneManager.GetActiveScene().GetRootGameObjects())
                if (top.name == "Cube" && Vector3.Distance(top.transform.position, new Vector3(0f, 0f, 2f)) < .01f && top.GetComponents<Component>().Length == 4
                    && top.GetComponent<MeshFilter>() && top.GetComponent<MeshFilter>().sharedMesh && top.GetComponent<MeshFilter>().sharedMesh.name == "Cube")
                    Object.DestroyImmediate(top);
            Transform woods = parent.Find("Forest and meadow");
            if (woods)
            {
                // Nothing grows where the brook, the bridge, the workshop and the yard now are; new trees stand beside them.
                var gone = new List<GameObject>();
                foreach (Transform child in woods)
                {
                    Vector3 at = child.position;
                    if ((child.name == "Tree trunk" || child.name == "Tree crown") && (HomesteadFeature(at.x, at.z, .9f) || InYard(at.x, at.z, 1.2f) || NearPath(at.x, at.z, .5f))) gone.Add(child.gameObject);
                    else if (child.name == "Wildflower" && (HomesteadFeature(at.x, at.z, .2f) || InYard(at.x, at.z, 0f) || NearPath(at.x, at.z, .1f))) gone.Add(child.gameObject);
                }
                foreach (GameObject go in gone) Object.DestroyImmediate(go);
                Transform planted = woods.Find("Homestead trees");
                if (planted) Object.DestroyImmediate(planted.gameObject);
                PlantHomesteadTrees(woods);
                ResculptWildflowers(woods);
                // Trees where the land now rises stand on it; what it buries goes.
                RaiseOntoHighland(woods);
            }
        }
        /// <summary>After the install steps: the brook, the bridge and the workshop, and the ground cleared under them.</summary>
        static void BuildHomestead(VillagePlayer player)
        {
            Transform root = FreshArt(parent, HomesteadGroup);
            var belt = player ? player.GetComponent<PlayerToolbelt>() : null;
            MeadowFarming field = belt && belt.field ? belt.field : parent.GetComponentInChildren<MeadowFarming>(true);
            BuildBrook(root);
            BuildFootbridge(root);
            BuildWorkshop(root);
            BuildHighland(root);
            ClearHomesteadGround(field);
            List<Bounds> keep = HomesteadKeep();
            if (field)
            {
                var protectedGround = new List<Bounds>(field.protectedGround);
                foreach (Bounds b in keep) if (!protectedGround.Contains(b)) protectedGround.Add(b);
                field.protectedGround = protectedGround.ToArray();
                EditorUtility.SetDirty(field);
            }
            var world = parent.GetComponentInChildren<BuildWorld>(true);
            if (world)
            {
                var clear = new List<Bounds>(world.keepClear);
                foreach (Bounds b in keep) if (!clear.Contains(b)) clear.Add(b);
                world.keepClear = clear.ToArray();
                EditorUtility.SetDirty(world);
            }
        }

        /// <summary>Nothing is tilled, dug or built in the water, on the bridge, in the workshop, or on the highland and its
        /// steps. Every path that resets the protected ground adds these back.</summary>
        static List<Bounds> HomesteadKeep()
        {
            var keep = new List<Bounds>();
            List<Vector2> line = BrookLine;
            for (int i = 0; i < line.Count; i += 4)
            {
                float reach = BrookHalf(i / (float)(line.Count - 1)) + BrookBank + .2f;
                keep.Add(new Bounds(new Vector3(line[i].x, .5f, line[i].y), new Vector3(reach * 2f, 2f, reach * 2f)));
            }
            keep.Add(new Bounds(new Vector3(SpringAt.x, .5f, SpringAt.y + .5f), new Vector3(4.6f, 2f, 4.4f)));
            Vector2 bridgeMid = (BridgeFrom + BridgeTo) * .5f;
            keep.Add(new Bounds(new Vector3(bridgeMid.x, .5f, bridgeMid.y), new Vector3((BridgeTo - BridgeFrom).magnitude + .6f, 2f, BridgeWidth + .6f)));
            keep.Add(new Bounds(new Vector3(WorkshopAt.x, .5f, WorkshopAt.z), new Vector3(WorkshopWidth + .5f, 2f, WorkshopDepth + .5f)));
            // Nor on the highland, its cliffs or its steps: its ground is not the meadow's.
            keep.AddRange(HighlandBounds());
            return keep;
        }

        /// <summary>Lists every renderer in the village still drawn with a primitive (Unity's cube, sphere, cylinder or
        /// capsule, or the soft rounded box), grouped by where it is, to Library/CozyQuestPrimitives.txt.</summary>
        [MenuItem("CozyQuest/Audit placeholder primitives")]
        public static void AuditPrimitives()
        {
            parent = GameObject.Find("Willowmere Village")?.transform;
            var lines = new List<string>(); var groups = new SortedDictionary<string, int>();
            if (parent)
                foreach (MeshFilter filter in parent.GetComponentsInChildren<MeshFilter>(true))
                {
                    Mesh mesh = filter.sharedMesh;
                    if (!mesh || filter.GetComponentInParent<Canvas>(true)) continue;
                    bool primitive = mesh.name == "Soft rounded box" || mesh.name == "Cube" || mesh.name == "Sphere" || mesh.name == "Cylinder" || mesh.name == "Capsule";
                    if (!primitive) continue;
                    string path = filter.name; Transform up = filter.transform.parent;
                    while (up && up != parent) { path = up.name + "/" + path; up = up.parent; }
                    string group = path.Contains("/") ? path.Substring(0, path.IndexOf('/')) : path;
                    groups[group] = groups.TryGetValue(group, out int count) ? count + 1 : 1;
                    lines.Add(path + " (" + mesh.name + ") at " + filter.transform.position.ToString("F1") + (filter.gameObject.activeInHierarchy ? "" : " [inactive]"));
                }
            var report = new List<string> { "Renderers still drawn with a primitive mesh, by group:" };
            foreach (var entry in groups) report.Add("  " + entry.Key + ": " + entry.Value);
            report.Add(""); report.AddRange(lines);
            File.WriteAllLines("Library/CozyQuestPrimitives.txt", report);
            Debug.Log("CozyQuest: " + lines.Count + " primitive renderers listed in Library/CozyQuestPrimitives.txt");
        }

        // ---- Clearing the ground under the new things: grass, flowers, pebbles and leaves go, the meadow keeps its colour.
        static void ClearHomesteadGround(MeadowFarming field)
        {
            bool Built(Vector3 p) => HomesteadFeature(p.x, p.z, .15f) || NearPathInner(p.x, p.z);
            bool Tall(Vector3 p) => Built(p) || InYard(p.x, p.z, .3f) || NearPath(p.x, p.z, .15f);
            var carpets = new List<MeshFilter>();
            foreach (MeshFilter filter in parent.GetComponentsInChildren<MeshFilter>(true))
            {
                string n = filter.name;
                if (n == "Ground grass" || n.StartsWith("Meadow ribbon") || n == "Ground shading" || n == "Pebbles" || n == "Fallen leaves") carpets.Add(filter);
            }
            foreach (MeshFilter filter in carpets)
            {
                Mesh mesh = filter.sharedMesh;
                if (!mesh) continue;
                var vertices = mesh.vertices; var triangles = mesh.triangles; var kept = new List<int>(triangles.Length);
                bool changed = false;
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    bool inside = false;
                    for (int j = 0; j < 3 && !inside; j++) inside = Built(filter.transform.TransformPoint(vertices[triangles[i + j]]));
                    if (inside) { changed = true; continue; }
                    kept.Add(triangles[i]); kept.Add(triangles[i + 1]); kept.Add(triangles[i + 2]);
                }
                if (!changed) continue;
                mesh.SetTriangles(kept, 0);
                EditorUtility.SetDirty(mesh);
            }
            var gone = new List<GameObject>();
            foreach (Transform node in parent.GetComponentsInChildren<Transform>(true))
                if ((node.name == "Grass patch" || node.name == "Wildflower" || node.name == "Leafy bush") && Tall(node.position))
                    gone.Add(node.gameObject);
            foreach (GameObject go in gone) if (go) Object.DestroyImmediate(go);
            if (!field) return;
            var tufts = new List<Transform>();
            foreach (Transform tuft in field.tufts) if (tuft) tufts.Add(tuft);
            field.tufts = tufts.ToArray();
            EditorUtility.SetDirty(field);
        }
        // The stone middle of a path, where no blade grows; its verge keeps a few.
        static bool NearPathInner(float x, float z)
        {
            var p = new Vector2(x, z);
            for (int i = 0; i < PathPlan.Length; i++) if (FromLine(p, PathLines[i], out _) < PathPlan[i].half * .72f) return true;
            return false;
        }

        // ---- The paths: trodden earth with its own soft verge into the meadow, laid with flagstones that thin out
        // towards the edges. One mesh for every 2.4 m, placed at its middle and turned along the path, so the ground map,
        // the farming and the hammer each see a snug box round it.
        static void BuildNaturalPaths(Transform group)
        {
            var rng = new System.Random(1407);
            for (int n = 0; n < PathPlan.Length; n++)
            {
                List<Vector2> line = PathLines[n];
                float half = PathPlan[n].half;
                int segments = line.Count - 1, pieces = Mathf.Max(1, Mathf.RoundToInt(segments / 8f));
                for (int piece = 0; piece < pieces; piece++)
                {
                    int start = segments * piece / pieces, end = segments * (piece + 1) / pieces;
                    Vector2 a = line[start], b = line[end], mid = (a + b) * .5f;
                    float yaw = Mathf.Atan2(b.x - a.x, b.y - a.y) * Mathf.Rad2Deg;
                    var frame = Matrix4x4.TRS(new Vector3(mid.x, 0f, mid.y), Quaternion.Euler(0f, yaw, 0f), Vector3.one);
                    // Cozy Crafted flagstones: soft creases, each stone's colour nudged; they lie flat, so no light-to-dark.
                    var s = Crafted(3541 + n * 97 + piece, false); s.place = frame.inverse;
                    // Only the lane's south end and the east path's far end run out into the meadow; the rest meet something.
                    PathPiece(s, line, start, end, half, rng, n == 0 && start == 0, n == 4 && end == line.Count - 1);
                    string title = PathPlan[n].name + " " + n + "-" + (piece + 1);
                    var go = MeshObject(PathPlan[n].name, SaveMesh(title, s.Build(title)), new Vector3(mid.x, 0f, mid.y), Vector3.one, CraftMat, group);
                    go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                    NoShadow(go);
                }
            }
        }
        static void PathPiece(Sculpt s, List<Vector2> line, int start, int end, float half, System.Random rng, bool openStart, bool openEnd, float stones = 1f)
        {
            // The earth: five strips across, the meadow's own colour at the rim so it melts into the grass.
            float[] across = { -half - .38f, -half - .02f, -half * .55f, 0f, half * .55f, half + .02f, half + .38f };
            float[] meadow = { 1f, .55f, 0f, 0f, 0f, .55f, 1f }, lift = { .004f, .011f, .015f, .016f, .015f, .011f, .004f };
            var ids = new int[end - start + 1, across.Length];
            for (int i = start; i <= end; i++)
            {
                Vector2 c = line[i], side = Across(line, i);
                // The very ends of a path fade out rather than stopping square.
                float fade = Mathf.Min(openStart ? Mathf.InverseLerp(0, 3, i) : 1f, openEnd ? Mathf.InverseLerp(line.Count - 1, line.Count - 4, i) : 1f);
                for (int k = 0; k < across.Length; k++)
                {
                    float wobble = (Mathf.PerlinNoise(c.x * 1.3f + k, c.y * 1.3f) - .5f) * .22f;
                    Vector2 p = c + side * (across[k] + (k == 0 || k == across.Length - 1 ? wobble : wobble * .5f));
                    Color grass = MeadowTone(p.x, p.y);
                    Color earth = Mix(ArtPalette.EarthWorn, ArtPalette.EarthPath, Mathf.PerlinNoise(p.x * .9f, p.y * .9f));
                    Color col = Mix(grass, Mix(earth, grass, meadow[k]), fade);
                    ids[i - start, k] = s.Point(new Vector3(p.x, lift[k], p.y), col);
                }
            }
            for (int i = 0; i < end - start; i++)
                for (int k = 0; k < across.Length - 1; k++) s.Quad(ids[i, k], ids[i + 1, k], ids[i + 1, k + 1], ids[i, k + 1]);
            // Flagstones, packed in the middle and scattered at the edges; each a soft, flat, rounded slab.
            var placed = new List<Vector3>();
            float length = (end - start) * .3f;
            int tries = Mathf.RoundToInt(length * half * 26f * stones);
            for (int t = 0; t < tries; t++)
            {
                float u = Range(rng, start, end);
                int i = Mathf.Min(Mathf.FloorToInt(u), line.Count - 2);
                Vector2 c = Vector2.Lerp(line[i], line[i + 1], u - i), side = Across(line, i);
                float fade = Mathf.Min(openStart ? Mathf.InverseLerp(0, 4, u) : 1f, openEnd ? Mathf.InverseLerp(line.Count - 1, line.Count - 5, u) : 1f);
                float off = Range(rng, -half * .92f, half * .92f);
                if (rng.NextDouble() > (1f - Mathf.Pow(Mathf.Abs(off) / half, 3f) * .7f) * fade) continue;
                float r = Range(rng, .2f, .31f) * Mathf.Lerp(1f, .72f, Mathf.Abs(off) / half);
                Vector2 p = c + side * off;
                bool clash = false;
                foreach (Vector3 o in placed) if (Vector2.Distance(p, new Vector2(o.x, o.y)) < (r + o.z) * .86f) { clash = true; break; }
                if (clash) continue;
                placed.Add(new Vector3(p.x, p.y, r));
                Color stone = Shade(Mix(Mix(ArtPalette.StoneWarm, ArtPalette.StoneCool, (float)rng.NextDouble()), ArtPalette.StonePale, Range(rng, 0f, .15f)), Range(rng, .84f, .98f)).Gloss(.1f);
                bool mossy = rng.NextDouble() < .18;
                Matrix4x4 keep = s.place;
                s.place = keep * Matrix4x4.TRS(new Vector3(p.x, .018f, p.y), Quaternion.Euler(Range(rng, -2.5f, 2.5f), Range(rng, 0f, 360f), Range(rng, -2.5f, 2.5f)), Vector3.one);
                s.Pillow(Vector3.zero, new Vector3(r, Range(rng, .03f, .045f), r * Range(rng, .72f, 1f)), Range(rng, 2.6f, 3.6f), 10, 5,
                    d => d.y > .5f ? (mossy && d.x > .3f ? Mix(stone, ArtPalette.StoneMoss, .45f) : Shade(stone, 1.06f)) : Shade(stone, .82f));
                s.place = keep;
            }
            // Pebbles and a few blades along the verge break the edge up.
            for (int t = 0; t < Mathf.RoundToInt(length * 3f); t++)
            {
                float u = Range(rng, start, end);
                int i = Mathf.Min(Mathf.FloorToInt(u), line.Count - 2);
                Vector2 c = Vector2.Lerp(line[i], line[i + 1], u - i), side = Across(line, i);
                float sign = rng.NextDouble() < .5 ? -1f : 1f;
                Vector2 p = c + side * sign * (half + Range(rng, -.1f, .25f));
                if (rng.NextDouble() < .5)
                {
                    float size = Range(rng, .03f, .07f);
                    Color pebble = Mix(ArtPalette.StoneCool, ArtPalette.StoneWarm, (float)rng.NextDouble()).Gloss(.08f);
                    s.Blob(new Vector3(p.x, .015f, p.y), new Vector3(size, size * .6f, size * Range(rng, .8f, 1.3f)), 7, 4, rng, d => d.y > .3f ? Shade(pebble, 1.08f) : pebble, .12f);
                }
                else
                {
                    Color root = ArtPalette.GrassDeep, tip = Mix(ArtPalette.GrassLight, ArtPalette.GrassSun, (float)rng.NextDouble());
                    for (int k = 0; k < 4; k++)
                    {
                        float h = Range(rng, .1f, .2f), turn = Range(rng, 0f, 6.28f);
                        var dir = new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn));
                        var foot = new Vector3(p.x, 0f, p.y) + dir * .03f;
                        s.Leaf(Curve(foot, foot + Vector3.up * h * .6f, foot + Vector3.up * h + dir * h * .35f, 4), dir, q => .012f * (1f - q * .85f), .1f, (q, e) => Mix(root, tip, q));
                    }
                }
            }
        }
    }
}
