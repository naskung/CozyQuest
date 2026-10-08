using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static CozyQuest.Editor.Sculpt;

namespace CozyQuest.Editor
{
    // ---- Kit models in the craft material (the storybook restyle, Manas 2026-10-01: "every model to the new theme"). The
    // furniture the wanderer places, the hammer's pieces and every prop are drawn in one vertex-coloured material (Storybook
    // craft) and merged freely, so a kit model joins them as a mesh whose points name a slice of the craft material's texture
    // array (Materials/Kit layers: the Medieval Village and Fantasy Props MegaKits' textures) in uv1, with where on it; its
    // colour tints it (white), and its glass keeps the build kit's glass colour so its windows still light up of an evening
    // (Handmade.WindowLight knows glass by its colour).
    public static partial class VillageBuilder
    {
        // The slices: 0 unused (plain white for nothing), then the two kits' textures, and a plain white one for a kit model's
        // vertex-coloured parts (the props kit paints its fruit and potions by their points).
        static readonly string[] CraftLayerFiles =
        {
            null,
            MedievalTextures + "T_Plaster_BaseColor.png", MedievalTextures + "T_WoodTrim_BaseColor.png", MedievalTextures + "T_UnevenBrick_BaseColor.png",
            MedievalTextures + "T_Brick_BaseColor.png", MedievalTextures + "T_RedBrick_BaseColor.png", MedievalTextures + "T_RockTrim_BaseColor.png",
            MedievalTextures + "T_RoundTiles_BaseColor.png", MedievalTextures + "T_WindowGradient.png", MedievalTextures + "T_VineLeaf.png",
            MedievalTextures + "T_MetalOrnaments_BaseColor.png",
            PropTextures + "T_Trim_Furniture_BaseColor.png", PropTextures + "T_Trim_Metal_BaseColor.png", PropTextures + "T_Trim_Cloth_BaseColor.png",
            PropTextures + "T_Trim_Props_BaseColor.png",
            null,
        };
        const int CraftPlaster = 1, CraftWood = 2, CraftUneven = 3, CraftBrick = 4, CraftRedBrick = 5, CraftRock = 6, CraftTiles = 7, CraftGlass = 8,
            CraftVine = 9, CraftOrnament = 10, CraftFurniture = 11, CraftMetal = 12, CraftCloth = 13, CraftProps = 14, CraftPainted = 15;
        /// <summary>The glass colour the build kit's windows are known by (Handmade.IsGlass: pale blue, alpha .9).</summary>
        static readonly Color32 KitGlassColour = new Color32(100, 160, 184, 230);

        static int CraftSlice(string material)
        {
            string m = material.Replace(" (Instance)", "");
            if (m.Contains("Glass")) return CraftGlass;
            if (m.Contains("Vine")) return CraftVine;
            if (m.Contains("Plaster")) return CraftPlaster;
            if (m.Contains("UnevenBrick")) return CraftUneven;
            if (m.Contains("RedBrick")) return CraftRedBrick;
            if (m.Contains("Brick")) return CraftBrick;
            if (m.Contains("RockTrim")) return CraftRock;
            if (m.Contains("RoundTiles")) return CraftTiles;
            if (m.Contains("MetalOrnament")) return CraftOrnament;
            if (m.Contains("Trim_Metal")) return CraftMetal;
            if (m.Contains("Trim_Cloth") || m.Contains("Banner")) return CraftCloth;
            if (m.Contains("Props_Vertex")) return CraftPainted;
            if (m.Contains("Trim_Props")) return CraftProps;
            if (m.Contains("Trim_Furniture")) return CraftFurniture;
            return CraftWood;
        }

        static Texture2DArray craftLayers;
        /// <summary>The craft material's texture array, made once a session, and set on Storybook craft.</summary>
        static Texture2DArray CraftLayers()
        {
            if (craftLayers) return craftLayers;
            craftLayers = LayerArray(Root + "/Materials/Kit layers.asset", "Kit layers", CraftLayerFiles, .45f);
            var craft = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/Storybook craft.mat");
            if (craft) { craft.SetTexture("_KitLayers", craftLayers); EditorUtility.SetDirty(craft); }
            var stone = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/" + StoneMat + ".mat");
            if (stone) { stone.SetTexture("_KitLayers", craftLayers); EditorUtility.SetDirty(stone); }
            return craftLayers;
        }

