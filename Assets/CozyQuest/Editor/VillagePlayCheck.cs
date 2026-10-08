using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace CozyQuest.Editor
{
    [InitializeOnLoad]
    public static class VillagePlayCheck
    {
        static VillagePlayCheck()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if(state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("CozyQuest.Check", false))
                {
                    SessionState.SetBool("CozyQuest.Check", false);
                    new GameObject("Temporary play validation").AddComponent<VillageCheckRunner>();
                }
            };
            EditorApplication.update += Requested;
        }
        static double nextWatch;
        // Watched the same way the builder watches its own requests, so a request left by an agent
        // outside Unity is picked up whenever it lands, not only on the next domain reload.
        static void Requested()
        {
            if(EditorApplication.timeSinceStartup < nextWatch) return;
            nextWatch = EditorApplication.timeSinceStartup + 1d;
            if(EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying) return;
            // A quick run of the starter homestead's checks alone, for work on the homestead's art.
            if(File.Exists("Library/CozyQuestStarterCheck.request")) {File.Delete("Library/CozyQuestStarterCheck.request");SessionState.SetBool("CozyQuest.CheckStarter",true);Run();return;}
            // The wanderer's life alone: vitals, faces, eating, drinking, fainting, berry bushes (about a minute).
            if(File.Exists("Library/CozyQuestSurvivalCheck.request")) {File.Delete("Library/CozyQuestSurvivalCheck.request");SessionState.SetBool("CozyQuest.CheckSurvival",true);Run();return;}
            // The town and its townsfolk alone (about a minute).
            if(File.Exists("Library/CozyQuestTownCheck.request")) {File.Delete("Library/CozyQuestTownCheck.request");SessionState.SetBool("CozyQuest.CheckTown",true);Run();return;}
            // Nothing walked through: every part at body height over the village, the town and the streamed world (a minute or two).
            if(File.Exists("Library/CozyQuestSolidCheck.request")) {File.Delete("Library/CozyQuestSolidCheck.request");SessionState.SetBool("CozyQuest.CheckSolid",true);Run();return;}
            // The vale's market and the woods' creatures alone: shops, buying and selling, a weapon's swing (about half a minute).
            if(File.Exists("Library/CozyQuestMarketCheck.request")) {File.Delete("Library/CozyQuestMarketCheck.request");SessionState.SetBool("CozyQuest.CheckMarket",true);Run();return;}
            // The vale's gardens and their keepers alone: picking, the market, sowing (about a minute).
            if(File.Exists("Library/CozyQuestGardenCheck.request")) {File.Delete("Library/CozyQuestGardenCheck.request");SessionState.SetBool("CozyQuest.CheckGardens",true);Run();return;}
            // The wide lands alone: the shovel and stumps, homestead claims (about a minute).
            if(File.Exists("Library/CozyQuestLandsCheck.request")) {File.Delete("Library/CozyQuestLandsCheck.request");SessionState.SetBool("CozyQuest.CheckLands",true);Run();return;}
            if(!File.Exists("Library/CozyQuestCheck.request")) return;
            // Let a pending rebuild bake into the scene first, or the checks run against the old one.
            foreach(string pending in new[]{"Build","Cottage","Garden","Tools","Inventory","Art","Hud","Look","Audio","Wanderer"})
                if(File.Exists("Library/CozyQuest"+pending+".request")) return;
            File.Delete("Library/CozyQuestCheck.request"); Run();
        }
        [MenuItem("CozyQuest/Validate playable village")]
        public static void Run()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode) return;
            SessionState.SetBool("CozyQuest.Check", true);
            EditorApplication.isPlaying = true;
        }
    }
    // An editor-only, temporary component drives the real input and real collision motor.
    public sealed partial class VillageCheckRunner : MonoBehaviour
    {
        const string Report = "Library/CozyQuestValidation.txt";
        // Where the movement, running, footstep and camera checks start: open meadow in the east with room to run in every
        // direction (the old spot, 3, -16, has stood inside an arrival cottage since the village threshold was built).
        static readonly Vector3 MovementStart = new Vector3(20.5f, .06f, -20.5f);
        VillagePlayer player;
        Keyboard keyboard;
        bool failed;
        float audioPeak, loudestYet;
        readonly float[] outputSamples = new float[1024];
        void Update()
        {
            AudioListener.GetOutputData(outputSamples, 0);
            foreach(float sample in outputSamples) audioPeak=Mathf.Max(audioPeak,Mathf.Abs(sample));
        }
        IEnumerator Start()
        {
            // A paused editor or a zero time scale makes WaitForSeconds stall forever before the first assertion.
            // Validation owns this temporary play session, so it can safely start from real time.
            EditorApplication.isPaused = false;
            Time.timeScale = 1f;
            File.WriteAllText(Report, "CozyQuest Unity play-mode validation\nUnity " + Application.unityVersion + "\n");
            Application.logMessageReceived += Log;
            IEnumerator tests = Tests();
            while(true)
            {
                object next;
                try { if(!tests.MoveNext()) break; next=tests.Current; }
                catch(Exception ex) {failed=true;File.AppendAllText(Report,"FAIL: "+ex+"\n");break;}
                yield return next;
            }
            if(keyboard != null) InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            if(player) {player.enabled=true;player.ReturnHome();}
            PlayerVitals.Steady=false;
            Application.logMessageReceived -= Log;
            File.AppendAllText(Report,failed?"RESULT: FAIL\n":"RESULT: PASS\n");
            if(failed) Debug.LogError("CozyQuest validation failed. See " + Report);
            else Debug.Log("CozyQuest: All play-mode checks passed. See " + Report);
            EditorApplication.isPlaying=false;
        }
        void Log(string message,string stack,LogType type)
        {
            if(type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            {failed=true;File.AppendAllText(Report,"Runtime error: "+message+"\n"+stack+"\n");}
        }
        /// <summary>Whether a line of the pickup feed above the minimap says this now.</summary>
        static bool FeedSays(VillageHud hud, string text)
        {
            PickupFeed feed = hud ? hud.GetComponent<PickupFeed>() : null;
            if (!feed) return false;
            foreach (string line in feed.Shown) if (line.Contains(text)) return true;
            return false;
        }
        /// <summary>How many of a crop are in the bag, of every quality.</summary>
        static int CropCount(PlayerBag bag, string id)
        {
            int count=0;
            foreach(string key in bag.Kinds) if(Items.IsCrop(key,out string crop,out _) && crop==id) count+=bag.Count(key);
            return count;
        }
        void Check(bool condition,string name)
        {
            if(!condition) throw new Exception(name);
            File.AppendAllText(Report,"PASS: "+name+"\n");
        }
        // The wardrobe: C opens it over the bag, face coverings follow their rules, a bigger bag opens more slots,
        // a smaller one is refused while things would not fit, and the tools in the quick slots ride on the body.
        IEnumerator WardrobeChecks(VillagePlayer player, PlayerToolbelt belt, InventoryWindow inventory, VillageHud hud)
        {
            var wardrobe = player.GetComponent<Wardrobe>();
            var window = hud.GetComponent<CharacterWindow>();
            Check(wardrobe && wardrobe.catalog && window && window.panel && window.portraitCamera, "Wardrobe, its catalogue and the character window are baked");
            int iconless = 0, kinds = 0;
            foreach (WardrobeItem item in wardrobe.catalog.items) if (!item.icon) iconless++;
            foreach (Garment garment in CharacterWindow.Slots) if (wardrobe.catalog.For(garment).Count >= 3) kinds++;
            Check(iconless == 0 && kinds == CharacterWindow.Slots.Length, "Every garment slot offers at least three things, each with an icon ("+wardrobe.catalog.items.Length+" items, "+iconless+" without)");
            Transform Part(string name) { foreach (Transform part in player.model.GetComponentsInChildren<Transform>(true)) if (part.name == name) return part; return null; }
            bool Shown(string name) { Transform part = Part(name); return part && part.gameObject.activeSelf; }
            Check(Shown("Head hat") && !Shown("Head glasses") && !Shown("Head mask") && Wardrobe.Drawn(Part("Tunic")) == wardrobe.Item("work-shirt").torso,
                "The wanderer starts in a straw hat and the teal work shirt");

            inventory.SetOpen(true); yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.C)); yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null;
            Check(window.IsOpen && !inventory.IsOpen && player.InputLocked && window.portraitCamera.enabled && window.portrait.texture,
                "C opens the wardrobe over the bag, locks movement and turns the portrait camera on");
            Check(window.portraitCamera.cullingMask == 1 << CharacterWindow.PortraitLayer && Part("Tunic").gameObject.layer == CharacterWindow.PortraitLayer,
                "The portrait camera sees only the wanderer");

            WardrobeItem glasses = wardrobe.Item("round-glasses"), bandana = wardrobe.Item("bandana"), mask = wardrobe.Item("fox-mask");
            wardrobe.Wear(glasses); wardrobe.Wear(bandana);
            Check(wardrobe.IsWorn(glasses) && wardrobe.IsWorn(bandana) && Shown("Head glasses") && Shown("Head mouth"), "Glasses and a mouth cover are worn together");
            wardrobe.Wear(mask);
            Check(wardrobe.IsWorn(mask) && !wardrobe.IsWorn(glasses) && !wardrobe.IsWorn(bandana) && Shown("Head mask") && !Shown("Head glasses") && !Shown("Head mouth"),
                "A mask takes the place of both");
            wardrobe.Wear(glasses);
            Check(wardrobe.IsWorn(glasses) && !wardrobe.IsWorn(mask) && !Shown("Head mask"), "Putting glasses back on takes the mask off");
            wardrobe.TakeOff(Garment.Face);

            window.Show(Garment.Hat); yield return null;
            int cap = -1;
            for (int i = 0; i < window.Listed.Count; i++) if (window.Listed[i] != null && window.Listed[i].id == "knit-cap") cap = i;
            window.Choose(cap);
            Check(wardrobe.hat == "knit-cap" && Part("Head hat").GetComponent<MeshFilter>().sharedMesh == wardrobe.Item("knit-cap").head, "Choosing a hat card dresses the wanderer in it");
            window.Choose(0);
            Check(string.IsNullOrEmpty(wardrobe.hat) && !Shown("Head hat"), "The first card takes the hat off");
            wardrobe.Wear(wardrobe.Item("straw-hat"));

            wardrobe.Wear(wardrobe.Item("rucksack")); yield return null;
            Check(belt.BackpackSlots == 18 && inventory.OpenSlots == 18 && player.Bag.capacity == 150, "A rucksack opens 18 backpack slots and holds 150");
            Transform back = Part("Holster back");
            float rucksackZ = back.localPosition.z;
            int seedSlot = -1;
            for (int i = 0; i < PlayerToolbelt.QuickSlotCount; i++) if (belt.StackAt(i) != null && belt.StackAt(i).kind == ToolKind.Seeds) seedSlot = i;
            bool stowed = belt.MoveEquipmentToBackpack(seedSlot, 14);
            string refused = wardrobe.Wear(wardrobe.Item("satchel"));
            Check(stowed && refused != null && wardrobe.bag == "rucksack", "A smaller bag is refused while something sits in a slot it would not have ("+refused+")");
            belt.MoveBackpackToEquipment(14, seedSlot);
            Check(wardrobe.Wear(wardrobe.Item("satchel")) == null && belt.BackpackSlots == 12 && player.Bag.capacity == 99 && back.localPosition.z > rucksackZ,
                "Back in the satchel: 12 slots, and the slung hoe sits closer to the back");

            belt.Select(ToolKind.Hoe); yield return null; yield return null;
            Check(belt.hoeHolster && belt.axeHolster && belt.seedHolster && !belt.hoeHolster.activeSelf && belt.axeHolster.activeSelf && belt.seedHolster.activeSelf,
                "With the hoe in hand, the axe rides in the belt and the seed pouch on its strap");
            belt.Select(ToolKind.Axe); yield return null; yield return null;
            Check(belt.hoeHolster.activeSelf && !belt.axeHolster.activeSelf, "With the axe in hand, the hoe is slung across the back");
            belt.Select(ToolKind.Hoe); yield return null;

            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape)); yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null;
            Check(!window.IsOpen && !window.panel.gameObject.activeSelf && !player.InputLocked && !window.portraitCamera.enabled, "Esc closes the wardrobe and gives the controls back");
        }
        // Dropping: the key for Drop lays what is in hand on the ground, dragging a slot out of the bag drops it too,
        // and walking up to a dropped thing and pressing the key for Use picks it up again.
        IEnumerator DropChecks(VillagePlayer player, PlayerToolbelt belt, InventoryWindow inventory, VillageHud hud)
        {
            Check(GroundItems.Active && GroundItems.Active.hoe && GroundItems.Active.axe && GroundItems.Active.seeds && GroundItems.Active.wood,
                "Every kind of thing can be dropped: hoe, axe, seeds, crops, wood");
            IEnumerator Tap(Key key)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(key)); yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null;
            }
            GroundItem Lying(bool tool, ToolKind kind, string item)
            {
                foreach (GroundItem found in Object.FindObjectsByType<GroundItem>())
                    if (found.isTool == tool && (tool ? found.tool == kind : found.item == item)) return found;
                return null;
            }
            belt.Select(ToolKind.Axe); yield return null;
            yield return Tap(Key.G);
            GroundItem axe = Lying(true, ToolKind.Axe, null);
            Check(axe && belt.Count(ToolKind.Axe) == 0 && belt.SelectedSlot < 0 && player.InHand == null,
                "G drops the axe on the ground in front and leaves the hands empty");
            yield return new WaitForSeconds(.6f);
            Check(axe && Vector3.Distance(axe.transform.position, player.transform.position) < 1.4f && hud.interaction.gameObject.activeSelf && hud.interaction.text.Contains("pick up"),
                "The axe lands a step ahead and offers to be picked up (\"" + hud.interaction.text + "\")");
            Transform head = null;
            foreach (Transform part in player.model.GetComponentsInChildren<Transform>()) if (part.name == "Head") head = part;
            float standing = head.position.y, feet = player.transform.position.y;
            yield return Tap(Key.E);
            Check(belt.Count(ToolKind.Axe) == 1 && player.PickingUp && !belt.axeHolster.activeSelf, "E picks the axe up: it is counted at once and the wanderer bends down for it");
            float lowestHead = standing, lowestPalm = 9f, waitedForPickup = 0f;
            while (player.PickingUp && waitedForPickup < 2f)
            {
                lowestHead = Mathf.Min(lowestHead, head.position.y); lowestPalm = Mathf.Min(lowestPalm, player.PickupPalm.y - feet);
                waitedForPickup += Time.deltaTime; yield return null;
            }
            yield return null;
            Check(!axe && standing - lowestHead > .3f && lowestPalm < .45f && belt.axeHolster.activeSelf && player.InHand == null,
                "The wanderer bends down (head " + (standing - lowestHead).ToString("F2") + " m lower, hand " + lowestPalm.ToString("F2") + " m off the ground), takes the axe and tucks it in the belt");

            int seedSlot = -1;
            for (int i = 0; i < PlayerToolbelt.QuickSlotCount; i++) if (belt.StackAt(i) != null && belt.StackAt(i).kind == ToolKind.Seeds) seedSlot = i;
            int seeds = belt.Count(ToolKind.Seeds);
            inventory.SetOpen(true); yield return null;
            bool dragged = inventory.BeginDrag(InventorySection.Equipment, seedSlot, Vector2.zero) && inventory.DropOutside();
            GroundItem pouch = Lying(true, ToolKind.Seeds, null);
            Check(dragged && pouch && pouch.amount == seeds && belt.Count(ToolKind.Seeds) == 0, "Dragging the seeds out of the bag drops the whole pouch (" + seeds + ")");
            string crop = player.Bag.Kinds.Count > 0 ? player.Bag.Kinds[0] : null;
            int cropCount = crop != null ? player.Bag.Count(crop) : 0;
            dragged = crop != null && inventory.BeginDrag(InventorySection.Backpack, 0, Vector2.zero) && inventory.DropOutside();
            GroundItem pile = crop != null ? Lying(false, ToolKind.Hoe, crop) : null;
            Check(dragged && pile && pile.amount == cropCount && player.Bag.Count(crop) == 0, "Dragging a stack out of the bag drops all of it (" + crop + " ×" + cropCount + ")");
            inventory.SetOpen(false);
            yield return new WaitForSeconds(.6f);
            IEnumerator Gather(GroundItem thing)
            {
                thing.Interact(player);
                float waited = 0f;
                while (player.PickingUp && waited < 2f) { waited += Time.deltaTime; yield return null; }
                yield return null;
            }
            yield return Gather(pouch);
            yield return Gather(pile);
            Check(!pouch && !pile && belt.Count(ToolKind.Seeds) == seeds && player.Bag.Count(crop) == cropCount, "Picking them up puts every seed and every " + crop + " back"); 
            belt.Select(ToolKind.Hoe); yield return null;
        }
        // Settings behind the gear and How to play behind the (i): keys can be set, a taken key is swapped rather than
        // doubled, and How to play shows the keys as they are set now.
        IEnumerator MenuChecks(VillagePlayer player, VillageHud hud)
        {
            var settings = hud.GetComponent<SettingsWindow>();
            var info = hud.GetComponent<InfoWindow>();
            Check(settings && settings.panel && settings.button && info && info.panel && info.button && !hud.transform.Find("Controls"),
                "A gear and an (i) sit at the top right; the key list is gone from the corner of the screen");
            settings.SetOpen(true); yield return null;
            Check(settings.IsOpen && player.InputLocked && settings.keys.Length == VillageKeys.All.Length, "Settings opens with a key for each of the " + VillageKeys.All.Length + " controls");
            settings.Listen(Control.Jump); yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.J)); yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null;
            Check(!settings.Waiting.HasValue && !VillageKeys.Listening && VillageKeys.Label(Control.Jump) == "J", "Jump can be set to J by clicking it and pressing J");
            settings.Listen(Control.Tool); yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.G)); yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null;
            Check(VillageKeys.Label(Control.Tool) == "G" && VillageKeys.Label(Control.Drop) == "F", "Giving the tool Drop's key swaps them: tool G, drop F");
            settings.SetOpen(false); yield return null;
            Check(!player.InputLocked, "Closing settings gives the controls back");
            float ground = player.transform.position.y;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.J)); yield return new WaitForSeconds(.15f);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null;
            Check(player.transform.position.y > ground + .2f, "J now jumps");
            yield return new WaitForSeconds(1.2f);
            info.SetOpen(true); yield return null;
            int jumpRow = System.Array.IndexOf(info.keySpecs, "Jump");
            Check(info.IsOpen && player.InputLocked && jumpRow >= 0 && info.keyLabels[jumpRow].text == "J", "How to play lists the keys as they are set now (jump: " + (jumpRow >= 0 ? info.keyLabels[jumpRow].text : "missing") + ")");
            settings.SetOpen(true); yield return null;
            Check(settings.IsOpen && !info.IsOpen && player.InputLocked, "Opening settings from How to play puts How to play away");
            settings.ResetKeys(); settings.SetVolume(1, .5f, false);
            Check(VillageKeys.Label(Control.Jump) == "Space" && VillageKeys.Label(Control.Tool) == "F" && VillageSounds.Active && Mathf.Approximately(VillageSounds.Active.effectsVolume, .5f),
                "Reset puts every key back, and the effects volume follows its slider");
            settings.SetVolume(1, .9f, false);
            settings.SetOpen(false); yield return null;
        }
        // Tidy rows: the hoe's square jumps onto the grid, the next one lines up flush beside the first, the two join
        // into one bed, and T turns it off and on.
        IEnumerator RowChecks(VillagePlayer player, PlayerToolbelt belt)
        {
            MeadowFarming field = belt.field;
            // The T presses below save the switch; what Manas had saved is put back at the end.
            int savedRows = PlayerPrefs.GetInt("CozyQuest.SnapRows", 1);
            belt.Select(ToolKind.Hoe); belt.SetSnapRows(true, false); yield return null;
            Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
            bool Clear(Vector3 at)
            {
                foreach (FarmPlot plot in field.plots) if (plot && plot.gameObject.activeSelf && Vector3.Distance(Flat(plot.transform.position), at) < 4.5f) return false;
                Teleport(at - Vector3.forward * 1.35f + Vector3.up * .06f);
                return field.CanTill(player, at, out _, MeadowFarming.Reach, false);
            }
            Vector3 first = Vector3.zero; bool found = false;
            for (int i = 2; i < 14 && !found; i++) for (int j = -12; j < 9 && !found; j++)
            {
                var at = new Vector3(i * MeadowFarming.TileSize, 0f, j * MeadowFarming.TileSize);
                if (Clear(at) && Clear(at + Vector3.right * MeadowFarming.TileSize)) { first = at; found = true; }
            }
            Check(found, "Open meadow has room for two plots side by side on the meadow's grid");
            // Standing a little off the square: tidy rows pulls the hoe's square onto it.
            Teleport(first + new Vector3(.35f, 0f, -.25f) - Vector3.forward * 1.35f + Vector3.up * .06f); player.model.rotation = Quaternion.identity;
            yield return null; yield return null;
            var hud = Object.FindAnyObjectByType<VillageHud>();
            Check(Vector3.Distance(Flat(belt.TargetPoint), first) < .01f && hud.rowsButton && hud.rowsButton.gameObject.activeSelf,
                "With tidy rows on, the hoe's square jumps onto the grid (" + Flat(belt.TargetPoint) + " for " + first + "), and the rows switch shows beside the hotbar");
            yield return new WaitForSeconds(.7f);
            Vector3 second = first + Vector3.right * MeadowFarming.TileSize;
            field.Cut(first); field.Cut(second);
            FarmPlot a = belt.UseSelected() ? field.PlotAt(first) : null;
            Teleport(second + new Vector3(-.3f, 0f, .2f) - Vector3.forward * 1.35f + Vector3.up * .06f); player.model.rotation = Quaternion.identity;
            yield return new WaitForSeconds(.7f);
            FarmPlot b = belt.UseSelected() ? field.PlotAt(second) : null;
            Check(a && b && Vector3.Distance(Flat(b.transform.position), second) < .01f,
                "The next plot lines up flush beside the first (" + (b ? Flat(b.transform.position).ToString() : "none") + ")");
            Mesh Soil(FarmPlot plot) => plot.transform.Find("Furrowed soil").GetComponent<MeshFilter>().sharedMesh;
            Check(field.Neighbours(a) == 2 && field.Neighbours(b) == 8 && Soil(a) == field.soilShapes[2] && Soil(b) == field.soilShapes[8],
                "Plots side by side join into one bed: each is open only on its outer sides");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.T)); yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null;
            bool off = !belt.SnapRows;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.T)); yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null;
            Check(off && belt.SnapRows, "T turns tidy rows off and on again");
            belt.SetSnapRows(false, false);
            PlayerPrefs.SetInt("CozyQuest.SnapRows", savedRows); PlayerPrefs.Save();
        }
        // The meadow is grass until the sickle cuts it: the hoe is refused on grass, the sickle sweeps it away at the
        // moment the blade passes and gives fibre, and then the hoe tills the cut square.
        IEnumerator SickleChecks(VillagePlayer player, PlayerToolbelt belt)
        {
            MeadowFarming field = belt.field;
            int savedPattern = PlayerPrefs.GetInt("CozyQuest.Pattern", 0), savedRows = PlayerPrefs.GetInt("CozyQuest.SnapRows", 1);
            belt.Select(ToolKind.Hoe); belt.SetSnapRows(true, false); belt.SetPattern(0, false); yield return null;
            Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
            Vector3 square = Vector3.zero; bool found = false;
            for (int i = 2; i < 14 && !found; i++) for (int j = -12; j < 9 && !found; j++)
            {
                var at = new Vector3(i * MeadowFarming.TileSize, 0f, j * MeadowFarming.TileSize);
                bool far = true;
                foreach (FarmPlot plot in field.plots) if (plot && plot.gameObject.activeSelf && Vector3.Distance(Flat(plot.transform.position), at) < 4.5f) far = false;
                if (!far || !field.Grassy(at)) continue;
                Teleport(at - Vector3.forward * 1.35f + Vector3.up * .06f);
                if (field.CanTill(player, at, out _, MeadowFarming.Reach, false)) { square = at; found = true; }
            }
            Check(found, "Open grassy meadow is there to cut");
            Teleport(square + new Vector3(.1f, 0f, -.1f) - Vector3.forward * 1.35f + Vector3.up * .06f); player.model.rotation = Quaternion.identity;
            yield return null; yield return null;
            bool refused = !field.CanTill(player, square, out string reason);
            var hud = Object.FindAnyObjectByType<VillageHud>();
            Check(refused && reason.Contains("sickle") && belt.marker && belt.marker.sharedMaterial == belt.blockedMaterial,
                "Grass stands in the way of the hoe until it is cut: the square shows terracotta (\"" + reason + "\")");
            int fibre = player.Bag.Count(PlayerToolbelt.FibreItem);
            belt.Select(ToolKind.Sickle); yield return null; yield return null;
            Check(belt.sickleHead && belt.sickleHead.activeSelf && !belt.handle.activeSelf && Vector3.Distance(Flat(belt.TargetPoint), square) < .01f,
                "The sickle is in hand, short handle and all, aimed at the square");
            yield return new WaitForSeconds(.7f);
            bool swung = belt.UseSelected();
            yield return null;
            bool stillStanding = field.Grassy(square);
            yield return new WaitForSeconds(.5f);
            int gained = player.Bag.Count(PlayerToolbelt.FibreItem) - fibre;
            Check(swung && stillStanding && !field.Grassy(square) && gained >= 1,
                "The sickle sweeps and the grass falls as the blade passes, giving " + gained + " fibre");
            belt.Select(ToolKind.Hoe); yield return null; yield return null;
            yield return new WaitForSeconds(.7f);
            Check(belt.UseSelected() && field.PlotAt(square), "Then the hoe tills the cut square");
            belt.SetSnapRows(false, false);
            PlayerPrefs.SetInt("CozyQuest.Pattern", savedPattern); PlayerPrefs.SetInt("CozyQuest.SnapRows", savedRows); PlayerPrefs.Save();
        }
        // A hundred crops, the seed stall, fertiliser, the watering can and the well, and the stars a harvest earns. Every
        // crop is sown, watered and picked the same way, so the carrot stands in for them all.
        IEnumerator WateringChecks(VillagePlayer player, PlayerToolbelt belt)
        {
            MeadowFarming field = belt.field;
            CropCatalog crops = field.crops;
            VillageClock clock = VillageClock.Active;
            var hud = Object.FindAnyObjectByType<VillageHud>();
            belt.SetSnapRows(false, false); belt.SetPattern(0, false);
            int complete = 0, staged = 0;
            var ids = new System.Collections.Generic.HashSet<string>(); var kinds = new System.Collections.Generic.HashSet<CropGroup>();
            var seasons = new int[4];
            if (crops) foreach (CropType crop in crops.crops)
            {
                ids.Add(crop.id); kinds.Add(crop.group);
                bool stages = crop.stages != null && crop.stages.Length >= 3 && crop.stages.Length <= 5 && System.Array.TrueForAll(crop.stages, m => m && m.vertexCount > 0);
                if (crop.icon && stages && crop.produce && crop.produce.vertexCount > 0 && crop.growDays > 0f && crop.harvest > 0 && crop.seasons != Seasons.None) complete++;
                if (crop.stages != null && crop.stages.Length == 5) staged++;
                for (int season = 0; season < 4; season++) if (crop.InSeason((Season)season)) seasons[season]++;
            }
            Check(crops && crops.crops.Length == 100 && ids.Count == 100 && kinds.Count == 8 && complete == 100,
                "The seed catalogue holds 100 crops in 8 kinds, each with its icon, 3 to 5 stages of growth, its produce, days to ripen and its seasons (" + complete + " complete)");
            Check(staged >= 30 && seasons[0] >= 15 && seasons[1] >= 15 && seasons[2] >= 15 && seasons[3] >= 10,
                "Crops that flower first show five stages (" + staged + "), and every season has crops that grow well in it (" + string.Join(", ", seasons) + ")");
            if (!crops) yield break;
            FarmPlot plot = null;
            foreach (FarmPlot candidate in field.plots) if (candidate && candidate.gameObject.activeSelf && !candidate.Sown && candidate.Moisture <= 0f) { plot = candidate; break; }
            Check(plot, "A tilled plot is bare and dry, ready to sow");
            if (!plot) yield break;

            // The seed stall: {Use} at the market opens it; a card gives a handful of seeds, and supplies give fertiliser.
            var stall = Object.FindAnyObjectByType<SeedStall>(); var window = hud.GetComponent<SeedWindow>();
            Check(stall && window && stall.CanInteract(player) && stall.Prompt.Contains("seed"), "The market stall is the seed stall (\"" + (stall ? stall.Prompt : "none") + "\")");
            int Shown() { int n = 0; foreach (RectTransform card in window.cards) if (card.gameObject.activeSelf) n++; return n; }
            stall.Interact(player); yield return null;
            Check(window.IsOpen && player.InputLocked && window.Tab == 0 && Shown() == crops.Group(CropGroup.Roots).Count,
                "{Use} at the stall opens it on the roots: " + Shown() + " cards");
            Transform dots = window.cards[0];
            Check(dots.Find("Season 0") && dots.Find("Season 0").gameObject.activeSelf && dots.Find("Season 0").GetComponent<UnityEngine.UI.Image>().color.a > .9f
                && dots.Find("Season 1").GetComponent<UnityEngine.UI.Image>().color.a < .5f, "Each card shows the seasons its crop likes (the turnip: spring, not summer)");
            window.ShowGroup(CropGroup.Herbs); yield return null;
            CropType firstHerb = crops.Group(CropGroup.Herbs)[0];
            Check(Shown() == crops.Group(CropGroup.Herbs).Count && window.cards[0].Find("Icon").GetComponent<UnityEngine.UI.Image>().sprite == firstHerb.icon,
                "Each tab shows its own kind, a card and a picture for each crop");
            CropType carrot = crops.Find("carrot");
            int carrotSeeds = belt.CountSeeds("carrot");
            Check(window.Take(carrot) && belt.CountSeeds("carrot") == carrotSeeds + SeedWindow.Handful, "A card gives a handful of " + SeedWindow.Handful + " carrot seeds");
            window.ShowTab(SeedWindow.Supplies); yield return null;
            Check(Shown() == 4 && window.cards[0].Find("Icon").GetComponent<UnityEngine.UI.Image>().sprite && window.cards[2].Find("Icon").GetComponent<UnityEngine.UI.Image>().sprite,
                "The supplies tab offers the two fertilisers and two baits, worms and crickets, with their pictures");
            int worms = player.Bag.Count(Items.Bait("worm"));
            Check(window.TakeBait("worm") && player.Bag.Count(Items.Bait("worm")) == worms + SeedWindow.Handful, "The stall gives a tub of " + SeedWindow.Handful + " worms, into the bag");
            Check(window.TakeFertiliser(FertiliserMix.Quality) && window.TakeFertiliser(FertiliserMix.Growth)
                && belt.CountFertiliser(FertiliserMix.Quality) == SeedWindow.Handful && belt.CountFertiliser(FertiliserMix.Growth) == SeedWindow.Handful,
                "Growth and quality fertiliser, five handfuls each, each in a slot of its own");
            window.SetOpen(false); yield return null;
            Check(!window.IsOpen && !player.InputLocked, "The stall closes and gives the controls back");
            int SlotOf(System.Func<ToolStack, bool> match) { for (int i = 0; i < PlayerToolbelt.QuickSlotCount; i++) if (belt.StackAt(i) != null && match(belt.StackAt(i))) return i; return -1; }
            int carrotSlot = SlotOf(s => s.kind == ToolKind.Seeds && s.crop == "carrot"), qualitySlot = SlotOf(s => s.kind == ToolKind.Fertiliser && s.mix == FertiliserMix.Quality);
            yield return null;
            Transform badge = carrotSlot >= 0 ? hud.hotbar.GetChild(carrotSlot).Find("Icon/Badge") : null;
            Check(badge && badge.gameObject.activeSelf && badge.GetComponent<UnityEngine.UI.Image>().sprite == carrot.icon, "The carrot seeds have a slot of their own, marked with a carrot");

            // Sown, it is a carrot plot, and it does not grow in dry soil.
            Teleport(plot.transform.position - Vector3.forward * 1.35f + Vector3.up * .06f); player.model.rotation = Quaternion.identity;
            belt.SelectSlot(carrotSlot);
            yield return new WaitForSeconds(.7f);
            bool sown = belt.UseSelected();
            Check(sown && plot.Sown && plot.CropId == "carrot" && plot.foliage[0].sharedMesh == carrot.stages[0] && plot.stages.Length == carrot.stages.Length
                && belt.CountSeeds("carrot") == carrotSeeds + SeedWindow.Handful - 1, "Carrot seeds sow a carrot plot: its own sprouts, one seed spent");
            Check(Mathf.Abs(plot.growTime - carrot.growDays * VillageClock.DayLength) < 1f, "It takes the carrot's own " + carrot.growDays + " days to ripen");
            yield return new WaitForSeconds(.3f);
            Check(plot.Growth == 0f && plot.Thirsty, "In dry soil the carrots do not grow");
            // Quality fertiliser, worked in with the tool key.
            belt.SelectSlot(qualitySlot); yield return new WaitForSeconds(.4f);
            Check(belt.UseSelected() && plot.Fertiliser == FertiliserMix.Quality && belt.CountFertiliser(FertiliserMix.Quality) == SeedWindow.Handful - 1 && player.InHand == null,
                "Quality fertiliser is worked into the carrots' soil by hand, a handful used");
            yield return new WaitForSeconds(.7f);
            Check(!belt.UseSelected() && belt.Message.Contains("already"), "A plot takes one fertiliser at a time (\"" + belt.Message + "\")");

            // An empty can pours nothing; the well fills it, by the tool key or by {Use}.
            belt.Select(ToolKind.WateringCan); yield return null; yield return null;
            ToolStack can = belt.Can; can.amount = 0;
            yield return new WaitForSeconds(.7f);
            Check(!belt.UseSelected() && !plot.Watered && belt.Message.Contains("empty"), "An empty can pours nothing (\"" + belt.Message + "\")");
            Teleport(field.well.position + new Vector3(0, .06f, -1.45f)); player.model.rotation = Quaternion.identity; yield return null; yield return null;
            yield return new WaitForSeconds(.7f);
            Check(field.NearWell(player) && belt.UseSelected() && can.amount == PlayerToolbelt.CanCapacity, "At the well the tool key fills the can: " + can.amount + "/" + PlayerToolbelt.CanCapacity);
            var well = field.well.GetComponent<VillageWell>();
            can.amount = 3;
            Check(well && well.CanInteract(player) && well.Prompt.Contains("fill"), "The well offers to fill the can (\"" + (well ? VillageKeys.Say(well.Prompt) : "none") + "\")");
            well.Interact(player);
            Check(can.amount == PlayerToolbelt.CanCapacity, "{Use} at the well fills it too");

            // Watered, and watered again before the soil runs dry, the carrots ripen with their own roots and many stars.
            Teleport(plot.transform.position - Vector3.forward * 1.35f + Vector3.up * .06f); player.model.rotation = Quaternion.identity;
            yield return new WaitForSeconds(.7f);
            bool poured = belt.UseSelected();
            float waited = 0f; bool wet = false;
            while (waited < VillageWalkAnimation.PourTime && !wet) { waited += Time.deltaTime; yield return null; wet |= plot.Watered; }
            Check(poured && wet && can.amount == PlayerToolbelt.CanCapacity - 1, "Watered from the can, the carrots start to grow");
            float quarter = carrot.growDays * 24f * .25f;
            clock.Skip(quarter * 60f); yield return null; yield return null;
            Check(plot.Growth > .2f && plot.Moisture > 0f && plot.Moisture < .5f, "They grow in village time while the soil dries (a quarter grown, soil " + (plot.Moisture * 100f).ToString("F0") + "% wet)");
            var stagesSeen = new System.Collections.Generic.HashSet<int> { 0, plot.Stage };
            for (int round = 0; round < 4 && !plot.Ripe; round++)
            {
                plot.Water(); clock.Skip(quarter * 60f); yield return null; yield return null;
                if (plot.foliage[0].sharedMesh == carrot.stages[plot.Stage]) stagesSeen.Add(plot.Stage);
            }
            yield return null;
            Check(stagesSeen.Count == carrot.stages.Length, "They come up through all " + carrot.stages.Length + " of their stages, sprout to ripe");
            var roots = plot.vegetables[0];
            Check(plot.Ripe && plot.foliage[0].sharedMesh == carrot.stages[carrot.stages.Length - 1] && roots.enabled && roots.GetComponent<MeshFilter>().sharedMesh == carrot.produce,
                "Kept wet, the carrots ripen, their own roots showing");
            int picked = CropCount(player.Bag, "carrot"), seedsBack = belt.CountSeeds("carrot");
            plot.Interact(player);
            int stars = Items.Stars(plot.LastHarvest);
            Check(CropCount(player.Bag, "carrot") == picked + carrot.harvest && belt.CountSeeds("carrot") == seedsBack + 1 && !plot.Sown && plot.Fertiliser == FertiliserMix.None,
                "Picking gives " + carrot.harvest + " carrots and a carrot seed back, and uses up the fertiliser");
            Check(stars >= 4, "Never left dry, fed quality fertiliser and in season, they are picked at " + stars + " stars " + Items.StarText(stars));
            Check(FeedSays(hud, "\u2605"), "What is picked shows for a moment above the minimap, with its stars");
            GroundItem dropped = GroundItems.Active.DropMaterial(plot.LastHarvest, 1, player);
            Check(dropped && dropped.model.GetComponentInChildren<MeshFilter>().sharedMesh == carrot.single, "A dropped carrot lies on the ground as a carrot");
            if (dropped) Object.Destroy(dropped.gameObject);

            // Neglect costs stars; growth fertiliser makes a crop grow half as fast again; out of season it grows at half speed.
            CropType watermelon = crops.Find("watermelon");
            belt.GiveSeeds("watermelon", 1);
            plot.Sow(watermelon); plot.Water();
            float before = plot.Growth; clock.Skip(4 * 60f); yield return null; yield return null;
            float offSeason = plot.Growth - before, expected = 4 * 60f / (watermelon.growDays * VillageClock.DayLength) * .5f;
            Check(!watermelon.InSeason(Season.Spring) && Mathf.Abs(offSeason - expected) < expected * .1f, "A summer crop sown in spring grows at half speed");
            plot.Restore(true, "watermelon", .5f, 1f, FertiliserMix.Growth, 0f, 0f);
            before = plot.Growth; clock.Skip(4 * 60f); yield return null; yield return null;
            Check(Mathf.Abs((plot.Growth - before) - expected * 1.5f) < expected * .15f, "Growth fertiliser makes it grow half as fast again");
            plot.Restore(true, "carrot", 1f, 0f, FertiliserMix.None, carrot.growDays * VillageClock.DayLength, 0f);
            int worst = 5; for (int i = 0; i < 20; i++) worst = Mathf.Min(worst, plot.Quality());
            int best = 0; for (int i = 0; i < 20; i++) best = Mathf.Max(best, plot.Quality());
            Check(best <= 2, "A crop left dry most of the time is picked at one or two stars (at best " + best + ")");
            plot.Prime(false);
            belt.Select(ToolKind.Hoe); yield return null;
        }
        // Farming patterns: a 2 × 2 is tilled with one stroke and sown with one more, Q moves to the next pattern and the
        // picker chooses one. What Manas had saved is put back at the end.
        IEnumerator PatternChecks(VillagePlayer player, PlayerToolbelt belt)
        {
            MeadowFarming field = belt.field;
            var hud = Object.FindAnyObjectByType<VillageHud>();
            int savedPattern = PlayerPrefs.GetInt("CozyQuest.Pattern", 0), savedRows = PlayerPrefs.GetInt("CozyQuest.SnapRows", 1);
            int square = System.Array.IndexOf(PlayerToolbelt.Patterns, new Vector2Int(2, 2));
            belt.Select(ToolKind.Hoe); belt.SetSnapRows(true, false); belt.SetPattern(square, false); yield return null;
            Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
            float t = MeadowFarming.TileSize;
            bool Clear(Vector3 at)
            {
                foreach (FarmPlot plot in field.plots) if (plot && plot.gameObject.activeSelf && Vector3.Distance(Flat(plot.transform.position), at) < 4.5f) return false;
                Teleport(at - Vector3.forward * 1.35f + Vector3.up * .06f);
                return field.CanTill(player, at, out _, MeadowFarming.BlockReach, false);
            }
            Vector3 first = Vector3.zero; bool found = false;
            for (int i = 2; i < 14 && !found; i++) for (int j = -12; j < 8 && !found; j++)
            {
                var at = new Vector3(i * t, 0f, j * t);
                if (Clear(at) && Clear(at + Vector3.right * t) && Clear(at + Vector3.forward * t) && Clear(at + new Vector3(t, 0f, t))) { first = at; found = true; }
            }
            Check(found, "Open meadow has room for a 2 × 2 block");
            Teleport(first + new Vector3(.2f, 0f, -.15f) - Vector3.forward * 1.35f + Vector3.up * .06f); player.model.rotation = Quaternion.identity;
            yield return null; yield return null;
            Check(belt.Block.Count == 4 && Vector3.Distance(Flat(belt.Block[0]), first) < .01f && hud.patternButton && hud.patternButton.gameObject.activeSelf && hud.patternCount.text == "4",
                "A 2 × 2 pattern lays out four squares from the one in front, and the pattern button says 4");
            int before = field.Used;
            var squares = new[]{ first, first + Vector3.right * t, first + Vector3.forward * t, first + new Vector3(t, 0f, t) };
            foreach (Vector3 at in squares) field.Cut(at);
            yield return new WaitForSeconds(.7f);
            belt.UseSelected(); yield return null;
            bool all = field.Used == before + 4;
            foreach (Vector3 at in squares) all &= field.PlotAt(at);
            Check(all && field.Neighbours(field.PlotAt(first)) == 3, "One stroke of the hoe tills all four, joined into one bed");
            belt.Select(ToolKind.Seeds); yield return null; yield return null;
            int seeds = belt.Count(ToolKind.Seeds);
            yield return new WaitForSeconds(.7f);
            belt.UseSelected(); yield return null;
            bool sown = true;
            foreach (Vector3 at in squares) sown &= field.PlotAt(at).Sown;
            Check(sown && belt.Count(ToolKind.Seeds) == seeds - 4, "One press with the seeds sows all four, a seed each");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Q)); yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null;
            Check(belt.PatternIndex == square + 1, "Q moves on to the next pattern (" + PlayerToolbelt.PatternName(belt.Pattern) + ")");
            int wide = System.Array.IndexOf(PlayerToolbelt.Patterns, new Vector2Int(4, 2));
            hud.SetPickerOpen(true); yield return null;
            bool shown = hud.patternPicker.gameObject.activeSelf && hud.patternCards.Length == PlayerToolbelt.Patterns.Length;
            hud.ChoosePattern(wide); yield return null;
            Check(shown && belt.PatternIndex == wide && !hud.patternPicker.gameObject.activeSelf, "The picker shows all " + PlayerToolbelt.Patterns.Length + " patterns and choosing 4 × 2 sets it");
            belt.SetPattern(0, false); belt.SetSnapRows(false, false); belt.Select(ToolKind.Hoe);
            PlayerPrefs.SetInt("CozyQuest.Pattern", savedPattern); PlayerPrefs.SetInt("CozyQuest.SnapRows", savedRows); PlayerPrefs.Save();
        }
        // Changing tools puts the old one back where it rides before the new one comes out; the same key again, or X,
        // empties the hands.
        IEnumerator SwitchChecks(VillagePlayer player, PlayerToolbelt belt)
        {
            belt.Select(ToolKind.Hoe); yield return null; yield return null;
            int hoeSlot = -1, axeSlot = -1;
            for (int i = 0; i < PlayerToolbelt.QuickSlotCount; i++)
            {
                if (belt.StackAt(i) != null && belt.StackAt(i).kind == ToolKind.Hoe) hoeSlot = i;
                if (belt.StackAt(i) != null && belt.StackAt(i).kind == ToolKind.Axe) axeSlot = i;
            }
            Transform palm = null;
            foreach (Transform part in player.model.GetComponentsInChildren<Transform>()) if (part.name == "Hand" && part.localPosition.x > 0f) palm = part;
            IEnumerator Tap(Key key)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(key)); yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null;
            }
            IEnumerator Settle() { float waited = 0f; while (player.Switching && waited < 2f) { waited += Time.deltaTime; yield return null; } yield return null; }
            Key Digit(int slot) => slot == 9 ? Key.Digit0 : Key.Digit1 + slot;
            yield return Tap(Digit(axeSlot));
            Check(belt.Selected == ToolKind.Axe && player.Switching && player.InHand == ToolKind.Hoe, "Changing to the axe starts by putting the hoe away, still in hand");
            float waitedForStow = 0f;
            while (player.InHand == ToolKind.Hoe && waitedForStow < 1f) { waitedForStow += Time.deltaTime; yield return null; }
            float reach = Vector3.Distance(palm.position, belt.hoeHolster.transform.TransformPoint(PlayerToolbelt.HoeGrab));
            yield return null;
            Check(player.InHand == null && belt.hoeHolster.activeSelf && !belt.tool.gameObject.activeSelf && reach < .12f,
                "The hoe goes back across the back first; the hand gets there (" + reach.ToString("F2") + " m)");
            yield return Settle();
            Check(player.InHand == ToolKind.Axe && belt.tool.gameObject.activeSelf && belt.axeHead.activeSelf && !belt.axeHolster.activeSelf && belt.hoeHolster.activeSelf,
                "Then the axe comes out of the belt while the hoe stays on the back");
            yield return Tap(Digit(axeSlot)); yield return Settle();
            Check(belt.SelectedSlot < 0 && player.InHand == null && !belt.tool.gameObject.activeSelf && belt.axeHolster.activeSelf,
                "Pressing the axe's key again puts it back in the belt: empty hands");
            yield return Tap(Digit(hoeSlot)); yield return Settle();
            Check(player.InHand == ToolKind.Hoe && !belt.hoeHolster.activeSelf, "The hoe is drawn from the back into empty hands");
            yield return Tap(Key.X); yield return Settle();
            Check(belt.SelectedSlot < 0 && player.InHand == null && belt.hoeHolster.activeSelf && belt.axeHolster.activeSelf, "X puts the hoe away too");
            belt.Select(ToolKind.Hoe); yield return null;
        }
        // Which part of the held tool is inside one of the character's own boxes, or null when it is clear.
        string Pierce(Transform tool,System.Collections.Generic.List<Transform> solids)
        {
            foreach(Transform piece in tool.GetComponentsInChildren<Transform>())
            {
                if(piece==tool) continue;
                for(int x=0;x<3;x++) for(int y=0;y<9;y++) for(int z=0;z<3;z++)
                {
                    Vector3 point=piece.TransformPoint(new Vector3(x*.5f-.5f,y*.125f-.5f,z*.5f-.5f));
                    foreach(Transform solid in solids)
                    {
                        Vector3 local=solid.InverseTransformPoint(point);
                        if(Mathf.Abs(local.x)<.5f && Mathf.Abs(local.y)<.5f && Mathf.Abs(local.z)<.5f)
                            return piece.name+" through the "+solid.name.ToLowerInvariant();
                    }
                }
            }
            return null;
        }
        void Teleport(Vector3 pos)
        {
            player.ReturnHome();
            var cc=player.GetComponent<CharacterController>();cc.enabled=false;player.transform.position=pos;cc.enabled=true;Physics.SyncTransforms();
        }
        static float FlatDistance(Vector3 a,Vector3 b) => Vector3.ProjectOnPlane(a-b,Vector3.up).magnitude;
        void CaptureArt(string name)
        {
            if(!File.Exists("Library/CozyQuestArtCapture.request")) return;
            Directory.CreateDirectory("Documentation/ArtReview");
            ScreenCapture.CaptureScreenshot("Documentation/ArtReview/"+name+".png",2);
        }
        // Jumps are stepped at a fixed 1/60 through the motor inside one frame, so they never depend on frame rate.
        void JumpChecks()
        {
            const float dt=1f/60f;
            Vector3 home=player.transform.position;
            void Drop(float height){player.TeleportTo(home+Vector3.up*height);Physics.SyncTransforms();}
            void Step(int frames){for(int i=0;i<frames;i++)player.Move(Vector2.zero,dt);}
            Drop(0f);Step(5);
            float ground=player.transform.position.y, top=ground;
            player.Jump();
            for(int i=0;i<90;i++){player.Move(Vector2.zero,dt);top=Mathf.Max(top,player.transform.position.y);}
            float single=top-ground;
            Check(single>.9f && single<1.5f && player.Grounded,"Space jumps about a metre and lands again (peak "+single.ToString("0.00")+" m)");

            Drop(0f);Step(5);top=ground;
            // A press is only queued; the motor spends it on its next step, so step once before reading it.
            player.Jump();Step(20);player.Jump();Step(1);
            bool spent=player.AirJumpsLeft==0;
            player.Jump();player.Move(Vector2.zero,dt);
            bool noThird=player.VerticalSpeed<player.doubleJumpForce;
            for(int i=0;i<120;i++){player.Move(Vector2.zero,dt);top=Mathf.Max(top,player.transform.position.y);}
            Check(spent && noThird && top-ground>single+.5f && player.Grounded,
                "A second press in the air double-jumps higher, and a third does nothing (peak "+(top-ground).ToString("0.00")+" m)");

            Drop(1.5f);Step(4);
            bool airborne=!player.Grounded;
            player.Jump();player.Move(Vector2.zero,dt);
            Check(airborne && player.VerticalSpeed>player.doubleJumpForce && player.AirJumpsLeft==player.airJumps,
                "Coyote time: a jump just after leaving the ground is still a full ground jump");
            Drop(3f);Step(20);
            player.Jump();player.Move(Vector2.zero,dt);
            Check(player.AirJumpsLeft==player.airJumps-1,"After the coyote window a press spends the air jump instead");

            // Spend the air jump, then press just before touchdown: the buffered press fires on landing.
            Drop(1f);Step(10);player.Jump();Step(1);
            int guard=0;
            while(guard++<240 && !(player.VerticalSpeed<0f && player.transform.position.y<ground+.3f)) player.Move(Vector2.zero,dt);
            bool early=!player.Grounded && player.AirJumpsLeft==0;
            player.Jump();
            bool buffered=false;
            for(int i=0;i<12 && !buffered;i++){player.Move(Vector2.zero,dt);buffered=player.VerticalSpeed>player.doubleJumpForce;}
            Check(early && buffered,"Jump buffering: a press just before landing jumps on touchdown");

            Drop(1f);Step(10);player.Jump();Step(1);
            guard=0;
            while(guard++<240 && player.VerticalSpeed>0f) player.Move(Vector2.zero,dt);
            player.Jump();
            bool fired=false;
            for(int i=0;i<90;i++){player.Move(Vector2.zero,dt);fired|=player.VerticalSpeed>0f;}
            Check(!fired && player.Grounded,"A press long before landing is dropped, not stored");
            player.ReturnHome();Physics.SyncTransforms();
        }
        IEnumerator Tests()
        {
            if (Wildlife.Active) Wildlife.Active.Quiet = true;
            yield return new WaitForSeconds(.5f);
            // The run presses the default keys at the default volumes, whatever the player has saved in Settings;
            // nothing here is saved over their choices.
            var settingsWindow=Object.FindAnyObjectByType<SettingsWindow>();
            if(settingsWindow) settingsWindow.UseDefaultsForNow(); else VillageKeys.UseDefaultsForNow();
            // In English, on the first spring morning at nine, saving only into a folder of its own.
            Lang.Set("en",false);
            VillageClock.Active?.Set(1,Season.Spring,1,9*60f);
            SaveGame.TestFolder=Path.GetFullPath("Library/CozyQuestSaveTest");
            if(Directory.Exists(SaveGame.TestFolder)) Directory.Delete(SaveGame.TestFolder,true);
            player=Object.FindAnyObjectByType<VillagePlayer>();
            // Hunger, thirst and tiredness hold still through the run (the vitals checks let them go), so no faint
            // carries the wanderer home in the middle of another check.
            PlayerVitals.Steady=true;
            // Prices, refusals and opening hours are checked as players meet them, not as the developer's free shopping has them.
            DevMode.Suspended=true;
            // The tilling checks aim at exact spots; tidy rows is switched on for its own checks further down.
            player?.GetComponent<PlayerToolbelt>()?.SetSnapRows(false,false);
            player?.GetComponent<PlayerToolbelt>()?.SetPattern(0,false);
            Check(player && player.model && player.view,"Player, model and view references exist");
            if(SessionState.GetBool("CozyQuest.CheckSurvival",false))
            {
                SessionState.SetBool("CozyQuest.CheckSurvival",false);
                keyboard=Keyboard.current;
                IEnumerator life=SurvivalChecks(player,player.GetComponent<PlayerToolbelt>(),Object.FindAnyObjectByType<VillageHud>());
                while(life.MoveNext()) yield return life.Current;
                yield break;
            }
            if(SessionState.GetBool("CozyQuest.CheckTown",false))
            {
                SessionState.SetBool("CozyQuest.CheckTown",false);
                IEnumerator town=TownChecks(player,player.GetComponent<PlayerToolbelt>());
                while(town.MoveNext()) yield return town.Current;
                yield break;
            }
            if(SessionState.GetBool("CozyQuest.CheckGardens",false))
            {
                SessionState.SetBool("CozyQuest.CheckGardens",false);
                IEnumerator gardens=GardenChecks(player,player.GetComponent<PlayerToolbelt>());
                while(gardens.MoveNext()) yield return gardens.Current;
                yield break;
            }
            if(SessionState.GetBool("CozyQuest.CheckMarket",false))
            {
                SessionState.SetBool("CozyQuest.CheckMarket",false);
                IEnumerator market=MarketChecks(player,player.GetComponent<PlayerToolbelt>());
                while(market.MoveNext()) yield return market.Current;
                yield break;
            }
            if(SessionState.GetBool("CozyQuest.CheckLands",false))
            {
                SessionState.SetBool("CozyQuest.CheckLands",false);
                IEnumerator lands=LandsChecks(player,player.GetComponent<PlayerToolbelt>());
                while(lands.MoveNext()) yield return lands.Current;
                yield break;
            }
            if(SessionState.GetBool("CozyQuest.CheckSolid",false))
            {
                SessionState.SetBool("CozyQuest.CheckSolid",false);
                IEnumerator solid=SolidChecks(player);
                while(solid.MoveNext()) yield return solid.Current;
                yield break;
            }
            if(SessionState.GetBool("CozyQuest.CheckStarter",false))
            {
                SessionState.SetBool("CozyQuest.CheckStarter",false);
                IEnumerator quick=StarterHomesteadChecks(player,player.GetComponent<PlayerToolbelt>());
                while(quick.MoveNext()) yield return quick.Current;
                yield break;
            }
            Check(Object.FindObjectsByType<VillagePlayer>().Length==1,"Exactly one playable character");
            Check(Object.FindObjectsByType<AudioListener>().Length==1,"Exactly one audio listener");
            foreach(var go in Object.FindObjectsByType<GameObject>())
                if(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go)>0) throw new Exception("Missing script on "+go.name);
            Check(true,"No missing script components in scene");
            foreach(var renderer in Object.FindObjectsByType<MeshRenderer>())
                foreach(var material in renderer.sharedMaterials) if(!material || !material.shader || !material.shader.isSupported) throw new Exception("Unsupported material on "+renderer.name);
            Check(true,"All scene mesh materials have supported shaders");
            var artSurface=GameObject.Find("Village meadow").GetComponent<MeshFilter>().sharedMesh;
            Check(artSurface.name=="Living meadow surface","Storybook meadow is baked in the saved scene");
            {
                Check(artSurface.colors.Length==artSurface.vertexCount,"Meadow color variation is baked into original geometry");
                var volume=GameObject.Find("Storybook post processing").GetComponent<Volume>();
                Check(volume.sharedProfile && volume.sharedProfile.components.Count==8 && volume.sharedProfile.Has<ColorCurves>(),"Golden hour tonemapping, grading, white balance, split tone, calmed yellow-greens, bloom, vignette and focus are persisted as volume subassets");
                Check(volume.sharedProfile.TryGet<ColorAdjustments>(out var grade) && grade.colorFilter.value==Color.white,"Daylight keeps a neutral overall color filter");
                Check(GameObject.Find("Golden hour") && Object.FindAnyObjectByType<WorldStreamer>() && GameObject.Find("Sunbeams") && !GameObject.Find("Outer woodland near") && !GameObject.Find("Meadow boundary"),
                    "Golden hour dressing and sunbeams are baked into the scene, and the meadow opens onto the streamed world (no walls, no painted backdrop)");
                Check(Camera.main && Camera.main.orthographic && Camera.main.GetComponent<VillageCamera>() && Mathf.Abs(Vector3.Angle(-Camera.main.GetComponent<VillageCamera>().offset,Vector3.ProjectOnPlane(-Camera.main.GetComponent<VillageCamera>().offset,Vector3.up))-VillageBuilder.ValePitch)<1f,
                    "The village is seen through the high isometric camera (orthographic, 52° down)");
            }
            // Every surface and every action has recorded takes, and the ground under the feet is recognised.
            var bank=VillageSounds.Bank;
            Check(bank,"The wanderer carries the village sound bank");
            foreach(Surface surface in Enum.GetValues(typeof(Surface)))
                Check(!bank.Step(surface).Empty,"Recorded footsteps on "+surface.ToString().ToLowerInvariant()+" ("+bank.Step(surface).clips.Length+" takes)");
            foreach(Sfx sfx in Enum.GetValues(typeof(Sfx)))
                if(bank.Get(sfx).Empty) throw new Exception("No recorded sound for "+sfx);
            Check(true,"Every action has a recorded sound ("+Enum.GetValues(typeof(Sfx)).Length+" actions)");
            Check(bank.meadow && bank.breeze,"Meadow and breeze ambience beds are loaded");
            Transform laneStone=GameObject.Find("Stone lanes").GetComponentInChildren<Renderer>().transform;
            Transform soilBed=Object.FindAnyObjectByType<FarmPlot>().transform;
            Check(VillageGround.At(new Vector3(MovementStart.x,0,MovementStart.z))==Surface.Grass && VillageGround.At(new Vector3(laneStone.position.x,0,laneStone.position.z))==Surface.Stone
                && VillageGround.At(new Vector3(-8,.56f,5))==Surface.Wood && VillageGround.At(new Vector3(soilBed.position.x,0,soilBed.position.z))==Surface.Soil
                && VillageGround.At(new Vector3(-8,.26f,2))==Surface.Masonry,
                "Footsteps know the ground: meadow grass, lane stone, cottage floorboards, bed soil, the stone front step");
            Check(player.footstepSound.walkingVolume < player.footstepSound.runningVolume && player.footstepSound.masterVolume > 0,
                "Exposed default volumes keep walking lighter than running");
            keyboard=Keyboard.current;
            Check(keyboard!=null,"Input System keyboard detected");
            Vector3 forward=Vector3.ProjectOnPlane(player.view.forward,Vector3.up).normalized;
            Vector3 right=Vector3.Cross(Vector3.up,forward);
            Key[] keys={Key.W,Key.S,Key.A,Key.D,Key.UpArrow,Key.DownArrow,Key.LeftArrow,Key.RightArrow};
            Vector3[] expected={forward,-forward,-right,right,forward,-forward,-right,right};
            for(int i=0;i<keys.Length;i++)
            {
                Teleport(MovementStart);
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return null;
                Vector3 start=player.transform.position;
                float elapsed=0;
                while(elapsed<.3f)
                {
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys[i]));
                    yield return null;
                    elapsed+=Time.deltaTime;
                }
                Vector3 delta=Vector3.ProjectOnPlane(player.transform.position-start,Vector3.up);
                Check(Vector3.Dot(delta.normalized,expected[i])>.99f && delta.magnitude > player.speed*elapsed*.45f && delta.magnitude <= player.speed*elapsed+.15f,keys[i]+" moves correctly at walking speed");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState()); yield return null;
            }
            Teleport(MovementStart);
            Vector3 diagonalStart=player.transform.position;
            float diagonalTime=0;
            while(diagonalTime<.3f) {InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W,Key.D));yield return null;diagonalTime+=Time.deltaTime;}
            Check(FlatDistance(player.transform.position,diagonalStart) <= player.speed*diagonalTime+.15f && player.PlanarVelocity.magnitude <= player.speed+.1f,"Diagonal input is normalized (no speed boost)");
            InputSystem.QueueStateEvent(keyboard,new KeyboardState()); yield return null;
            yield return new WaitForSeconds(.3f);
            Vector3 idle=player.transform.position;yield return new WaitForSeconds(.2f);
            Check(FlatDistance(idle,player.transform.position)<.02f,"Releasing movement keys eases to a complete stop");
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.R));yield return null;
            Check(FlatDistance(player.transform.position,new Vector3(0,0,-6))<.05f,"R returns the character to spawn");
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return null;
            var interactor=player.GetComponent<PlayerInteractor>();
            var frontDoor=Object.FindAnyObjectByType<HingedDoor>();
            var cottage=GameObject.Find("Willowmere Village/Timber cottage").GetComponent<BuildingCutaway>();
            Check(interactor && frontDoor && cottage,"The cottage has a hinged door and its own cutaway");
            Check(Object.FindObjectsByType<VillagePlayer>()[0].GetComponentInChildren<BuildingCutaway>()==null,"No cutaway rides on the character; each building owns its own");
            bool ownShellOnly=cottage.shell.Length>0;
            foreach(var piece in cottage.shell) ownShellOnly &= piece && piece.transform.IsChildOf(cottage.transform);
            Check(ownShellOnly,"A cutaway only ever fades its own building ("+cottage.shell.Length+" pieces)");
            Vector3 doorstep=new Vector3(-8,.03f,1.45f);
            Teleport(doorstep);
            yield return null;
            var interactionHud=Object.FindAnyObjectByType<VillageHud>();
            Check(interactionHud.interaction && interactionHud.interaction.gameObject.activeSelf && interactionHud.interaction.text.Contains("open"),"Nearby cottage door shows one clear E prompt");
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.E)); yield return new WaitForSeconds(.4f);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState()); yield return null;
            Check(frontDoor.IsOpen && FlatDistance(player.transform.position,doorstep)<.25f,"E opens the door and never teleports the character (open="+frontDoor.IsOpen+", drift="+FlatDistance(player.transform.position,doorstep).ToString("F3")+")");
            Check(interactionHud.interaction.gameObject.activeSelf && interactionHud.interaction.text.Contains("close"),"The prompt follows the door from open to closed");
            Check(cottage.Opacity>.999f,"Standing outside leaves the cottage whole");
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.E)); yield return new WaitForSeconds(.4f);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState()); yield return null;
            Check(!frontDoor.IsOpen,"E closes the door again from the same spot");
            // Farming: pick a ripe bed, sow the bare soil, watch it ripen, pick it again.
            var satchel=player.Bag;
            var plots=Object.FindObjectsByType<FarmPlot>();
            Check(satchel && plots.Length==6,"Six raised beds and a satchel exist");
            FarmPlot bare=null,ripe=null;
            foreach(var plot in plots) {if(!plot.Sown && !bare) bare=plot; if(plot.Ripe && !ripe) ripe=plot;}
            Check(bare && ripe,"The garden starts with beds to pick and bare beds to sow");
            Teleport(bare.transform.position+Vector3.up*.06f);
            yield return null;
            Check(interactionHud.interaction.gameObject.activeSelf && interactionHud.interaction.text.Contains("sow"),"A bare bed offers to be sown");
            Teleport(ripe.transform.position+Vector3.up*.06f);
            yield return null;
            Check(interactionHud.interaction.text.Contains("pick"),"A ripe bed offers to be picked");
            int carried=satchel.Total;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.E)); yield return new WaitForSeconds(.3f);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState()); yield return null;
            Check(satchel.Total==carried+ripe.harvest && satchel.Count(Items.Crop(ripe.CropId,1))>=ripe.harvest,"Picking a ripe bed puts "+ripe.harvest+" "+Items.CropName(ripe.CropId,ripe.catalog)+" in the satchel");
            Check(!ripe.Sown && !ripe.Ripe,"A picked bed is bare again, ready to sow");
            Check(FeedSays(interactionHud, Items.CropName(ripe.CropId,ripe.catalog)),"What was picked shows above the minimap");
            float patience=ripe.growTime;
            ripe.growTime=.8f;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.E)); yield return new WaitForSeconds(.25f);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState()); yield return null;
            Check(ripe.Sown && !ripe.Ripe && ripe.Growth>0f,"E sows the bare bed and the crop starts growing");
            Check(ripe.stages.Length==3 && ripe.foliage.Length>0 && ripe.Stage<2 && ripe.foliage[0].sharedMesh==ripe.stages[ripe.Stage],"A fresh sowing shows sprouts or young leaves, not a grown plant");
            int sownCarry=satchel.Total;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.E)); yield return new WaitForSeconds(.2f);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState()); yield return null;
            Check(satchel.Total==sownCarry && ripe.Sown,"Seedlings cannot be picked before they ripen");
            Check(interactionHud.interaction.text.Contains("% grown"),"A growing bed reports how far along it is (\""+interactionHud.interaction.text+"\")");
            yield return new WaitForSeconds(1f);
            Check(ripe.Ripe && interactionHud.interaction.text.Contains("pick"),"A sown bed ripens on its own clock");
            Check(ripe.foliage[0].sharedMesh==ripe.stages[2],"A ripe bed has its full-grown leaves");
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.E)); yield return new WaitForSeconds(.3f);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState()); yield return null;
            Check(satchel.Total==sownCarry+ripe.harvest,"A second harvest stacks on top of the first");
            ripe.growTime=patience;
            // From here until the headroom check only feet and the ambience are sounding, so that is all it measures.
            loudestYet=Mathf.Max(loudestYet,audioPeak); audioPeak=0f;
            // Exercise both real Input System Shift bindings before checking the motor directly.
            foreach(Key shift in new[]{Key.LeftShift, Key.RightShift})
            {
                Teleport(MovementStart);
                yield return null;
                Vector3 runStart=player.transform.position;
                float elapsed=0;
                while(elapsed<.65f)
                {
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState(shift, Key.W));
                    yield return null; elapsed+=Time.deltaTime;
                }
                Check(Mathf.Abs(player.PlanarVelocity.magnitude-player.runSpeed)<.12f && FlatDistance(runStart,player.transform.position)>player.speed*elapsed, shift+" runs visibly faster than walking");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W));
                yield return new WaitForSeconds(.25f);
                Check(Mathf.Abs(player.PlanarVelocity.magnitude-player.speed)<.12f, "Releasing "+shift+" returns to walking without releasing movement");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState()); yield return null;
            }
            Teleport(MovementStart);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.LeftShift,Key.RightShift,Key.W));
            yield return new WaitForSeconds(.4f);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.RightShift,Key.W));
            yield return new WaitForSeconds(.1f);
            Check(player.PlanarVelocity.magnitude>player.runSpeed-.12f, "Releasing one Shift keeps running while the other remains held");
            InputSystem.QueueStateEvent(keyboard,new KeyboardState()); yield return null;
            Teleport(MovementStart);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.LeftShift,Key.W,Key.D));
            yield return new WaitForSeconds(.4f);
            Check(Mathf.Abs(player.PlanarVelocity.magnitude-player.runSpeed)<.12f, "Running diagonally has no speed boost");
            InputSystem.QueueStateEvent(keyboard,new KeyboardState()); yield return null;
            Teleport(MovementStart);
            Vector3 shiftOnly=player.transform.position;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.LeftShift));
            yield return new WaitForSeconds(.2f);
            Check(FlatDistance(shiftOnly,player.transform.position)<.01f, "Shift alone does not move the character");
            InputSystem.QueueStateEvent(keyboard,new KeyboardState()); yield return null;
            Check(audioPeak > .00001f && audioPeak < .5f, "Footsteps and the meadow ambience reach the output with ample headroom (peak " + audioPeak.ToString("F4") + ")");
            player.enabled=false;
            // Pose/contact checks use the same motor as real keyboard play.
            Teleport(MovementStart);
            int stepsBefore = player.FootstepCount;
            float firstSpeed = 0;
            bool sawOppositeLimbs = false;
            Transform leftBoot = null, rightBoot = null, leftArm = null;
            foreach (Transform part in player.model.GetComponentsInChildren<Transform>())
            {
                if (part.name == "Boot") { if(part.localPosition.x < 0) leftBoot=part; else rightBoot=part; }
                if (part.name == "Sleeve" && part.localPosition.x < 0) leftArm=part;
            }
            Check(leftBoot && rightBoot && leftArm, "Procedural leg and arm rig exists");
            for(int n=0;n<55;n++)
            {
                player.Move(Vector2.up,1f/60);
                if(n==0) firstSpeed=player.PlanarVelocity.magnitude;
                float leftAngle=Mathf.DeltaAngle(0,leftBoot.localEulerAngles.x);
                float rightAngle=Mathf.DeltaAngle(0,rightBoot.localEulerAngles.x);
                float armAngle=Mathf.DeltaAngle(0,leftArm.localEulerAngles.x);
                if(Mathf.Abs(leftAngle)>20 && leftAngle*rightAngle<0 && leftAngle*armAngle<0) sawOppositeLimbs=true;
            }
            Check(firstSpeed < player.speed*.2f && player.PlanarVelocity.magnitude > player.speed*.9f, "Walking accelerates smoothly to full speed");
            Check(sawOppositeLimbs, "Legs alternate with opposite arm swings over 20 degrees");
            Check(player.FootstepCount-stepsBefore >= 2, "Footfalls follow the walking gait");
            for(int n=0;n<45;n++) player.Move(Vector2.zero,1f/60);
            Check(player.PlanarVelocity.magnitude < .01f && player.GaitAmount < .01f, "Braking and walk pose settle fully at idle");
            Check(Quaternion.Angle(leftBoot.localRotation,Quaternion.identity)<.1f, "Boots return to their neutral idle pose");
            Vector3 idleBody=leftBoot.parent.localPosition;
            for(int n=0;n<20;n++) player.Move(Vector2.zero,1f/60);
            Check(Vector3.Distance(idleBody,leftBoot.parent.localPosition)>.001f, "Idle breathing remains subtly animated");
            int walkSteps=player.FootstepCount;
            Teleport(MovementStart);
            for(int n=0;n<60;n++) player.Move(Vector2.up,1f/60);
            walkSteps=player.FootstepCount-walkSteps;
            int runSteps=player.FootstepCount;
            Teleport(MovementStart);
            for(int n=0;n<60;n++) player.Move(Vector2.up,1f/60,true);
            runSteps=player.FootstepCount-runSteps;
            Check(runSteps>walkSteps, "Running increases footfall cadence");
            player.Move(Vector2.up,1f/60,false);
            Check(player.PlanarVelocity.magnitude>player.speed && player.PlanarVelocity.magnitude<player.runSpeed, "Run-to-walk transition eases down instead of snapping");
            // Test physical obstacles with the actual CharacterController and camera-relative motor.
            Vector2 north=new Vector2(Vector3.Dot(Vector3.forward,right),Vector3.Dot(Vector3.forward,forward));
            Vector2 east=new Vector2(Vector3.Dot(Vector3.right,right),Vector3.Dot(Vector3.right,forward));
            Teleport(new Vector3(-10,.06f,.5f));
            bool sawRecoil=false;
            for(int n=0;n<180;n++) {player.Move(north,1f/60);sawRecoil |= player.RecoilAmount > .1f;}
            Check(sawRecoil, "Hitting a wall triggers a visible recoil");
            Check(player.RecoilAmount < .01f && player.GaitAmount < .05f, "Holding against a wall recovers without endless stepping or recoil");
            int blockedSteps=player.FootstepCount;
            for(int n=0;n<60;n++) player.Move(north,1f/60);
            Check(blockedSteps==player.FootstepCount, "Blocked movement does not emit footfalls");
            Check(player.transform.position.z<2.5f && player.transform.position.z>.7f,"Cottage walls block walking through the house");
            Teleport(new Vector3(-10,.06f,-1));
            bool runRecoil=false;
            for(int n=0;n<150;n++) {player.Move(north,1f/60,true);runRecoil |= player.RecoilAmount>.1f;}
            Check(runRecoil && player.transform.position.z<2.5f && player.RecoilAmount<.01f, "Running into the cottage recoils and recovers without clipping");
            // Walking in is the only way in: no teleport, no second copy of the room, no other building touched.
            Teleport(new Vector3(-8,.06f,.6f));
            for(int n=0;n<200;n++) player.Move(north,1f/60);
            Check(player.transform.position.z<2.72f,"A shut door keeps the doorway closed");
            frontDoor.Interact(player);
            yield return new WaitForSeconds(.6f);
            Check(frontDoor.IsOpen && cottage.Opacity>.999f,"Opening the door alone does not fade the cottage");
            Vector3 previous=player.transform.position;
            float biggestHop=0;
            for(int n=0;n<260;n++)
            {
                player.Move(north,1f/60);
                biggestHop=Mathf.Max(biggestHop,FlatDistance(player.transform.position,previous));
                previous=player.transform.position;
            }
            Vector3 inside=player.transform.position;
            Check(inside.z>4f && inside.y>.5f,"Walking through the doorway carries the character onto the cottage floor");
            Check(biggestHop<player.speed/60f+.02f,"Entering is one continuous walk, never a jump (largest step "+biggestHop.ToString("F3")+" m)");
            yield return new WaitForSeconds(.6f);
            Check(cottage.Occupied && cottage.Opacity<.02f,"Standing inside softly dissolves that cottage's roof and camera-side walls");
            CaptureArt("Cottage-cutaway");
            bool stillCasting=false;
            foreach(var piece in cottage.shell) stillCasting |= piece.shadowCastingMode==ShadowCastingMode.ShadowsOnly;
            Check(stillCasting,"A dissolved wall still casts, so the village outside is unchanged");
            for(int n=0;n<320;n++) player.Move(-north,1f/60);
            yield return new WaitForSeconds(.6f);
            Check(player.transform.position.z<2.6f && !cottage.Occupied && cottage.Opacity>.999f,"Walking back out restores the cottage behind the character");
            frontDoor.Interact(player);
            yield return new WaitForSeconds(.6f);
            Teleport(new Vector3(-12,.06f,-12));
            for(int n=0;n<120;n++) player.Move(north,1f/60);
            Check(player.transform.position.z< -10.15f,"Garden fence blocks walking through rails");
            Teleport(new Vector3(7,.06f,1));
            for(int n=0;n<120;n++) player.Move(north,1f/60);
            Check(player.transform.position.z<3.7f,"Tree trunk blocks movement");
            // The meadow is no longer walled in: walking east off it carries on onto the wild ground of its chunk.
            {
                float lane=0f;
                for(float z=-18f;z<=18f;z+=1f)
                    if(!Physics.SphereCast(new Vector3(21f,1f,z),.5f,Vector3.right,out _,9f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) {lane=z;break;}
                Teleport(new Vector3(22,.06f,lane));
                for(int n=0;n<120;n++) player.Move(east,1f/60);
                Check(player.transform.position.x>24.5f && player.transform.position.y>-.2f,"Walking east off the meadow carries on onto the wild ground past it (x "+player.transform.position.x.ToString("F1")+")");
            }
            Teleport(new Vector3(8,.06f,13));
            for(int n=0;n<55;n++) player.Move(north,1f/60);
            Check(player.transform.position.z>16 && player.transform.position.y>-.2f,"Cave entrance is reachable and has a walkable floor");
            var hud=Object.FindAnyObjectByType<VillageHud>();
            foreach(var landmark in hud.landmarks) {Teleport(landmark.position+Vector3.up*.06f);yield return null;}
            Quest explored=Quests.Find(hud,Quests.Explore);
            Check(explored!=null && explored.done && explored.goal==Lang.T("hud.welcome"),"Visiting all three landmarks completes the explore quest");
            // The meadow has to be moving: grass bends, foliage follows, leaves cross on the wind.
            var wind=Object.FindAnyObjectByType<VillageWind>();
            Check(wind,"A meadow breeze drives the village");
            var sways=Object.FindObjectsByType<VillageSway>();
            Check(sways.Length>150,"Grass, foliage and blossoms bend with the breeze ("+sways.Length+" sway points)");
            int rootedSolid=0; VillageSway tuft=null;
            foreach(var sway in sways)
            {
                if(sway.GetComponentInChildren<Collider>()) rootedSolid++;
                if(!tuft && sway.name=="Grass patch") tuft=sway;
            }
            Check(rootedSolid==0,"Grass and foliage never block the walk");
            Check(tuft,"Meadow grass patches are present");
            // Undergrowth is cheap to add and expensive to draw. These budgets caught a 5,200 draw-call meadow once.
            var renderers=Object.FindObjectsByType<MeshRenderer>();
            int casters=0;
            foreach(var renderer in renderers) if(renderer.shadowCastingMode!=ShadowCastingMode.Off) casters++;
            Check(renderers.Length<900,"The village stays inside its draw-call budget ("+renderers.Length+" renderers)");
            Check(casters<550,"Shadow casters stay affordable ("+casters+" casting into "+UniversalRenderPipeline.asset.shadowCascadeCount+" cascades)");
            Quaternion settled=tuft.RestRotation;
            float bent=0;
            for(int n=0;n<90;n++) {yield return null;bent=Mathf.Max(bent,Quaternion.Angle(settled,tuft.transform.localRotation));}
            Check(bent>1.5f,"Grass bends in the breeze (peak "+bent.ToString("F1")+" degrees)");
            float breeze=wind.strength;
            wind.strength=0;
            yield return null; yield return null;
            Check(Quaternion.Angle(tuft.transform.localRotation,settled)<.05f,"Stilling the wind settles every blade back to rest");
            wind.strength=breeze;
            var drift=Object.FindAnyObjectByType<VillageLeafDrift>();
            Check(drift && drift.LeafCount>0,"Leaves drift across the meadow");
            var flying=drift.GetComponentsInChildren<MeshRenderer>();
            Check(flying.Length==drift.LeafCount,"Every drifting leaf is rendered");
            Vector3 leafStart=flying[0].transform.position;
            float lowest=99f;
            for(int n=0;n<90;n++) {yield return null;foreach(var flyer in flying) lowest=Mathf.Min(lowest,flyer.transform.position.y);}
            Check(Vector3.Distance(leafStart,flying[0].transform.position)>.3f,"Drifting leaves travel on the wind");
            Check(lowest>-.25f,"Drifting leaves recycle before sinking through the meadow");
            Teleport(MovementStart);
            yield return new WaitForSeconds(.8f);
            var follow=Object.FindAnyObjectByType<VillageCamera>();
            follow.Snap();
            Check(Vector3.Distance(follow.transform.position,player.transform.position+follow.offset)<.01f,"Elevated camera can realign exactly after a play-test move");
            {
                // The high isometric view zooms (the mouse wheel) only between its limits.
                var lens=follow.GetComponent<Camera>(); float zoomWas=follow.Wanted;
                follow.ZoomTo(99f);
                Check(lens.orthographic && Mathf.Approximately(follow.Wanted,follow.farthest) && Mathf.Approximately(lens.orthographicSize,follow.farthest),
                    "The isometric camera zooms out only as far as its limit ("+follow.farthest+" m half-height)");
                follow.ZoomTo(.1f);
                Check(Mathf.Approximately(follow.Wanted,follow.closest),"The isometric camera zooms in only as close as its limit ("+follow.closest+" m)");
                follow.ZoomTo(zoomWas);
            }
            player.enabled=true;player.ReturnHome();
            yield return new WaitForSeconds(.5f);
            Check(player.transform.position.y>-.1f && player.transform.position.y<.2f,"Player stays grounded at spawn");
            JumpChecks();
            var belt = player.GetComponent<PlayerToolbelt>();
            Check(belt && belt.field && hud.tools,"Toolbelt, meadow field and HUD are baked into the scene");
            Check(belt && belt.ToolAudio,"Tool actions have recorded swing and impact sounds");
            Check(belt.Count(ToolKind.Hoe)==1 && belt.Count(ToolKind.Axe)==1 && belt.Count(ToolKind.Seeds)==24 && belt.Count(ToolKind.Sickle)==1 && belt.Count(ToolKind.WateringCan)==PlayerToolbelt.CanCapacity,
                "Starter hoe, axe, sickle, a full watering can and 24 seeds are owned");
            foreach(var pair in new[]{(Key.Digit2,ToolKind.Axe),(Key.Digit3,ToolKind.Seeds),(Key.Digit1,ToolKind.Hoe)})
            {
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(pair.Item1)); yield return new WaitForSeconds(.1f);
                InputSystem.QueueStateEvent(keyboard,new KeyboardState()); yield return null;
                Check(belt.Selected==pair.Item2 && hud.tools.text.ToLowerInvariant().Contains(pair.Item2.ToString().ToLowerInvariant()),
                    "Keyboard selects "+pair.Item2+" and HUD follows (held "+belt.Selected+", HUD \""+hud.tools.text.Split('\n')[0]+"\")");
            }
            int iconVariants=0, iconSprites=0;
            foreach(Transform icon in hud.hotbar.GetComponentsInChildren<Transform>(true))
            {
                Transform picture=icon.name=="Icon" && icon.gameObject.activeSelf ? icon.Find("Picture") : null;
                if(picture) {iconVariants++; if(picture.GetComponent<UnityEngine.UI.Image>().sprite) iconSprites++;}
            }
            Check(iconVariants>=5 && iconSprites==iconVariants,"Every hotbar item shows its picture, rendered from the item's own model ("+iconSprites+" of "+iconVariants+")");
            var inventory = hud.GetComponent<InventoryWindow>();
            Check(inventory, "Inventory window is baked into the HUD");
            Check(inventory.panel, "Inventory panel is baked into the HUD");
            inventory.SetOpen(true); yield return null;
            Check(inventory.equipmentSlots != null && inventory.equipmentSlots.Length == PlayerToolbelt.QuickSlotCount,
                "Inventory has ten quick slots");
            Check(inventory.backpackSlots != null && inventory.backpackSlots.Length == PlayerToolbelt.MaxBackpack && inventory.OpenSlots == 12,
                "Inventory draws "+PlayerToolbelt.MaxBackpack+" backpack cells and the satchel opens "+inventory.OpenSlots+" of them");
            Check(inventory.IsOpen && inventory.panel.gameObject.activeSelf && player.InputLocked,
                "Opening the inventory locks movement and displays the backpack");
            ToolKind equipped = belt.Selected;
            Check(inventory.MoveEquipment(0, 1) && belt.StackAt(1).kind == equipped && belt.Selected == equipped && belt.SelectedSlot == 1,
                "Moving an equipment slot reorders its hotkey while keeping the held item in hand");
            ToolStack heldTool = belt.StackAt(belt.SelectedSlot);
            int heldToolSlot = belt.SelectedSlot;
            Check(inventory.MoveEquipmentToBackpack(heldToolSlot, 7) && belt.StackAt(heldToolSlot) == null && belt.BackpackAt(7) == heldTool && !belt.HasSelectedTool,
                "A held tool can move into the upper backpack and leaves the hand empty");
            Check(inventory.MoveBackpackToEquipment(7, heldToolSlot) && belt.StackAt(heldToolSlot) == heldTool && belt.BackpackAt(7) == null && belt.SelectedSlot == heldToolSlot,
                "A backpack tool can return to a lower quick slot and becomes held again");
            Check(inventory.BeginDrag(InventorySection.Equipment, heldToolSlot, Vector2.zero)
                && inventory.Drop(InventorySection.Backpack, 6)
                && belt.StackAt(heldToolSlot) == null && belt.BackpackAt(6) == heldTool && !belt.HasSelectedTool,
                "Dragging a held tool to the backpack clears the hand");
            Check(inventory.BeginDrag(InventorySection.Backpack, 6, Vector2.zero)
                && inventory.Drop(InventorySection.Equipment, heldToolSlot)
                && belt.StackAt(heldToolSlot) == heldTool && belt.BackpackAt(6) == null && belt.SelectedSlot == heldToolSlot,
                "Dragging a stored tool back to a quick slot equips it again");
            player.Bag.Add("Inventory check A", 1); player.Bag.Add("Inventory check B", 2);
            int last = player.Bag.Kinds.Count - 1;
            Check(inventory.MoveBackpack(last - 1, last) && player.Bag.Kinds[last] == "Inventory check A",
                "Moving backpack stacks changes their stored order without changing amounts");
            inventory.SetOpen(false); yield return null;
            Check(!inventory.IsOpen && !inventory.panel.gameObject.activeSelf && !player.InputLocked,
                "Closing the inventory restores play controls");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Tab)); yield return null;
            Check(inventory.IsOpen && player.InputLocked, "Tab opens the inventory during play");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.I)); yield return null;
            Check(!inventory.IsOpen && !player.InputLocked, "I closes the inventory during play");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null;
            // Stepped here rather than yielded, so a failed check inside it still stops the run with its name.
            IEnumerator wardrobeSteps = WardrobeChecks(player, belt, inventory, hud);
            while (wardrobeSteps.MoveNext()) yield return wardrobeSteps.Current;
            IEnumerator switchSteps = SwitchChecks(player, belt);
            while (switchSteps.MoveNext()) yield return switchSteps.Current;
            IEnumerator dropSteps = DropChecks(player, belt, inventory, hud);
            while (dropSteps.MoveNext()) yield return dropSteps.Current;
            IEnumerator menuSteps = MenuChecks(player, hud);
            while (menuSteps.MoveNext()) yield return menuSteps.Current;
            // A real open meadow point, independent of decorative scatter positions.
            Vector3 fresh = Vector3.zero; bool found = false;
            for(float x=3f;x<15f && !found;x+=1.6f) for(float z=-8f;z<12f && !found;z+=1.6f)
            {
                Teleport(new Vector3(x,.06f,z-1.35f));
                if(belt.field.CanTill(player,new Vector3(x,0,z),out _,MeadowFarming.Reach,false)) {fresh=new Vector3(x,0,z);found=true;}
            }
            Check(found,"Open meadow supports a whole soil footprint");
            // The grass is cut first, as the sickle would; the sickle itself has its own checks further on.
            belt.field.Cut(fresh);
            Teleport(fresh-Vector3.forward*1.35f+Vector3.up*.06f); player.model.rotation=Quaternion.identity;
            yield return null;
            int hoeSwings=belt.ToolAudio.SwingCount, hoeImpacts=belt.ToolAudio.ImpactCount;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.F)); yield return new WaitForSeconds(.15f);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState()); yield return null;
            var meadowPlot = belt.field.PlotAt(fresh);
            Check(meadowPlot && !meadowPlot.Sown && belt.field.Used==1,"F with hoe tills a persistent new meadow plot");
            Check(belt.Swing>0f && belt.tool.gameObject.activeSelf && player.ToolActionAmount>0f,"Using a hoe animates the held tool, arms and body");
            Check(belt.ToolAudio.SwingCount==hoeSwings+1 && belt.ToolAudio.LastSwing==ToolKind.Hoe,"Hoe swing produces a soft tool whoosh");
            yield return new WaitForSeconds(.25f);
            Check(belt.ToolAudio.ImpactCount==hoeImpacts+1 && belt.ToolAudio.LastImpact==ToolKind.Hoe,"Hoe strike produces a soil impact sound");
            Transform palm=null;
            foreach(Transform part in player.model.GetComponentsInChildren<Transform>())
                if(part.name=="Hand" && part.localPosition.x>0f) palm=part;
            Check(palm && belt.tool.parent && belt.tool.parent.name==VillageWalkAnimation.GripName,"The tool hangs from the right hand's grip, not from the torso");
            // A tool welded to the body drifts away from the palm the moment the arm swings. Both the arc
            // and the pose are stepped by hand, so the whole swing is sampled at any editor frame rate.
            player.enabled=false;
            var solids=new System.Collections.Generic.List<Transform>();
            foreach(Transform part in player.model.GetComponentsInChildren<Transform>())
                if(part.name=="Sleeve"||part.name=="Tunic"||part.name=="Boot"||part.name=="Satchel") solids.Add(part);
            float gripDrift=0f, armSwing=0f; string pierced=null;
            foreach(ToolKind kind in new[]{ToolKind.Hoe,ToolKind.Axe,ToolKind.Sickle,ToolKind.WateringCan})
            {
                belt.Select(kind); player.PlayToolAction(kind);
                for(int n=0;n<Mathf.CeilToInt(VillageWalkAnimation.Duration(kind)*60f)+4 && palm;n++)
                {
                    player.Move(Vector2.zero,1f/60);
                    belt.PoseTool();                           // the rig has just posed the swing for this step
                    pierced=pierced ?? Pierce(belt.tool,solids);
                    gripDrift=Mathf.Max(gripDrift,Vector3.Distance(palm.position,belt.tool.TransformPoint(VillageWalkAnimation.ToolGripPoint)));
                    armSwing=Mathf.Max(armSwing,Mathf.Abs(Mathf.DeltaAngle(0,palm.localEulerAngles.x)));
                }
                for(int n=0;n<50;n++) { player.Move(Vector2.up,1f/60); belt.PoseTool(); pierced=pierced ?? Pierce(belt.tool,solids); }
            }
            belt.Select(ToolKind.Hoe); belt.PoseTool(); player.enabled=true;
            Teleport(fresh-Vector3.forward*1.35f+Vector3.up*.06f); player.model.rotation=Quaternion.identity;
            Check(armSwing>25f && gripDrift<.05f,"The handle stays closed in the swinging hand (arm "+armSwing.ToString("F0")+"\u00b0, drift "+gripDrift.ToString("F3")+" m)");
            Check(pierced==null,"The held tool never passes through the wanderer, walking or swinging ("+(pierced ?? "clear")+")");
            Check(!belt.field.CanTill(player,fresh,out _),"Overlapping a tilled plot is rejected");
            var blocked = new[]{new Vector3(0,0,-6),new Vector3(-8,0,5),bare.transform.position,new Vector3(24,0,0)};
            foreach(var at in blocked)
            {
                Teleport(at-Vector3.forward*1.35f+Vector3.up*.06f);
                Check(!belt.field.CanTill(player,at,out _),"Reject protected or unsupported ground at "+at);
            }
            Teleport(fresh-Vector3.forward*1.35f+Vector3.up*.06f); player.model.rotation=Quaternion.identity;
            Check(!belt.field.CanTill(player,fresh+Vector3.forward*6f,out _),"Hoe cannot till out of reach");
            yield return new WaitForSeconds(.6f);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Digit3)); yield return null;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState()); yield return null;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.F)); yield return new WaitForSeconds(.25f);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState()); yield return null;
            // Sowing sets the crop's own time in village minutes; this one is made a day long.
            meadowPlot.growTime = VillageClock.DayLength;
            Check(meadowPlot.Sown && !meadowPlot.Ripe && belt.Count(ToolKind.Seeds)==23 && meadowPlot.CropId==CropCatalog.Default,"Seeds plant tilled soil with their crop and consume exactly one seed");
            Check(meadowPlot.plants[0].gameObject.activeSelf && meadowPlot.plants[0].localScale.x<.8f && !meadowPlot.vegetables[0].enabled,"Young meadow plants have a small leafy silhouette without ripe roots");
            int beforeCrop = CropCount(player.Bag, meadowPlot.CropId);
            meadowPlot.Interact(player);
            Check(CropCount(player.Bag, meadowPlot.CropId)==beforeCrop && meadowPlot.Sown,"Meadow seedlings cannot be harvested early");
            yield return new WaitForSeconds(.4f);
            belt.UseSelected();
            Check(belt.Count(ToolKind.Seeds)==23,"Planting an occupied tile does not spend another seed");
            Check(meadowPlot.Thirsty && meadowPlot.Growth==0f,"Sown in dry soil, the seeds wait for water");
            // The can's key takes it out of the bag; the tool key tips it over the plot in front.
            int canSlot=-1;
            for(int i=0;i<PlayerToolbelt.QuickSlotCount;i++) if(belt.StackAt(i)!=null && belt.StackAt(i).kind==ToolKind.WateringCan) canSlot=i;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(canSlot==9 ? Key.Digit0 : Key.Digit1+canSlot)); yield return null;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState()); yield return null;
            float drawing=0f; while(player.Switching && drawing<2f){drawing+=Time.deltaTime; yield return null;}
            yield return null;
            Check(player.InHand==ToolKind.WateringCan && belt.canBody.activeSelf && belt.canSpout.activeSelf && !belt.handle.activeSelf,"The watering can comes out of the bag into the hand");
            yield return new WaitForSeconds(.7f);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.F)); yield return null;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState()); yield return null;
            bool wetSeen=false, pouring=false; float roseGap=9f, pourClock=0f; int drops=0;
            while(pourClock<VillageWalkAnimation.PourTime+.1f)
            {
                pourClock+=Time.deltaTime; yield return null;
                wetSeen|=meadowPlot.Watered;
                if(belt.PouringWater) {pouring=true; drops=Mathf.Max(drops,belt.water.particleCount); roseGap=Mathf.Min(roseGap,Vector3.Distance(belt.water.transform.position,belt.canSpout.transform.TransformPoint(0,.5f,0)));}
            }
            ToolStack wateringCan=belt.StackAt(canSlot);
            Check(wetSeen && wateringCan.amount==PlayerToolbelt.CanCapacity-1,"The can waters the plot in front, one of its "+PlayerToolbelt.CanCapacity+" waterings"
                +(wetSeen && wateringCan.amount==PlayerToolbelt.CanCapacity-1 ? "" : " (can "+wateringCan.amount+", \""+belt.Message+"\", aim "+Vector3.Distance(belt.TargetPoint,meadowPlot.transform.position).ToString("F2")
                +", thirsty "+meadowPlot.Thirsty+", growth "+meadowPlot.Growth.ToString("F2")+", at well "+belt.field.NearWell(player)+")"));
            Check(pouring && drops>10 && roseGap<.05f && !belt.PouringWater,"Water runs from the rose while the can is tipped, and stops when it is set upright ("+drops+" drops)");
            var soilTint=new MaterialPropertyBlock(); meadowPlot.soil.GetPropertyBlock(soilTint);
            Check(meadowPlot.Moisture>.95f && soilTint.GetColor("_BaseColor").r<.7f,"Fresh-watered soil is full of water, and drawn darker");
            // The soil dries through the day: six hours on, it has grown a quarter and a quarter of the water is gone.
            VillageClock clock=VillageClock.Active;
            float grownBefore=meadowPlot.Growth;
            clock.Skip(6*60f); yield return null; yield return null;
            float afterSix=meadowPlot.Growth, wetAfterSix=meadowPlot.Moisture;
            Check(afterSix-grownBefore>.2f && afterSix-grownBefore<.3f && wetAfterSix>.6f && wetAfterSix<.8f,
                "Wet soil grows the crop in village time and dries as the hours pass (6 h: grown "+((afterSix-grownBefore)*100f).ToString("F0")+"%, soil "+(wetAfterSix*100f).ToString("F0")+"% wet)");
            clock.Skip(20*60f); yield return null; yield return null;
            float stalledAt=meadowPlot.Growth; yield return new WaitForSeconds(.3f);
            meadowPlot.soil.GetPropertyBlock(soilTint);
            Check(!meadowPlot.Watered && meadowPlot.Thirsty && !meadowPlot.Ripe && Mathf.Abs(meadowPlot.Growth-stalledAt)<.001f && soilTint.GetColor("_BaseColor").r>.99f,
                "Left a day, the soil dries out and the crop waits at "+(stalledAt*100f).ToString("F0")+"% for water");
            Check(meadowPlot.foliage[0].sharedMesh==meadowPlot.stages[meadowPlot.Stage] && meadowPlot.Stage==1,"Part-grown, it shows its middle stage");
            meadowPlot.Water();
            clock.Skip(4*60f); yield return null; yield return null; yield return null;
            Check(meadowPlot.Ripe && meadowPlot.vegetables[0].enabled && meadowPlot.plants[0].localScale.x>.99f && meadowPlot.foliage[0].sharedMesh==meadowPlot.stages[meadowPlot.stages.Length-1],
                "Watered again, meadow turnips grow on, show their roots and ripen");
            belt.Select(ToolKind.Seeds);
            Teleport(fresh+Vector3.up*.06f); yield return null;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.E)); yield return new WaitForSeconds(.15f);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState()); yield return null;
            Check(!meadowPlot.Sown && CropCount(player.Bag, CropCatalog.Default)==beforeCrop+4 && belt.Count(ToolKind.Seeds)==24 && Items.Stars(meadowPlot.LastHarvest)>=1,
                "E harvests four turnips ("+Items.StarText(Items.Stars(meadowPlot.LastHarvest))+"), returns one seed, and leaves reusable soil");
            Teleport(fresh-Vector3.forward*1.35f+Vector3.up*.06f); player.model.rotation=Quaternion.identity;
            belt.Give(ToolKind.Seeds,-24); yield return new WaitForSeconds(.6f);
            Check(!belt.UseSelected() && !meadowPlot.Sown,"Empty seed inventory cannot plant");
            belt.Give(ToolKind.Seeds,24);
            // A separate tree leaves the original movement/cottage fixtures untouched.
            ChoppableTree chopTree = null;
            foreach(var tree in Object.FindObjectsByType<ChoppableTree>())
                if(FlatDistance(tree.transform.position,new Vector3(6,0,-11))<.1f) chopTree=tree;
            Check(chopTree && chopTree.crown,"A nearby tree has an axe target and crown reference");
            Vector3 treeBase = new Vector3(6,0,-11);
            Teleport(treeBase-Vector3.forward*1.35f+Vector3.up*.06f); player.model.rotation=Quaternion.identity;
            belt.Select(ToolKind.Axe); yield return new WaitForSeconds(.6f);
            int logCount=player.Bag.Count(Items.Wood);
            int axeSwings=belt.ToolAudio.SwingCount, axeImpacts=belt.ToolAudio.ImpactCount;
            for(int hit=0;hit<3;hit++)
            {
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.F)); yield return new WaitForSeconds(.1f);
                InputSystem.QueueStateEvent(keyboard,new KeyboardState()); yield return null;
                Check(chopTree.hits==2-hit && belt.Swing>0f && chopTree.Feedback>0f,"Axe swing "+(hit+1)+" damages the nearby tree with feedback (hits="+chopTree.hits+", swing="+belt.Swing.ToString("F2")+", feedback="+chopTree.Feedback.ToString("F2")+")");
                yield return new WaitForSeconds(.55f);
            }
            Check(belt.ToolAudio.SwingCount==axeSwings+3 && belt.ToolAudio.ImpactCount==axeImpacts+3 && belt.ToolAudio.LastImpact==ToolKind.Axe,
                "Axe strikes produce three whooshes and three wood impact sounds");
            Check(chopTree.IsStump && chopTree.Felling && chopTree.crown.gameObject.activeSelf && player.Bag.Count(Items.Wood)==logCount && chopTree.Pieces>=2 && chopTree.Pieces<=3,
                "The third chop fells the tree: it starts to topple, to break into "+chopTree.Pieces+" logs");
            Vector3 away=Vector3.ProjectOnPlane(treeBase-player.transform.position,Vector3.up).normalized;
            CaptureArt("Tree-falling");
            yield return new WaitForSeconds(chopTree.fallTime);
            Vector3 lean=Vector3.ProjectOnPlane(chopTree.crown.up,Vector3.up);
            Check(chopTree.FallAngle>60f && chopTree.crown.gameObject.activeSelf && Vector3.Dot(lean.normalized,away)>.9f,
                "The felled tree topples over onto the meadow, away from the woodcutter ("+chopTree.FallAngle.ToString("F0")+"\u00b0)");
            CaptureArt("Tree-felled");
            yield return new WaitForSeconds(ChoppableTree.SplitDelay+1.2f);
            Check(!chopTree.crown.gameObject.activeSelf && !chopTree.Felling,"A moment after it lands the fallen tree breaks up, leaving the stump");
            List<GroundItem> villageLogs=Pieces("log",treeBase,6f);
            Check(villageLogs.Count==chopTree.Pieces && villageLogs.TrueForAll(l=>l.item==Items.Wood && l.amount==1 && l.gather && Vector3.Dot(Vector3.ProjectOnPlane(l.transform.position-treeBase,Vector3.up),away)>.3f),
                "...into "+villageLogs.Count+" logs lying along where it fell, away from the woodcutter, one wood each");
            Check(chopTree.GetComponent<Collider>().enabled && chopTree.transform.localScale.y<.2f,"Stump retains a small stable collider");
            Check(!belt.UseSelected() && player.Bag.Count(Items.Wood)==logCount,"A stump cannot award duplicate logs");
            IEnumerator gatherLogs=WalkOver(villageLogs);
            while(gatherLogs.MoveNext()) yield return gatherLogs.Current;
            Check(player.Bag.Count(Items.Wood)==logCount+chopTree.Pieces && Pieces("log",treeBase,6f).Count==0,
                "Walking over the logs gathers them into the bag: +"+chopTree.Pieces+" wood");
            IEnumerator rowSteps = RowChecks(player, belt);
            while (rowSteps.MoveNext()) yield return rowSteps.Current;
            IEnumerator patternSteps = PatternChecks(player, belt);
            while (patternSteps.MoveNext()) yield return patternSteps.Current;
            IEnumerator sickleSteps = SickleChecks(player, belt);
            while (sickleSteps.MoveNext()) yield return sickleSteps.Current;
            IEnumerator wateringSteps = WateringChecks(player, belt);
            while (wateringSteps.MoveNext()) yield return wateringSteps.Current;
            // Fill every slot with ripe crops: test the actual worst-case runtime renderer budget.
            for(float x=3f;x<16f && belt.field.Used<belt.field.plots.Length;x+=1.6f)
                for(float z=-16f;z<12f && belt.field.Used<belt.field.plots.Length;z+=1.6f)
                {
                    var at=new Vector3(x,0,z); Teleport(at-Vector3.forward*1.35f+Vector3.up*.06f);
                    belt.field.Cut(at); var filled=belt.field.Till(player,at,out _); if(filled) filled.Prime(true);
                }
            Check(belt.field.Used==belt.field.plots.Length,"Every meadow plot slot can be placed on suitable ground");
            meadowPlot.Prime(true);
            var fullRenderers=Object.FindObjectsByType<MeshRenderer>(); int fullCasters=0;
            foreach(var renderer in fullRenderers) if(renderer.shadowCastingMode!=ShadowCastingMode.Off) fullCasters++;
            Check(fullRenderers.Length<900 && fullCasters<550,"All meadow crops ripe remain within budget ("+fullRenderers.Length+" renderers, "+fullCasters+" casters)");
            Check(belt.field.Used==belt.field.plots.Length,"Meadow plots persist while walking away and using other tools ("+belt.field.plots.Length+" plots)");
            loudestYet=Mathf.Max(loudestYet,audioPeak);
            Check(loudestYet<.98f,"No sound in the whole run clips the output: door, harvest, chops, a falling tree (peak "+loudestYet.ToString("F2")+")");
            player.ReturnHome(); belt.Select(ToolKind.Hoe);
            if(File.Exists("Library/CozyQuestArtCapture.request"))
            {
                Teleport(new Vector3(-3,.06f,1));
                player.view.GetComponent<VillageCamera>().Snap();
                var canvas=hud.GetComponent<Canvas>();canvas.enabled=false;
                yield return new WaitForSeconds(.4f);
                CaptureArt("Village-overview");
                yield return new WaitForSeconds(.4f);
                canvas.enabled=true;player.ReturnHome();
                player.view.GetComponent<VillageCamera>().Snap();
                yield return new WaitForSeconds(.4f);
                CaptureArt("Arrival-gameplay");
                yield return new WaitForSeconds(.4f);
                File.Delete("Library/CozyQuestArtCapture.request");
            }
            IEnumerator mapSteps = MapChecks(player, hud);
            while (mapSteps.MoveNext()) yield return mapSteps.Current;
            IEnumerator craftSteps = CraftChecks(player, belt, hud);
            while (craftSteps.MoveNext()) yield return craftSteps.Current;
            IEnumerator furnitureSteps = FurnitureChecks(player, belt, hud);
            while (furnitureSteps.MoveNext()) yield return furnitureSteps.Current;
            IEnumerator homesteadSteps = HomesteadChecks(player, belt, hud);
            while (homesteadSteps.MoveNext()) yield return homesteadSteps.Current;
            IEnumerator starterSteps = StarterHomesteadChecks(player, belt);
            while (starterSteps.MoveNext()) yield return starterSteps.Current;
            IEnumerator wildSteps = WildChecks(player, belt, hud);
            while (wildSteps.MoveNext()) yield return wildSteps.Current;
            IEnumerator economySteps = EconomyAndSettlementChecks(player, belt, hud);
            while (economySteps.MoveNext()) yield return economySteps.Current;
            IEnumerator worldSteps = WorldChecks(player, belt);
            while (worldSteps.MoveNext()) yield return worldSteps.Current;
            IEnumerator timeSteps = TimeChecks(player, belt, hud);
            while (timeSteps.MoveNext()) yield return timeSteps.Current;
            IEnumerator languageSteps = LanguageChecks(player, belt, hud);
            while (languageSteps.MoveNext()) yield return languageSteps.Current;
            IEnumerator survivalSteps = SurvivalChecks(player, belt, hud);
            while (survivalSteps.MoveNext()) yield return survivalSteps.Current;
            IEnumerator townSteps = TownChecks(player, belt);
            while (townSteps.MoveNext()) yield return townSteps.Current;
            // Nothing walked through, anywhere on the map (VillagePlayCheck.Solid.cs).
            IEnumerator solidSteps = SolidChecks(player);
            while (solidSteps.MoveNext()) yield return solidSteps.Current;
            // Last, because loading reloads the village.
            IEnumerator saveSteps = SaveChecks(player, belt);
            while (saveSteps.MoveNext()) yield return saveSteps.Current;
        }
        // Puts a tool in hand: from its quick slot, or from the backpack into the last quick slot.
        static bool Hold(PlayerToolbelt belt, ToolKind kind)
        {
            if (belt.Select(kind)) return true;
            for (int b = 0; b < belt.backpackItems.Length; b++)
                if (belt.backpackItems[b] != null && belt.backpackItems[b].kind == kind) return belt.MoveBackpackToEquipment(b, PlayerToolbelt.QuickSlotCount - 1);
            return false;
        }
        // The shovel, the bug net and the hand lantern; a hundred kinds of creature about the village; and the minimap's side.
        IEnumerator WildChecks(VillagePlayer player, PlayerToolbelt belt, VillageHud hud)
        {
            PlayerBag bag = player.Bag;
            bag.Add(Items.Wood, 8); bag.Add(Items.Stone, 6); bag.Add(Items.Fibre, 10);
            foreach (string id in new[]{ "shovel", "bug_net", "hand_lantern" })
            {
                string refused = Recipes.Make(bag, belt, Array.Find(Recipes.All, r => r.id == id));
                Check(refused == null, "The " + id.Replace('_', ' ') + " is crafted (" + (refused ?? "made") + ")");
            }
            // The shovel: a square of open meadow, once a day.
            Check(Hold(belt, ToolKind.Shovel), "The shovel goes in hand");
            yield return new WaitForSeconds(.8f);
            Vector3 dig = Vector3.zero; bool open = false;
            for (float x = -12f; x <= 14f && !open; x += 2.5f) for (float z = -16f; z <= -6f && !open; z += 2.5f)
            {
                Teleport(new Vector3(x, .06f, z)); player.model.rotation = Quaternion.identity; yield return null; yield return null;
                // Where the shovel itself will dig, not a point near it: at the meadow's edge a bush can be in reach of one
                // and not the other.
                dig = belt.TargetPoint;
                // A square not dug yet today (the squares dug are saved, so an earlier run may have dug one).
                var square = new Vector2Int(Mathf.RoundToInt(dig.x / MeadowFarming.TileSize), Mathf.RoundToInt(dig.z / MeadowFarming.TileSize));
                bool fresh = !(belt.Dug.TryGetValue(square, out int dugOn) && dugOn == VillageClock.Active.DayNumber);
                open = fresh && belt.field.CanTill(player, dig, out _, MeadowFarming.Reach, false);
            }
            Check(open, "There is open meadow to dig");
            var wallet = player.GetComponent<PlayerWallet>();
            int worms = bag.Count(Items.Bait("worm")), stones = bag.Count(Items.Stone), coins = wallet ? wallet.Coins : 0;
            Vector3 stood = player.transform.position; Quaternion faced = player.model.rotation;
            bool dugOpen = belt.UseSelected();
            string blockers = "";
            if (!dugOpen)
                foreach (Collider hit in Physics.OverlapBox(belt.TargetPoint + Vector3.up * .4f, new Vector3(.6f, .4f, .6f), Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
                    if (!hit.transform.IsChildOf(player.transform)) blockers += hit.name + (hit.isTrigger ? " (trigger)" : "") + "; ";
            Check(dugOpen, "The shovel digs open meadow (\"" + belt.Message + "\"" + (blockers.Length > 0 ? ", there: " + blockers : "") + " at " + belt.TargetPoint.ToString("F1") + ", checked " + dig.ToString("F1") + ")");
            yield return new WaitForSeconds(.8f);
            bool turnedUp = bag.Count(Items.Bait("worm")) > worms || bag.Count(Items.Stone) > stones || (wallet && wallet.Coins > coins) || belt.Message == Lang.T("dig.nothing")
                || bag.Count(Goods.Item("clay")) > 0 || bag.Count(Goods.Item("sand")) > 0;
            Check(turnedUp, "Digging turns up worms, a stone, old coins, or just soil (\"" + belt.Message + "\")");
            // Aimed at the same square again: from where the wanderer stood and the way they faced for the first dig.
            float drift = Vector3.Distance(player.transform.position, stood), turned = Quaternion.Angle(player.model.rotation, faced);
            Teleport(stood); player.model.rotation = faced; yield return null;
            Check(!belt.UseSelected() && belt.Message == Lang.T("dig.done_today"), "The same square gives up nothing more today (\"" + belt.Message + "\"; the wanderer had drifted "
                + drift.ToString("F2") + " m and turned " + turned.ToString("F0") + "\u00b0 since the first dig)");
            // The lantern: lit in the hand; the tool key puts it out and lights it again.
            Check(Hold(belt, ToolKind.Lantern), "The hand lantern goes in hand");
            yield return new WaitForSeconds(.8f);
            Light lamp = belt.lanternBody ? belt.lanternBody.GetComponent<Light>() : null;
            Check(lamp && lamp.enabled && belt.LanternOn, "The lantern is lit while it is carried");
            belt.UseSelected(); yield return null;
            Check(!lamp.enabled && !belt.LanternOn, "The tool key puts it out (\"" + belt.Message + "\")");
            yield return new WaitForSeconds(.4f); belt.UseSelected(); yield return null;
            Check(lamp.enabled, "and lights it again");
            // A hundred kinds of creature, each with its frames and its picture.
            Wildlife wild = Wildlife.Active;
            CreatureCatalog catalog = wild ? wild.catalog : null;
            Check(wild && catalog, "The village has its wildlife");
            if (!wild || !catalog) yield break;
            bool complete = Array.TrueForAll(catalog.creatures, c => c.frames.Length > 0 && Array.TrueForAll(c.frames, m => m && m.vertexCount > 0) && c.icon);
            Check(catalog.creatures.Length == 100 && catalog.Count(CreatureGroup.Fish) == 25 && catalog.Count(CreatureGroup.Bird) == 30 && catalog.Count(CreatureGroup.Insect) == 35
                && catalog.Count(CreatureGroup.Animal) == 10 && complete,
                "A hundred kinds of creature: 25 fish, 30 birds, 35 insects and 10 small animals, each with its model and picture");
            Check(Wildlife.InstinctOf(catalog.Find("fox")) == CreatureInstinct.Predator && Wildlife.InstinctOf(catalog.Find("rabbit")) == CreatureInstinct.Prey
                && Wildlife.InstinctOf(catalog.Find("hedgehog")) == CreatureInstinct.Forager,
                "Wildlife roles identify a fox as a predator, a rabbit as prey and a hedgehog as a forager");
            int alerts = wild.AlertCount;
            wild.Release(catalog.Find("sparrow"), player.transform.position + Vector3.forward * 1.5f + Vector3.up * .06f);
            Wildlife.Alert(player.transform.position, 4f, WildlifeStimulus.ToolImpact); yield return null;
            Check(wild.AlertCount > alerts, "A nearby tool impact alerts wildlife so it can flee the disturbance");
            // The bug net catches the insect in front, into the bag, and it is noted as seen (on a summer morning, when
            // the butterflies are out).
            VillageClock.Active.Set(VillageClock.Active.Day, Season.Summer, VillageClock.Active.Year, 11 * 60f);
            Check(Hold(belt, ToolKind.BugNet), "The bug net goes in hand");
            yield return new WaitForSeconds(.8f);
            Vector3 facing = Vector3.ProjectOnPlane(player.model.forward, Vector3.up).normalized;
            wild.Release(catalog.Find("cabbagewhite"), player.transform.position + facing * 1.2f + Vector3.up * .6f);
            int whites = bag.Count(Items.Bug("cabbagewhite"));
            belt.UseSelected(); yield return new WaitForSeconds(.8f);
            Check(bag.Count(Items.Bug("cabbagewhite")) == whites + 1 && wild.HasSeen("cabbagewhite"), "The bug net catches the butterfly in front, into the bag, noted as seen (\"" + belt.Message + "\")");
            // Out on the meadow, and by the pond.
            player.ReturnHome(); yield return new WaitForSeconds(4f);
            var about = new System.Collections.Generic.List<string>();
            foreach (CreatureType c in wild.About()) about.Add(c.id);
            Check(wild.Alive >= 6, "On a summer morning wild things come round the wanderer: " + wild.Alive + " about (" + string.Join(", ", about) + ")");
            Teleport(new Vector3(8.2f, .06f, -1.8f)); yield return new WaitForSeconds(4f);
            bool fish = false; foreach (CreatureType c in wild.About()) fish |= c.group == CreatureGroup.Fish;
            Check(fish, "Fish swim in the pond");
            // Wild things keep to the ground and out of things. Nothing on the ground or in the water is ever sunk under
            // what it stands on, inside something solid, or (a fish) out of the water: watched every frame by the pond,
            // then while a rabbit runs from a noise straight at the garden hedge and a fox is after it from behind.
            var misplaced = new System.Collections.Generic.List<string>();
            int wrong = 0;
            for (float t = 0f; t < 5f; t += Time.deltaTime) { wrong += wild.Misplaced(misplaced); yield return null; }
            FishingWater pond = FishingWater.All.Count > 0 ? FishingWater.All[0] : null;
            if (pond)
            {
                Vector2 lip = pond.outline[pond.outline.Length / 3], middle = Vector2.zero;
                foreach (Vector2 q in pond.outline) middle += q / pond.outline.Length;
                // On the bank's slope, clear of the invisible wall along the water's edge.
                Vector3 bank = new Vector3(lip.x, 0f, lip.y) + new Vector3(lip.x - middle.x, 0f, lip.y - middle.y).normalized * .3f;
                wild.Clear("frog"); int frogToken = wild.Release(catalog.Find("frog"), bank); yield return null;
                Check(wild.Where(frogToken, out Vector3 frog) && frog.y >= pond.BankHeight(bank) - .01f && pond.BankHeight(bank) > .04f,
                    "A frog on the pond's raised bank sits on it, not sunk into it (" + frog.y.ToString("F2") + " m on a " + pond.BankHeight(bank).ToString("F2") + " m bank)");
            }
            Teleport(new Vector3(-3f, .06f, -17f)); yield return null;
            wild.Clear("rabbit", "fox");
            var start = new Vector3(-7.75f, 0f, -12.2f);
            bool hedge = Physics.Raycast(start + Vector3.up * .3f, Vector3.forward, 1.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            int rabbit = wild.Release(catalog.Find("rabbit"), start);
            int fox = wild.Release(catalog.Find("fox"), start + new Vector3(-1.2f, 0f, -1.4f));
            float reached = -99f, runStarted = Time.time;
            for (float t = 0f; t < 4f; t += Time.deltaTime)
            {
                wild.Scare("rabbit", start + Vector3.back * 3f, 1f);
                if (Time.time - runStarted < .8f)
                {
                    // The two released here, not others that come and go meanwhile.
                    if (wild.Where(rabbit, out Vector3 r)) reached = Mathf.Max(reached, r.z);
                    if (wild.Where(fox, out Vector3 f)) reached = Mathf.Max(reached, f.z);
                }
                wrong += wild.Misplaced(misplaced);
                yield return null;
            }
            Check(hedge && reached < -10.9f, "A rabbit running from a noise straight at the garden hedge, and the fox behind it, stop at the hedge (" + reached.ToString("F2") + " before " + "-10.85)");
            Check(wrong == 0, "No creature is ever under the ground, inside something solid, or a fish out of the water ("
                + wrong + (misplaced.Count > 0 ? ": " + string.Join("; ", misplaced.GetRange(0, Mathf.Min(3, misplaced.Count))) : "") + ")");
            player.ReturnHome();
            // The minimap's corner, from Settings: left unless the player chose right.
            var map = hud.GetComponent<WorldMap>(); var settings = hud.GetComponent<SettingsWindow>();
            bool was = WorldMap.MinimapLeft;
            Check(settings.displayTab && settings.minimapLeft && settings.minimapRight, "Settings has a DISPLAY tab with the minimap's side");
            WorldMap.MinimapLeft = false; yield return null;
            bool right = map.mini.anchorMin == Vector2.right && map.mini.anchoredPosition.x < 0f;
            WorldMap.MinimapLeft = true; yield return null;
            bool left = map.mini.anchorMin == Vector2.zero && map.mini.anchoredPosition.x > 0f;
            WorldMap.MinimapLeft = was;
            Check(right && left, "The minimap moves to the chosen corner (right, then left)");
            belt.Select(ToolKind.Hoe); yield return new WaitForSeconds(.5f);
        }
        // The map: drawn from above only while shown, the minimap following the wanderer north up, {Map} opening the whole
        // village with its places, and M or Esc closing it again.
        IEnumerator MapChecks(VillagePlayer player, VillageHud hud)
        {
            var map = hud.GetComponent<WorldMap>();
            Check(map && map.mapCamera && map.mapCamera.orthographic && Vector3.Angle(map.mapCamera.transform.forward, Vector3.down) < 1f && map.mapCamera.targetTexture
                && map.mini && map.panel && map.pins.Length >= 5 && map.pins.Length == map.places.Length,
                "The map has a camera straight down over the village drawing into a texture, a minimap, and the whole village with " + (map ? map.pins.Length : 0) + " places");
            if (!map) yield break;
            player.ReturnHome(); yield return null;
            int drawn = map.Drawn;
            yield return new WaitForSeconds(1.2f);
            Check(map.mini.gameObject.activeInHierarchy && map.Drawn - drawn >= 2 && map.View && map.View.IsCreated(),
                "The minimap shows in the corner and is drawn again twice a second (" + (map.Drawn - drawn) + " times in 1.2 s)");
            Vector2 before = map.miniImage.uvRect.center;
            Teleport(new Vector3(-6f, .06f, -12f)); player.model.rotation = Quaternion.Euler(0f, 90f, 0f); yield return null; yield return null;
            Vector2 after = map.miniImage.uvRect.center, expected = new Vector2((-6f + WorldMap.Half) / (2f * WorldMap.Half), (-12f + WorldMap.Half) / (2f * WorldMap.Half));
            Check(Vector2.Distance(after, expected) < .01f && Vector2.Distance(before, after) > .02f && map.miniArrow.anchoredPosition.magnitude < 1f,
                "The minimap follows the wanderer, north up, with the arrow in the middle");
            Check(Mathf.Abs(Mathf.DeltaAngle(map.miniArrow.localEulerAngles.z, -90f)) < 1f, "The arrow points the way the wanderer faces (east)");
            var keyboard = Keyboard.current;
            IEnumerator Tap(Key key) { InputSystem.QueueStateEvent(keyboard, new KeyboardState(key)); yield return null; InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null; }
            yield return Tap(Key.M);
            Check(map.IsOpen && map.panel.gameObject.activeSelf && player.InputLocked && !map.mini.gameObject.activeSelf, "M opens the map of the whole village and holds the wanderer still; the minimap steps aside");
            yield return new WaitForSeconds(.2f);
            bool named = true;
            foreach (RectTransform pin in map.pins) named &= pin.Find("Label").GetComponent<UnityEngine.UI.Text>().text.Length > 0;
            float edge = map.fullImage.rectTransform.rect.width * .5f;
            Check(named && Mathf.Abs(map.fullArrow.anchoredPosition.x) < edge && Mathf.Abs(map.fullArrow.anchoredPosition.y) < edge
                && Vector2.Distance(map.fullArrow.anchoredPosition, (expected - new Vector2(.5f, .5f)) * edge * 2f) < 2f,
                "Every place on the map is named, and the arrow stands where the wanderer does");
            yield return Tap(Key.M);
            Check(!map.IsOpen && !player.InputLocked && map.mini.gameObject.activeSelf, "M again closes it and gives the controls back");
            yield return Tap(Key.M);
            yield return Tap(Key.Escape);
            Check(!map.IsOpen && !player.InputLocked, "Esc closes the map too");
            player.ReturnHome(); yield return null;
        }
        // The 200 placeables use the same game loop as a normal crafted item: make it, select it from the bag,
        // place it on loaded ground, then pick it back up. SaveGame has its own reload test later.
        IEnumerator FurnitureChecks(VillagePlayer player, PlayerToolbelt belt, VillageHud hud)
        {
            PlayerBag bag = player.Bag;
            var inventory = hud.GetComponent<InventoryWindow>();
            FurnitureDefinition chest = Furnishings.Find("small_chest");
            Check(Furnishings.All.Count == 200 && Furnishings.Recipes.Count == 200 && chest != null,
                "The settlement catalogue contains 200 stable furniture definitions and recipes");
            int furnitureRecipes = 0;
            foreach (Recipe recipe in Recipes.All) if (recipe.group == RecipeGroup.Furniture && Furnishings.Find(recipe.furniture) != null) furnitureRecipes++;
            Check(furnitureRecipes == 200 && Recipes.All.Length >= 200, "All 200 furnishings appear in the shared craft recipe list");
            // Every piece has its own model and picture, fitted to its footprint.
            FurnitureCatalog catalog = FurnitureWorld.Active ? FurnitureWorld.Active.catalog : null;
            var meshes = new System.Collections.Generic.HashSet<Mesh>(); var pictures = new System.Collections.Generic.HashSet<Sprite>();
            var misfits = new List<string>(); int thin = 0;
            if (catalog) foreach (FurnitureDefinition definition in Furnishings.All)
            {
                FurnitureCatalog.Entry entry = catalog.Find(definition.id);
                if (entry == null || !entry.mesh || !entry.icon) { misfits.Add(definition.id + " (no model)"); continue; }
                meshes.Add(entry.mesh); pictures.Add(entry.icon);
                if (entry.mesh.vertexCount < 150) thin++;
                Bounds b = entry.mesh.bounds;
                float halfX = definition.footprint.x * .5f + .12f, halfZ = definition.footprint.y * .5f + .12f;
                if (b.min.x < -halfX || b.max.x > halfX || b.min.z < -halfZ || b.max.z > halfZ || b.min.y < -.02f)
                    misfits.Add(definition.id + " " + b.size.ToString("F2"));
            }
            Check(catalog && meshes.Count == 200 && pictures.Count == 200 && thin == 0,
                "Each of the 200 furnishings has a model and a picture of its own (" + meshes.Count + " models, " + pictures.Count + " pictures)");
            Check(misfits.Count == 0, "Every model stands on the ground inside its footprint" + (misfits.Count > 0 ? " (" + string.Join(", ", misfits.GetRange(0, Mathf.Min(6, misfits.Count))) + ")" : ""));
            var icons = AssetDatabase.LoadAssetAtPath<ItemIcons>(VillageBuilder.ItemIconsPath);
            Check(icons && icons.Material(Furnishings.Item("small_chest")) == catalog.Icon("small_chest") && icons.Material(Furnishings.Item("campfire")) == catalog.Icon("campfire")
                && icons.Material(Furnishings.Item("small_chest")) != icons.Material(Furnishings.Item("large_chest")), "The bag shows each furnishing's own picture");

            string item = Furnishings.Item(chest.id);
            int count = bag.Count(item);
            Check(count > 0, "Crafting made a Small Chest backpack item ready to place");
            FurniturePlacement placement = FurniturePlacement.Ensure(player);
            bool selectedIt = placement && placement.Select(item);
            Check(selectedIt && placement.Selected == chest.id, "Selecting a crafted furnishing from the bag enters placement mode ("
                + selectedIt + ", " + (placement ? placement.Selected ?? "nothing" : "no placement") + ", " + bag.Count(item) + " in the bag)");
            placement.Cancel();

            FurnitureWorld world = FurnitureWorld.Ensure();
            Vector3 at = Vector3.zero;
            bool found = false;
            Vector3[] directions = { Vector3.forward, Vector3.right, Vector3.back, Vector3.left };
            for (int ring = 2; ring <= 5 && !found; ring++) foreach (Vector3 direction in directions)
            {
                Vector3 candidate = FurnitureWorld.Snap(player.transform.position + direction * ring);
                string reason;
                if (world.CanPlace(chest.id, candidate, 1, player, out reason)) { at = candidate; found = true; break; }
            }
            Check(found, "There is clear loaded ground where a settlement furnishing may be placed");
            if (!found) yield break;
            FurnitureInstance placed = world.Place(chest.id, at, 1);
            Check(placed && bag.Take(item, 1) && world.Placed.Count > 0 && placed.GetComponent<Collider>() && !world.CanPlace(chest.id, at, 1, player, out _),
                "A placed chest is solid and rejects overlapping furniture");
            Check(placed.GetComponentsInChildren<Renderer>().Length == 1 && placed.GetComponent<MeshFilter>().sharedMesh == catalog.Find(chest.id).mesh
                && placed.GetComponent<Renderer>().sharedMaterial == catalog.material && placed.transform.childCount == 0,
                "A placed piece is one object drawn by one renderer: its own model, in the storybook craft material");
            FurnitureInstance arch = world.Place("garden_arch", at + Vector3.right * 3f, 0);
            Check(arch && arch.GetComponent<Collider>().isTrigger && !placed.GetComponent<Collider>().isTrigger, "An arch is walked through (its collider only finds it for picking up); a chest is solid");
            world.Remove(arch);
            Check(placed.CanHold(player) && placed.Prompt.Contains("{Use}"), "A placed furnishing is used with {Use} and picked up by holding it (\"" + VillageKeys.Say(placed.Prompt) + "\")");
            int beforePickup = bag.Count(item);
            placed.Hold(player);
            yield return null;
            Check(bag.Count(item) == beforePickup + 1 && world.Placed.Count == 0,
                "Holding {Use} returns a furnishing to the backpack so it can be moved to another settlement");

            FurnitureInstance saved = world.Place(chest.id, at, 3);
            bool placedForSave = saved;   // Restore replaces it with a copy grown from the snapshot, so ask now.
            bag.Take(item, 1);
            List<SavedFurniture> snapshot = world.Saved();
            world.Restore(snapshot);
            yield return null;
            FurnitureInstance restored = world.Placed.Count == 1 ? world.Placed[0] : null;
            Check(placedForSave && snapshot.Count == 1 && restored && restored.id == chest.id && restored.turn == 3 && Vector3.Distance(restored.transform.position, at) < .01f,
                "Placed furnishing state records its id, rotation and world position for save/load");
            world.Remove(restored);
            if (inventory) inventory.Refresh();
        }

        // The CRAFT tab of the bag; rocks broken for stone; building with the hammer, a block and a whole plan; the fish,
        // the baits and a catch on the dock; and the can filled at the pond.
        IEnumerator CraftChecks(VillagePlayer player, PlayerToolbelt belt, VillageHud hud)
        {
            PlayerBag bag = player.Bag;
            var inventory = hud.GetComponent<InventoryWindow>();
            var craft = hud.GetComponent<CraftPanel>();
            Check(inventory.bagTab && inventory.craftTab && craft && craft.page && craft.cards.Length > 0 && craft.previousPage && craft.nextPage && craft.pageLabel,
                "The bag has BAG and CRAFT tabs, with paged cards for all " + Recipes.All.Length + " recipes");
            inventory.SetOpen(true); inventory.ShowCraft(true); yield return null;
            Check(craft.Showing && !inventory.bagPage.gameObject.activeSelf, "The CRAFT tab shows the recipes in place of the bag");
            int Index(string id) => Array.FindIndex(Recipes.All, r => r.id == id);
            bag.Add(Items.Fibre, 3); bag.Add(Items.Wood, 1);
            int fibre = bag.Count(Items.Fibre), wood = bag.Count(Items.Wood), flies = bag.Count(Items.Bait("fly"));
            craft.Choose(Index("fly_bait"));
            string refused = craft.Craft();
            Check(refused == null && bag.Count(Items.Bait("fly")) == flies + 5 && bag.Count(Items.Fibre) == fibre - 3 && bag.Count(Items.Wood) == wood - 1,
                "Crafting flies takes 3 fibre and a stick and gives 5 flies (" + (refused ?? "made") + ")");
            foreach (string small in new[]{ "minnow", "bleak", "loach" }) for (int stars = 1; stars <= 5; stars++) bag.Take(Items.Catch(small, stars), bag.Count(Items.Catch(small, stars)));
            craft.Choose(Index("cut_bait"));
            int cut = bag.Count(Items.Bait("cut"));
            refused = craft.Craft();
            Check(refused != null && bag.Count(Items.Bait("cut")) == cut, "Without a small fish, cut bait cannot be made (\"" + refused + "\")");
            int Hammers() { int n = 0; foreach (ToolStack t in belt.items) if (t != null && t.kind == ToolKind.Hammer) n++; foreach (ToolStack t in belt.backpackItems) if (t != null && t.kind == ToolKind.Hammer) n++; return n; }
            bag.Add(Items.Wood, 3); bag.Add(Items.Stone, 3);
            int hammers = Hammers(); wood = bag.Count(Items.Wood); int stone = bag.Count(Items.Stone);
            craft.Choose(Index("hammer"));
            refused = craft.Craft();
            Check(belt.HasRoom() || refused != null, "A tool is only made with room for it");
            Check(refused == null && Hammers() == hammers + 1 && bag.Count(Items.Wood) == wood - 3 && bag.Count(Items.Stone) == stone - 3,
                "A hammer is made from 3 wood and 3 stone (" + (refused ?? "made") + ")");
            Recipe furnishing = Array.Find(Recipes.All, recipe => recipe.furniture == "small_chest");
            Check(furnishing != null, "The Small Chest is a furniture recipe, not a menu-only entry");
            int usualCapacity = bag.capacity;
            bag.capacity = Mathf.Max(usualCapacity, bag.Total + 40);
            foreach (Ingredient need in furnishing.needs) bag.Add(need.ids[0], need.count);
            int chest = bag.Count(furnishing.item);
            craft.Choose(Index(furnishing.id));
            refused = craft.Craft();
            Check(refused == null && bag.Count(furnishing.item) == chest + 1,
                "The first furniture recipe makes a Small Chest and puts it in the backpack");
            Recipe laterFurnishing = Array.Find(Recipes.All, recipe => recipe.furniture == "large_chest");
            foreach (Ingredient need in laterFurnishing.needs) bag.Add(need.ids[0], need.count);
            int largeChest = bag.Count(laterFurnishing.item);
            craft.Choose(Index(laterFurnishing.id));
            refused = craft.Craft();
            Check(craft.Category == CraftCategory.Storage && refused == null && bag.Count(laterFurnishing.item) == largeChest + 1,
                "The Large Chest is under Storage, and crafting it puts it in the backpack");
            // Categories: a tab for each, every recipe under exactly one, and a page at a time within one.
            var counts = new System.Collections.Generic.Dictionary<CraftCategory, int>();
            foreach (Recipe recipe in Recipes.All) { CraftCategory at = Recipes.CategoryOf(recipe); counts[at] = counts.TryGetValue(at, out int n) ? n + 1 : 1; }
            int listed = 0; foreach (CraftCategory category in Enum.GetValues(typeof(CraftCategory))) listed += Recipes.In(category).Count;
            Check(craft.tabs.Length == 12 && Array.TrueForAll(craft.tabs, t => t && t.Find("Icon").GetComponent<UnityEngine.UI.Image>().sprite) && listed == Recipes.All.Length
                && counts[CraftCategory.Tools] == 10 && counts[CraftCategory.Fishing] == 6 && counts[CraftCategory.Farming] == 22 && counts[CraftCategory.Storage] == 20,
                "The CRAFT page has 12 category tabs, each with its picture; every recipe is under exactly one (tools 10, fishing 6, farming 22, storage 20)");
            craft.ShowCategory(CraftCategory.Cooking); yield return null;
            int shownCooking = 0; foreach (RectTransform c in craft.cards) if (c.gameObject.activeSelf) shownCooking++;
            Check(craft.Category == CraftCategory.Cooking && craft.Shown.Count == 20 && shownCooking == craft.cards.Length && Recipes.CategoryOf(Recipes.All[craft.Chosen]) == CraftCategory.Cooking
                && craft.categoryTitle.text.Contains("20"), "Choosing Cooking shows its 20 recipes, a page of " + craft.cards.Length + " at a time (\"" + craft.categoryTitle.text + "\")");
            craft.TurnPage(1); yield return null;
            int secondPage = 0; foreach (RectTransform c in craft.cards) if (c.gameObject.activeSelf) secondPage++;
            Check(craft.Page == 1 && secondPage == 20 - craft.cards.Length && craft.pageLabel.text == "2 / 2", "...and its second page holds the rest (" + secondPage + ")");
            craft.ShowCategory(CraftCategory.Tools); yield return null;
            Check(craft.Page == 0 && !craft.nextPage.gameObject.activeSelf && craft.Shown.Count == 10, "Tools fit on one page, with no page arrows");
            bag.capacity = usualCapacity;
            inventory.ShowCraft(false); inventory.SetOpen(false); yield return null;
            Check(!inventory.IsOpen && !player.InputLocked, "The bag closes from the CRAFT tab and gives the controls back");

            // Rocks: the hammer will not break them; three blows of the pickaxe do, for stone; the rock is back two days later.
            var build = player.GetComponent<BuildTool>();
            BuildWorld world = BuildWorld.Active;
            var rocks = Array.FindAll(Object.FindObjectsByType<BreakableRock>(), r => !r.GetComponent<ChunkResource>());
            Check(build && world && world.catalog && rocks.Length >= 4, "The hammer builds into the village's build grid; " + rocks.Length + " rocks stand about the meadow");
            build.IgnorePointer = true;
            BreakableRock rock = rocks[0];
            Vector3 toRock = Vector3.ProjectOnPlane(rock.transform.position - Vector3.zero, Vector3.up).normalized;
            Teleport(rock.transform.position - toRock * 1.5f + Vector3.up * .06f); player.model.rotation = Quaternion.LookRotation(toRock); yield return null;
            belt.Select(ToolKind.Hammer); yield return new WaitForSeconds(.7f);
            player.model.rotation = Quaternion.LookRotation(toRock); yield return null;
            Check(!belt.UseSelected() && !rock.Broken && rock.Left == rock.hits && belt.Message == Lang.T("build.need_pickaxe"), "The hammer does not break rocks (\"" + belt.Message + "\")");
            Check(Hold(belt, ToolKind.Pickaxe), "The wanderer starts with a pickaxe");
            yield return new WaitForSeconds(.7f);
            player.model.rotation = Quaternion.LookRotation(toRock); yield return null;
            stone = bag.Count(Items.Stone);
            for (int blow = 0; blow < rock.hits; blow++) { belt.UseSelected(); yield return new WaitForSeconds(.7f); }
            List<GroundItem> lumps = Pieces("rubble", rock.transform.position, 2f);
            Check(rock.Broken && bag.Count(Items.Stone) == stone && rock.Pieces >= rock.stone - 1 && lumps.Count == rock.Pieces && lumps.TrueForAll(l => l.item == Items.Stone && l.gather),
                "Three blows of the pickaxe break a rock into " + lumps.Count + " lumps of stone round where it stood (\"" + belt.Message + "\")");
            IEnumerator gatherLumps = WalkOver(lumps);
            while (gatherLumps.MoveNext()) yield return gatherLumps.Current;
            Check(bag.Count(Items.Stone) == stone + rock.Pieces, "Walking over them gathers the stone: +" + rock.Pieces);
            rock.Break(VillageClock.Active.DayNumber - rock.regrowDays); yield return null;
            Check(!rock.Broken && rock.GetComponent<Collider>().enabled, "A broken rock has pushed up again " + rock.regrowDays + " days later");
            belt.Select(ToolKind.Hammer); yield return new WaitForSeconds(.7f);
            {
                // With the hammer in hand the high camera draws back to see the plot, and may go further out.
                var eye = Object.FindAnyObjectByType<VillageCamera>();
                Check(eye && eye.Building && eye.Wanted >= eye.buildingView - .01f, "With the hammer in hand the isometric camera draws back for building ("
                    + (eye ? eye.Wanted.ToString("F1") : "no camera") + " m half-height, up to " + (eye ? eye.buildingFarthest : 0f) + " m)");
            }

            // A block: built where the hammer aims, on the town kit's three-metre lattice along the edge it faces, paid for,
            // solid, and taken down again for its cost.
            int WallIndex() => Array.FindIndex(world.catalog.blocks, b => b.id == "town_wall_plank");
            BlockType wall = world.catalog.blocks[WallIndex()];
            Vector3Int? Free(Blueprint plan, BlockType single)
            {
                for (int x = -12; x <= 18; x += 3) for (int z = -16; z <= 14; z += 3)
                {
                    var origin = BuildWorld.Snap(new Vector3Int(x, 0, z)); bool ok = true;
                    if (plan != null) { foreach (BlueprintCell c in plan.cells) if (world.Blocked(origin + c.at, world.catalog.Find(c.block), null, false, c.turn) != null) { ok = false; break; } }
                    else ok = world.Blocked(origin, single, null, true, 3) == null && world.Blocked(origin + new Vector3Int(0, 0, -3), single, null, true, 3) == null;
                    if (ok) return origin;
                }
                return null;
            }
            Vector3Int? spot = Free(null, wall);
            Check(spot.HasValue, "There is open meadow to build on");
            if (!spot.HasValue) yield break;
            Vector3Int cell = spot.Value;
            build.Select(false, WallIndex());
            while (build.Turning != 3) build.Turn();
            Teleport(world.Base(cell) + new Vector3(0, .06f, -4.2f)); player.model.rotation = Quaternion.identity; yield return null;
            bag.Add(Items.Wood, 10); wood = bag.Count(Items.Wood);
            build.AimAt(cell); yield return new WaitForSeconds(.7f);
            build.AimAt(cell);
            Vector3Int wallKey = BuildWorld.KeyOf(cell, wall, 3);
            Check(belt.UseSelected() && world.Stands(wallKey) && wallKey == cell + new Vector3Int(0, 0, -1) && world.Has(wallKey) && !world.Has(cell) && bag.Count(Items.Wood) == wood - 4,
                "The hammer builds a board wall of the town kit (three metres long, a storey high) along the edge of its square it faces, for 4 wood (\"" + belt.Message + "\")");
            yield return null;
            var controller = player.GetComponent<CharacterController>();
            controller.Move(Vector3.forward * 5f);
            Check(player.transform.position.z < cell.z - 1f, "A built wall is solid: the wanderer walks into it and stops (" + player.transform.position.z.ToString("F2") + " before " + (cell.z - .85f).ToString("F2") + ")");
            Teleport(world.Base(cell) + new Vector3(0, .06f, -4.2f)); yield return null;
            build.AimAt(cell + Vector3Int.up * 6); yield return new WaitForSeconds(.7f);
            build.AimAt(cell + Vector3Int.up * 6);
            Check(!belt.UseSelected() && !world.Stands(BuildWorld.KeyOf(cell + Vector3Int.up * 6, wall, 3)) && belt.Message == Lang.T("build.unsupported"), "A piece in mid-air is refused (\"" + belt.Message + "\")");
            build.AimAt(wallKey); yield return new WaitForSeconds(.2f);
            build.AimAt(wallKey);
            Check(build.Remove() && !world.Stands(wallKey) && !world.Has(wallKey) && bag.Count(Items.Wood) == wood, "Taking the wall down gives its 4 wood back");

            // The kit: Kenney's Fantasy Town Kit, over a hundred designs in nine tabs, each in the materials it comes in; every
            // block (the first kit's too, kept for older saves) with a clean model, a picture, a cost and a name.
            BlockCatalog kit = world.catalog;
            int designCount = 0, tabCount = 0;
            foreach (BuildCategory tab in (BuildCategory[])Enum.GetValues(typeof(BuildCategory))) { int n = kit.Designs(tab).Count; designCount += n; if (n > 0) tabCount++; }
            bool Clean(Mesh mesh) => mesh && mesh.vertexCount > 0 && Array.TrueForAll(mesh.normals, n => n.sqrMagnitude > .25f);
            var incomplete = new System.Collections.Generic.List<string>();
            int kitBlocks = 0;
            foreach (BlockType b in kit.blocks)
            {
                string named = kit.Name(b);
                if (!b.retired) kitBlocks++;
                bool leafOk = b.shape != BlockShape.Door && b.shape != BlockShape.Gate || !b.collider || Clean(b.collider);
                bool kitOk = b.retired || b.span == BuildWorld.Lattice && b.fills.Length > 0 && b.design.StartsWith("town_");
                if (!Clean(b.mesh) || !leafOk || !kitOk || !b.icon || b.costItems.Length == 0 || named.Contains("design.") || named.Contains("material.")) incomplete.Add(b.id);
            }
            Check(designCount >= 110 && tabCount == 9 && kitBlocks >= 150 && kit.blocks.Length >= 600 && incomplete.Count == 0,
                "The hammer builds " + designCount + " designs of the town kit in " + tabCount + " tabs (" + kitBlocks + " blocks, each three metres on the lattice), with the first kit's "
                + (kit.blocks.Length - kitBlocks) + " kept for older saves; each with a clean model, a picture, a cost and a name"
                + (incomplete.Count > 0 ? " (not: " + string.Join(", ", incomplete.GetRange(0, Math.Min(8, incomplete.Count))) + ")" : ""));
            // Choosing: a tab, a design in it, then what it is made of; the next design keeps the material when it comes in it.
            build.SelectCategory(BuildCategory.Walls); build.SelectDesign("town_wall"); build.SelectMaterial("plaster");
            BlockType plasterWall = build.Block;
            int clayEach = plasterWall != null && BlockCatalog.Cost(plasterWall).TryGetValue(Goods.Item("clay"), out int c2) ? c2 : 0;
            build.SelectDesign("town_window");
            Check(plasterWall != null && plasterWall.id == "town_wall_plaster" && clayEach == 4 && build.Block.id == "town_window_plaster",
                "The palette picks a design, then its material: a plaster wall costs 4 clay, and the window picked next is plaster too (" + build.Name() + ")");
            build.SelectCategory(BuildCategory.Roofs);
            bool roofsFirst = build.Block.category == BuildCategory.Roofs && build.Block.design == "town_roof";
            build.SelectCategory(BuildCategory.Walls);
            bool wallsKept = build.Block.id == "town_wall_plaster";
            build.SelectCategory(BuildCategory.Openings);
            Check(roofsFirst && wallsKept && build.Block.id == "town_window_plaster", "Each tab opens on its first design, and going back to a tab finds what was chosen there");
            build.SelectCategory(BuildCategory.Walls);
            yield return null; yield return null;
            var palette = Object.FindAnyObjectByType<BuildPanel>();
            int Shown(RectTransform[] rects) => Array.FindAll(rects, r => r && r.gameObject.activeSelf).Length;
            int wallDesigns = kit.Designs(BuildCategory.Walls).Count, wallCards = palette ? Math.Min(palette.cards.Length, wallDesigns) : 0;
            Check(palette && palette.Showing && Shown(palette.tabs) == 10 && Shown(palette.cards) == wallCards && Shown(palette.swatches) == kit.Variants("town_wall").Count,
                "The palette shows its 10 tabs, the first " + wallCards + " of the " + wallDesigns + " wall designs and the " + kit.Variants("town_wall").Count + " materials a wall comes in"
                + (palette ? " (showing " + palette.Showing + ": " + Shown(palette.tabs) + " tabs, " + Shown(palette.cards) + " cards, " + Shown(palette.swatches) + " swatches; in hand " + player.InHand + ", window open " + VillageWindows.AnyOpen + ")" : " (no palette)"));
            // A tab with more designs than cards turns its pages with the arrows by its heading.
            bool arrows = palette && palette.nextPage && palette.previousPage && palette.nextPage.gameObject.activeSelf && palette.previousPage.gameObject.activeSelf;
            int pageBefore = palette ? palette.Page : -1;
            build.SelectDesign(kit.Designs(BuildCategory.Walls)[wallDesigns - 1]);
            yield return null; yield return null;
            Check(wallDesigns > wallCards && arrows && palette.Page == (wallDesigns - 1) / palette.cards.Length && pageBefore == 0 && palette.pageLabel.text.Contains("/"),
                "The walls tab's " + wallDesigns + " designs are paged: choosing the last opens its page (" + (palette ? palette.pageLabel.text : "") + ")");
            build.SelectCategory(BuildCategory.Landscape);
            yield return null;
            Check(build.Block != null && build.Block.category == BuildCategory.Landscape && kit.Designs(BuildCategory.Landscape).Count >= 20,
                "The landscape tab has " + kit.Designs(BuildCategory.Landscape).Count + " designs: trees, rocks, fountains and pools, the windmill and the watermill (" + build.Name() + ")");
            build.SelectCategory(BuildCategory.Walls); build.SelectDesign("town_wall"); build.SelectMaterial("plaster");
            while (build.Turning != 3) build.Turn();
            yield return null;
            // A plaster wall is paid for in the workshop's clay, and gives it back.
            bag.Add(Goods.Item("clay"), 4); int clay = bag.Count(Goods.Item("clay"));
            build.AimAt(cell); yield return new WaitForSeconds(.7f);
            build.AimAt(cell);
            Check(belt.UseSelected() && world.At(wallKey, out _, out _)?.id == "town_wall_plaster" && bag.Count(Goods.Item("clay")) == clay - 4, "A plaster wall is built from 4 of the workshop's clay (\"" + belt.Message + "\")");
            build.AimAt(wallKey);
            Check(build.Remove() && !world.Stands(wallKey) && bag.Count(Goods.Item("clay")) == clay, "Taking it down gives the clay back");
            yield return null;
            // Every block stands in its cell (a town kit piece in its three-metre square), solid, and comes down again.
            var unsolid = new System.Collections.Generic.List<string>();
            foreach (BlockType b in kit.blocks)
            {
                world.Place(cell, b, 0);
                Physics.SyncTransforms();
                Vector3Int key = BuildWorld.KeyOf(cell, b, 0);
                bool solid = false;
                Vector3 half = b.span > 1 ? new Vector3(1.49f, b.height * .5f - .01f, 1.49f) : new Vector3(.49f, b.height * .5f - .01f, .49f);
                foreach (Collider hit in Physics.OverlapBox(world.Base(cell) + Vector3.up * b.height * .5f, half, Quaternion.identity, Physics.AllLayers, QueryTriggerInteraction.Ignore))
                    if (hit.GetComponentInParent<BuiltBlock>()) { solid = true; break; }
                if (!world.Stands(key) || !solid || world.Remove(key) != b || world.Stands(key)) unsolid.Add(b.id);
                yield return null;
            }
            Check(unsolid.Count == 0, "Every one of the " + kit.blocks.Length + " blocks stands in its place, solid, and comes down again"
                + (unsolid.Count > 0 ? " (not: " + string.Join(", ", unsolid.GetRange(0, Math.Min(8, unsolid.Count))) + ")" : ""));
            // A built well, and built water, can be drunk from (a frame between them, for the one taken down to go).
            var drinkable = new System.Collections.Generic.List<string>();
            foreach (string id in new[]{ "stone_well", "pond_water", "stone_wall" })
            {
                BlockType b = kit.Find(id);
                if (b == null || !world.Place(cell, b, 0)) continue;
                Physics.SyncTransforms();
                foreach (Collider hit in Physics.OverlapBox(world.Base(cell) + Vector3.up * .5f, new Vector3(.49f, .49f, .49f)))
                    if (hit.GetComponentInParent<BuiltBlock>() && hit.GetComponentInParent<DrinkingWater>()) { drinkable.Add(id); break; }
                world.Remove(cell);
                yield return null;
            }
            Check(drinkable.Contains("stone_well") && drinkable.Contains("pond_water") && !drinkable.Contains("stone_wall"),
                "A built well and built pond water can be drunk from; a wall cannot (drinkable: " + string.Join(", ", drinkable) + ")");
            // Made by hand: a built chimney smokes, and a built window's glass is ready to light up of an evening.
            BlockType chimneyTop = kit.Find("town_chimney"), glazedBlock = kit.Find("town_window_plaster");
            bool smokes = false, lights = false;
            if (chimneyTop != null && world.Place(cell, chimneyTop, 0))
            {
                yield return null;
                smokes = world.GetComponentsInChildren<ChimneySmoke>().Length > 0;
                world.Remove(BuildWorld.KeyOf(cell, chimneyTop, 0)); yield return null;
            }
            if (glazedBlock != null && world.Place(cell, glazedBlock, 0))
            {
                yield return null; yield return null;
                foreach (MeshFilter lit in world.GetComponentsInChildren<MeshFilter>())
                    if (lit.name == "Lit windows" && lit.sharedMesh && lit.sharedMesh.vertexCount > 0) lights = true;
                world.Remove(BuildWorld.KeyOf(cell, glazedBlock, 0)); yield return null;
            }
            Check(smokes && lights && world.smoke && world.windowLight, "A built chimney smokes, and a built window's glass lights up of an evening");
            // The plans include the 3m town kit and the hand-crafted 1m cottage/workshop parts. Only town-kit plans
            // use the larger lattice; both sets must remain buildable from the hammer.
            var cottagePlan = kit.Plan("town_cottage"); var hallPlan = kit.Plan("town_hall"); var timberPlan = kit.Plan("town_timber_house");
            var villagePlan = kit.Plan("village_cottage"); var workshopPlan = kit.Plan("open_workshop");
            bool Has(Blueprint plan, string design) => plan != null && Array.Exists(plan.cells, c => kit.Find(c.block)?.design.StartsWith(design) == true);
            bool Whole(Blueprint plan) => plan != null && Array.TrueForAll(plan.cells, c => kit.Find(c.block) != null && !kit.Find(c.block).retired);
            Check(kit.blueprints.Length >= 16 && Array.TrueForAll(kit.blueprints, Whole)
                && kit.OnLattice(cottagePlan) && kit.OnLattice(hallPlan) && kit.OnLattice(timberPlan)
                && !kit.OnLattice(villagePlan) && !kit.OnLattice(workshopPlan)
                && Has(cottagePlan, "town_door") && Has(cottagePlan, "town_window") && Has(cottagePlan, "town_roof_hip") && Has(cottagePlan, "town_chimney")
                && Has(hallPlan, "town_roof_dormer") && hallPlan.size.y >= 9 && Has(timberPlan, "town_wall") && timberPlan.cells.Length > 20
                && Has(villagePlan, "plinth_wall") && Has(villagePlan, "cottage_window") && Has(villagePlan, "canopy_door") && Has(villagePlan, "roof")
                && Has(workshopPlan, "frame_bay"),
                "The hammer's " + kit.blueprints.Length + " plans include detailed one-metre cottage/workshop builds plus the town kit: the cottage (" + (cottagePlan != null ? cottagePlan.cells.Length : 0) + " pieces: walls, a door, windows, a hipped roof, a chimney), "
                + "the two-storey timber house (" + (timberPlan != null ? timberPlan.cells.Length : 0) + "), the great hall with dormers (" + (hallPlan != null ? hallPlan.cells.Length : 0) + ")");
            build.Select(false, WallIndex());

            // A plan: the hut, every piece at once, for what all its pieces cost.
            Blueprint hutPlan = kit.Plan("town_hut");
            spot = hutPlan != null ? Free(hutPlan, null) : null;
            Check(spot.HasValue && hutPlan.cells.Length >= 5, "There is room for the hut (" + (hutPlan != null ? hutPlan.cells.Length : 0) + " pieces)");
            if (!spot.HasValue) yield break;
            int pieces = world.Count;
            var planCost = kit.Cost(hutPlan);
            var had = new System.Collections.Generic.Dictionary<string, int>();
            foreach (var pair in planCost) { bag.Add(pair.Key, pair.Value); had[pair.Key] = bag.Count(pair.Key); }
            build.Select(true, Array.FindIndex(kit.blueprints, b => b.id == "town_hut"));
            Teleport(world.Base(spot.Value) + new Vector3(0, .06f, -4.5f)); player.model.rotation = Quaternion.identity; yield return null;
            build.AimAt(spot.Value); yield return new WaitForSeconds(.7f);
            build.AimAt(spot.Value);
            bool built = belt.UseSelected();
            bool paid = true; foreach (var pair in planCost) paid &= bag.Count(pair.Key) == had[pair.Key] - pair.Value;
            Check(built && world.Count == pieces + hutPlan.cells.Length && paid,
                "A plan builds the whole hut at once: " + hutPlan.cells.Length + " pieces for " + string.Join(", ", new System.Collections.Generic.List<string>(System.Linq.Enumerable.Select(planCost, c => c.Value + " " + Items.Name(c.Key, null)))) + " (\"" + belt.Message + "\")");
            // Taken down again, piece by piece, so nothing that wanders the meadow later is shut inside it.
            foreach (BlueprintCell c in hutPlan.cells)
                world.Remove(BuildWorld.KeyOf(spot.Value + BlockCatalog.Turned(c.at, build.Turning), kit.Find(c.block), c.turn + build.Turning));
            Check(world.Count == pieces, "The hut comes down again, piece by piece");
            build.IgnorePointer = false;

            // Fish: twenty-five, each with its model and picture, a difficulty of 1 to 5, and baits that draw their own families.
            FishCatalog fish = Items.Fish;
            int complete = 0; var families = new System.Collections.Generic.HashSet<FishFamily>();
            if (fish) foreach (FishType f in fish.fish) { families.Add(f.family); if (f.mesh && f.mesh.vertexCount > 0 && f.icon && f.difficulty >= 1 && f.difficulty <= 5 && f.maxCm > f.minCm) complete++; }
            Check(fish && fish.fish.Length == 25 && complete == 25 && families.Count == 6 && fish.baits.Length == 8 && Array.TrueForAll(fish.baits, b => b.icon),
                "The pond holds 25 kinds of fish in 6 families, each with its model, picture and a difficulty of 1 to 5, and there are 8 baits");
            bool Only(string bait, params FishFamily[] allowed) => fish.Takers(bait, 12f, Season.Summer).TrueForAll(f => Array.IndexOf(allowed, f.family) >= 0) && fish.Takers(bait, 12f, Season.Summer).Count > 0;
            Check(Only("cut", FishFamily.Predator) && Only("worm", FishFamily.Common, FishFamily.Bottom) && Only("fly", FishFamily.Surface) && Only("dough", FishFamily.Carp),
                "Each bait draws its own fish: cut bait predators, worms bottom feeders and fry, flies surface feeders, dough the carp");
            Check(fish.Takers("berry", 23f, Season.Summer).Exists(f => f.id == "moonfish") && !fish.Takers("berry", 12f, Season.Summer).Exists(f => f.id == "moonfish")
                && !fish.Takers("cut", 12f, Season.Summer).Exists(f => f.id == "pike") && fish.Takers("cut", 12f, Season.Autumn).Exists(f => f.id == "pike"),
                "Some fish keep their hours and seasons: the moonfish comes at night, the pike in autumn and winter");

            // Casting: not away from water, not without bait; on the dock with worms, a catch.
            var rod = player.GetComponent<FishingRod>();
            FishingWater pond = FishingWater.All.Count > 0 ? FishingWater.All[0] : null;
            Check(rod && rod.bobber && rod.line && rod.panel && pond, "The rod has its float, its line and the reeling bar, and there is a pond to fish");
            if (!rod || !pond) yield break;
            belt.Select(ToolKind.FishingRod); yield return new WaitForSeconds(.7f);
            player.ReturnHome(); yield return null;
            belt.UseSelected();
            Check(rod.Now == FishingRod.State.Idle && belt.Message == Lang.T("fish.face_water"), "Away from water the rod will not cast (\"" + belt.Message + "\")");
            var carried = new System.Collections.Generic.Dictionary<string, int>();
            foreach (BaitType b in fish.baits) { string key = Items.Bait(b.id); carried[key] = bag.Count(key); bag.Take(key, carried[key]); }
            Vector3 dockEnd = new Vector3(10.75f, .26f, .3f);
            Teleport(dockEnd); player.model.rotation = Quaternion.LookRotation(Vector3.right); yield return new WaitForSeconds(.3f);
            belt.UseSelected();
            Check(rod.Now == FishingRod.State.Idle && belt.Message == Lang.T("fish.no_bait"), "Without bait nothing is cast (\"" + belt.Message + "\")");
            bag.Add(Items.Bait("worm"), 3); rod.bait = "worm";
            rod.QuickBite = .4f;
            rod.Hand = game => game == null || game.Fish > game.Zone + game.Size * .5f;
            yield return new WaitForSeconds(.3f);
            belt.UseSelected();
            Check(rod.Now == FishingRod.State.Casting && bag.Count(Items.Bait("worm")) == 2 && player.InputLocked, "On the dock with worms, the rod casts and a worm goes on the hook");
            float waited = 0f; bool reeled = false;
            while (rod.Now != FishingRod.State.Idle && waited < 30f) { if (rod.Now == FishingRod.State.Reeling) reeled = true; waited += Time.deltaTime; yield return null; }
            string landed = rod.Landed; string caught = "";
            bool isFish = landed != null && Items.IsFish(landed, out caught, out int caughtStars) && caughtStars >= 1 && caughtStars <= 5;
            FishType kind = isFish ? fish.Find(caught) : null;
            Check(reeled && isFish && kind != null && (kind.family == FishFamily.Common || kind.family == FishFamily.Bottom) && bag.Count(landed) > 0 && !player.InputLocked,
                "A bite, a fight on the reel, and a fish in the bag: " + (landed ?? "none") + " (\"" + belt.Message + "\")");
            rod.QuickBite = null; rod.Hand = null;
            foreach (var pair in carried) bag.Add(pair.Key, pair.Value);
            // The pond fills the can.
            belt.Select(ToolKind.WateringCan); yield return new WaitForSeconds(.7f);
            belt.Can.amount = 0;
            Check(belt.AtWater && belt.UseSelected() && belt.Can.amount == PlayerToolbelt.CanCapacity, "At the pond the can fills too");
            player.ReturnHome(); belt.Select(ToolKind.Hoe); yield return new WaitForSeconds(.5f);
        }
        // The calendar and the clock, the light over the day, the seasons, and sleeping in the cottage bed.
        IEnumerator TimeChecks(VillagePlayer player, PlayerToolbelt belt, VillageHud hud)
        {
            VillageClock clock = VillageClock.Active;
            var daylight = Object.FindAnyObjectByType<VillageDaylight>();
            Check(clock && daylight && daylight.sun, "The village keeps a calendar and a clock, and the light follows it");
            clock.Set(3, Season.Spring, 1, 12 * 60f); yield return null; yield return null;
            Check(hud.clock && hud.clock.text.Contains("Spring 3") && (hud.time ? hud.time.text : hud.clock.text).Contains("12:00"),
                "The HUD shows the date and the time (\"" + (hud.clock ? hud.clock.text : "none") + "\", \"" + (hud.time ? hud.time.text : "") + "\")");
            float noon = daylight.sun.intensity, height = daylight.sun.transform.eulerAngles.x, lampDay = daylight.lamps.Length > 0 ? daylight.lamps[0].intensity : 0f;
            clock.Set(3, Season.Spring, 1, 23 * 60f); yield return null; yield return null;
            float night = daylight.sun.intensity, lampNight = daylight.lamps.Length > 0 ? daylight.lamps[0].intensity : 0f;
            Check(noon > 1.8f && height > 50f && night < noon * .35f && lampNight > lampDay * 2f,
                "At noon the sun is high and bright (" + noon.ToString("F1") + "); at night the moon is dim (" + night.ToString("F2") + ") and the lamps burn brighter");
            clock.Set(28, Season.Winter, 1, 23 * 60f + 55f); int dayBefore = clock.DayNumber;
            clock.Skip(10f); yield return null; yield return null;
            Check(clock.Day == 1 && clock.Season == Season.Spring && clock.Year == 2 && clock.DayNumber == dayBefore + 1, "After the 28th of winter comes spring 1 of the next year");
            clock.Set(3, Season.Autumn, 1, 12 * 60f); yield return null; yield return null;
            Vector4 autumn = Shader.GetGlobalVector("_CozySeason");
            clock.Set(3, Season.Spring, 1, 12 * 60f); yield return null; yield return null;
            Check(autumn.w > .3f && autumn.z < .8f, "In autumn the meadow turns golden");
            var bed = Object.FindAnyObjectByType<CottageBed>();
            Check(bed && bed.fade && bed.CanInteract(player) && bed.Prompt.Contains("sleep"), "The cottage has a bed to sleep in (\"" + (bed ? VillageKeys.Say(bed.Prompt) : "none") + "\")");
            clock.Set(5, Season.Spring, 1, 21 * 60f);
            bed.Interact(player);
            float slept = 0f; while (bed.Sleeping && slept < 6f) { slept += Time.deltaTime; yield return null; }
            Check(!bed.Sleeping && clock.Day == 6 && clock.Hour >= 6f && clock.Hour < 6.3f && SaveGame.Has(SaveGame.AutoSlot) && !player.InputLocked,
                "Sleeping ends the day: it is " + clock.Clock + " on spring " + clock.Day + ", and the morning is saved");
            player.ReturnHome();
        }
        // Seven languages, each a file with every key; the whole game follows a choice at once, in each language's face.
        IEnumerator LanguageChecks(VillagePlayer player, PlayerToolbelt belt, VillageHud hud)
        {
            string Tokens(string text)
            {
                var found = new System.Collections.Generic.List<string>();
                foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(text, @"\{[A-Za-z0-9]+\}")) found.Add(m.Value);
                found.Sort(); return string.Join(",", found);
            }
            var english = Lang.Read("en");
            foreach (string code in Lang.Codes)
            {
                var table = Lang.Read(code); int missing = 0, mismatched = 0;
                foreach (var pair in english)
                {
                    if (!table.TryGetValue(pair.Key, out string text)) { missing++; continue; }
                    if (Tokens(pair.Value) != Tokens(text)) mismatched++;
                }
                Check(table.Count > 300 && missing == 0 && mismatched == 0, "The " + code + " language file has every key, each with the same {…} slots (" + table.Count + " lines)");
            }
            var fonts = hud.GetComponent<UiFonts>();
            Check(fonts && fonts.regular.Length == Lang.Codes.Length && System.Array.TrueForAll(fonts.regular, f => f) && System.Array.TrueForAll(fonts.heavy, f => f),
                "Each language has its typeface, regular and heavy");
            belt.Select(ToolKind.Hoe); yield return null;
            var settings = hud.GetComponent<SettingsWindow>();
            settings.SetOpen(true); settings.Show(SettingsWindow.Page.Language); yield return null;
            var ribbon = settings.panel.Find("Title ribbon/Title").GetComponent<UnityEngine.UI.Text>();
            Check(settings.languages.Length == Lang.Codes.Length && settings.languagePage.gameObject.activeSelf, "Settings lists the seven languages, each written in itself");
            settings.ChooseLanguage(System.Array.IndexOf(Lang.Codes, "th")); yield return null; yield return null;
            Check(Lang.Current == "th" && ribbon.text == Lang.T("ui.settings") && ribbon.font == fonts.heavy[1],
                "Choosing ไทย turns the game Thai at once, in the Thai typeface (\"" + ribbon.text + "\")");
            settings.SetOpen(false); yield return null; yield return null;
            Check(hud.tools.text.Contains(Lang.T("tool.hoe")) && hud.tools.font == fonts.regular[1], "The tool line speaks Thai too (\"" + hud.tools.text + "\")");
            Lang.Set("ar", false); yield return null; yield return null;
            bool joined = false; foreach (char c in hud.tools.text) joined |= c >= '\uFE70' && c <= '\uFEFF';
            Check(joined && hud.tools.font == fonts.regular[6], "Arabic is drawn with its letters joined, right to left, in the Arabic typeface");
            foreach (string code in new[]{ "zh", "ja", "ko", "ru" })
            {
                Lang.Set(code, false); yield return null; yield return null;
                Check(hud.tools.text.Contains(Lang.T("tool.hoe")) && hud.tools.font == fonts.regular[Lang.Index], code + ": the tool line reads " + Lang.T("tool.hoe"));
            }
            Lang.Set("en", false); yield return null; yield return null;
            settings.SetOpen(true); yield return null;
            Check(ribbon.text == "SETTINGS" && hud.tools.font == fonts.regular[0] && ribbon.font == fonts.heavy[0], "And back to English, in Nunito");
            settings.SetOpen(false); yield return null;
        }
        // The first economy loop: a delivery order gives coins, and a player-placed homestead flag becomes Return Home.
        IEnumerator EconomyAndSettlementChecks(VillagePlayer player, PlayerToolbelt belt, VillageHud hud)
        {
            PlayerBag bag = player.Bag;
            PlayerWallet wallet = player.GetComponent<PlayerWallet>();
            MarketOrders market = MarketOrders.Active;
            BuildWorld world = BuildWorld.Active;
            BlockType flag = world != null && world.catalog != null ? world.catalog.Find("homestead_flag") : null;
            Check(wallet && market && world && flag != null && hud.coins && Quests.Find(hud, Quests.Market) != null,
                "The village has a coin purse, an active market order, and a buildable homestead flag");
            if (!wallet || !market || !world || flag == null) yield break;

            // Give the order its exact stack without relying on a particular crop being ready during this run.
            int originalCapacity = bag.capacity;
            bag.capacity += market.Amount + 4;
            string requested = market.RequiresCrop ? Items.Crop(market.RequiredItem, 1) : market.RequiredItem;
            bag.Add(requested, market.Amount);
            int completed = market.Completed, coins = wallet.Coins, reward = market.Reward;
            market.Interact(player); yield return null;
            Check(market.Completed == completed + 1 && wallet.Coins == coins + reward,
                "Delivering the active order removes its items and pays " + reward + " coins");
            bag.capacity = originalCapacity;

            Vector3Int home = default;
            bool found = false;
            // A broad scan intentionally avoids the authored village and finds an arbitrary open meadow cell. This is
            // the test for player-chosen settlement placement, rather than a pre-authored home position.
            for (int x = -22; x <= 22 && !found; x++)
                for (int z = -22; z <= 22 && !found; z++)
                {
                    Vector3Int cell = world.Top(x, z);
                    if (cell.y != 0 || world.Blocked(cell, flag, null) != null) continue;
                    home = cell;
                    found = true;
                }
            Check(found && world.Place(home, flag, 0) && world.SetHome(home),
                "A homestead flag can be placed and claimed on an open meadow tile");
            player.ReturnHome(); yield return null;
            Check(world.HasHome && world.HomeCell == home && Vector3.Distance(player.transform.position, world.HomeSpawn) < .25f,
                "Return Home goes to the player's claimed settlement, not the starter village");
        }
        // The streamed world: 8 x 8 chunks of 64 m round the village, the 3 x 3 round the wanderer loaded whole and the
        // ring past them drawn from afar; walking over a border; farming, felling, breaking rock, building and settling
        // far from the village; and what was changed out there kept through unloading. (Saving it is in SaveChecks.)
        IEnumerator WorldChecks(VillagePlayer player, PlayerToolbelt belt)
        {
            WorldStreamer streamer = WorldStreamer.Active;
            MeadowFarming field = belt.field;
            BuildWorld world = BuildWorld.Active;
            ChunkKit kit = streamer ? streamer.kit : null;
            Check(streamer && kit && kit.trees.Length >= 6 && kit.farTrees.Length == kit.trees.Length && kit.stump && kit.bushes.Length > 0 && kit.flowers.Length > 0 && kit.rocks.Length > 0 && kit.grassTiles.Length > 0
                && kit.flora && kit.flora.shader.name == "CozyQuest/Wild foliage" && kit.ground && kit.grass && kit.stone,
                "The streamed world is installed, with its storybook chunk kit (" + (kit ? kit.trees.Length : 0) + " trees, " + (kit ? kit.flowers.Length : 0) + " wildflowers, " + (kit ? kit.grassTiles.Length : 0) + " grass tiles)");
            if (!streamer || !kit) yield break;
            // The map as the environment found it in the scene, and the chunks covering all of it.
            EnvironmentSystem env = EnvironmentSystem.Active;
            string outside = "";
            bool covers = env && env.CoversAll(out outside);
            float size = WorldGrid.ChunkSize;
            Check(env && covers && env.sources.Count > 0 && WorldGrid.CountX == env.chunkMax.x - env.chunkMin.x + 1 && WorldGrid.CountZ == env.chunkMax.y - env.chunkMin.y + 1
                && WorldGrid.CountX * size >= env.worldBounds.width && WorldGrid.CountZ * size >= env.worldBounds.height
                && WorldGrid.LowX <= env.worldBounds.xMin && WorldGrid.HighX >= env.worldBounds.xMax && WorldGrid.LowZ <= env.worldBounds.yMin && WorldGrid.HighZ >= env.worldBounds.yMax
                && WorldGrid.ChunkOf(Vector3.zero) == WorldGrid.Village && WorldGrid.ChunkOf(new Vector3(size * .5f - .1f, 0f, -(size * .5f - .1f))) == Vector2Int.zero
                && WorldGrid.ChunkOf(new Vector3(size * .5f + .1f, 0f, 0f)) == new Vector2Int(1, 0) && WorldGrid.Centre(new Vector2Int(2, 1)) == new Vector3(2f * size, 0f, size)
                && WorldGrid.Exists(new Vector2Int(WorldGrid.MinX, WorldGrid.MaxZ)) && !WorldGrid.Exists(new Vector2Int(WorldGrid.MaxX + 1, 0)) && !WorldGrid.Exists(new Vector2Int(0, WorldGrid.MinZ - 1))
                && WorldGrid.Id(new Vector2Int(2, -1)) == "chunk_2_-1" && WorldGrid.ResourceId(new Vector2Int(2, 1), "tree", 40) == "chunk_2_1/tree_40",
                "The map is found in the scene (" + (env ? env.sources.Count + " pieces of ground, " + env.worldBounds.width.ToString("F0") + " x " + env.worldBounds.height.ToString("F0") + " m" : "no environment system")
                + ") and covered, with none left out, by " + WorldGrid.CountX + " x " + WorldGrid.CountZ + " chunks of " + size + " m; every chunk and every tree in it has a fixed id"
                + (covers ? "" : " (outside the chunks: " + outside + ")"));
            // Every chunk of the whole map grows, by the rules of its land: nothing on paths, buildings, fields, water or
            // hand-made places; grass and flowers gathered along their edges; few trees in villages and towns.
            int chunks = 0, wrong = 0, edged = 0, townTrees = 0, wildTrees = 0; float townArea = 0f, wildArea = 0f;
            var misplaced = new System.Collections.Generic.List<string>();
            for (int z = WorldGrid.MinZ; z <= WorldGrid.MaxZ; z++) for (int x = WorldGrid.MinX; x <= WorldGrid.MaxX; x++)
            {
                ChunkLayout grown = streamer.LayoutOf(new Vector2Int(x, z));
                if (grown == null) continue;
                chunks++;
                foreach (var list in new[]{ grown.trees, grown.bushes, grown.rocks, grown.berries, grown.flowers, grown.tufts, grown.pebbles, grown.details })
                    foreach (ChunkLayout.Plant plant in list)
                        if (EnvironmentRules.Blocked(plant.at, 0f, out EnvironmentAreaKind on)) { wrong++; if (misplaced.Count < 4) misplaced.Add(on + " at " + plant.at.ToString("F0")); }
                foreach (ChunkLayout.Plant tuft in grown.tufts) if (EnvironmentRules.FromEdge(tuft.at, 1.4f) <= 1.4f) edged++;
                foreach (ChunkLayout.Plant tree in grown.trees) if (EnvironmentRules.InSettlement(tree.at)) townTrees++; else wildTrees++;
                for (int i = 0; i < 16; i++) for (int j = 0; j < 16; j++)
                {
                    var probe = WorldGrid.Corner(new Vector2Int(x, z)) + new Vector3((i + .5f) * size / 16f, 0f, (j + .5f) * size / 16f);
                    if (EnvironmentRules.Blocked(probe, 0f)) continue;
                    if (EnvironmentRules.InSettlement(probe)) townArea += size * size / 256f; else wildArea += size * size / 256f;
                }
            }
            float townDensity = townArea > 0f ? townTrees / townArea * 10000f : 0f, wildDensity = wildArea > 0f ? wildTrees / wildArea * 10000f : 0f;
            Check(chunks == WorldGrid.CountX * WorldGrid.CountZ && wrong == 0 && edged > 100 && townArea > 0f && townDensity < wildDensity * .3f,
                "Every one of the " + chunks + " chunks of the whole map grows by the rules of its land: nothing on a path, building, field, water or hand-made place ("
                + wrong + " astray" + (misplaced.Count > 0 ? ": " + string.Join("; ", misplaced) : "") + "), " + edged + " tufts of grass and weeds along their edges, "
                + townDensity.ToString("F0") + " trees a hectare in the town against " + wildDensity.ToString("F0") + " in the wild");
            // The map's nature is Kenney's (CC0, recoloured into our palette): every tree, bush, rock, flower, tuft and pebble
            // of the kit, and a woodland floor of logs, stumps, mushrooms and ferns, thick in the deep woods, thinner at their
            // edges and sparse in the open (VillageBuilder.KenneyNature.cs).
            int kitMeshes = 0, kenneyModels = 0, floorCount = 0;
            var floorFound = new float[3]; var floorRoom = new float[3];
            Mesh[] kitDetails = kit.details ?? new Mesh[0];
            foreach (Mesh[] set in new[]{ kit.trees, kit.bushes, kit.rocks, kit.flowers, kit.tufts, kit.pebbles, kitDetails, new[]{ kit.stump } })
                foreach (Mesh m in set) { kitMeshes++; if (m && m.name.StartsWith("Kenney")) kenneyModels++; }
            int WoodBand(float wood) => wood > .5f ? 0 : wood > .2f ? 1 : 2;
            for (int z = WorldGrid.MinZ; z <= WorldGrid.MaxZ; z++) for (int x = WorldGrid.MinX; x <= WorldGrid.MaxX; x++)
            {
                ChunkLayout grown = streamer.LayoutOf(new Vector2Int(x, z));
                if (grown == null) continue;
                foreach (ChunkLayout.Plant d in grown.details) { floorCount++; floorFound[WoodBand(ChunkLayout.Wood(d.at.x, d.at.z))]++; }
                for (int i = 0; i < 16; i++) for (int j = 0; j < 16; j++)
                {
                    var probe = WorldGrid.Corner(new Vector2Int(x, z)) + new Vector3((i + .5f) * size / 16f, 0f, (j + .5f) * size / 16f);
                    if (!EnvironmentRules.Blocked(probe, 0f) && !EnvironmentRules.InSettlement(probe)) floorRoom[WoodBand(ChunkLayout.Wood(probe.x, probe.z))] += size * size / 256f;
                }
            }
            float FloorPer(int band) => floorRoom[band] > 0f ? floorFound[band] / floorRoom[band] * 1000f : 0f;
            var villageCrowns = new System.Collections.Generic.List<MeshFilter>();
            foreach (ChoppableTree tree in Object.FindObjectsByType<ChoppableTree>(FindObjectsSortMode.None))
                if (tree.crown) foreach (MeshFilter f in tree.crown.GetComponentsInChildren<MeshFilter>(true)) if (f.name != "Felled trunk") villageCrowns.Add(f);
            int kenneyCrowns = villageCrowns.FindAll(f => f.sharedMesh && f.sharedMesh.name.StartsWith("Kenney")).Count;
            Check(kenneyModels == kitMeshes && kitDetails.Length >= 6 && floorCount > 0 && FloorPer(0) > FloorPer(1) && FloorPer(1) > FloorPer(2) && FloorPer(2) > 0f && villageCrowns.Count > 0 && kenneyCrowns == villageCrowns.Count,
                "The map's nature is Kenney's: " + kenneyModels + " of the kit's " + kitMeshes + " models and " + kenneyCrowns + " of the village's " + villageCrowns.Count + " tree crowns; " + floorCount
                + " logs, stumps, mushrooms and ferns on the woodland floorCount, " + FloorPer(0).ToString("F1") + " per 1000 m² in the deep woods, " + FloorPer(1).ToString("F1") + " at their edges, "
                + FloorPer(2).ToString("F1") + " in the open");
            ChunkLayout first = ChunkLayout.Grow(new Vector2Int(2, 1), kit.trees.Length, kit.bushes.Length, kit.rocks.Length, kit.flowers.Length, kit.grassTiles.Length);
            ChunkLayout again = ChunkLayout.Grow(new Vector2Int(2, 1), kit.trees.Length, kit.bushes.Length, kit.rocks.Length, kit.flowers.Length, kit.grassTiles.Length);
            ChunkLayout other = ChunkLayout.Grow(new Vector2Int(-3, 2), kit.trees.Length, kit.bushes.Length, kit.rocks.Length, kit.flowers.Length, kit.grassTiles.Length);
            Check(first.trees.Count == again.trees.Count && first.trees.Count > 0 && first.trees[0].at == again.trees[0].at && first.flowers.Count == again.flowers.Count
                && (other.trees.Count != first.trees.Count || other.trees[0].at != first.trees[0].at),
                "A chunk grows the same from its seed on every visit, and differently from the next (" + first.trees.Count + " trees, " + first.rocks.Count + " rocks, " + first.flowers.Count + " wildflower patches)");

            // Round the village.
            player.TeleportTo(new Vector3(2f, .06f, -3f)); yield return null;
            int farWanted = streamer.drawWholeMap ? WorldGrid.CountX * WorldGrid.CountZ - 9 : 16;
            for (int n = 0; n < 200 && streamer.FarCount < farWanted; n++) yield return null;
            Check(streamer.NearCount == 9 && streamer.IsLoaded(Vector2Int.zero) && streamer.IsLoaded(new Vector2Int(1, 1)) && streamer.IsLoaded(new Vector2Int(-1, -1)) && !streamer.IsLoaded(new Vector2Int(2, 0)),
                "The 3 x 3 chunks round the village are loaded whole");
            Check(streamer.FarCount == farWanted && streamer.IsDrawnFar(new Vector2Int(2, 2)) && streamer.IsDrawnFar(new Vector2Int(-2, 0)) && !streamer.IsDrawnFar(new Vector2Int(1, 0))
                && (!streamer.drawWholeMap || streamer.IsDrawnFar(new Vector2Int(WorldGrid.MinX, WorldGrid.MinZ)) && streamer.IsDrawnFar(new Vector2Int(WorldGrid.MaxX, WorldGrid.MaxZ))),
                "Every other chunk " + (streamer.drawWholeMap ? "of the whole map (" + farWanted + ")" : "out to 5 x 5") + " is drawn from afar, never where a chunk is loaded");

            // Over a border, on foot.
            Transform view = Camera.main.transform;
            Vector3 ahead = Vector3.ProjectOnPlane(view.forward, Vector3.up).normalized, side = Vector3.Cross(Vector3.up, ahead);
            Vector2 east = new Vector2(Vector3.Dot(Vector3.right, side), Vector3.Dot(Vector3.right, ahead));
            float lane = float.NaN;
            for (float z = -20f; z <= 20f && float.IsNaN(lane); z += 1f)
                if (!Physics.SphereCast(new Vector3(26f, 1f, z), .55f, Vector3.right, out _, 13f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) lane = z;
            Check(!float.IsNaN(lane), "There is an open way east out of the village into chunk (1, 0) (at z " + lane + ")");
            player.TeleportTo(new Vector3(27f, .06f, lane)); yield return null;
            int loads = streamer.Loads;
            for (int n = 0; n < 400 && player.transform.position.x < 35f; n++) { player.Move(east, 1f / 60f); yield return null; }
            Vector3 p = player.transform.position;
            Check(WorldGrid.ChunkOf(p) == new Vector2Int(1, 0) && p.y > -.2f && p.y < .3f && player.Grounded,
                "Walking east over the border at x = 32 carries the wanderer seamlessly into chunk (1, 0), feet on the ground (" + p.x.ToString("F1") + ", " + p.y.ToString("F2") + ")");
            for (int n = 0; n < 10; n++) yield return null;
            Check(streamer.Centre == new Vector2Int(1, 0) && streamer.IsLoaded(new Vector2Int(2, -1)) && streamer.IsLoaded(new Vector2Int(2, 0)) && streamer.IsLoaded(new Vector2Int(2, 1)) && streamer.Loads == loads + 3,
                "The three chunks ahead load, one a frame, as they come into range");
            Check(streamer.IsLoaded(new Vector2Int(-1, 0)), "The ones left behind wait a moment, in case the wanderer steps back");
            yield return new WaitForSeconds(streamer.unloadDelay + .5f);
            Check(!streamer.IsLoaded(new Vector2Int(-1, 0)) && !streamer.IsLoaded(new Vector2Int(-1, 1)) && streamer.NearCount == 9 && streamer.IsDrawnFar(new Vector2Int(-1, 0)),
                "...then go back to the pool, drawn from afar again");

            // Far out, chunk (2, 1): a teleport loads the ground first.
            Vector2Int farChunk = new Vector2Int(2, 1);
            Vector3 farCentre = WorldGrid.Centre(farChunk);
            player.TeleportTo(farCentre + Vector3.up * .06f); yield return null;
            Check(streamer.IsLoaded(farChunk) && streamer.Centre == farChunk && streamer.NearCount == 9, "A teleport far out loads the chunks round it before the wanderer lands");
            yield return new WaitForSeconds(.3f);
            Check(player.transform.position.y > -.2f && player.Grounded, "...and the wanderer stands on its ground");

            // Farming out there: cut, till and sow, exactly as on the meadow.
            belt.SetSnapRows(false, false); belt.SetPattern(0, false);
            Vector3 square = Vector3.zero; bool found = false;
            for (int r = 0; r < 12 && !found; r++) for (int i = -r; i <= r && !found; i++) for (int j = -r; j <= r && !found; j++)
            {
                if (Mathf.Max(Mathf.Abs(i), Mathf.Abs(j)) != r) continue;
                var at = new Vector3(Mathf.Round((farCentre.x + i * 2.4f) / MeadowFarming.TileSize) * MeadowFarming.TileSize, 0f, Mathf.Round((farCentre.z + j * 2.4f) / MeadowFarming.TileSize) * MeadowFarming.TileSize);
                if (!field.Grassy(at) || BladesAt(streamer.ChunkAt(at), at, .5f) <= 0) continue;
                player.TeleportTo(at - Vector3.forward * 1.35f + Vector3.up * .06f); Physics.SyncTransforms();
                if (field.CanTill(player, at, out _, MeadowFarming.Reach, false)) { square = at; found = true; }
            }
            Check(found, "There is open grassland far from the village to farm (" + square + ")");
            WorldChunk farmed = streamer.ChunkAt(square);
            int blades = BladesAt(farmed, square, .5f);
            player.model.rotation = Quaternion.identity;
            Check(Hold(belt, ToolKind.Sickle), "The sickle goes in hand"); yield return new WaitForSeconds(.7f);
            player.model.rotation = Quaternion.identity;
            bool cut = belt.UseSelected(); yield return new WaitForSeconds(.6f);
            Check(cut && !field.Grassy(square) && blades > 0 && BladesAt(farmed, square, .5f) == 0,
                "The sickle cuts the wild grass there too: " + blades + " blades gone from the chunk's carpet");
            Check(Hold(belt, ToolKind.Hoe), "The hoe goes in hand"); yield return new WaitForSeconds(.7f);
            player.model.rotation = Quaternion.identity;
            bool tilled = belt.UseSelected(); yield return new WaitForSeconds(.3f);
            FarmPlot farPlot = field.PlotAt(square);
            Check(tilled && farPlot, "The hoe tills it into a plot (\"" + belt.Message + "\")");
            belt.GiveSeeds(CropCatalog.Default, 3);
            int pouch = Array.FindIndex(belt.items, stack => stack != null && stack.kind == ToolKind.Seeds && stack.amount > 0);
            Check(pouch >= 0 && belt.SelectSlot(pouch), "A pouch of seeds goes in hand"); yield return new WaitForSeconds(.7f);
            player.model.rotation = Quaternion.identity;
            bool sowed = belt.UseSelected(); yield return new WaitForSeconds(.3f);
            Check(sowed && farPlot && farPlot.Sown, "...and seeds are sown in it, " + Mathf.RoundToInt(Vector3.Distance(square, Vector3.zero)) + " m from the village (\"" + belt.Message + "\")");

            // Felling a chunk tree with the axe.
            PlayerBag bag = player.Bag;
            ChunkTree felled = null;
            Check(Hold(belt, ToolKind.Axe), "The axe goes in hand"); yield return new WaitForSeconds(.7f);
            foreach (Vector2Int c in new List<Vector2Int>(streamer.Loaded))
            {
                WorldChunk chunk = streamer.ChunkAt(WorldGrid.Centre(c));
                // Two chunks or more from the village, so going home lets it go.
                if (felled || !chunk || WorldGrid.Distance(c, WorldGrid.Village) < 2) continue;
                foreach (ChunkTree tree in chunk.Trees)
                {
                    if (felled || tree.IsStump) continue;
                    Vector3 stand = tree.transform.position - Vector3.forward * 1.35f;
                    bool clear = WorldGrid.Inside(stand, 2f);
                    foreach (Collider hit in Physics.OverlapSphere(stand + Vector3.up * .9f, 1.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                        if (hit.gameObject != tree.gameObject && !field.IsGround(hit) && !hit.GetComponentInParent<VillagePlayer>()) clear = false;
                    if (!clear) continue;
                    player.TeleportTo(stand + Vector3.up * .06f); player.model.rotation = Quaternion.identity; Physics.SyncTransforms();
                    yield return new WaitForSeconds(.1f);
                    int logs = bag.Count(Items.Wood);
                    player.model.rotation = Quaternion.identity;
                    if (!belt.UseSelected() || tree.Hits != ChunkTree.Blows - 1) { yield return new WaitForSeconds(.7f); continue; }
                    Check(tree.Lifted, "The first blow lifts the tree out of its chunk's flora mesh so it can shake (\"" + belt.Message + "\")");
                    for (int blow = 1; blow < ChunkTree.Blows; blow++) { yield return new WaitForSeconds(.75f); player.model.rotation = Quaternion.identity; belt.UseSelected(); }
                    yield return new WaitForSeconds(.2f);
                    Check(tree.IsStump && tree.Felling && bag.Count(Items.Wood) == logs && tree.Pieces >= 2 && tree.Pieces <= 3 && streamer.ChangedOn(tree.Id) == WorldStreamer.Today,
                        "Three blows fell a wild tree: it topples, to break into " + tree.Pieces + " logs, and the chunk notes the day (" + tree.Id + ")");
                    felled = tree;
                }
            }
            Check(felled, "A wild tree could be reached and felled");
            if (!felled) yield break;
            string treeId = felled.Id;
            Vector2Int treeChunk = WorldGrid.ChunkOf(felled.transform.position);
            yield return new WaitForSeconds(ChunkTree.FallTime + .5f);
            Check(felled.FallAngle > 60f, "It falls over, away from the woodcutter (" + felled.FallAngle.ToString("F0") + "\u00b0)");
            yield return new WaitForSeconds(ChoppableTree.SplitDelay + 1.2f);
            Check(!felled.Lifted && felled.IsStump && felled.GetComponent<Collider>().enabled, "Then it breaks up, leaving a stump in the flora mesh with a small collider");
            List<GroundItem> wildLogs = Pieces("log", felled.transform.position, 6f);
            Check(wildLogs.Count == felled.Pieces, "...and " + wildLogs.Count + " logs lying where it fell");
            int woodBefore = bag.Count(Items.Wood);
            IEnumerator gatherWild = WalkOver(wildLogs);
            while (gatherWild.MoveNext()) yield return gatherWild.Current;
            Check(bag.Count(Items.Wood) == woodBefore + felled.Pieces, "...gathered by walking over them: +" + felled.Pieces + " wood");

            // Breaking a chunk rock with the pickaxe.
            BreakableRock broken = null;
            Check(Hold(belt, ToolKind.Pickaxe), "The pickaxe goes in hand"); yield return new WaitForSeconds(.7f);
            foreach (Vector2Int c in new List<Vector2Int>(streamer.Loaded))
            {
                WorldChunk chunk = streamer.ChunkAt(WorldGrid.Centre(c));
                if (broken || !chunk || WorldGrid.Distance(c, WorldGrid.Village) < 2) continue;
                foreach (BreakableRock rock in chunk.Rocks)
                {
                    if (broken || rock.Broken) continue;
                    Vector3 stand = rock.transform.position - Vector3.forward * 1.5f;
                    bool clear = WorldGrid.Inside(stand, 2f);
                    foreach (Collider hit in Physics.OverlapSphere(stand + Vector3.up * .9f, .6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                        if (!hit.transform.IsChildOf(rock.transform) && !field.IsGround(hit) && !hit.GetComponentInParent<VillagePlayer>()) clear = false;
                    if (!clear) continue;
                    player.TeleportTo(stand + Vector3.up * .06f); player.model.rotation = Quaternion.identity; Physics.SyncTransforms();
                    yield return new WaitForSeconds(.1f);
                    int stone = bag.Count(Items.Stone);
                    for (int blow = 0; blow < rock.hits; blow++) { player.model.rotation = Quaternion.identity; belt.UseSelected(); yield return new WaitForSeconds(.75f); }
                    if (!rock.Broken) continue;
                    List<GroundItem> wildLumps = Pieces("rubble", rock.transform.position, 2f);
                    Check(bag.Count(Items.Stone) == stone && wildLumps.Count == rock.Pieces && rock.Pieces >= 3, "Three blows of the pickaxe break a wild rock into " + rock.Pieces + " lumps of stone");
                    IEnumerator gatherWildLumps = WalkOver(wildLumps);
                    while (gatherWildLumps.MoveNext()) yield return gatherWildLumps.Current;
                    Check(bag.Count(Items.Stone) == stone + rock.Pieces, "...gathered by walking over them: +" + rock.Pieces + " stone");
                    broken = rock;
                }
            }
            Check(broken, "A wild rock could be reached and broken");
            if (!broken) yield break;
            string rockId = broken.GetComponent<ChunkResource>().Id;
            Vector2Int rockChunk = WorldGrid.ChunkOf(broken.transform.position);

            // Building and settling out there.
            BlockType flag = world.catalog.Find("homestead_flag");
            bool hadHome = world.HasHome; Vector3Int villageHome = world.HomeCell;
            Vector3Int homeCell = default; bool room = false;
            for (int x = -2; x <= 6 && !room; x++) for (int z = 2; z <= 8 && !room; z++)
            {
                var cell = new Vector3Int(Mathf.FloorToInt(square.x) + x, 0, Mathf.FloorToInt(square.z) + z);
                if (world.Blocked(cell, flag, null) == null) { homeCell = cell; room = true; }
            }
            Check(room && world.Place(homeCell, flag, 0) && world.SetHome(homeCell), "A homestead flag is built and claimed out in chunk " + WorldGrid.ChunkOf(world.Base(homeCell)) + ", far from the village");
            Check(world.Blocked(new Vector3Int(Mathf.CeilToInt(WorldGrid.HighX) + 2, 0, 0), flag, null) == Lang.T("build.off_meadow"), "Nothing can be built past the edge of the world");

            // Away, then back: the chunk goes, and comes back as it was left.
            player.TeleportTo(new Vector3(2f, .06f, -3f)); yield return null;
            Check(!streamer.IsLoaded(farChunk) && !streamer.IsLoaded(rockChunk) && !streamer.IsLoaded(treeChunk), "Back in the village, the far chunks are let go");
            player.ReturnHome(); yield return null;
            Check(Vector3.Distance(player.transform.position, world.HomeSpawn) < .25f && streamer.IsLoaded(WorldGrid.ChunkOf(world.HomeSpawn)),
                "Return Home takes the wanderer to the flag in the far chunk, loading it first");
            yield return new WaitForSeconds(.3f);
            Check(player.transform.position.y > -.2f && player.Grounded, "...where they land on its ground");
            ChunkTree stump = null; BreakableRock gone = null;
            foreach (Vector2Int c in streamer.Loaded)
            {
                WorldChunk chunk = streamer.ChunkAt(WorldGrid.Centre(c));
                foreach (ChunkTree tree in chunk.Trees) if (tree.Id == treeId) stump = tree;
                foreach (BreakableRock rock in chunk.Rocks) if (rock.GetComponent<ChunkResource>().Id == rockId) gone = rock;
            }
            Check(stump && stump.IsStump && stump != null && gone && gone.Broken && streamer.ChangedOn(rockId) >= 0,
                "Reloaded, the chunk grows as it was left: the felled tree a stump, the broken rock gone");
            WorldChunk farmedAgain = streamer.ChunkAt(square);
            Check(farmedAgain && BladesAt(farmedAgain, square, .5f) == 0 && field.PlotAt(square) && field.PlotAt(square).Sown && world.Has(homeCell),
                "...and the grass cut there stays cut, the plot and its seeds and the flag stand where they were");

            // Things grow back: a stump in three days, a rock in two.
            VillageClock clock = VillageClock.Active;
            int day = clock.Day; Season season = clock.Season; int year = clock.Year; float time = clock.TimeOfDay;
            clock.Set(day, season, year, time);
            int felledOn = streamer.ChangedOn(treeId);
            clock.Set(1, Season.Spring, year + 1, 9 * 60f);
            yield return new WaitForSeconds(.7f);
            Check(felledOn >= 0 && !stump.IsStump && streamer.ChangedOn(treeId) < 0 && !gone.Broken && streamer.ChangedOn(rockId) < 0,
                "Days later the stump has grown back into a tree and the rock has pushed up again; the chunk forgets both");
            clock.Set(day, season, year, time);

            // The edge of the world.
            player.TeleportTo(new Vector3(WorldGrid.HighX - 8f, .06f, 0f)); yield return null;
            Vector3 edge = Vector3.zero; bool open = false;
            for (float z = -90f; z <= 90f && !open; z += 2f)
            {
                var at = new Vector3(WorldGrid.HighX - .8f, .06f, z);
                if (!Physics.CheckCapsule(at + Vector3.up * .5f, at + Vector3.up * 1.4f, .45f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) { edge = at; open = true; }
            }
            Check(open, "There is a spot by the world's edge to stand on");
            player.TeleportTo(edge); Physics.SyncTransforms(); yield return null;
            player.GetComponent<CharacterController>().Move(Vector3.right * 4f);
            Check(player.transform.position.x < WorldGrid.HighX, "The edge of the world stops the wanderer (" + player.transform.position.x.ToString("F1") + " of " + WorldGrid.HighX + ")");

            // Back to the village's own flag, for the checks that follow.
            if (hadHome) world.SetHome(villageHome);
            player.TeleportTo(new Vector3(2f, .06f, -3f)); yield return null;
            belt.Select(ToolKind.Hoe); yield return new WaitForSeconds(.5f);
        }
        // How many grass triangles of a chunk's carpet stand on a square.
        static int BladesAt(WorldChunk chunk, Vector3 at, float half)
        {
            if (!chunk) return -1;
            Mesh mesh = chunk.Grass.sharedMesh; Vector3[] points = mesh.vertices; int[] corners = mesh.triangles; Vector3 origin = chunk.Grass.transform.position;
            int count = 0;
            for (int i = 0; i < corners.Length; i += 3)
            {
                Vector3 point = points[corners[i]] + origin;
                if (Mathf.Abs(point.x - at.x) < half && Mathf.Abs(point.z - at.z) < half) count++;
            }
            return count;
        }
        // Saving and loading. Loading reloads the village, so this runs last, on a runner that outlives the reload.
        IEnumerator SaveChecks(VillagePlayer player, PlayerToolbelt belt)
        {
            VillageClock clock = VillageClock.Active;
            clock.Set(12, Season.Summer, 2, 15 * 60f + 30f);
            player.Bag.Add(Items.Crop("carrot", 5), 3);
            belt.Can.amount = 7;
            // Out in the world: a tree felled and a rock broken today, kept by id alone.
            string farTree = null, farRock = null, farBerry = null; int today = clock.DayNumber;
            Vector3 farCentre = WorldGrid.Centre(new Vector2Int(2, 1)) + Vector3.up * .06f;
            if (WorldStreamer.Active)
            {
                player.TeleportTo(farCentre); yield return null;
                foreach (Vector2Int c in WorldStreamer.Active.Loaded)
                {
                    WorldChunk chunk = WorldStreamer.Active.ChunkAt(WorldGrid.Centre(c));
                    if (!chunk || c == WorldGrid.Village) continue;
                    foreach (ChunkTree tree in chunk.Trees) if (farTree == null && !tree.IsStump) { for (int hit = 0; hit < 3; hit++) tree.Chop(player.Bag); if (tree.IsStump) farTree = tree.Id; }
                    foreach (BreakableRock rock in chunk.Rocks) if (farRock == null && !rock.Broken) { rock.Break(today); farRock = rock.GetComponent<ChunkResource>().Id; }
                    foreach (BerryBush bush in chunk.BerryBushes) if (farBerry == null && bush.Ripe && bush.Pick(player) > 0) farBerry = bush.Id;
                }
            }
            PlayerVitals vitals = player.GetComponent<PlayerVitals>();
            if (vitals) vitals.Set(81f, 57f, 43f, 66f);
            Vector3 spot = new Vector3(2f, .06f, -3f); Teleport(spot); yield return null;
            FurnitureWorld furnitureWorld = FurnitureWorld.Ensure();
            furnitureWorld.Restore(null);
            FurnitureInstance savedChest = furnitureWorld.Place("small_chest", FurnitureWorld.Snap(spot + Vector3.right * 4f), 2);
            Check(savedChest, "A Small Chest can be placed at a settlement before saving");
            FarmPlot sown = null;
            foreach (FarmPlot candidate in belt.field.plots) if (candidate.gameObject.activeSelf && candidate.Sown) { sown = candidate; break; }
            string crop = sown ? sown.CropId : ""; float growth = sown ? sown.Growth : 0f; Vector3 at = sown ? sown.transform.position : Vector3.zero;
            int used = belt.field.Used, bagTotal = player.Bag.Total, stumps = 0, carrots = player.Bag.Count(Items.Crop("carrot", 5));
            int built = BuildWorld.Active ? BuildWorld.Active.Count : 0;
            int seenBefore = Wildlife.Active ? Wildlife.Active.Seen.Count : 0, dugBefore = belt.Dug.Count;
            int coins = player.GetComponent<PlayerWallet>() ? player.GetComponent<PlayerWallet>().Coins : -1;
            MarketOrders market = MarketOrders.Active;
            int completedOrders = market ? market.Completed : -1;
            bool hasHome = BuildWorld.Active && BuildWorld.Active.HasHome;
            Vector3Int homeCell = BuildWorld.Active ? BuildWorld.Active.HomeCell : default;
            BreakableRock brokenRock = null;
            foreach (BreakableRock candidate in Object.FindObjectsByType<BreakableRock>()) if (!candidate.GetComponent<ChunkResource>()) { brokenRock = candidate; break; }
            if (brokenRock) brokenRock.Break(clock.DayNumber);
            foreach (ChoppableTree tree in Object.FindObjectsByType<ChoppableTree>()) if (tree.IsStump) stumps++;
            Check(sown && SaveGame.Save(1) && SaveGame.Has(1), "Saving writes slot 1");
            SaveData data = SaveGame.Read(1);
            Check(data.version == SaveGame.Version && data.day == 12 && data.season == (int)Season.Summer && data.year == 2 && data.plots.Count == used && data.bag.Contains(Items.Crop("carrot", 5)) && data.stumps.Count == stumps && data.coins == coins && data.marketCompleted == completedOrders && data.hasHome == hasHome && data.homeCell.x == homeCell.x && data.homeCell.z == homeCell.z && data.furnishings.Count == 1 && data.furnishings[0].id == "small_chest",
                "The save holds the date, " + used + " plots, the bag, furniture, " + stumps + " stumps, coins, orders and the claimed home");
            Check(SaveGame.Summary(1).Contains("Summer 12"), "Settings can say what is in a slot (\"" + SaveGame.Summary(1) + "\")");
            DontDestroyOnLoad(gameObject);
            SaveGame.Load(1);
            yield return null; yield return null; yield return null;
            yield return new WaitForSeconds(.5f);
            var loaded = Object.FindAnyObjectByType<VillagePlayer>();
            var loadedBelt = loaded ? loaded.GetComponent<PlayerToolbelt>() : null;
            clock = VillageClock.Active;
            this.player = loaded;
            Check(loaded && loaded != player && clock && clock.Day == 12 && clock.Season == Season.Summer && clock.Year == 2 && Mathf.Abs(clock.TimeOfDay - (15 * 60 + 30)) < 5f,
                "Loading reloads the village and puts the clock back: summer 12, year 2, " + (clock ? clock.Clock : "?"));
            Check(Vector3.Distance(loaded.transform.position, spot) < .25f && loaded.Bag.Count(Items.Crop("carrot", 5)) == carrots && loaded.Bag.Total == bagTotal && loadedBelt.Can != null && loadedBelt.Can.amount == 7,
                "The wanderer is back where they stood, with the same bag, and the can 7/20 full (moved " + Vector3.Distance(loaded.transform.position, spot).ToString("F2")
                + " m, carrots " + loaded.Bag.Count(Items.Crop("carrot", 5)) + ", bag " + loaded.Bag.Total + "/" + bagTotal + " of " + loaded.Bag.capacity + ", can " + (loadedBelt.Can != null ? loadedBelt.Can.amount.ToString() : "none") + ")");
            FarmPlot again = loadedBelt.field.PlotAt(at);
            Check(loadedBelt.field.Used == used && again && again.Sown && again.CropId == crop && Mathf.Abs(again.Growth - growth) < .02f && !loadedBelt.field.Grassy(at),
                "Every plot is back where it was, its crop part-grown as it was, the grass gone round it");
            int stumpsAfter = 0;
            foreach (ChoppableTree tree in Object.FindObjectsByType<ChoppableTree>()) if (tree.IsStump) stumpsAfter++;
            Check(stumpsAfter == stumps, "Felled trees are still stumps (" + stumpsAfter + ")");
            int builtAfter = BuildWorld.Active ? BuildWorld.Active.Count : -1, brokenAfter = 0;
            foreach (BreakableRock rock in Object.FindObjectsByType<BreakableRock>()) if (rock.Broken && !rock.GetComponent<ChunkResource>()) brokenAfter++;
            Check(built > 0 && builtAfter == built && brokenAfter == 1, "What was built is standing again (" + builtAfter + " pieces), and the broken rock is still gone");
            Check(seenBefore > 0 && Wildlife.Active && Wildlife.Active.Seen.Count >= seenBefore && loadedBelt.Dug.Count == dugBefore,
                "The creatures seen (" + seenBefore + ") and the squares dug today (" + dugBefore + ") are remembered"); 
            PlayerWallet loadedWallet = loaded ? loaded.GetComponent<PlayerWallet>() : null;
            MarketOrders loadedMarket = MarketOrders.Active;
            Check(loadedWallet && loadedWallet.Coins == coins && loadedMarket && loadedMarket.Completed == completedOrders && BuildWorld.Active && BuildWorld.Active.HasHome == hasHome && BuildWorld.Active.HomeCell == homeCell,
                "Coins, delivery progress and the claimed settlement return with the loaded world");
            FurnitureWorld loadedFurniture = FurnitureWorld.Active;
            Check(loadedFurniture && loadedFurniture.Placed.Count == 1 && loadedFurniture.Placed[0].id == "small_chest" && loadedFurniture.Placed[0].turn == 2,
                "The placed Small Chest returns with the loaded settlement");
            WorldStreamer streamer = WorldStreamer.Active;
            Check(streamer && farTree != null && farRock != null && data.worldIds.Contains(farTree) && data.worldIds.Contains(farRock) && data.worldLayout == WorldStreamer.LayoutVersion
                && streamer.ChangedOn(farTree) == today && streamer.ChangedOn(farRock) == today,
                "The save keeps only what was changed out in the world, by id (" + data.worldIds.Count + " changes: " + farTree + ", " + farRock + "), and loading puts them back");
            loaded.TeleportTo(farCentre); yield return null;
            bool stump = false, gone = false;
            foreach (Vector2Int c in streamer.Loaded)
            {
                WorldChunk chunk = streamer.ChunkAt(WorldGrid.Centre(c));
                foreach (ChunkTree tree in chunk.Trees) if (tree.Id == farTree) stump = tree.IsStump;
                foreach (BreakableRock rock in chunk.Rocks) if (rock.GetComponent<ChunkResource>().Id == farRock) gone = rock.Broken;
            }
            Check(stump && gone, "Out there the felled tree is a stump and the broken rock is gone, grown from the chunk's seed with the saved changes over it");
            bool bare = false;
            foreach (BerryBush bush in streamer.BerryBushes) if (bush.Id == farBerry) bare = bush.Picked && !bush.Ripe;
            Check(farBerry != null && data.worldIds.Contains(farBerry) && streamer.ChangedOn(farBerry) == today && bare, "The berry bush picked before saving is still bare (" + farBerry + ")");
            PlayerVitals loadedVitals = loaded.GetComponent<PlayerVitals>();
            Check(loadedVitals && Mathf.Approximately(loadedVitals.Health, 81f) && Mathf.Approximately(loadedVitals.Food, 57f) && Mathf.Approximately(loadedVitals.Water, 43f) && Mathf.Approximately(loadedVitals.Rest, 66f),
                "Health, food, water and rest come back as they were saved (" + (loadedVitals ? loadedVitals.Health + "/" + loadedVitals.Food + "/" + loadedVitals.Water + "/" + loadedVitals.Rest : "none") + ")");
            loaded.TeleportTo(spot); yield return null;

            // A save from before the streamed world (version 2, with no world changes in it) still loads.
            // Furniture now holds nested contents, so it is emptied before the fields a version 2 file never had are cut out.
            SaveData v2 = SaveGame.Read(1);
            v2.furnishings.Clear(); v2.worldIds.Clear(); v2.worldDays.Clear(); v2.buffs = null;
            string old = JsonUtility.ToJson(v2, true);
            old = System.Text.RegularExpressions.Regex.Replace(old, @",\s*""world(Ids|Days)"":\s*\[[^\]]*\]", "");
            old = System.Text.RegularExpressions.Regex.Replace(old, @",\s*""worldLayout"":\s*\d+", "");
            old = System.Text.RegularExpressions.Regex.Replace(old, @",\s*""furnishings"":\s*\[[^\]]*\]", "");
            old = old.Replace("\"version\": " + SaveGame.Version, "\"version\": 2");
            File.WriteAllText(Path.Combine(SaveGame.TestFolder, "slot2.json"), old);
            Check(!old.Contains("world") && old.Contains("\"version\": 2") && SaveGame.Read(2) != null && SaveGame.Read(2).worldIds.Count == 0, "A version 2 save, with no world changes in it, reads");
            SaveGame.Load(2);
            yield return null; yield return null; yield return null;
            yield return new WaitForSeconds(.5f);
            var older = Object.FindAnyObjectByType<VillagePlayer>();
            this.player = older;
            PlayerVitals olderVitals = older ? older.GetComponent<PlayerVitals>() : null;
            Check(older && older != loaded && VillageClock.Active && VillageClock.Active.Day == 12 && Vector3.Distance(older.transform.position, spot) < .25f
                && WorldStreamer.Active && WorldStreamer.Active.Changes.Count == 0 && WorldStreamer.Active.NearCount == 9 && olderVitals && olderVitals.Health == PlayerVitals.Max && olderVitals.Water == PlayerVitals.Max,
                "…and loads: the village as it was saved, the world grown fresh round it with nothing changed, and the wanderer's bars full");
            SaveGame.TestFolder = null;
        }
    }
}
