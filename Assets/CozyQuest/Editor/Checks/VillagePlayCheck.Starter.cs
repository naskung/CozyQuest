using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace CozyQuest.Editor
{
    // The starter homestead's art pass (VillageBuilder.Homestead, .Brook, .Workshop, .Props): the brook runs with its own
    // water and keeps the wanderer out, the footbridge carries them over it, the workshop opens its roof like the cottage,
    // the yard takes furniture and gives it back, the woods have several kinds of tree, and no prop is a bare primitive.
    public sealed partial class VillageCheckRunner
    {
        IEnumerator StarterHomesteadChecks(VillagePlayer player, PlayerToolbelt belt)
        {
            Transform village = GameObject.Find("Willowmere Village").transform;
            Transform homestead = village.Find("Starter homestead");
            Transform water = homestead ? homestead.Find("Brook/Brook water") : null;
            Check(water && homestead.Find("Footbridge") && homestead.Find("Workshop"), "The starter homestead has its brook, footbridge and workshop");
            if (!water) yield break;
            Check(water.GetComponent<Renderer>().sharedMaterial.shader.name == "CozyQuest/Brook water" && water.GetComponent<MeshFilter>().sharedMesh.uv.Length > 0,
                "The brook runs with its own flowing-water shader");
            // The village's trees, in the scene as it is: every crown and trunk in a material that thins out between the
            // camera and the wanderer, as the wild trees do.
            var treeParts = new List<Renderer>();
            foreach (Renderer part in village.GetComponentsInChildren<Renderer>())
                if (part.name == "Tree trunk" || part.transform.parent && part.transform.parent.name == "Tree crown" && part.name != "Felled trunk") treeParts.Add(part);
            int thinning = treeParts.FindAll(part => part.sharedMaterial && part.sharedMaterial.shader.name == "CozyQuest/Wild foliage" && part.sharedMaterial.GetFloat("_SeeThrough") > .9f).Count;
            Check(treeParts.Count >= 40 && thinning == treeParts.Count,
                "Every village tree's crown and trunk thins out between the camera and the wanderer, as the wild trees do (" + thinning + " of " + treeParts.Count + ")");
            Vector3 forward = Vector3.ProjectOnPlane(player.view.forward, Vector3.up).normalized, right = Vector3.Cross(Vector3.up, forward);
            Vector2 Toward(Vector3 world) => new Vector2(Vector3.Dot(world, right), Vector3.Dot(world, forward));

            // Over the footbridge from the village side to the east path, up over its arch and down again.
            Teleport(new Vector3(11.1f, .06f, 6.05f)); yield return null;
            float highest = 0f;
            for (int n = 0; n < 600 && player.transform.position.x < 16.4f; n++) { player.Move(Toward(Vector3.right), 1f / 60); highest = Mathf.Max(highest, player.transform.position.y); }
            Check(player.transform.position.x > 16f && highest > .25f && player.transform.position.y > -.1f,
                "The footbridge carries the wanderer over the brook (x " + player.transform.position.x.ToString("F1") + ", " + highest.ToString("F2") + " m up at the arch)");
            // The brook's edge: walking east at it from the west bank stops at the lip.
            // The brook's edge: walking at it from either bank, the wanderer slides along the lip and never steps in.
            bool wet = false; string where = "";
            foreach (var (start, heading) in new[]{ (new Vector3(11.8f, .06f, 9.6f), Vector3.right), (new Vector3(17.6f, .06f, 14.8f), Vector3.left), (new Vector3(11f, .06f, 4.6f), new Vector3(1f, 0f, -.25f)) })
            {
                Teleport(start); yield return null;
                for (int n = 0; n < 240 && !wet; n++)
                {
                    player.Move(Toward(heading.normalized), 1f / 60);
                    if (VillageBuilder.InBrookWater(player.transform.position)) { wet = true; where = player.transform.position.ToString("F2"); }
                }
                if (!wet) where += " " + player.transform.position.ToString("F1");
            }
            Check(!wet, "The brook's banks keep the wanderer out of the water (" + (wet ? "stepped in at " : "stopped at") + where + ")");
            // In the spring pool, where the water is wider than the hoe's square, so only the keep-clear rule can refuse it.
            bool brookRefused = !belt.field.CanTill(player, new Vector3(16.4f, 0f, 20.1f), out string brookWhy, 99f, false);
            Check(brookRefused && brookWhy == Lang.T("ground.keep_clear") && !belt.field.CanTill(player, new Vector3(-8f, 0f, 15.1f), out _, 99f, false),
                "Nobody digs in the brook or the workshop (\"" + brookWhy + "\")");

            // The workshop: its roof opens when the wanderer steps in, and the cottage is not touched.
            var shop = homestead.Find("Workshop").GetComponent<BuildingCutaway>();
            var cottage = village.Find("Timber cottage").GetComponent<BuildingCutaway>();
            Teleport(new Vector3(-8.3f, .06f, 12.2f)); yield return null;
            for (int n = 0; n < 200 && !shop.Occupied; n++) player.Move(Toward(Vector3.forward), 1f / 60);
            for (int n = 0; n < 30; n++) player.Move(Toward(Vector3.forward), 1f / 60);
            yield return new WaitForSeconds(.6f);
            Check(shop.Occupied && shop.Opacity < .05f && cottage.Opacity > .999f, "Stepping into the workshop opens its roof and leaves the cottage whole");
            for (int n = 0; n < 240 && shop.Occupied; n++) player.Move(Toward(Vector3.back), 1f / 60);
            yield return new WaitForSeconds(.6f);
            Check(!shop.Occupied && shop.Opacity > .999f, "Walking back out of the workshop closes its roof");

            // The yard is open ground for furniture, and a piece placed there goes back into the bag.
            FurnitureWorld world = FurnitureWorld.Ensure();
            PlayerBag bag = player.Bag;
            int capacity = bag.capacity; bag.capacity = Mathf.Max(capacity, bag.Total + 10);
            Teleport(new Vector3(-1.2f, .06f, 13.3f)); yield return null;
            Vector3 spot = FurnitureWorld.Snap(new Vector3(-1.4f, 0f, 16.2f));
            Check(world.CanPlace("small_chest", spot, 0, player, out string why), "The homestead yard is open for furniture (" + (why ?? "fits") + ")");
            FurnitureInstance chest = world.Place("small_chest", spot, 0);
            string item = Furnishings.Item("small_chest");
            int held = bag.Count(item);
            if (chest) chest.Hold(player);
            yield return null;
            Check(!chest && bag.Count(item) == held + 1, "A piece placed in the yard is picked up into the bag again");
            bag.Take(item, 1); bag.capacity = capacity;

            // Trees of several kinds, and no bare primitives left standing in for props.
            var crowns = new HashSet<string>();
            foreach (Transform node in village.GetComponentsInChildren<Transform>())
                if (node.name == "Tree crown")
                    foreach (MeshFilter filter in node.GetComponentsInChildren<MeshFilter>())
                    {
                        if (filter.name == "Felled trunk" || !filter.sharedMesh) continue;
                        // "Pine crown 1", or since the Kenney nature pass "Kenney crown Pine 1" (a broadleaf's is the orchard's).
                        string[] words = filter.sharedMesh.name.Split(' ');
                        string kind = words[0] == "Kenney" && words.Length > 2 ? words[2] : words[0];
                        crowns.Add(kind == "Broadleaf" ? "Orchard" : kind);
                    }
            Check(crowns.Contains("Pine") && crowns.Contains("Birch") && crowns.Contains("Willow") && crowns.Contains("Orchard"),
                "The woods mix broadleaves, firs, birches and willows (" + string.Join(", ", crowns) + ")");
            int loose = 0; string first = null;
            foreach (MeshFilter filter in village.GetComponentsInChildren<MeshFilter>())
            {
                Mesh mesh = filter.sharedMesh;
                if (!mesh || filter.GetComponentInParent<Canvas>() || filter.GetComponentInParent<VillagePlayer>()) continue;
                bool primitive = mesh.name == "Soft rounded box" || mesh.name == "Cube" || mesh.name == "Sphere" || mesh.name == "Cylinder" || mesh.name == "Capsule";
                // The cottage's own walls, beams and windows, the soil under the meadow and the dark inside the mine are building fabric.
                if (!primitive || filter.transform.IsChildOf(village.Find("Timber cottage")) || filter.name == "Soil foundation" || filter.name == "Mine interior") continue;
                loose++; first ??= filter.name;
            }
            foreach (GameObject top in SceneManager.GetActiveScene().GetRootGameObjects())
                if (top.GetComponent<MeshFilter>() && top.GetComponent<MeshFilter>().sharedMesh && top.GetComponent<MeshFilter>().sharedMesh.name == "Cube") { loose++; first ??= top.name; }
            Check(loose == 0, "No prop in the village is a bare primitive (" + (first ?? "none") + ")");
            IEnumerator highland = HighlandChecks(player, belt);
            while (highland.MoveNext()) yield return highland.Current;
            IEnumerator characters = CharacterChecks(player, belt);
            while (characters.MoveNext()) yield return characters.Current;
            player.ReturnHome();
        }
    }
}