        /// <summary>A kit model as one mesh for the craft material: its points white (or its own colour where the kit paints
        /// by points, the glass colour on glass), uv1 (slice, u, v), placed by <paramref name="place"/> after being stood on
        /// the origin over its middle (when <paramref name="stand"/>).</summary>
        static Mesh CraftKitMesh(string asset, string folder, string model, Matrix4x4 place, bool stand = true)
        {
            CraftLayers();
            KitPiece piece = RawKitPiece(model, folder);
            if (stand) place *= Matrix4x4.Translate(new Vector3(-piece.bounds.center.x, -piece.bounds.min.y, -piece.bounds.center.z));
            var points = new List<Vector3>(); var normals = new List<Vector3>(); var colours = new List<Color32>(); var uv0 = new List<Vector2>(); var uv1 = new List<Vector4>(); var tris = new List<int>();
            foreach (var (mesh, names, to) in piece.parts)
            {
                Matrix4x4 m = place * to;
                bool mirrored = m.determinant < 0f;
                Vector3[] v = mesh.vertices, nm = mesh.normals; Vector2[] uv = mesh.uv; Color32[] own = mesh.colors32;
                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    int slice = CraftSlice(names[Mathf.Min(s, names.Length - 1)]);
                    var map = new Dictionary<int, int>();
                    int[] t = mesh.GetTriangles(s);
                    for (int i = 0; i + 2 < t.Length; i += 3)
                        foreach (int c in mirrored ? new[]{ t[i], t[i + 2], t[i + 1] } : new[]{ t[i], t[i + 1], t[i + 2] })
                        {
                            if (!map.TryGetValue(c, out int k))
                            {
                                map[c] = k = points.Count;
                                points.Add(m.MultiplyPoint3x4(v[c])); normals.Add(c < nm.Length ? m.MultiplyVector(nm[c]).normalized : Vector3.up);
                                Vector2 at = c < uv.Length ? uv[c] : Vector2.zero;
                                // The kit's own point colours are sRGB; ours are kept linear.
                                Color32 painted = c < own.Length ? (Color32)((Color)own[c]).linear : new Color32(255, 255, 255, 255);
                                if (slice == CraftPainted) painted.a = 20;
                                colours.Add(slice == CraftGlass ? KitGlassColour : slice == CraftPainted ? painted : new Color32(255, 255, 255, 20));
                                uv0.Add(Vector2.zero); uv1.Add(new Vector4(slice, at.x, at.y, 0f));
                            }
                            tris.Add(k);
                        }
                }
            }
            var made = new Mesh { name = asset, indexFormat = points.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            made.SetVertices(points); made.SetNormals(normals); made.SetColors(colours); made.SetUVs(0, uv0); made.SetUVs(1, uv1); made.SetTriangles(tris, 0);
            made.RecalculateBounds();
            return made;
        }

        // ---- The furniture the wanderer places: the props kit's own where it has the thing.
        static readonly Dictionary<string, string> KitFurnitureModels = new Dictionary<string, string>
        {
            { "delivery_crate", "Crate_Wooden" }, { "small_chest", "Chest_Wood" }, { "large_chest", "Chest_Wood" }, { "reinforced_chest", "Chest_Wood" },
            { "treasure_chest", "Chest_Wood" }, { "expedition_chest", "Chest_Wood" }, { "travel_trunk", "Chest_Wood" }, { "seed_chest", "Chest_Wood" },
            { "pantry_cabinet", "Cabinet" }, { "kitchen_cupboard", "Cabinet" }, { "simple_workbench", "Workbench" }, { "carpenter_bench", "Workbench_Drawers" },
            { "rain_barrel", "Barrel" }, { "irrigation_barrel", "Barrel" }, { "fermentation_barrel", "Barrel_Holder" }, { "harvest_basket", "FarmCrate_Apple" },
            { "sturdy_bed", "Bed_Twin1" }, { "guest_bed", "Bed_Twin2" }, { "bedside_table", "Nightstand_Shelf" }, { "dining_table", "Table_Large" },
            { "dining_chair", "Chair_1" }, { "reading_chair", "Chair_1" }, { "long_bench", "Bench" }, { "bookshelf", "Bookcase_2" },
            { "display_shelf", "Shelf_Arch" }, { "metal_anvil", "Anvil" }, { "tool_rack", "Peg_Rack" }, { "soup_kettle", "Cauldron" },
            { "cooking_pot", "Pot_1" }, { "pickling_crock", "Pot_1" }, { "ceramic_vase", "Vase_2" }, { "market_stall", "Stall_Empty" },
            { "supply_cart", "Stall_Cart_Empty" }, { "wall_banner", "Banner_1" },
        };

