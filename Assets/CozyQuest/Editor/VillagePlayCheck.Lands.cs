using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CozyQuest.Editor
{
    // The wide lands (2026-10-05), checked in play on their own (Library/CozyQuestLandsCheck.request): the shovel digs out
    // stumps, village and wild alike; a stump dug out grows back on its day, but never inside a homestead flag's claim.
    public sealed partial class VillageCheckRunner
    {
        IEnumerator LandsChecks(VillagePlayer player, PlayerToolbelt belt)
        {
            IEnumerator stumps = StumpChecks(player, belt);
            while (stumps.MoveNext()) yield return stumps.Current;
            IEnumerator lands = WideLandsChecks(player, belt);
            while (lands.MoveNext()) yield return lands.Current;
        }

        // ---- The wide lands: the map, its water, falls and bridges, the hamlets and their people, the abandoned houses, and the
        // 150 kinds of creature.
        IEnumerator WideLandsChecks(VillagePlayer player, PlayerToolbelt belt)
        {
            EnvironmentSystem env = EnvironmentSystem.Active;
            Check(env && env.lands && WideLands.Loaded && WideLands.Places != null, "The wide lands' map and places are loaded");
            Check(Mathf.Abs(WorldGrid.Area.width - 1000f) < 1f && Mathf.Abs(WorldGrid.Area.height - 1000f) < 1f, "The world is " + WorldGrid.Area.width + " x " + WorldGrid.Area.height + " m");
            float high = float.MinValue, low = float.MaxValue;
            for (float x = -490f; x <= 490f; x += 10f) for (float z = -490f; z <= 490f; z += 10f) { float h = WideLands.Height(x, z); high = Mathf.Max(high, h); low = Mathf.Min(low, h); }
            Check(high > 35f && low < .5f, "The land rises and falls: " + low.ToString("0.0") + " to " + high.ToString("0.0") + " m (mountains, lakes)");
            var kinds = new HashSet<Biome>();
            for (float x = -490f; x <= 490f; x += 8f) for (float z = -490f; z <= 490f; z += 8f) kinds.Add(WideLands.BiomeAt(x, z));
            Check(kinds.Count >= 10, "Every kind of land is somewhere on it (" + kinds.Count + " kinds)");
            WideLandsPlaces places = WideLands.Places;
            Check(places.hamlets.Length == 5 && places.ruins.Length == 12 && places.falls.Length >= 4 && places.bridges.Length >= 3 && places.rivers.Length == 2,
                places.hamlets.Length + " hamlets, " + places.ruins.Length + " abandoned houses, " + places.falls.Length + " waterfalls, " + places.bridges.Length + " bridges, " + places.rivers.Length + " rivers");
            Transform lands = GameObject.Find("Wide lands")?.transform;
            Check(lands && lands.Find("Waterfalls") && lands.Find("Waterfalls").childCount == places.falls.Length && lands.Find("Bridges").childCount == places.bridges.Length,
                "Each waterfall has its falling water and each crossing its footbridge");
            // A waterfall is heard from the dry ground beside it.
            FallSound roar = lands ? lands.GetComponentInChildren<FallSound>() : null;
            Vector3 bank = Vector3.zero;
            for (float r = 8f; r < 24f && bank == Vector3.zero && roar; r += 2f)
                for (int a = 0; a < 16; a++)
                {
                    Vector3 p = roar.transform.position + Quaternion.Euler(0f, a * 22.5f, 0f) * Vector3.forward * r;
                    if (WideLands.Water(p.x, p.z, out float level) && WideLands.Height(p.x, p.z) < level || WideLands.Slope(p.x, p.z) > .5f) continue;
                    bank = new Vector3(p.x, WideLands.Height(p.x, p.z) + .1f, p.z); break;
                }
            if (bank != Vector3.zero) { player.TeleportTo(bank); yield return new WaitForSeconds(1.2f); }
            Check(roar && bank != Vector3.zero && System.Array.IndexOf(FurnitureAudio.Playing, LoopSound.Waterfall) >= 0,
                "A waterfall roars where its water lands, heard " + (roar ? Vector3.Distance(bank, roar.transform.position).ToString("0") : "?") + " m off");

            // A hamlet: its houses and people there as the wanderer comes, its name on the card, its folk at their work.
            WideLandsPlaces.Hamlet farm = System.Array.Find(places.hamlets, h => h.kind == "farm");
            player.TeleportTo(new Vector3(farm.x + 3f, WideLands.Height(farm.x + 3f, farm.z - 3f) + .1f, farm.z - 3f));
            yield return new WaitForSeconds(1.2f);
            FarPlace near = null;
            foreach (FarPlace f in Object.FindObjectsByType<FarPlace>(FindObjectsSortMode.None)) if (f.name.Contains("Thistledown")) near = f;
            Check(near && near.Shown, "Thistledown is there as the wanderer comes to it");
            var hud = Object.FindAnyObjectByType<VillageHud>();
            yield return null;
            Check(hud && hud.location && hud.location.text == Lang.T("place.thistledown"), "The card says where the wanderer is: " + (hud && hud.location ? hud.location.text : "?"));
            Check(MonsterSpawner.Safe(player.transform.position), "No creature comes into a hamlet");
            TownLife life = null;
            foreach (TownLife l in TownLife.All) if (!l.primary && l.transform.IsChildOf(near.transform)) life = l;
            var folk = new List<Townsfolk>();
            foreach (Townsfolk t in Object.FindObjectsByType<Townsfolk>(FindObjectsSortMode.None)) if (t.life == life && life) folk.Add(t);
            Check(life && life.spots.Length > 15 && life.walk.Length > 0 && folk.Count == 4 && TownLife.Active != life, "Its four people live by its own ground and places (" + (life ? life.spots.Length : 0) + "), not the vale's");
            int everyone = 0, stiff = 0;
            foreach (Townsfolk t in Object.FindObjectsByType<Townsfolk>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                everyone++;
                foreach (Animator a in t.GetComponentsInChildren<Animator>(true)) if (!a.runtimeAnimatorController) stiff++;
            }
            Check(everyone > 20 && stiff == 0, "Every one of the " + everyone + " townsfolk, the vale's and the hamlets', has their animations (" + stiff + " without)");
            Townsfolk hollis = folk.Find(t => t.id == "hollis");
            VillageClock.Active.Set(VillageClock.Active.Day, VillageClock.Active.Season, VillageClock.Active.Year, 8.6f * 60f);
            yield return new WaitForSeconds(.5f);
            Check(hollis && hollis.Spot >= 0 && life.spots[hollis.Spot].name.StartsWith("field") && hollis.Doing == TownActivity.Dig, "At half past eight Hollis is digging in a field (" + (hollis && hollis.Spot >= 0 ? life.spots[hollis.Spot].name : "?") + ")");
            float walked = hollis.Walked;
            for (float h = 8.8f; h <= 10.2f; h += .2f)
            {
                VillageClock.Active.Set(VillageClock.Active.Day, VillageClock.Active.Season, VillageClock.Active.Year, h * 60f);
                yield return new WaitForSeconds(.6f);
            }
            for (int i = 0; i < 40 && hollis.Walking; i++) yield return new WaitForSeconds(.25f);
            Check(hollis.Walked > walked + 2f && life.Walkable(hollis.transform.position), "By ten he has walked " + (hollis.Walked - walked).ToString("0") + " m on to the other field, on his own ground");

            // An abandoned house: put away while far, there when near; a ruin's land name.
            WideLandsPlaces.Ruin ruin = places.ruins[0];
            FarPlace ruinPlace = null;
            foreach (FarPlace f in Object.FindObjectsByType<FarPlace>(FindObjectsSortMode.None)) if (f.name.Contains(ruin.id)) ruinPlace = f;
            yield return new WaitForSeconds(.8f);
            Check(ruinPlace && !ruinPlace.Shown, "An abandoned house far off is put away");
            player.TeleportTo(new Vector3(ruin.x + 4f, WideLands.Height(ruin.x + 4f, ruin.z - 5f) + .1f, ruin.z - 5f));
            yield return new WaitForSeconds(1.2f);
            Check(ruinPlace.Shown && hud.location.text == Lang.T("place.ruin"), "…and there as the wanderer comes to it (\"" + hud.location.text + "\")");

            // The mere: water to see, to drink from, to fish in, deep water no one walks into.
            WideLandsPlaces.Lake mere = System.Array.Find(places.lakes, l => l.id == "mere");
            Vector2 shore = new Vector2(mere.x, mere.z);
            for (float r = 40f; r < 200f; r += 1f)
            {
                Vector2 q = new Vector2(mere.x + r, mere.z);
                if (!WideLands.Water(q.x, q.y, out float lv) || WideLands.Height(q.x, q.y) > lv + .1f) { shore = q + Vector2.right * 2f; break; }
            }
            player.TeleportTo(new Vector3(shore.x, WideLands.Height(shore.x, shore.y) + .1f, shore.y));
            yield return new WaitForSeconds(1f);
            WorldChunk chunk = WorldStreamer.Active.ChunkAt(player.transform.position + Vector3.left * 6f);
            Transform water = chunk ? chunk.transform.Find("Water") : null;
            Transform deep = chunk ? chunk.transform.Find("Deep water") : null;
            Check(water && water.gameObject.activeSelf && water.GetComponent<MeshFilter>().sharedMesh.vertexCount > 0, "The mere's water is drawn by the chunk on its shore");
            bool walled = false;
            foreach (Vector2Int c in new List<Vector2Int>(WorldStreamer.Active.Loaded))
            {
                WorldChunk loaded = WorldStreamer.Active.ChunkAt(WorldGrid.Centre(c));
                Transform walls = loaded ? loaded.transform.Find("Deep water") : null;
                walled |= walls && walls.GetComponent<MeshCollider>().enabled && walls.GetComponent<MeshCollider>().sharedMesh && walls.GetComponent<MeshCollider>().sharedMesh.vertexCount > 0;
            }
            Check(walled, "Walls nobody sees stand round the mere's deep water");
            bool fishable = false;
            for (float d = 3f; d < 12f && !fishable; d += .5f) fishable = WideLands.Fishable(player.transform.position + Vector3.left * d, out _);
            Check(fishable, "A float can be cast on it from the shore");
            bool drink = false;
            foreach (DrinkingWater w in Object.FindObjectsByType<DrinkingWater>(FindObjectsSortMode.None))
                if (w.place == "water.wild" && Vector3.Distance(w.transform.position, player.transform.position) < 40f) drink = true;
            Check(drink, "There are places to drink along its shore");
            player.TeleportTo(player.transform.position + Vector3.left * .5f);
            Vector3 before = player.transform.position;
            float walkedIn = 0f;
            // West, out into the mere, as the stick would push it (the camera's frame).
            Vector3 viewForward = Vector3.ProjectOnPlane(player.view ? player.view.forward : Vector3.forward, Vector3.up).normalized, viewRight = Vector3.Cross(Vector3.up, viewForward);
            var west = new Vector2(Vector3.Dot(Vector3.left, viewRight), Vector3.Dot(Vector3.left, viewForward));
            player.enabled = false;
            float deepest = 0f, still = 0f; Vector3 last = player.transform.position;
            for (float t = 0f; t < 12f && still < 1f; t += Time.deltaTime)
            {
                player.Move(west, Time.deltaTime); yield return null;
                deepest = Mathf.Max(deepest, WideLands.Depth(player.transform.position.x, player.transform.position.z));
                still = FlatDistance(player.transform.position, last) < .002f ? still + Time.deltaTime : 0f;
                last = player.transform.position;
            }
            player.enabled = true;
            walkedIn = WideLands.Depth(player.transform.position.x, player.transform.position.z);
            float waded = FlatDistance(player.transform.position, before);
            Check(deepest > .4f && walkedIn < WorldChunk.Wading + .3f, "Walking out into the mere the wanderer wades " + waded.ToString("0.0") + " m into the shallows and stops where it grows deep (" + walkedIn.ToString("0.00") + " m under them)");

            // The creatures: 50 bodies, 150 kinds, each with its look and name; each body brought in stands, moves and can be hurt.
            WildMonsters wild = WildMonsters.Active;
            Check(wild && wild.bodies.Length == 50 && System.Array.TrueForAll(wild.bodies, b => b) && wild.looks.Length == 150 && System.Array.TrueForAll(wild.looks, m => m),
                "The wild's 50 bodies are laid out with the 150 kinds' looks");
            var ids = new HashSet<string>(); var names = new HashSet<string>();
            foreach (MonsterKind k in MonsterKinds.All) { ids.Add(k.id); names.Add(k.Name); }
            Check(MonsterKinds.All.Length == 150 && ids.Count == 150 && names.Count == 150, "150 kinds, each its own id and its own name (" + names.Count + " names)");
            foreach (MonsterKind k in MonsterKinds.All)
                if (k.Name.Contains("monster.") || Goods.Price(Goods.Item(k.loot)) <= 0) throw new System.Exception("A kind without a name or a loot that is no good: " + k.id + " (" + k.Name + ", " + k.loot + ")");
            Check(true, "Every kind is named in English and leaves something that is a good");
            WideLandsPlaces.Hamlet steppe = System.Array.Find(places.hamlets, h => h.kind == "steppe");
            Vector3 field = new Vector3(steppe.x + 60f, 0f, steppe.z - 40f);
            field.y = WideLands.Height(field.x, field.z) + .1f;
            player.TeleportTo(field);
            yield return new WaitForSeconds(1f);
            wild.Clear();
            int stood = 0; var badBodies = new List<string>();
            for (int b = 0; b < MonsterKinds.Bodies.Length; b++)
            {
                MonsterKind k = System.Array.Find(MonsterKinds.All, x => x.body == MonsterKinds.Bodies[b]);
                Vector3 at = player.transform.position + new Vector3(6f, 0f, 0f);
                Monster m = wild.Bring(k, new Vector3(at.x, WideLands.Height(at.x, at.z), at.z));
                yield return null; yield return null;
                // All its parts together (a body may be several meshes: the mushroom king's cap and stalk).
                SkinnedMeshRenderer[] parts = m ? m.GetComponentsInChildren<SkinnedMeshRenderer>() : new SkinnedMeshRenderer[0];
                SkinnedMeshRenderer body = parts.Length > 0 ? parts[0] : null;
                Bounds whole = body ? body.bounds : new Bounds();
                foreach (SkinnedMeshRenderer part in parts) whole.Encapsulate(part.bounds);
                float tall = body ? whole.size.y : 0f;
                Material want = wild.looks[System.Array.IndexOf(MonsterKinds.All, k)];
                bool ok = m && m.Alive && body && System.Array.TrueForAll(parts, part => part.enabled && part.sharedMaterial == want) && tall > k.body.tall * .45f && tall < k.body.tall * 2f
                    && m.animator && m.animator.HasState(0, Animator.StringToHash("Attack"));
                if (ok) stood++; else badBodies.Add(k.body.id + " (" + tall.ToString("0.0") + " m)");
                wild.Clear();
            }
            Check(stood == 50, "Each of the 50 bodies, brought in, stands its height in its look, animated" + (badBodies.Count > 0 ? ": not " + string.Join(", ", badBodies) : ""));
            // One fought with a sword: struck it loses health, it fights back, it dies paying coins.
            belt.items[9] = new ToolStack { kind = ToolKind.Weapon, amount = 1, crop = "sword" };
            belt.SelectSlot(9); yield return new WaitForSeconds(.6f);
            MonsterKind green = MonsterKinds.Find("blob_green.plain");
            Vector3 forward = Vector3.ProjectOnPlane(player.model.forward, Vector3.up).normalized;
            Monster foe = wild.Bring(green, player.transform.position + forward * 1.3f);
            var wallet = player.GetComponent<PlayerWallet>();
            int purse = wallet.Coins;
            yield return null;
            Check(foe && foe.Kind == green && Mathf.Approximately(foe.maxHealth, green.health) && foe.Name == green.Name, "A " + foe.Name + " (level " + green.level + ", " + green.health + " health) comes in");
            for (int swing = 0; swing < 14 && foe.Health > 0f; swing++)
            {
                Vector3 to = foe.transform.position - player.transform.position; to.y = 0f;
                if (to.sqrMagnitude > .01f) player.model.rotation = Quaternion.LookRotation(to.normalized);
                if (to.magnitude > 1.4f) foe.transform.position = player.transform.position + to.normalized * 1.1f;
                belt.UseSelected();
                yield return new WaitForSeconds(.75f);
            }
            Check(foe.Health <= 0f && wallet.Coins >= purse + green.coins, "The sword brings it down: " + (wallet.Coins - purse) + " coins");
            yield return new WaitForSeconds(2.6f);
            // Out in the wild on their own: given a moment in the woods, the land's own creatures come.
            wild.Clear();
            WideLandsPlaces.Hamlet wood = System.Array.Find(places.hamlets, h => h.kind == "wood");
            Vector3 woods = new Vector3(330f, 0f, 150f); woods.y = WideLands.Height(woods.x, woods.z) + .1f;
            player.TeleportTo(woods);
            VillageClock.Active.Set(VillageClock.Active.Day, VillageClock.Active.Season, VillageClock.Active.Year, 11f * 60f);
            for (int i = 0; i < 40 && wild.About.Count < 3; i++) yield return new WaitForSeconds(.25f);
            bool fit = wild.About.Count > 0;
            foreach (var (m, k) in wild.About)
                fit &= System.Array.IndexOf(k.body.lands, WideLands.BiomeAt(m.transform.position.x, m.transform.position.z)) >= 0 || k.body.ruins;
            Check(wild.About.Count >= 3 && fit, wild.About.Count + " of the forest's own creatures come about the wanderer in the woods");
            wild.Clear();
            // The map: the whole lands painted, a click away, with the wanderer's arrow on it and the hamlets named.
            WorldMap map = Object.FindAnyObjectByType<WorldMap>();
            Check(map && map.landsMap && map.landsHint, "The map window has the whole lands' picture and the line saying so");
            map.SetOpen(true); yield return null;
            map.ShowLands(true); yield return null; yield return null;
            int named = 0;
            foreach (Text label in map.panel.GetComponentsInChildren<Text>()) if (label.text == Lang.T("place.reedwater") || label.text == Lang.T("place.mere")) named++;
            Vector2 arrow = map.fullArrow.anchoredPosition, size = map.fullImage.rectTransform.rect.size;
            Vector2 wantAt = new Vector2((woods.x - WideLands.OriginX) / WideLands.Span - .5f, (woods.z - WideLands.OriginZ) / WideLands.Span - .5f) * size;
            Check(map.WholeLands && map.fullImage.texture == map.landsMap && named >= 2 && Vector2.Distance(arrow, wantAt) < 8f,
                "A click shows the whole lands: the hamlets and the mere named, the arrow where the wanderer stands");
            map.ShowLands(false); yield return null;
            Check(!map.WholeLands && map.fullImage.texture == map.View, "…and another the land round them again");
            map.SetOpen(false);
            player.ReturnHome();
        }

        /// <summary>Whether a homestead flag could be built a few metres from a point.</summary>
        static bool FlagRoom(BuildWorld world, BlockType flag, VillagePlayer player, Vector3 near)
        {
            for (int r = 4; r <= 9; r++)
                for (int a = 0; a < 12; a++)
                {
                    Vector3 p = near + Quaternion.Euler(0f, a * 30f, 0f) * Vector3.forward * r;
                    if (!Solidity.Floor(p + Vector3.up * 2f, 2f, 3f, 1f, out float y)) continue;
                    if (world.Blocked(world.CellOf(new Vector3(p.x, y, p.z)), flag, player) == null) return true;
                }
            return false;
        }
        static void DaysOn(int ahead)
        {
            VillageClock clock = VillageClock.Active;
            int n = clock.DayNumber + ahead, perYear = 4 * VillageClock.DaysPerSeason, rest = n % perYear;
            clock.Set(rest % VillageClock.DaysPerSeason + 1, (Season)(rest / VillageClock.DaysPerSeason), n / perYear + 1, clock.TimeOfDay);
        }
        static Vector3 FootOf(IChoppable tree) => tree is ChoppableTree village ? village.transform.position - Vector3.up * village.transform.lossyScale.y : tree.transform.position;
        /// <summary>A spot a step and a bit from a tree's foot with room to stand and swing, on the ground at its foot's height.</summary>
        static bool StandBy(Vector3 foot, out Vector3 stand)
        {
            for (int a = 0; a < 8; a++)
            {
                Vector3 dir = Quaternion.Euler(0f, a * 45f + 22.5f, 0f) * Vector3.forward;
                stand = foot + dir * 1.45f;
                if (!Solidity.Floor(stand + Vector3.up * 1.2f, 1.2f, 2f, .5f, out float y) || Mathf.Abs(y - foot.y) > .4f) continue;
                stand.y = y;
                if (Solidity.Room(stand + Vector3.up * .05f, .32f, 1.6f)) return true;
            }
            stand = foot;
            return false;
        }
        /// <summary>Stands by a tree facing it with the axe, true when the axe would strike that tree (nothing else nearer in
        /// front, nothing between).</summary>
        IEnumerator FaceTree(VillagePlayer player, PlayerToolbelt belt, IChoppable tree, Vector3 stand, bool[] ok)
        {
            Vector3 foot = FootOf(tree);
            player.TeleportTo(stand + Vector3.up * .06f);
            player.model.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(foot - stand, Vector3.up));
            Hold(belt, ToolKind.Axe); yield return new WaitForSeconds(.7f);
            ok[0] = ReferenceEquals(belt.AxeTarget, tree);
        }
        /// <summary>The first of the trees that the axe can be put to from beside it.</summary>
        IEnumerator FirstReachable<T>(VillagePlayer player, PlayerToolbelt belt, List<(T tree, Vector3 stand)> trees, int from, int step, (T, Vector3)[] found) where T : IChoppable
        {
            var ok = new bool[1];
            for (int i = from; i >= 0 && i < trees.Count; i += step)
            {
                IEnumerator face = FaceTree(player, belt, trees[i].tree, trees[i].stand, ok);
                while (face.MoveNext()) yield return face.Current;
                if (ok[0]) { found[0] = trees[i]; yield break; }
            }
        }
        IEnumerator FellAndDig(VillagePlayer player, PlayerToolbelt belt, IChoppable tree, Vector3 stand, string what, bool claimed)
        {
            Vector3 foot = FootOf(tree);
            var ok = new bool[1];
            IEnumerator face = FaceTree(player, belt, tree, stand, ok);
            while (face.MoveNext()) yield return face.Current;
            Check(ok[0], what + ": the axe is put to it");
            for (int i = 0; i < 6 && !tree.IsStump; i++) { belt.UseSelected(); yield return new WaitForSeconds(.65f); }
            Check(tree.IsStump, what + ": felled with the axe");
            yield return new WaitForSeconds(ChunkTree.FallTime + ChoppableTree.SplitDelay + 1f);
            Hold(belt, ToolKind.Shovel); yield return new WaitForSeconds(.7f);
            player.model.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(foot - player.transform.position, Vector3.up));
            int before = Pieces("log", foot, 3f).Count;
            bool first = belt.UseSelected(); string firstSaid = belt.Message;
            Check(first && !tree.DugOut && firstSaid == Lang.F("stump.dig", 1), what + ": the shovel's first strike digs round the roots (\"" + firstSaid + "\")");
            yield return new WaitForSeconds(.7f);
            belt.UseSelected(); string said = belt.Message;
            Check(tree.DugOut && said == Lang.T(claimed ? "stump.out_claimed" : "stump.out"), what + ": the second takes the stump out (\"" + said + "\")");
            yield return new WaitForSeconds(1.2f);
            Check(Pieces("log", foot, 3f).Count == before + 1, what + ": a log lies by the hole");
            Collider c = tree.transform.GetComponent<Collider>();
            Check(c && !c.enabled, what + ": nothing stands there to bump into");
        }
        IEnumerator StumpChecks(VillagePlayer player, PlayerToolbelt belt)
        {
            belt.items[8] = new ToolStack { kind = ToolKind.Axe }; belt.items[9] = new ToolStack { kind = ToolKind.Shovel };
            BuildWorld world = BuildWorld.Active;
            var claim = world ? world.GetComponent<HomesteadClaim>() : null;
            Check(world && claim && claim.line, "The homestead claims are installed on the build world, with their border's line");
            BlockType flag = world.catalog.Find("homestead_flag");
            Check(flag != null, "The hammer can build a homestead flag");
            // Village trees with room to stand by them: one to dig out in the open, one inside a claim.
            var village = new List<(ChoppableTree tree, Vector3 stand)>();
            foreach (ChoppableTree t in Object.FindObjectsByType<ChoppableTree>(FindObjectsSortMode.None))
                if (!t.IsStump && t.crown && StandBy(FootOf(t), out Vector3 s) && !HomesteadClaim.Claimed(FootOf(t))) village.Add((t, s));
            Check(village.Count >= 2, "Village trees to try the shovel on (" + village.Count + " with room by them)");
            var pick = new (ChoppableTree, Vector3)[1];
            IEnumerator find = FirstReachable(player, belt, village, 0, 1, pick);
            while (find.MoveNext()) yield return find.Current;
            var (open, openStand) = pick[0];
            Check(open, "A village tree the axe can be put to");
            village.RemoveAll(v => FlatDistance(FootOf(v.tree), FootOf(open)) <= HomesteadClaim.Half + 10f);
            // (Only trees with level ground near them where a flag can be built: not up on a terrace.)
            village.RemoveAll(v => !FlagRoom(world, flag, player, FootOf(v.tree)));
            pick[0] = default;
            find = FirstReachable(player, belt, village, 0, 1, pick);
            while (find.MoveNext()) yield return find.Current;
            var (inClaim, inStand) = pick[0];
            Check(inClaim, "Another, well away from it");
            // Out in the open: dug out, it grows back on its day.
            IEnumerator dig = FellAndDig(player, belt, open, openStand, "A village tree", false);
            while (dig.MoveNext()) yield return dig.Current;
            Check(!open.Cleared && open.GetComponents<Renderer>().Length > 0 && !open.GetComponent<Renderer>().enabled, "…its stump is gone from sight, not cleared for good");
            SaveData saved = SaveGame.Capture();
            int at = saved.stumpIds.IndexOf(PersistentWorldId.Of(open));
            Check(at >= 0 && saved.stumpDug[at] == 1, "A save keeps the stump as dug out");
            DaysOn(open.regrowDays); yield return null; yield return null;
            Check(!open.IsStump && !open.DugOut && open.GetComponent<Renderer>().enabled && open.GetComponent<Collider>().enabled, "Dug out in the open, the tree grows back on its day");
            // A homestead flag near the second tree: its claim takes the tree in.
            Vector3 claimFoot = FootOf(inClaim);
            Vector3Int cell = default; bool placed = false;
            for (int r = 4; r <= 9 && !placed; r++)
                for (int a = 0; a < 12 && !placed; a++)
                {
                    Vector3 p = claimFoot + Quaternion.Euler(0f, a * 30f, 0f) * Vector3.forward * r;
                    if (!Solidity.Floor(p + Vector3.up * 2f, 2f, 3f, 1f, out float y)) continue;
                    cell = world.CellOf(new Vector3(p.x, y, p.z));
                    if (world.Blocked(cell, flag, player) == null) placed = world.Place(cell, flag, 0);
                }
            Check(placed && HomesteadClaim.Claimed(claimFoot), "A homestead flag built " + FlatDistance(world.Base(cell), claimFoot).ToString("0.0") + " m from a tree claims the land it stands on");
            Check(!HomesteadClaim.Claimed(world.Base(cell) + new Vector3(HomesteadClaim.Half + 1f, 0f, 0f)) && HomesteadClaim.Claimed(world.Base(cell) + new Vector3(HomesteadClaim.Half - 1f, 0f, HomesteadClaim.Half - 1f)),
                "The claim is " + HomesteadClaim.Size + " x " + HomesteadClaim.Size + " m round the flag");
            dig = FellAndDig(player, belt, inClaim, inStand, "A tree inside the claim", true);
            while (dig.MoveNext()) yield return dig.Current;
            yield return new WaitForSeconds(.6f);
            LineRenderer border = claim.GetComponentInChildren<LineRenderer>();
            Check(border && border.gameObject.activeInHierarchy && border.positionCount == 4 * Mathf.RoundToInt(HomesteadClaim.Size), "With the shovel in hand the claim's border is drawn on the ground (" + (border ? border.positionCount : 0) + " points)");
            Check(inClaim.Cleared, "…its tree is cleared for good");
            saved = SaveGame.Capture();
            at = saved.stumpIds.IndexOf(PersistentWorldId.Of(inClaim));
            Check(at >= 0 && saved.stumpDug[at] == 2, "A save keeps it cleared for good");
            DaysOn(30); yield return null; yield return null;
            Check(inClaim.IsStump && inClaim.DugOut && !inClaim.GetComponent<Renderer>().enabled, "A month on, nothing has grown back inside the claim");
            Hold(belt, ToolKind.Axe); yield return new WaitForSeconds(.6f);
            Check(!border.gameObject.activeInHierarchy, "With another tool in hand the border is gone");
            world.Remove(cell);

            // The wild trees the chunks grow, the same way.
            WorldStreamer streamer = WorldStreamer.Active;
            Check(streamer, "The streamed world is there");
            var wild = new List<(ChunkTree tree, Vector3 stand)>();
            foreach (Vector2Int c in new List<Vector2Int>(streamer.Loaded))
            {
                WorldChunk chunk = streamer.ChunkAt(WorldGrid.Centre(c));
                if (chunk) foreach (ChunkTree t in chunk.Trees) if (!t.IsStump && !MonsterSpawner.Safe(t.transform.position) && StandBy(t.transform.position, out Vector3 s)) wild.Add((t, s));
            }
            Check(wild.Count >= 2, "Wild trees grown by the chunks to try the shovel on (" + wild.Count + ")");
            var wildPick = new (ChunkTree, Vector3)[1];
            find = FirstReachable(player, belt, wild, 0, 1, wildPick);
            while (find.MoveNext()) yield return find.Current;
            var (wildOpen, wildOpenStand) = wildPick[0];
            Check(wildOpen, "A wild tree the axe can be put to");
            wild.RemoveAll(v => FlatDistance(v.tree.transform.position, wildOpen.transform.position) <= HomesteadClaim.Half + 10f);
            wild.RemoveAll(v => !FlagRoom(world, flag, player, v.tree.transform.position));
            wildPick[0] = default;
            find = FirstReachable(player, belt, wild, 0, 1, wildPick);
            while (find.MoveNext()) yield return find.Current;
            var (wildIn, wildInStand) = wildPick[0];
            Check(wildIn, "Another wild tree, well away from it");
            string openId = wildOpen.Id, inId = wildIn.Id;
            Vector3 wildFoot = wildIn.transform.position;
            dig = FellAndDig(player, belt, wildOpen, wildOpenStand, "A wild tree", false);
            while (dig.MoveNext()) yield return dig.Current;
            Check(streamer.IsDugOut(openId) && !streamer.ClearedForGood(openId), "Its chunk remembers the stump dug out, not cleared");
            placed = false;
            for (int r = 4; r <= 9 && !placed; r++)
                for (int a = 0; a < 12 && !placed; a++)
                {
                    Vector3 p = wildFoot + Quaternion.Euler(0f, a * 30f, 0f) * Vector3.forward * r;
                    if (!Solidity.Floor(p + Vector3.up * 2f, 2f, 3f, 1f, out float y)) continue;
                    cell = world.CellOf(new Vector3(p.x, y, p.z));
                    if (world.Blocked(cell, flag, player) == null) placed = world.Place(cell, flag, 0);
                }
            Check(placed && HomesteadClaim.Claimed(wildFoot), "A flag built by a wild tree claims it");
            dig = FellAndDig(player, belt, wildIn, wildInStand, "A wild tree inside the claim", true);
            while (dig.MoveNext()) yield return dig.Current;
            Check(streamer.ClearedForGood(inId), "Its chunk remembers it cleared for good");
            saved = SaveGame.Capture();
            Check(saved.worldCleared.Contains(inId) && saved.worldDug.Contains(openId), "A save keeps both (dug out, cleared for good)");
            DaysOn(30); yield return new WaitForSeconds(1.2f);
            // Let every chunk go and grow them again round the wanderer: what was dug out is as it was left.
            streamer.Reload(); streamer.Prepare(player.transform.position); yield return null;
            ChunkTree again = null, openAgain = null;
            foreach (Vector2Int c in new List<Vector2Int>(streamer.Loaded))
            {
                WorldChunk chunk = streamer.ChunkAt(WorldGrid.Centre(c));
                if (chunk) foreach (ChunkTree t in chunk.Trees) { if (t.Id == inId) again = t; if (t.Id == openId) openAgain = t; }
            }
            Check(again && again.IsStump && again.DugOut, "A month on and the chunk grown again, the tree inside the claim is still gone");
            Check(!openAgain || !openAgain.IsStump, "…while the one dug out in the open has grown back");
            world.Remove(cell);
        }
    }
}
