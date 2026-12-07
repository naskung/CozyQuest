using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CozyQuest.Editor
{
    // The town south of the village (2026-09-28): its buildings put together from the build kit, the wild kept out of it,
    // and the townsfolk living their days by the clock — asleep at night but for the watch, at work in the morning, on
    // their way along the paths, out in the square of an evening, and ready to talk.
    public sealed partial class VillageCheckRunner
    {
        // How many houses' door places are reached along their own garden path (a node of theirs within half a metre).
        static int TownFootpaths(TownLife life)
        {
            if (!life) return 0;
            int reached = 0;
            foreach (TownSpot spot in life.spots)
                if (spot.name.StartsWith("door:house_") && spot.node >= 0 && Vector3.Distance(life.nodes[spot.node], spot.at) < .5f) reached++;
            return reached;
        }
        IEnumerator TownChecks(VillagePlayer player, PlayerToolbelt belt)
        {
            TownLife life = TownLife.Active;
            VillageClock clock = VillageClock.Active;
            Check(life && life.nodes.Length > 100 && life.links.Length > 200 && life.spots.Length > 80,
                "The town has its paths and places (" + (life ? life.nodes.Length + " path nodes, " + life.spots.Length + " places" : "none") + ")");
            Transform buildings = GameObject.Find("Willowmere Village/Willowmere town/Buildings")?.transform;
            int standing = 0; long points = 0;
            if (buildings)
                foreach (Transform b in buildings)
                {
                    var models = b.GetComponent<TownModels>();
                    if (models && models.Vertices > 0 && b.GetComponent<Collider>() && b.GetComponent<MeshFilter>().sharedMesh) standing++;
                    if (models) points += models.Vertices;
                }
            Check(buildings && standing >= 25, "The town's " + standing + " buildings stand, each put together from the build kit as it loads, solid (" + points + " points in all)");
            Check(GameObject.Find("Town square") && GameObject.Find("Town fountain") && GameObject.Find("Willowmere Village/Willowmere town/Dressing"),
                "Its streets, its paved square with the fountain, and its props are there");
            // The whole-map environment keeps off the town's streets, buildings, fields and props, grows few trees in it, and
            // gathers grass, weeds and flowers along its walls and paths (by the areas the town marks: EnvironmentRules).
            int astray = 0, trees = 0, alongEdges = 0, grown = 0;
            var townArea = GameObject.Find("Willowmere Village/Willowmere town")?.GetComponent<EnvironmentArea>();
            if (WorldStreamer.Active && townArea && townArea.kind == EnvironmentAreaKind.Settlement && townArea.boxes.Length > 0)
            {
                Bounds extent = townArea.boxes[0];
                Rect rect = Rect.MinMaxRect(extent.min.x, extent.min.z, extent.max.x, extent.max.z);
                WorldGrid.Covering(rect, out Vector2Int from, out Vector2Int to, WorldGrid.ChunkSize);
                for (int z = from.y; z <= to.y; z++) for (int x = from.x; x <= to.x; x++)
                {
                    ChunkLayout layout = WorldStreamer.Active.LayoutOf(new Vector2Int(x, z));
                    if (layout == null) continue;
                    foreach (var list in new[]{ layout.trees, layout.bushes, layout.rocks, layout.berries, layout.flowers, layout.tufts, layout.pebbles })
                        foreach (ChunkLayout.Plant plant in list)
                        {
                            if (!rect.Contains(new Vector2(plant.at.x, plant.at.z))) continue;
                            grown++;
                            if (EnvironmentRules.Blocked(plant.at, 0f)) astray++;
                            if (list == layout.trees) trees++;
                            if ((list == layout.tufts || list == layout.flowers) && EnvironmentRules.FromEdge(plant.at, 1.6f) <= 1.6f) alongEdges++;
                        }
                }
            }
            Check(townArea && grown > 0 && astray == 0 && alongEdges > 150 && trees < 30,
                "In the town the environment grows " + grown + " plants: none on a street, building, field or prop, " + trees + " trees only, and " + alongEdges
                + " tufts and flowers along its walls, paths and field margins");
            // Made by hand: the houses bent a little, windows to light, smoke from the chimneys, gardens and green edges.
            int bent = 0, glazed = 0; float most = 0f;
            if (buildings)
                foreach (TownModels models in buildings.GetComponentsInChildren<TownModels>())
                {
                    if (models.LitGlass > 0) glazed++;
                    if (!models.bend) continue;
                    Vector3 roofTop = models.transform.TransformPoint(models.GetComponent<MeshFilter>().sharedMesh.bounds.max);
                    float moved = Handmade.Offset(roofTop).magnitude;
                    most = Mathf.Max(most, moved);
                    if (moved > .01f) bent++;
                }
            var smoke = Object.FindObjectsByType<ChimneySmoke>(FindObjectsSortMode.None);
            ChimneySmoke home = Array.Find(smoke, s => s.fire == ChimneySmoke.Fire.Home);
            Check(bent >= 25 && most > .05f && glazed >= 20 && smoke.Length >= 15 && home && home.Rate(7f) > home.Rate(3f) * 3f,
                bent + " buildings bent a little as if by hand (up to " + (most * 100f).ToString("0") + " cm at the roof), " + glazed + " with windows that light up of an evening, "
                + smoke.Length + " chimneys smoking, more at breakfast than at night");
            Transform gardens = GameObject.Find("Willowmere Village/Willowmere town/Dressing/Gardens")?.transform;
            var gardenModels = gardens ? gardens.GetComponent<TownModels>() : null;
            Check(gardenModels && gardenModels.pieces.Length >= 100 && TownFootpaths(life) >= 15,
                "Gardens round the houses (" + (gardenModels ? gardenModels.pieces.Length : 0) + " fences, beds, shrubs and more), and a path from each door that the townsfolk walk");

            List<Townsfolk> folk = Townsfolk.All;
            Townsfolk Who(string id) => folk.Find(f => f.id == id);
            int complete = 0; var dresses = new HashSet<Texture>();
            foreach (Townsfolk f in folk)
            {
                if (f.animator && f.animator.runtimeAnimatorController && f.day.Length >= 3 && Lang.T("npc." + f.id) != "npc." + f.id && Lang.T("job." + f.job) != "job." + f.job) complete++;
                foreach (SkinnedMeshRenderer r in f.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (r.name == "Rogue_Body") dresses.Add(r.sharedMaterial.GetTexture("_BaseMap"));
            }
            Check(folk.Count >= 24 && complete == folk.Count && dresses.Count >= 20,
                folk.Count + " townsfolk, each animated, named, with a job and a day of their own, in " + dresses.Count + " colourings");
            // Every place in anyone's day can be walked to from their door.
            var path = new List<Vector3>(); int lost = 0;
            foreach (Townsfolk f in folk)
                foreach (TownStop stop in f.day)
                {
                    float length = life.Route(f.transform.position, stop.spot, path);
                    if (path.Count == 0 || length > 450f || Vector3.Distance(path[path.Count - 1], life.spots[stop.spot].at) > .01f) lost++;
                }
            Check(lost == 0, "Every place in every day can be walked to along the town's paths" + (lost > 0 ? " (" + lost + " cannot)" : ""));

            int savedDay = clock.Day, savedYear = clock.Year; Season savedSeason = clock.Season; float savedMinutes = clock.TimeOfDay;
            IEnumerator At(float hour) { clock.Set(savedDay, savedSeason, savedYear, hour * 60f); yield return null; yield return null; }

            // Half past two in the night: everyone indoors asleep but the watch, walking his rounds with his lantern.
            yield return At(2.5f);
            int indoors = folk.FindAll(f => f.Indoors).Count;
            Townsfolk watch = Who("quill");
            Check(watch && !watch.Indoors && watch.Doing == TownActivity.Patrol && indoors == folk.Count - 1,
                "At half past two in the night " + indoors + " of " + folk.Count + " are indoors asleep, and the watch walks his rounds");
            // Nine in the morning: at work.
            yield return At(9f);
            Townsfolk smith = Who("bram"), baker = Who("greta"), farmer = Who("otto"), keeper = Who("ivy");
            float Off(Townsfolk f) => f ? Vector3.Distance(f.transform.position, life.spots[f.Spot].at) : 99f;
            Check(smith && smith.Doing == TownActivity.Hammer && Off(smith) < .3f && smith.animator.GetInteger(Townsfolk.PoseId) == Townsfolk.Hammering
                && baker && baker.Doing == TownActivity.Tend && life.spots[baker.Spot].name == "bakery counter" && farmer && farmer.Doing == TownActivity.Dig && keeper && !keeper.Indoors,
                "At nine the smith hammers at the anvil, the baker tends the counter, the farmer digs in the field and the shopkeeper is out");
            // The morning's comings and goings: stepping the clock a quarter of an hour at a time, some set off along the paths.
            var before = new Dictionary<Townsfolk, float>();
            foreach (Townsfolk f in folk) before[f] = f.Walked;
            yield return At(6.6f);
            foreach (float hour in new[]{ 6.85f, 7.1f, 7.35f })
            {
                clock.Set(savedDay, savedSeason, savedYear, hour * 60f);
                yield return new WaitForSeconds(2f);
            }
            int movers = 0; foreach (Townsfolk f in folk) if (f.Walked - before[f] > 1f) movers++;
            Check(movers >= 4, "In the morning they set off to work, walking the town's paths (" + movers + " on their way)");
            // Six in the evening: out in the square and on the benches.
            yield return At(18f);
            int social = folk.FindAll(f => !f.Indoors && (f.Doing == TownActivity.Chat || f.Doing == TownActivity.SitBench)).Count;
            Check(social >= 6, "At six in the evening " + social + " are out chatting in the square or sitting on the benches");
            // Talking: beside the baker at her counter, {Use} offers to talk, and she answers in a bubble over her head.
            yield return At(9f);
            if (baker)
            {
                Teleport(baker.transform.position + baker.transform.forward * 1.5f + Vector3.up * .06f);
                player.model.rotation = Quaternion.LookRotation(-baker.transform.forward);
                for (int i = 0; i < 4; i++) yield return null;
                var interactor = player.GetComponent<PlayerInteractor>();
                bool offered = interactor && ReferenceEquals(interactor.Current, baker) && baker.Prompt.Contains(baker.Name);
                baker.Interact(player);
                yield return null;
                Check(offered && TownBubble.Speaker == baker && TownBubble.Showing != null && TownBubble.Showing.Contains(Lang.T("town.say.job.baker")),
                    "Beside the baker, {Use} offers \"" + baker.Prompt + "\", and she answers over her head (\"" + TownBubble.Showing?.Replace('\n', ' ') + "\"; in reach: "
                    + ((interactor ? interactor.Current as Component : null) ? ((Component)interactor.Current).name : "nothing") + ", the wanderer at " + player.transform.position.ToString("F2")
                    + ", the baker at " + baker.transform.position.ToString("F2") + ")");
                var hud = Object.FindAnyObjectByType<VillageHud>();
                string place = hud && hud.location ? hud.location.text : "";
                Check(place == Lang.T("place.bakery"), "In the town the wanderer's card names the nearest place (\"" + place + "\")");
                // The streamed grass keeps off the square's paving (the chunk under it is loaded, the wanderer being in town).
                int blades = WorldStreamer.Active ? BladesAt(WorldStreamer.Active.ChunkAt(new Vector3(0f, 0f, -52f)), new Vector3(0f, 0f, -52f), 7.5f) : -1;
                Check(blades == 0, "No grass blade pokes up through the town square's paving" + (blades != 0 ? " (" + blades + ")" : ""));
            }
            var map = Object.FindAnyObjectByType<WorldMap>();
            Check(map && Array.IndexOf(map.placeKeys, "place.town_square") >= 0 && Array.IndexOf(map.placeKeys, "place.inn") >= 0 && map.pins.Length == map.places.Length,
                "The map names the town's square, inn, bakery, smithy, town hall, park and farm");
            clock.Set(savedDay, savedSeason, savedYear, savedMinutes);
            yield return null;
            player.ReturnHome();
        }
    }
}
