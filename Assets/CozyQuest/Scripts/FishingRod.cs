using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CozyQuest
{
    /// <summary>Fishing. Facing water with the rod, {Tool} casts: a bait goes on the hook, the rod swings over and the
    /// float lands out on the water. What bites depends on the bait (each draws its own families of fish), the time of
    /// day and the season; if nothing takes that bait now, nothing bites. When the float dips, {Tool} strikes, and the
    /// fish is reeled in by holding {Tool}. {Pattern} chooses the bait. A catch is 1 to 5 stars: its size, and a star
    /// more for a perfect fight.</summary>
    [RequireComponent(typeof(PlayerToolbelt))]
    public sealed class FishingRod : MonoBehaviour
    {
        public enum State { Idle, Casting, Waiting, Biting, Reeling }
        public Transform bobber;
        public LineRenderer line;
        public ReelPanel panel;
        public ParticleSystem splash;
        [Tooltip("The bait on the hook: a BaitType id.")] public string bait = "worm";
        public const float BiteWindow = 1.1f;
        public State Now { get; private set; }
        public ReelGame Game { get; private set; }
        public FishType Hooked { get; private set; }
        /// <summary>The last fish landed, for the checks: its key in the bag.</summary>
        public string Landed { get; private set; }
        /// <summary>For the checks: pull the line in with this instead of the key.</summary>
        public System.Func<ReelGame, bool> Hand;
        /// <summary>For the checks: how long until a bite, instead of a few seconds.</summary>
        public float? QuickBite;
        VillagePlayer player;
        PlayerToolbelt belt;
        InputAction pull;
        Vector3 cast;
        bool struck;
        float biteClock;

        void Awake()
        {
            player = GetComponent<VillagePlayer>(); belt = GetComponent<PlayerToolbelt>();
            pull = VillageKeys.Button("Reel in", Control.Tool, "<Mouse>/leftButton");
            pull.performed += _ => { if (Now == State.Biting) struck = true; else if (Now == State.Waiting) StopFishing(Lang.T("fish.reeled_in")); };
        }
        void OnEnable() => pull.Enable();
        void OnDisable() { pull.Disable(); if (Now != State.Idle) StopFishing(null); }
        void OnDestroy() => pull.Dispose();
        FishCatalog Catalog => Items.Fish;
        PlayerBag Bag => player.Bag;
        Vector3 Tip => belt.rodShaft ? belt.rodShaft.transform.TransformPoint(0f, .5f, 0f) : transform.position + Vector3.up * 2f;
        public string BaitKey => Items.Bait(bait);

        /// <summary>The next bait carried, round and round.</summary>
        public void NextBait()
        {
            if (!Catalog || Now != State.Idle) return;
            int start = Mathf.Max(0, System.Array.FindIndex(Catalog.baits, b => b.id == bait));
            for (int i = 1; i <= Catalog.baits.Length; i++)
            {
                BaitType next = Catalog.baits[(start + i) % Catalog.baits.Length];
                if (Bag.Count(Items.Bait(next.id)) > 0) { bait = next.id; belt.Notify(Lang.F("fish.bait_now", Items.Name(BaitKey, null), Bag.Count(BaitKey))); VillageSounds.Play(Sfx.BagRustle, .35f, 1.3f); return; }
            }
            belt.Refuse(Lang.T("fish.no_bait"));
        }
        public string Hint
        {
            get
            {
                string on = Bag.Count(BaitKey) > 0 ? Items.Name(BaitKey, null) + " ×" + Bag.Count(BaitKey) : Lang.T("fish.no_bait_short");
                return (Water(out _) ? Lang.T("hint.cast") : Lang.T("hint.face_water")) + "   ·   " + Lang.F("hint.bait", on);
            }
        }
        // A spot out on the water in front, far enough from the bank for a float.
        bool Water(out Vector3 at)
        {
            Vector3 facing = player.model ? Vector3.ProjectOnPlane(player.model.forward, Vector3.up).normalized : transform.forward;
            for (float d = 2.5f; d <= 6.5f; d += .25f)
            {
                at = transform.position + facing * d;
                FishingWater water = FishingWater.Under(at);
                if (water && water.Edge(at) > .45f) { at.y = water.transform.position.y + water.surface; return true; }
                // The wide lands' rivers, lakes and pools.
                if (WideLands.Fishable(at, out float surface)) { at.y = surface; return true; }
            }
            at = Vector3.zero;
            return false;
        }
        /// <summary>{Tool} with the rod in hand while not fishing: cast, if there is water and bait.</summary>
        public void Use()
        {
            if (Now != State.Idle) return;
            if (!Water(out cast)) { belt.Refuse(Lang.T("fish.face_water")); return; }
            if (Bag.Count(BaitKey) == 0)
            {
                // Out of this bait: take the next one carried, or say there is none.
                string before = bait; NextBait();
                if (bait == before || Bag.Count(BaitKey) == 0) { belt.Refuse(Lang.T("fish.no_bait")); return; }
            }
            Bag.Take(BaitKey, 1);
            StartCoroutine(Fish());
        }
        IEnumerator Fish()
        {
            Now = State.Casting;
            player.SetInputLocked(true);
            player.PlayToolAction(ToolKind.FishingRod);
            toolSound(true);
            yield return new WaitForSeconds(VillageWalkAnimation.CastTime * VillageWalkAnimation.StrikeAt);
            // The float flies out over the water and lands with a splash.
            player.Fishing = true;
            Vector3 from = Tip;
            ShowLine(true);
            for (float t = 0f; t < .5f; t += Time.deltaTime)
            {
                float u = t / .5f;
                bobber.position = Vector3.Lerp(from, cast, u) + Vector3.up * Mathf.Sin(u * Mathf.PI) * 1.2f;
                yield return null;
            }
            bobber.position = cast;
            Splash(cast, 10);
            VillageSounds.PlayAt(Sfx.Plop, cast, .7f);
            Now = State.Waiting;
            VillageClock clock = VillageClock.Active;
            float hour = clock ? clock.Hour : 12f; Season season = clock ? clock.Season : Season.Spring;
            Hooked = Catalog ? Catalog.Pick(bait, hour, season, Random.value) : null;
            // Lucky, they bite sooner.
            float wait = QuickBite ?? (Hooked != null ? Random.Range(2.5f, 6.5f) * PlayerBuffs.BiteWait : 8f);
            for (float t = 0f; t < wait && Now == State.Waiting; t += Time.deltaTime) yield return null;
            if (Now != State.Waiting) yield break;
            if (Hooked == null) { StopFishing(Lang.F("fish.nothing", Items.Name(BaitKey, null))); yield break; }
            // A bite: the float dips and shakes; strike before it lets go.
            Now = State.Biting; struck = false; biteClock = 0f;
            belt.Notify(Lang.T("fish.bite"));
            VillageSounds.PlayAt(Sfx.Plop, cast, .8f, 1.25f);
            Splash(cast, 6);
            while (biteClock < BiteWindow && !struck) { biteClock += Time.deltaTime; if (Hand != null && Hand(null)) struck = true; yield return null; }
            if (!struck) { StopFishing(Lang.T("fish.missed")); yield break; }
            // The fight.
            Now = State.Reeling;
            Game = new ReelGame(Hooked.difficulty, Random.Range(0, 100000));
            if (panel) panel.Begin(Hooked.icon);
            float nextClick = 0f;
            while (!Game.Over)
            {
                bool holding = Hand != null ? Hand(Game) : pull.IsPressed();
                // The reel clicks as the line comes in.
                if (holding && Time.time >= nextClick) { VillageSounds.Play(Sfx.Reel, .35f); nextClick = Time.time + .9f; }
                Game.Step(holding, Time.deltaTime);
                player.Tension = holding ? 1f : .3f;
                if (panel) panel.Show(Game);
                bobber.position = cast + (Tip - cast) * (Game.Progress * .7f) + new Vector3(Mathf.Sin(Time.time * 17f), 0, Mathf.Cos(Time.time * 13f)) * .06f;
                if (Random.value < Time.deltaTime * 3f) Splash(bobber.position, 2);
                yield return null;
            }
            if (panel) panel.End();
            if (!Game.Caught) { StopFishing(Lang.T("fish.escaped")); yield break; }
            Land(Hooked, Game.Perfect);
        }
        void Land(FishType fish, bool perfect)
        {
            // Bigger fish are rarer; a perfect fight is worth a star more.
            float size = Mathf.Pow(Random.value, 1.3f);
            int cm = Mathf.RoundToInt(Mathf.Lerp(fish.minCm, fish.maxCm, size));
            int stars = Mathf.Clamp(1 + Mathf.FloorToInt(size * 3.99f) + (perfect ? 1 : 0) + (PlayerBuffs.Has(Buff.Lucky) && Random.value < .5f ? 1 : 0), 1, Items.MaxStars);
            string key = Items.Catch(fish.id, stars);
            bool kept = Bag.Add(key, 1) > 0;
            Landed = kept ? key : null;
            string name = Items.FishName(fish.id);
            string info = Items.StarText(stars) + "   ·   " + cm + " cm" + (perfect ? "   ·   " + Lang.T("fish.perfect") : "");
            if (panel) panel.ShowCatch(fish.icon, name, info);
            VillageSounds.PlayAt(Sfx.Splash, bobber.position, .9f);
            Splash(bobber.position, 14);
            StopFishing(kept ? Lang.F("fish.caught", name, Items.StarText(stars), cm) : Lang.F("fish.bag_full", name));
        }
        void StopFishing(string message)
        {
            StopAllCoroutines();
            Now = State.Idle; Game = null;
            player.Fishing = false; player.Tension = 0f;
            player.SetInputLocked(false);
            ShowLine(false);
            if (panel) panel.End();
            if (message != null) belt.Notify(message);
        }
        void toolSound(bool cast) { if (cast) VillageSounds.Play(Sfx.Cast, .7f); }
        void ShowLine(bool on)
        {
            if (bobber) bobber.gameObject.SetActive(on);
            if (line) line.enabled = on;
        }
        void Splash(Vector3 at, int count)
        {
            if (!splash) return;
            var burst = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                burst.position = at + new Vector3(Random.Range(-.1f, .1f), .02f, Random.Range(-.1f, .1f));
                burst.velocity = new Vector3(Random.Range(-.6f, .6f), Random.Range(.8f, 1.6f), Random.Range(-.6f, .6f));
                splash.Emit(burst, 1);
            }
        }
        void LateUpdate()
        {
            if (!line || !line.enabled || !bobber) return;
            // The line sags between the rod tip and the float, and pulls straight while reeling.
            Vector3 a = Tip, b = bobber.position;
            float sag = Now == State.Reeling ? .05f : .45f;
            int n = line.positionCount = 14;
            for (int i = 0; i < n; i++)
            {
                float t = i / (n - 1f);
                line.SetPosition(i, Vector3.Lerp(a, b, t) + Vector3.down * Mathf.Sin(t * Mathf.PI) * sag);
            }
            if (Now == State.Waiting) bobber.position = cast + Vector3.up * Mathf.Sin(Time.time * 2.4f) * .02f;
            if (Now == State.Biting) bobber.position = cast + Vector3.down * (.06f + Mathf.Abs(Mathf.Sin(Time.time * 23f)) * .05f);
        }
    }
}
