using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CozyQuest.Editor
{
    // The imported CC0 characters (VillageBuilder.Characters): the wanderer shows as the KayKit adventurer and really
    // walks, runs and swings its tools (clip, pace and a tool in its own hand, frame by frame in real play); three
    // villagers from one model differ in colour and what they hold, and live their day; the animals and monsters move.
    public sealed partial class VillageCheckRunner
    {
        // Close-ups for review, rendered in real play: Library/CozyQuestPoses/Puppet-*.png.
        static void Snap(Transform subject, float height, Vector3 offset, string name)
        {
            System.IO.Directory.CreateDirectory("Library/CozyQuestPoses");
            VillagePoseReviewRunner.Shoot(subject.position + Vector3.up * height, subject.TransformDirection(offset), "Library/CozyQuestPoses/Puppet-" + name + ".png");
        }
        IEnumerator CharacterChecks(VillagePlayer player, PlayerToolbelt belt)
        {
            var animated = player.GetComponent<AnimatedWanderer>();
            Check(animated && animated.Showing && animated.animator && animated.animator.runtimeAnimatorController && animated.rightHand,
                "The wanderer is shown as the imported KayKit adventurer, run by its own Animator");
            if (!animated || !animated.Showing) yield break;
            bool handMadeHidden = true, puppetShown = animated.puppetRenderers.Length >= 6;
            foreach (Renderer r in animated.handBuilt) if (r && r.enabled) handMadeHidden = false;
            foreach (Renderer r in animated.puppetRenderers) if (!r || !r.enabled) puppetShown = false;
            Check(handMadeHidden && puppetShown && animated.puppetRenderers[0].gameObject.layer == CharacterWindow.PortraitLayer,
                "Only the adventurer is drawn (" + animated.puppetRenderers.Length + " parts), on the layer the wardrobe portrait sees");

            Animator animator = animated.animator;
            Transform foot = null, otherFoot = null;
            foreach (Transform t in animated.puppet.GetComponentsInChildren<Transform>()) { if (t.name == "foot.l") foot = t; if (t.name == "foot.r") otherFoot = t; }
            Vector3 forward = Vector3.ProjectOnPlane(player.view.forward, Vector3.up).normalized, right = Vector3.Cross(Vector3.up, forward);
            Vector2 Toward(Vector3 world) => new Vector2(Vector3.Dot(world, right), Vector3.Dot(world, forward));
            player.enabled = false;
            // Walking and running, in real frames: the Animator's pace follows the wanderer and the feet really stride.
            IEnumerator Stride(bool running, System.Action<float, float> done)
            {
                Teleport(new Vector3(3f, .06f, -16f)); yield return null;
                float pace = 0f, spread = 0f, least = 9f, most = -9f;
                for (float t = 0f; t < 1.2f; t += Time.deltaTime)
                {
                    player.Move(Toward(Vector3.right), Time.deltaTime, running);
                    yield return null;
                    if (t < .5f) continue;
                    if (t > .8f && t - Time.deltaTime <= .8f) Snap(player.model, .8f, new Vector3(2.6f, 1f, 1.6f), running ? "run" : "walk");
                    pace = Mathf.Max(pace, animator.GetFloat(AnimatedWanderer.SpeedId));
                    float apart = Vector3.Dot(foot.position - otherFoot.position, player.model.forward);
                    least = Mathf.Min(least, apart); most = Mathf.Max(most, apart);
                }
                spread = most - least;
                done(pace, spread);
            }
            float walkPace = 0f, walkStride = 0f, runPace = 0f, runStride = 0f;
            yield return Stride(false, (p, s) => { walkPace = p; walkStride = s; });
            Check(walkPace > 3.5f && walkPace < 6f && walkStride > .15f && animator.GetCurrentAnimatorStateInfo(0).IsName("Move"),
                "Walking plays the adventurer's walk at the wanderer's pace (" + walkPace.ToString("F1") + " m/s, feet " + walkStride.ToString("F2") + " m apart and back)");
            yield return Stride(true, (p, s) => { runPace = p; runStride = s; });
            Check(runPace > 6.5f && runStride > walkStride * .9f, "Running plays the run (" + runPace.ToString("F1") + " m/s, feet " + runStride.ToString("F2") + " m apart and back)");
            // Open ground for the tools, where a close-up sees the whole swing.
            Teleport(new Vector3(2.6f, .06f, -12.4f)); player.model.rotation = Quaternion.LookRotation(Vector3.back);
            for (int n = 0; n < 40; n++) { player.Move(Vector2.zero, Time.deltaTime); yield return null; }

            // Each tool: its own clip, the tool in the adventurer's hand all the way through, and the hand really swinging.
            var clips = new Dictionary<ToolKind, string> { [ToolKind.Hoe] = "Dig", [ToolKind.Axe] = "Chop", [ToolKind.Sickle] = "Swipe", [ToolKind.WateringCan] = "Use", [ToolKind.Shovel] = "Dig" };
            foreach (var entry in clips)
            {
                if (!belt.Select(entry.Key)) { belt.Receive(new ToolStack { kind = entry.Key }); belt.Select(entry.Key); }
                for (float t = 0f; t < 1f; t += Time.deltaTime) { player.Move(Vector2.zero, Time.deltaTime); yield return null; }
                player.PlayToolAction(entry.Key);
                bool played = false; int snapped = 0; float drift = 0f, reach = 0f; string seen = "";
                Vector3 start = animated.rightHand.position - player.transform.position;
                for (float t = 0f; t < VillageWalkAnimation.Duration(entry.Key); t += Time.deltaTime)
                {
                    player.Move(Vector2.zero, Time.deltaTime);
                    yield return null;
                    played |= animator.GetCurrentAnimatorStateInfo(0).IsName(entry.Value) || animator.GetNextAnimatorStateInfo(0).IsName(entry.Value);
                    foreach (string state in new[]{ "Move", "Dig", "Chop", "Swipe", "Hammer", "Use", "Cast", "PickUp", "Airborne", "Seated", "Fishing" })
                        if (animator.GetCurrentAnimatorStateInfo(0).IsName(state) && !seen.Contains(state)) seen += state + " ";
                    if (belt.tool && belt.tool.gameObject.activeInHierarchy)
                        drift = Mathf.Max(drift, Vector3.Distance(belt.tool.TransformPoint(VillageWalkAnimation.ToolGripPoint), animated.rightHand.position));
                    reach = Mathf.Max(reach, Vector3.Distance(animated.rightHand.position - player.transform.position, start));
                    float along = t / VillageWalkAnimation.Duration(entry.Key);
                    if (snapped < 2 && along > (snapped == 0 ? .3f : .6f)) Snap(player.model, .8f, new Vector3(3.2f, 1.1f, 1.4f), entry.Key + "-" + (++snapped));
                }
                Check(played && drift < .03f && reach > (entry.Key == ToolKind.WateringCan ? .12f : .25f) && animated.LastAct == AnimatedWanderer.ActionFor(entry.Key),
                    "The " + entry.Key + " plays the adventurer's " + entry.Value + " clip with the tool in its hand (states " + seen.Trim() + "; grip " + drift.ToString("F3") + " m off, hand moved " + reach.ToString("F2") + " m)");
                for (int n = 0; n < 30; n++) { player.Move(Vector2.zero, Time.deltaTime); yield return null; }
            }
            // Tools not in hand ride on the adventurer, not where the hand-made body would be.
            belt.Select(ToolKind.Sickle);
            for (float t = 0f; t < 1f; t += Time.deltaTime) { player.Move(Vector2.zero, Time.deltaTime); yield return null; }
            Check(belt.hoeHolster.activeSelf && Vector3.Distance(belt.hoeHolster.transform.position, animated.chest.TransformPoint(animated.backAt)) < .01f,
                "The hoe rides across the adventurer's back while another tool is in hand");
            // Carried, the hoe is held head up at the side, not pointing down or out like a sword; mid-dig it follows the hand.
            belt.Select(ToolKind.Hoe);
            for (float t = 0f; t < 1f; t += Time.deltaTime) { player.Move(Vector2.zero, Time.deltaTime); yield return null; }
            float headUp = Vector3.Dot(belt.tool.up, Vector3.up);
            player.PlayToolAction(ToolKind.Hoe);
            float followed = 0f;
            for (float t = 0f; t < VillageWalkAnimation.ToolTime; t += Time.deltaTime) { player.Move(Vector2.zero, Time.deltaTime); yield return null; followed = Mathf.Max(followed, animated.SwingHold); }
            Snap(player.model, .9f, new Vector3(2.4f, .9f, 2.2f), "hoe-carried");
            Check(headUp > .5f && followed > .9f, "The hoe is carried head up (" + headUp.ToString("F2") + ") and follows the adventurer's hand through the dig (" + followed.ToString("F2") + ")");
            for (float t = 0f; t < .8f; t += Time.deltaTime) { player.Move(Vector2.zero, Time.deltaTime); yield return null; }
            player.enabled = true;

            // The wardrobe dresses the adventurer: colours repaint it, a hood or a knight's mail swap its parts, and hats,
            // glasses and bags made for the hand-made wanderer are worn on it.
            var wardrobe = player.GetComponent<Wardrobe>();
            string[] was = { wardrobe.hat, wardrobe.eyes, wardrobe.mouth, wardrobe.mask, wardrobe.shirt, wardrobe.pants, wardrobe.shoes, wardrobe.gloves, wardrobe.bag };
            GameObject Part(string name) { foreach (AnimatedWanderer.Part p in animated.parts) if (p.name == name) return p.go; return null; }
            Vector4 Swatch(string part, int cell)
            {
                var block = new MaterialPropertyBlock();
                Part(part).GetComponent<Renderer>().GetPropertyBlock(block);
                Vector4[] paint = block.GetVectorArray("_Swatch");
                return paint != null && paint.Length > cell ? paint[cell] : Vector4.zero;
            }
            // Put on directly (wearing a hat that is already on would take it off).
            void Outfit(string hat, string eyes, string shirt, string pants, string bag)
            {
                wardrobe.hat = hat; wardrobe.eyes = eyes; wardrobe.mouth = wardrobe.mask = ""; wardrobe.shirt = shirt; wardrobe.pants = pants; wardrobe.bag = bag;
                wardrobe.Apply();
            }
            Outfit("straw-hat", "round-glasses", "flannel", "denim", "satchel");
            yield return null;
            Color red = wardrobe.Item("flannel").puppetColours[0].linear, blue = wardrobe.Item("denim").puppetColours[0].linear;
            Vector4 tunic = Swatch("Rogue_Body", 8), legs = Swatch("Rogue_LegLeft", 15);
            bool painted = tunic.w > .5f && Mathf.Abs(tunic.x - red.r) < .01f && legs.w > .5f && Mathf.Abs(legs.z - blue.b) < .01f;
            bool hatOn = animated.hatWear.gameObject.activeSelf && animated.hatWear.sharedMesh == wardrobe.Item("straw-hat").head && Part("Rogue_Head").activeSelf
                && animated.eyesWear.gameObject.activeSelf;
            Snap(player.model, 1.1f, new Vector3(0f, .4f, 3f), "dressed-flannel");
            Outfit("hood", "", "knight-mail", "denim", "rucksack");
            yield return null;
            bool swapped = Part("Rogue_Head_Hooded").activeSelf && !Part("Rogue_Head").activeSelf && !animated.hatWear.gameObject.activeSelf
                && Part("Knight_Body").activeSelf && Part("Knight_Cape").activeSelf && !Part("Rogue_Body").activeSelf
                && animated.bagWear.gameObject.activeSelf && animated.bagWear.sharedMesh == wardrobe.Item("rucksack").bag;
            Snap(player.model, 1.1f, new Vector3(0f, .4f, 3f), "dressed-knight");
            Snap(player.model, 1.1f, new Vector3(1.2f, .6f, -3f), "dressed-knight-back");
            Outfit("wizard-hat", "", "mage-robe", "olive", "rucksack");
            yield return null;
            Snap(player.model, 1.1f, new Vector3(0f, .4f, 3f), "dressed-mage");
            bool mage = Part("Mage_Hat").activeSelf && Part("Mage_Body").activeSelf && Part("Rogue_Head").activeSelf && !Part("Knight_Body").activeSelf;
            wardrobe.hat = was[0]; wardrobe.eyes = was[1]; wardrobe.mouth = was[2]; wardrobe.mask = was[3]; wardrobe.shirt = was[4];
            wardrobe.pants = was[5]; wardrobe.shoes = was[6]; wardrobe.gloves = was[7]; wardrobe.bag = was[8]; wardrobe.Apply();
            Check(painted && hatOn && swapped && mage,
                "The wardrobe dresses the adventurer: a red flannel and blue trousers repaint it, a straw hat and glasses sit on its head, "
                + "a hood, a knight's mail and cape, a rucksack, a wizard's hat and robe swap its parts (" + painted + ", " + hatOn + ", " + swapped + ", " + mage + ")");

            // Three villagers from one model: other colours, other things in hand, and a day of their own.
            var villagers = Object.FindObjectsByType<VillageNpc>(FindObjectsSortMode.None);
            var bodies = new HashSet<Mesh>(); var dresses = new HashSet<Texture>(); var held = new HashSet<string>();
            foreach (VillageNpc npc in villagers)
            {
                foreach (SkinnedMeshRenderer r in npc.GetComponentsInChildren<SkinnedMeshRenderer>()) if (r.name.EndsWith("_Body")) { bodies.Add(r.sharedMesh); dresses.Add(r.sharedMaterial.GetTexture("_BaseMap")); }
                foreach (Transform t in npc.GetComponentsInChildren<Transform>()) if (t.name.StartsWith("Held ")) held.Add(t.name);
            }
            Check(villagers.Length >= 3 && bodies.Count == 1 && dresses.Count >= 3 && held.Count >= 3,
                villagers.Length + " villagers from one model, in " + dresses.Count + " colourings, holding " + string.Join(", ", held));
            VillageNpc walker = System.Array.Find(villagers, v => v.mode == VillageNpc.Mode.Stroll), sitter = System.Array.Find(villagers, v => v.mode == VillageNpc.Mode.Sit);
            float walkedBefore = walker ? walker.Walked : 0f;
            yield return new WaitForSeconds(6f);
            foreach (VillageNpc npc in villagers) Snap(npc.transform, .8f, new Vector3(1.2f, 1f, 3f), npc.name.Replace(' ', '-'));
            Check(walker && walker.Walked - walkedBefore > 1f && sitter && sitter.animator.GetCurrentAnimatorStateInfo(0).IsName("Seated"),
                "A villager strolls their round (" + (walker ? walker.Walked - walkedBefore : 0f).ToString("F1") + " m in 6 s) and another sits reading on the grass");
            // Animals and monsters from the packs, moving about.
            var creatures = Object.FindObjectsByType<AmbientCreature>(FindObjectsSortMode.None);
            int animatedCreatures = 0; float travelled = 0f;
            foreach (AmbientCreature c in creatures) { if (c.animator && c.animator.runtimeAnimatorController) animatedCreatures++; travelled += c.Travelled; }
            foreach (AmbientCreature c in creatures) Snap(c.transform, c.flies ? 0f : .3f, c.flies ? new Vector3(0f, -2f, 6f) : new Vector3(1.4f, 1f, 2.2f), "creature-" + c.name);
            Check(creatures.Length >= 5 && animatedCreatures == creatures.Length && travelled > 3f,
                creatures.Length + " imported animals and monsters are about, animated (" + travelled.ToString("F1") + " m between them so far)");
            player.ReturnHome();
        }
    }
}
