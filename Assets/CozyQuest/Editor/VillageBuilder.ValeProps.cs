using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace CozyQuest.Editor
{
    // ---- The vale's props from Quaternius's Fantasy Props MegaKit (CC0, Imported/Quaternius/FantasyPropsMegaKit): the
    // storybook restyle (Manas, 2026-10-01: "the whole village, not just the houses"). Barrels, crates, farm crates, benches
    // and pots in their painted textures stand where the furniture catalogue's hand-modelled ones stood, and the market's
    // stall and cart are the kit's. Drawn in the Storybook kit shader, as the houses and trees are.
    public static partial class VillageBuilder
    {
        const string PropModels = MegaKitImport.PropsFolder + "Models/", PropTextures = MegaKitImport.PropsFolder + "Textures/";

        /// <summary>The kit props that stand in for a catalogue furnishing outdoors (one of them, by where it stands).</summary>
        static readonly Dictionary<string, string[]> KitForFurnishing = new Dictionary<string, string[]>
        {
            { "rain_barrel", new[]{ "Barrel" } },
            { "delivery_crate", new[]{ "Crate_Wooden" } },
            { "harvest_basket", new[]{ "FarmCrate_Apple", "FarmCrate_Carrot" } },
            { "long_bench", new[]{ "Bench" } },
            { "pickling_crock", new[]{ "Pot_1" } },
        };

        /// <summary>The kit props that stand in for a catalogue furnishing indoors.</summary>
        static readonly Dictionary<string, string> KitForInside = new Dictionary<string, string>
        {
            { "dining_table", "Table_Large" }, { "dining_chair", "Chair_1" }, { "bookshelf", "Bookcase_2" }, { "bedside_table", "Nightstand_Shelf" },
            { "pantry_cabinet", "Cabinet" }, { "prep_table", "Workbench_Drawers" }, { "large_chest", "Chest_Wood" }, { "seed_chest", "Chest_Wood" },
            { "delivery_crate", "Crate_Wooden" }, { "simple_workbench", "Workbench" }, { "wardrobe", "Cabinet" },
        };

        static readonly Dictionary<string, (Mesh mesh, string[] materials)> kitProps = new Dictionary<string, (Mesh, string[])>();
        /// <summary>A kit prop as one mesh, a submesh to each of its materials, standing on the origin over its middle.</summary>
        static Mesh KitPropMesh(string name, out string[] materials)
        {
            if (kitProps.TryGetValue(name, out var made) && made.mesh) { materials = made.materials; return made.mesh; }
            Mesh mesh = KitModelMesh(PropModels, name, 1f, true, out materials);
            kitProps[name] = (mesh, materials);
            return mesh;
        }
        /// <summary>The material for one of the props kit's texture sets (cloth, furniture, metal, props), by its material's name.</summary>
        static Material KitPropMaterial(string kitName)
        {
            string set = kitName.Contains("Cloth") ? "Cloth" : kitName.Contains("Furniture") ? "Furniture" : kitName.Contains("Metal") ? "Metal" : "Props";
            return KitMaterialAt("Kit props " + set.ToLowerInvariant(), PropTextures + "T_Trim_" + set + "_BaseColor.png", PropTextures + "T_Trim_" + set + "_Normal.png",
                Color.white, 0f, set == "Cloth", set == "Metal" ? .3f : .1f);
        }
        /// <summary>The materials for a kit prop, registered for ValeProps' textured clusters under "Kit prop name".</summary>
        static string KitPropLook(string name, out Mesh mesh)
        {
            mesh = KitPropMesh(name, out string[] materials);
            string key = "Kit prop " + name;
            kitLooks[key] = System.Array.ConvertAll(materials, KitPropMaterial);
            return key;
        }
        /// <summary>A kit prop on its own, with the materials it is drawn in, under a parent.</summary>
        static GameObject KitPropObject(string name, Transform parent, Vector3 at, float yaw, float scale = 1f)
        {
            Mesh mesh = KitPropMesh(name, out string[] materials);
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at; go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f); go.transform.localScale = Vector3.one * scale;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterials = System.Array.ConvertAll(materials, KitPropMaterial);
            return go;
        }

        /// <summary>A fence of the Medieval Village MegaKit's wooden fence pieces from a to b (both on the ground), each
        /// stretched a little to fill the run exactly, as one mesh in its painted wood, with a collider along each piece.</summary>
        static void ValeKitFence(Vector3 a, Vector3 b, Transform p)
        {
            KitPiece piece = MedievalPart("Prop_WoodenFence_Single");
            bool alongZ = piece.bounds.size.z > piece.bounds.size.x;
            float length = alongZ ? piece.bounds.size.z : piece.bounds.size.x;
            float run = Vector3.Distance(a, b);
            int count = Mathf.Max(1, Mathf.RoundToInt(run / length));
            Vector3 dir = (b - a) / run;
            float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg + (alongZ ? 0f : -90f);
            var kit = new KitBuilder();
            float stretch = run / count / length;
            Vector3 middle = new Vector3(piece.bounds.center.x, 0f, piece.bounds.center.z);
            for (int i = 0; i < count; i++)
            {
                Vector3 at = Vector3.Lerp(a, b, (i + .5f) / count);
                Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
                Vector3 scale = alongZ ? new Vector3(1f, 1f, stretch) : new Vector3(stretch, 1f, 1f);
                kit.Add("Prop_WoodenFence_Single", Matrix4x4.TRS(at, turn, scale) * Matrix4x4.Translate(-middle));
                var stop = Node("Fence", at + Vector3.up * piece.bounds.size.y * .5f, p);
                stop.localRotation = Quaternion.LookRotation(dir);
                stop.gameObject.AddComponent<BoxCollider>().size = new Vector3(.16f, piece.bounds.size.y, run / count);
            }
            string name = "Kit fence " + Mathf.RoundToInt(a.x) + "," + Mathf.RoundToInt(a.z) + " to " + Mathf.RoundToInt(b.x) + "," + Mathf.RoundToInt(b.z);
            Mesh mesh = SaveMesh(name, kit.Build(name, out string[] materials));
            var go = new GameObject("Wooden fence", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(p, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterials = System.Array.ConvertAll(materials, n => KitMaterialFor(n, ValeHouses[0]));
        }
    }
}
