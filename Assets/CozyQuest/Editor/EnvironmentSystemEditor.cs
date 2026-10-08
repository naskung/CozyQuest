using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace CozyQuest.Editor
{
    // The environment's Inspector: scan the map, preview the whole of it in the Scene view, refresh it when the map grows,
    // regenerate a chunk or all, clear the preview, and see what the scan found. The preview (EnvironmentPreview) is only
    // for the editor: it is never saved and goes when Play starts; in play the streamed world grows the same chunks.
    [CustomEditor(typeof(EnvironmentSystem))]
    public sealed class EnvironmentSystemEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            var env = (EnvironmentSystem)target;
            DrawDefaultInspector();
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Whole map", EditorStyles.boldLabel);
            using (new EditorGUI.DisabledScope(Application.isPlaying))
            {
                if (GUILayout.Button("Scan Whole Map")) { env.Scan(); Mark(env); }
                if (GUILayout.Button("Generate Whole Map")) { EnvironmentPreview.Generate(env, false); Mark(env); }
                if (GUILayout.Button("Refresh World Bounds")) { EnvironmentPreview.Refresh(env); Mark(env); }
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Regenerate Selected Chunk")) { EnvironmentPreview.Regenerate(env, env.selectedChunk); Mark(env); }
                    if (GUILayout.Button("Pick chunk at Scene view", GUILayout.Width(170f)) && SceneView.lastActiveSceneView)
                    { env.selectedChunk = WorldGrid.ChunkOf(SceneView.lastActiveSceneView.pivot); Mark(env); }
                }
                if (GUILayout.Button("Regenerate Whole Map")) { EnvironmentPreview.Generate(env, true); Mark(env); }
                if (GUILayout.Button("Clear Generated Environment")) { EnvironmentPreview.Clear(env); Mark(env); }
            }
            EditorGUILayout.Space();
            EditorGUILayout.HelpBox(EnvironmentPreview.Report(env), MessageType.None);
        }
        static void Mark(EnvironmentSystem env)
        {
            EditorUtility.SetDirty(env);
            if (!Application.isPlaying) EditorSceneManager.MarkSceneDirty(env.gameObject.scene);
            SceneView.RepaintAll();
        }
    }

    [InitializeOnLoad]
    public static class EnvironmentPreview
    {
        const string RootName = "Environment preview (editor only)";
        static EnvironmentPreview()
        {
            // Gone before Play (the streamed world grows the real thing), back after it.
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.ExitingEditMode) Destroy();
                else if (state == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += Rebuild;
            };
            EditorSceneManager.sceneOpened += (_, __) => EditorApplication.delayCall += Rebuild;
            EditorApplication.delayCall += Rebuild;
        }
        // The chunks previewed before stay previewed: built again after a reload, a play session or opening the scene.
        static void Rebuild()
        {
            if (Application.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode) return;
            var env = Object.FindAnyObjectByType<EnvironmentSystem>();
            if (!env || env.generated.Count == 0 || Root(false)) return;
            env.Scan();
            foreach (Vector2Int chunk in env.generated) Build(env, chunk);
        }
        static Transform Root(bool make)
        {
            foreach (GameObject go in Resources.FindObjectsOfTypeAll<GameObject>())
                if (go.name == RootName && go.scene.IsValid()) return go.transform;
            if (!make) return null;
            var root = new GameObject(RootName) { hideFlags = HideFlags.DontSave };
            return root.transform;
        }
        static void Destroy() { Transform root = Root(false); if (root) Object.DestroyImmediate(root.gameObject); }
        static ChunkKit Kit(EnvironmentSystem env)
        {
            var streamer = env.GetComponent<WorldStreamer>() ?? Object.FindAnyObjectByType<WorldStreamer>();
            return streamer ? streamer.kit : null;
        }
        static ChunkLayout Grow(ChunkKit kit, Vector2Int chunk) => ChunkLayout.Grow(chunk, kit.trees.Length, kit.bushes.Length, kit.rocks.Length, kit.flowers.Length,
            kit.grassTiles.Length, kit.tufts.Length, kit.pebbles.Length, Mathf.Min(kit.berryBushes.Length, Berries.All.Length), kit.details != null ? kit.details.Length : 0, kit.treeFamily);

        /// <summary>Every chunk of the map previewed (again, when <paramref name="fresh"/>, from nothing).</summary>
        public static void Generate(EnvironmentSystem env, bool fresh)
        {
            env.Scan();
            if (fresh) Clear(env);
            var chunks = new List<Vector2Int>(env.Chunks());
            try
            {
                for (int i = 0; i < chunks.Count; i++)
                {
                    if (EditorUtility.DisplayCancelableProgressBar("Environment", "Growing chunk " + chunks[i] + " (" + (i + 1) + " of " + chunks.Count + ")", i / (float)chunks.Count)) break;
                    Build(env, chunks[i]);
                    if (!env.generated.Contains(chunks[i])) env.generated.Add(chunks[i]);
                }
            }
            finally { EditorUtility.ClearProgressBar(); }
        }
        /// <summary>Scans the map again; previews the chunks it has grown by, and only the old chunks whose growth changed
        /// (those at the old edge, where the woods closed in).</summary>
        public static int Refresh(EnvironmentSystem env)
        {
            ChunkKit kit = Kit(env);
            var before = new Dictionary<Vector2Int, int>();
            if (kit) foreach (Vector2Int c in env.generated) before[c] = Fingerprint(Grow(kit, c));
            env.Scan();
            var have = new HashSet<Vector2Int>(env.Chunks());
            int built = 0;
            env.generated.RemoveAll(c => { if (have.Contains(c)) return false; Remove(c); return true; });
            foreach (Vector2Int c in env.Chunks())
            {
                bool had = env.generated.Contains(c);
                if (had && kit && before.TryGetValue(c, out int print) && print == Fingerprint(Grow(kit, c))) continue;
                Build(env, c); built++;
                if (!had) env.generated.Add(c);
            }
            return built;
        }
        public static void Regenerate(EnvironmentSystem env, Vector2Int chunk)
        {
            env.Scan();
            if (!WorldGrid.Exists(chunk)) { Debug.LogWarning("CozyQuest: chunk " + chunk + " is not on the map."); return; }
            Build(env, chunk);
            if (!env.generated.Contains(chunk)) env.generated.Add(chunk);
        }
        public static void Clear(EnvironmentSystem env) { Destroy(); env.generated.Clear(); }

        static int Fingerprint(ChunkLayout l)
        {
            unchecked
            {
                int h = l.trees.Count * 31 + l.bushes.Count * 7 + l.rocks.Count * 3 + l.flowers.Count + l.tufts.Count * 5 + l.berries.Count * 11 + l.details.Count * 13;
                foreach (ChunkLayout.Plant p in l.trees) h = h * 17 + p.cell;
                return h;
            }
        }
        static void Remove(Vector2Int chunk)
        {
            Transform root = Root(false);
            Transform old = root ? root.Find(Name(chunk)) : null;
            if (old) Object.DestroyImmediate(old.gameObject);
        }
        static string Name(Vector2Int chunk) => "Chunk " + chunk.x + ", " + chunk.y;

        // One chunk as the Scene view shows it: its ground where the streamed ground lies, its trees as seen from afar, and
        // its bushes, berry bushes, woodland floor, rocks, pebbles, flowers and tall grass.
        static void Build(EnvironmentSystem env, Vector2Int chunk)
        {
            ChunkKit kit = Kit(env);
            if (!kit) { Debug.LogWarning("CozyQuest: no chunk kit to preview the environment with."); return; }
            Remove(chunk);
            ChunkLayout layout = Grow(kit, chunk);
            var node = new GameObject(Name(chunk)) { hideFlags = HideFlags.DontSave };
            node.transform.SetParent(Root(true), false);
            Vector3 origin = WorldGrid.Centre(chunk);
            node.transform.position = origin;
            void Part(string name, Material material, List<CombineInstance> parts, bool shadows)
            {
                if (parts.Count == 0 || !material) return;
                var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)) { hideFlags = HideFlags.DontSave };
                go.transform.SetParent(node.transform, false);
                var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32, hideFlags = HideFlags.DontSave };
                mesh.CombineMeshes(parts.ToArray(), true, true);
                go.GetComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.GetComponent<MeshRenderer>(); r.sharedMaterial = material; r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            }
            CombineInstance At(Mesh mesh, ChunkLayout.Plant p) =>
                new CombineInstance { mesh = mesh, transform = Matrix4x4.TRS(p.at - origin, Quaternion.Euler(0f, p.yaw, 0f), Vector3.one * p.scale) };
            // The ground, a cell every four metres.
            Rect area = layout.area; const float step = 4f;
            int nx = Mathf.RoundToInt(area.width / step), nz = Mathf.RoundToInt(area.height / step);
            var points = new List<Vector3>(); var tints = new List<Color>(); var corners = new List<int>();
            for (int j = 0; j <= nz; j++) for (int i = 0; i <= nx; i++)
            {
                float x = area.xMin + i * step, z = area.yMin + j * step;
                points.Add(new Vector3(x, ChunkLayout.Height(x, z) - .02f, z) - origin); tints.Add(WorldChunk.Tone(x, z));
            }
            for (int j = 0; j < nz; j++) for (int i = 0; i < nx; i++)
            {
                if (!WorldChunk.DrawsGround(area.xMin + (i + .5f) * step, area.yMin + (j + .5f) * step)) continue;
                int a = j * (nx + 1) + i;
                corners.Add(a); corners.Add(a + nx + 1); corners.Add(a + nx + 2); corners.Add(a); corners.Add(a + nx + 2); corners.Add(a + 1);
            }
            if (corners.Count > 0)
            {
                var ground = new Mesh { name = "Ground", indexFormat = IndexFormat.UInt32, hideFlags = HideFlags.DontSave };
                ground.SetVertices(points); ground.SetColors(tints); ground.SetTriangles(corners, 0); ground.RecalculateNormals();
                Part("Ground", kit.ground, new List<CombineInstance>{ new CombineInstance { mesh = ground, transform = Matrix4x4.identity } }, false);
                Object.DestroyImmediate(ground);
            }
            var flora = new List<CombineInstance>();
            foreach (ChunkLayout.Plant p in layout.trees) if (p.variant < kit.farTrees.Length && kit.farTrees[p.variant]) flora.Add(At(kit.farTrees[p.variant], p));
            foreach (ChunkLayout.Plant p in layout.wildwood) if (p.variant < kit.farTrees.Length && kit.farTrees[p.variant]) flora.Add(At(kit.farTrees[p.variant], p));
            foreach (ChunkLayout.Plant p in layout.bushes) if (p.variant < kit.bushes.Length && kit.bushes[p.variant]) flora.Add(At(kit.bushes[p.variant], p));
            foreach (ChunkLayout.Plant p in layout.berries) if (p.variant < kit.berryBushes.Length && kit.berryBushes[p.variant]) flora.Add(At(kit.berryBushes[p.variant], p));
            if (kit.details != null) foreach (ChunkLayout.Plant p in layout.details) if (p.variant < kit.details.Length && kit.details[p.variant]) flora.Add(At(kit.details[p.variant], p));
            Part("Trees and bushes", kit.flora, flora, true);
            var small = new List<CombineInstance>();
            foreach (ChunkLayout.Plant p in layout.flowers) if (p.variant < kit.flowers.Length && kit.flowers[p.variant]) small.Add(At(kit.flowers[p.variant], p));
            foreach (ChunkLayout.Plant p in layout.tufts) if (p.variant < kit.tufts.Length && kit.tufts[p.variant]) small.Add(At(kit.tufts[p.variant], p));
            Part("Flowers and tall grass", kit.grass, small, false);
            var stones = new List<CombineInstance>();
            foreach (ChunkLayout.Plant p in layout.rocks) if (p.variant < kit.rocks.Length && kit.rocks[p.variant]) stones.Add(At(kit.rocks[p.variant], p));
            foreach (ChunkLayout.Plant p in layout.pebbles) if (p.variant < kit.pebbles.Length && kit.pebbles[p.variant]) stones.Add(At(kit.pebbles[p.variant], p));
            Part("Rocks and pebbles", kit.stone, stones, true);
        }

        /// <summary>What the scan found and what the map holds, for the Inspector and Library/CozyQuestEnvironment.txt.</summary>
        public static string Report(EnvironmentSystem env)
        {
            var text = new StringBuilder();
            Rect b = env.worldBounds, area = env.ChunkArea;
            int across = env.chunkMax.x - env.chunkMin.x + 1, deep = env.chunkMax.y - env.chunkMin.y + 1;
            text.AppendLine("World bounds (from the scene): x " + b.xMin.ToString("F1") + " … " + b.xMax.ToString("F1") + ", z " + b.yMin.ToString("F1") + " … " + b.yMax.ToString("F1")
                + "  (" + b.width.ToString("F1") + " × " + b.height.ToString("F1") + " m)");
            text.AppendLine("Chunk size: " + env.chunkSize + " m.  Chunks: " + across + " × " + deep + " = " + env.ChunkCount + "  (x " + env.chunkMin.x + "…" + env.chunkMax.x + ", z " + env.chunkMin.y + "…" + env.chunkMax.y + ")");
            text.AppendLine("Covered: x " + area.xMin.ToString("F0") + " … " + area.xMax.ToString("F0") + ", z " + area.yMin.ToString("F0") + " … " + area.yMax.ToString("F0")
                + "  = " + (area.width * area.height).ToString("N0") + " m² (" + (area.width * area.height / 1e6f).ToString("F3") + " km²); the map itself " + (b.width * b.height).ToString("N0") + " m²");
            bool all = env.CoversAll(out string outside);
            text.AppendLine(all ? "Every piece of ground the scan found lies inside the chunks." : "OUTSIDE the chunks: " + outside);
            text.AppendLine("Ground found (" + env.sources.Count + "):");
            foreach (EnvironmentSystem.Source s in env.sources)
            {
                bool inside = s.bounds.min.x >= area.xMin - .01f && s.bounds.min.z >= area.yMin - .01f && s.bounds.max.x <= area.xMax + .01f && s.bounds.max.z <= area.yMax + .01f;
                text.AppendLine("  " + (inside ? "✓ " : "✗ ") + s.name + " (" + s.kind + "): x " + s.bounds.min.x.ToString("F1") + " … " + s.bounds.max.x.ToString("F1")
                    + ", z " + s.bounds.min.z.ToString("F1") + " … " + s.bounds.max.z.ToString("F1"));
            }
            text.Append("Areas:");
            foreach (EnvironmentSystem.AreaCount a in env.areas) text.Append("  " + a.kind + " " + a.count);
            text.AppendLine();
            text.Append("Previewed in the editor: " + env.generated.Count + " of " + env.ChunkCount + " chunks.");
            return text.ToString();
        }

        /// <summary>Proof that the map may grow without touching code (Library/CozyQuestEnvironmentGrow.request): widen the
        /// streamed ground to 1000 × 1000 m and refresh; put it back and add a Unity terrain past the old edge, raised 2 m,
        /// and refresh; take it away and refresh. Each time: the bounds, the chunks, whether all ground is covered, how
        /// many chunks the refresh rebuilt; on the terrain, whether things grow there at its height. Nothing is saved; the
        /// scene is as it was after. Written to Library/CozyQuestEnvironmentGrow.txt.</summary>
        public static void GrowTest()
        {
            var env = Object.FindAnyObjectByType<EnvironmentSystem>();
            var text = new StringBuilder();
            if (!env) { File.WriteAllText("Library/CozyQuestEnvironmentGrow.result", "FAIL: no EnvironmentSystem\n"); return; }
            ChunkKit kit = Kit(env);
            Rect saved = env.streamedArea;
            var savedGenerated = new List<Vector2Int>(env.generated);
            bool ok = true;
            string Line(string what, int rebuilt) =>
                what + ": bounds x " + env.worldBounds.xMin.ToString("F0") + "…" + env.worldBounds.xMax.ToString("F0") + ", z " + env.worldBounds.yMin.ToString("F0") + "…" + env.worldBounds.yMax.ToString("F0")
                + " (" + env.worldBounds.width.ToString("F0") + " × " + env.worldBounds.height.ToString("F0") + " m); " + (env.chunkMax.x - env.chunkMin.x + 1) + " × " + (env.chunkMax.y - env.chunkMin.y + 1)
                + " = " + env.ChunkCount + " chunks of " + env.chunkSize + " m; all ground covered: " + env.CoversAll(out _) + (rebuilt >= 0 ? "; refresh rebuilt " + rebuilt + " chunks" : "");
            try
            {
                Generate(env, true);
                int before = env.ChunkCount;
                text.AppendLine(Line("As it is", -1));
                env.streamedArea = Rect.MinMaxRect(-500f, -500f, 500f, 500f);
                int rebuilt = Refresh(env);
                ok &= env.CoversAll(out _) && env.worldBounds.width >= 1000f && env.ChunkCount > before && env.generated.Count == env.ChunkCount;
                text.AppendLine(Line("Streamed ground widened to 1000 × 1000 m", rebuilt));
                env.streamedArea = saved;
                rebuilt = Refresh(env);
                text.AppendLine(Line("Put back", rebuilt));
                // A terrain past the old eastern edge, 200 × 200 m, 2 m up.
                var data = new TerrainData { heightmapResolution = 33, size = new Vector3(200f, 20f, 200f), hideFlags = HideFlags.DontSave };
                // An ordinary scene object, as a terrain someone adds would be (the scan does not see objects kept out of the
                // scene's save); taken away again below, before anything saves the scene.
                GameObject terrain = Terrain.CreateTerrainGameObject(data);
                terrain.name = "Grow test terrain";
                terrain.transform.position = new Vector3(saved.xMax + 40f, 2f, -100f);
                rebuilt = Refresh(env);
                bool coversTerrain = env.worldBounds.xMax >= saved.xMax + 240f - .01f && env.CoversAll(out _);
                int onTerrain = 0, atHeight = 0;
                if (kit)
                    foreach (Vector2Int c in env.Chunks())
                    {
                        Rect r = WorldGrid.Bounds(c);
                        if (r.xMax < saved.xMax + 40f) continue;
                        ChunkLayout l = Grow(kit, c);
                        foreach (var list in new[]{ l.trees, l.bushes, l.flowers, l.tufts })
                            foreach (ChunkLayout.Plant p in list)
                                if (p.at.x > saved.xMax + 40f && p.at.x < saved.xMax + 240f && p.at.z > -100f && p.at.z < 100f) { onTerrain++; if (Mathf.Abs(p.at.y - 2f) < .05f) atHeight++; }
                    }
                ok &= coversTerrain && onTerrain > 0 && atHeight == onTerrain;
                text.AppendLine(Line("A terrain added at x " + (saved.xMax + 40f) + "…" + (saved.xMax + 240f) + ", z −100…100, 2 m up", rebuilt)
                    + "; " + onTerrain + " trees, bushes, flowers and tufts grow on it, " + atHeight + " at its height");
                Object.DestroyImmediate(terrain);
                rebuilt = Refresh(env);
                ok &= env.ChunkCount == before && env.CoversAll(out _);
                text.AppendLine(Line("The terrain taken away", rebuilt));
            }
            finally
            {
                env.streamedArea = saved;
                env.Scan();
                Clear(env);
                foreach (Vector2Int c in savedGenerated) Regenerate(env, c);
            }
            File.WriteAllText("Library/CozyQuestEnvironmentGrow.txt", (ok ? "PASS" : "FAIL") + "\n" + text);
            File.WriteAllText("Library/CozyQuestEnvironmentGrow.result", (ok ? "PASS" : "FAIL") + ": Library/CozyQuestEnvironmentGrow.txt\n");
        }

        /// <summary>For the checks and for looking from outside Unity (Library/CozyQuestEnvironmentScan.request): scan,
        /// grow every chunk of the whole map, and write what was found and grown to Library/CozyQuestEnvironment.txt.</summary>
        public static void ScanAndReport()
        {
            var env = Object.FindAnyObjectByType<EnvironmentSystem>();
            if (!env) { File.WriteAllText("Library/CozyQuestEnvironment.txt", "FAIL: no EnvironmentSystem in the scene\n"); return; }
            Generate(env, true);
            EditorUtility.SetDirty(env);
            ChunkKit kit = Kit(env);
            var text = new StringBuilder(Report(env));
            text.AppendLine();
            int trees = 0, bushes = 0, rocks = 0, flowers = 0, tufts = 0, pebbles = 0, berries = 0, grass = 0, details = 0, astray = 0, empty = 0;
            if (kit)
                foreach (Vector2Int c in env.Chunks())
                {
                    ChunkLayout l = Grow(kit, c);
                    trees += l.trees.Count; bushes += l.bushes.Count; rocks += l.rocks.Count; flowers += l.flowers.Count; tufts += l.tufts.Count;
                    pebbles += l.pebbles.Count; berries += l.berries.Count; grass += l.grass.Count; details += l.details.Count;
                    if (l.trees.Count + l.bushes.Count + l.flowers.Count + l.tufts.Count + l.grass.Count == 0) empty++;
                    foreach (var list in new[]{ l.trees, l.bushes, l.rocks, l.berries, l.flowers, l.tufts, l.pebbles, l.details })
                        foreach (ChunkLayout.Plant p in list) if (EnvironmentRules.Blocked(p.at, 0f)) astray++;
                }
            text.AppendLine("Grown over the whole map: " + trees + " trees, " + bushes + " bushes, " + rocks + " rocks, " + berries + " berry bushes, " + flowers + " flower patches, "
                + tufts + " tufts of tall grass and weeds, " + pebbles + " pebbles, " + details + " logs, stumps, mushrooms and ferns on the woodland floor, " + grass + " grass tiles; " + empty + " chunks with nothing grown; " + astray + " on a path, building, field, water or hand-made place.");
            string verdict = env.CoversAll(out _) && astray == 0 ? "PASS" : "FAIL";
            File.WriteAllText("Library/CozyQuestEnvironment.txt", verdict + "\n" + text);
            File.WriteAllText("Library/CozyQuestEnvironmentScan.result", verdict + ": environment report in Library/CozyQuestEnvironment.txt\n");
        }
    }
}