        /// <summary>Swaps the catalogue's meshes for the props kit's where it has the thing, each turned to face as ours do (to
        /// -z) and sized to our model's width, so it takes the same room; their pictures baked again. Returns how many.</summary>
        static int KitFurniture(FurnitureCatalog catalog)
        {
            var kept = new Dictionary<string, Mesh>();
            foreach (Object sub in AssetDatabase.LoadAllAssetRepresentationsAtPath(FurnitureCatalogPath)) if (sub is Mesh mesh) kept[mesh.name] = mesh;
            int swapped = 0;
            foreach (FurnitureCatalog.Entry entry in catalog.entries)
            {
                if (entry == null || !KitFurnitureModels.TryGetValue(entry.id, out string model) || !entry.mesh) continue;
                if (!AssetDatabase.LoadAssetAtPath<GameObject>(PropModels + model + ".fbx")) continue;
                Bounds ours = entry.mesh.bounds;
                Mesh raw = CraftKitMesh("probe", PropModels, model, Matrix4x4.Rotate(Quaternion.Euler(0f, 180f, 0f)));
                float width = Mathf.Max(raw.bounds.size.x, raw.bounds.size.z), want = Mathf.Max(ours.size.x, ours.size.z);
                float scale = Mathf.Clamp(want / Mathf.Max(width, .01f), .6f, 1.25f);
                Object.DestroyImmediate(raw);
                Mesh built = CraftKitMesh("Furniture " + entry.id + " kit", PropModels, model, Matrix4x4.Scale(Vector3.one * scale) * Matrix4x4.Rotate(Quaternion.Euler(0f, 180f, 0f)));
                string name = built.name;
                if (kept.TryGetValue(name, out Mesh saved)) { Refill(saved, built); Object.DestroyImmediate(built); EditorUtility.SetDirty(saved); built = saved; }
                else AssetDatabase.AddObjectToAsset(built, catalog);
                entry.mesh = built;
                if (entry.alt) entry.alt = built;
                swapped++;
            }
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            BakeFurnitureIcons(catalog);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            return swapped;
        }
        // ---- The hammer's pieces from the Medieval Village MegaKit, on the town kit's three-metre lattice (BuildWorld.Lattice)
        // beside its pieces: a wall along the square's -x edge, its outside to -x, the kit's 2 m pieces stretched to 3 m along
        // and to a 3 m storey up (from 3.12), a little thinner (0.31 m, as the town kit's walls are).
        static Matrix4x4 KitEdge => Matrix4x4.Translate(new Vector3(-1.35f, 0f, 0f)) * Matrix4x4.Rotate(Quaternion.Euler(0f, -90f, 0f))
            * Matrix4x4.Scale(new Vector3(1.5f, 3f / KitStorey, .75f)) * Matrix4x4.Translate(new Vector3(0f, 0f, .11f));
        sealed class StoryDesign
        {
            public string id, stuff; public BuildCategory tab; public string[] models; public Matrix4x4 place; public KitSlot slot;
            public BlockShape shape = BlockShape.Cube; public (string item, int count)[] cost; public string leaf;
        }
        static List<StoryDesign> StoryDesigns()
        {
            const BuildCategory W = BuildCategory.Walls, O = BuildCategory.Openings, F = BuildCategory.Floors, N = BuildCategory.Fences;
            string glass = Goods.Item("glass"), clay = KitItem("plaster");
            StoryDesign D(string id, BuildCategory tab, KitSlot slot, string[] models, params (string, int)[] cost) =>
                new StoryDesign { id = "storybook_" + id, tab = tab, slot = slot, models = models, place = KitEdge, cost = cost };
            var floor = D("floor", F, KitSlot.Floor, new[]{ "Floor_WoodLight" }, (Items.Wood, 3)); floor.place = Matrix4x4.Scale(new Vector3(1.5f, 1f, 1.5f));
            var fence = D("fence", N, KitSlot.Edge, new[]{ "Prop_WoodenFence_Single" }, (Items.Wood, 2));
            fence.place = Matrix4x4.Translate(new Vector3(-1.4f, 0f, 0f)) * Matrix4x4.Rotate(Quaternion.Euler(0f, -90f, 0f)) * Matrix4x4.Scale(new Vector3(3f / 2.06f, 1f, 1f));
            var door = D("door", O, KitSlot.Edge, new[]{ "Wall_Plaster_Door_Round" }, (clay, 3), (Items.Wood, 2)); door.shape = BlockShape.Door; door.leaf = "Door_1_Round";
            return new List<StoryDesign>
            {
                D("wall_plaster", W, KitSlot.Edge, new[]{ "Wall_Plaster_Straight" }, (clay, 4)),
                D("wall_timber", W, KitSlot.Edge, new[]{ "Wall_Plaster_WoodGrid" }, (clay, 2), (Items.Wood, 2)),
                D("wall_brick", W, KitSlot.Edge, new[]{ "Wall_UnevenBrick_Straight" }, (Items.Stone, 4)),
                D("window_plaster", O, KitSlot.Edge, new[]{ "Wall_Plaster_Window_Wide_Round", "Window_Wide_Round1", "WindowShutters_Wide_Round_Open" }, (clay, 3), (glass, 1), (Items.Wood, 1)),
                D("window_timber", O, KitSlot.Edge, new[]{ "Wall_Plaster_Window_Wide_Flat", "Window_Wide_Flat1" }, (clay, 2), (Items.Wood, 1), (glass, 1)),
                D("window_brick", O, KitSlot.Edge, new[]{ "Wall_UnevenBrick_Window_Wide_Round", "Window_Wide_Round1" }, (Items.Stone, 3), (glass, 1)),
                D("doorway", O, KitSlot.Edge, new[]{ "Wall_Plaster_Door_Round" }, (clay, 3)),
                door, floor, fence,
            };
        }
        /// <summary>The Medieval Village MegaKit's pieces as the hammer's blocks, their models kept in <paramref name="home"/> and
        /// their pictures queued in <paramref name="shots"/>, as the town kit's are (TownKitBlocks).</summary>
        static List<BlockType> StorybookKitBlocks(System.Func<string, Mesh, Object, Mesh> keep, Object home, List<(Mesh, string, Quaternion)> shots, string iconFolder)
        {
            var blocks = new List<BlockType>();
            // Their pictures from outside (the town kit's from the square's side): the kit's walls are plaster within.
            Quaternion look = Quaternion.AngleAxis(-14f, Vector3.right) * Quaternion.AngleAxis(-45f, Vector3.up);
            foreach (StoryDesign d in StoryDesigns())
            {
                var parts = new List<CombineInstance>();
                foreach (string model in d.models)
                    if (AssetDatabase.LoadAssetAtPath<GameObject>(MedievalModels + model + ".fbx")) parts.Add(new CombineInstance { mesh = CraftKitMesh(model, MedievalModels, model, d.place, false), transform = Matrix4x4.identity });
                if (parts.Count == 0) continue;
                var made = new Mesh { name = d.id, indexFormat = IndexFormat.UInt32 };
                made.CombineMeshes(parts.ToArray(), true, true);
                foreach (CombineInstance c in parts) Object.DestroyImmediate(c.mesh);
                Vector3Int[] fills = KitFills(made, d.slot, out int height);
                Mesh mesh = keep(d.id + " block", made, home);
                var block = new BlockType
                {
                    id = d.id, design = d.id, material = "storybook", category = d.tab, shape = d.shape, height = height, span = BuildWorld.Lattice, fills = fills,
                    costItems = System.Array.ConvertAll(d.cost, c => c.item), costCounts = System.Array.ConvertAll(d.cost, c => c.count), mesh = mesh, faces = true,
                };
                Mesh picture = mesh;
                if (d.leaf != null)
                {
                    // The leaf shut in the middle of the opening (the kit's leaf has its pivot at one edge).
                    Bounds b = MedievalPart(d.leaf).bounds;
                    Mesh leaf = CraftKitMesh(d.id + " leaf", MedievalModels, d.leaf, d.place * Matrix4x4.Translate(new Vector3(-b.center.x, 0f, -b.center.z)), false);
                    block.collider = keep(d.id + " leaf", leaf, home);
                    Bounds lb = block.collider.bounds;
                    block.hinge = new Vector3(lb.center.x, 0f, lb.min.z);
                    picture = new Mesh { indexFormat = IndexFormat.UInt32 };
                    picture.CombineMeshes(new[]{ new CombineInstance { mesh = mesh, transform = Matrix4x4.identity }, new CombineInstance { mesh = block.collider, transform = Matrix4x4.identity } }, true, true);
                }
                blocks.Add(block);
                shots.Add((picture, iconFolder + "/" + d.id + ".png", look));
            }
            return blocks;
        }

        /// <summary>Library/CozyQuestKitFurniture.request: the props kit's furniture into the catalogue as it stands.</summary>
        static void KitFurnitureMenu()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<FurnitureCatalog>(FurnitureCatalogPath);
            int n = catalog ? KitFurniture(catalog) : 0;
            System.IO.File.WriteAllText("Library/CozyQuestKitFurniture.result", (catalog ? "PASS: " : "FAIL: no catalogue, ") + n + " pieces of furniture from the Fantasy Props MegaKit\n");
        }
    }
}
