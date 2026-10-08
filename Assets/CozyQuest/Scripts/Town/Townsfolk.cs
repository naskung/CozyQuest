using System.Collections.Generic;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>One of the town's people, living a day of their own by the village clock: up and out of their door in the
    /// morning, to work (at a counter, an anvil, a field, a stall), home or to the inn for their dinner, back to work, out
    /// in the square with their friends of an evening or on a bench, and home to bed; a child runs about the square, the
    /// watchman walks his rounds by night. Each part of the day has its chance and its jitter, drawn afresh each day from
    /// their own seed, so no two days are the same and every day is the same on a replay. Indoors they are hidden. They
    /// walk the town's paths (<see cref="TownLife"/>), their feet on the ground. {Use} beside one talks: they turn to the
    /// wanderer and say something fitting in a bubble over their head; passing close, they now and then say hello.
    /// Moved by hand, with only a trigger for talking, so they never get in anyone's way.</summary>
    public sealed class Townsfolk : MonoBehaviour, IInteractable
    {
        [Tooltip("Their name's key: npc.{id}.")] public string id;
        [Tooltip("Their work's key, job.{job}; what they say at it is town.say.job.{job}.")] public string job;
        public Animator animator;
        public TownStop[] day = System.Array.Empty<TownStop>();
        [Tooltip("The spots a patrol walks between, in turn.")] public int[] rounds = System.Array.Empty<int>();
        [Tooltip("Walking pace, metres a second.")] public float pace = 1.25f;
        public bool child;
        [Tooltip("The Townsfolk controller's layer holding the right arm steady for what is in the hand (0 none).")] public int carryLayer;
        [Tooltip("How tall they stand, for the bubble over their head.")] public float height = 1.75f;
        [Tooltip("Whose places and ground they live by: a hamlet's own; none: the vale's (TownLife.Active).")] public TownLife life;
        [Header("A garden of their own")]
        [Tooltip("The garden or field they keep: picked, taken to market and sown again in their day's Garden and Sell.")] public FolkGarden garden;
        [Tooltip("The basket the pick is carried in, hung from a hand while they pick and take it to market.")] public Transform basket;
        [Tooltip("The hand it hangs from.")] public Transform basketHand;
        [Tooltip("How far below the hand the basket's foot hangs.")] public float basketDrop = .34f;
        TownLife Life => life ? life : TownLife.Active;

        public static readonly int SpeedId = Animator.StringToHash("Speed"), PoseId = Animator.StringToHash("Pose"),
            GestureId = Animator.StringToHash("Gesture"), ActId = Animator.StringToHash("Act");
        /// <summary>The controller's poses (Pose): standing and walking, then each held pose.</summary>
        public const int Upright = 0, SitFloor = 1, SitChair = 2, Hammering = 3, Digging = 4, Chopping = 5, Sweeping = 6;
        /// <summary>The controller's gestures (Gesture), made standing.</summary>
        public const int Wave = 1, Cheer = 2, Use = 3, PickUp = 4;
        public static readonly List<Townsfolk> All = new List<Townsfolk>();

        struct Planned { public float hour; public int spot; public TownActivity act; }
        readonly List<Planned> plan = new List<Planned>();
        readonly List<Vector3> route = new List<Vector3>();
        Renderer[] shown = new Renderer[0];
        Collider[] talk = new Collider[0];
        Light[] glows = new Light[0];
        int planDay = -1, current = -1, leg, patrolAt, atSpot = -1, pose;
        TownActivity atAct;
        bool walking, roaming, indoors;
        float lastClock = -1f, nextGesture, idleUntil, carry, faceUntil, greetAfter, goalYaw;
        Vector3 roamGoal;
        Transform listener;
        // The door they go in or come out by: opened as they pass, shut behind them.
        HingedDoor doorHeld;
        float doorShutAt;
        static HingedDoor[] doors;
        // Where they look while they stand at something (about them now and then), and when they next say something to
        // whoever they are chatting with.
        float lookYaw, lookUntil, chatAfter;
        // Garden work: the plant they are going to or at (a tile of the garden's bed), turned to it, at it until then; what
        // the basket holds; whether the pick is sold at the stall yet. Walks about a spot go at their own pace.
        int workBed = -1, workTile = -1, workKind, basketLoad;
        const int Hoe = 0, PickIt = 1, SowIt = 2;
        bool working, sold, sowing;
        float workUntil, workYaw, sellAt, roamPace = 2.4f;

        public string Name => Lang.T("npc." + id);
        public string JobName => Lang.T("job." + job);
        public bool Indoors => indoors;
        public bool Walking => walking || roaming;
        /// <summary>What they are doing, or on their way to do.</summary>
        public TownActivity Doing => atAct;
        /// <summary>The spot they are at, or on their way to.</summary>
        public int Spot => atSpot;
        /// <summary>How far they have walked since they appeared, for the checks.</summary>
        public float Walked { get; private set; }
        public int PlannedToday => plan.Count;
        /// <summary>How many of their garden's pick the basket holds (shown while it is carried).</summary>
        public int BasketLoad => basketLoad;
        public bool Carrying => basket && basket.gameObject.activeSelf;

        void Awake()
        {
            if (!animator) animator = GetComponentInChildren<Animator>();
            shown = GetComponentsInChildren<Renderer>(true);
            talk = GetComponents<Collider>();
            glows = GetComponentsInChildren<Light>(true);
            greetAfter = Random.Range(5f, 30f);
        }
        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        void Update()
        {
            VillageClock clock = VillageClock.Active; TownLife town = Life;
            if (!clock || !town || town.spots.Length == 0) return;
            float minutes = clock.TimeOfDay;
            int dayNumber = clock.DayNumber;
            if (planDay != dayNumber) Plan(dayNumber, clock.Season);
            int want = Now(minutes / 60f);
            float absolute = dayNumber * VillageClock.DayLength + minutes;
            // A long jump in time (a night's sleep, a loaded game, the checks setting the hour) finds them where the hour
            // puts them; otherwise they walk there.
            bool jumped = lastClock < 0f || Mathf.Abs(absolute - lastClock) > 20f;
            lastClock = absolute;
            if (want < 0) return;
            if (jumped) Snap(want);
            else if (want != current && !Unfinished(minutes / 60f)) Begin(want);
            Tick(Time.deltaTime);
        }

        // ---- The day's plan.
        void Plan(int dayNumber, Season season)
        {
            planDay = dayNumber; plan.Clear();
            var rng = new System.Random(unchecked(Hash(id) * 31 + dayNumber * 7919));
            bool market = TownLife.IsMarketDay(dayNumber);
            foreach (TownStop stop in day)
            {
                // Both drawn whatever happens, so one part of the day's chance never moves another's.
                double roll = rng.NextDouble(), jitter = rng.NextDouble();
                if (stop.seasons != Seasons.None && (stop.seasons & VillageClock.Flag(season)) == 0) continue;
                if (stop.days == TownDays.MarketDay && !market || stop.days == TownDays.NotMarketDay && market) continue;
                int spot = stop.spot; TownActivity act = stop.act;
                if (roll > stop.chance) { if (stop.altSpot < 0) continue; spot = stop.altSpot; act = stop.altAct; }
                float hour = stop.hour + (float)(jitter - .5) * .5f;
                // Longer evenings in summer, in earlier on winter nights and up later on winter mornings.
                if (stop.hour >= 17f) hour += season == Season.Summer ? .5f : season == Season.Winter ? -.5f : 0f;
                else if (stop.hour >= 5f && stop.hour < 9f && season == Season.Winter) hour += .4f;
                plan.Add(new Planned { hour = Mathf.Repeat(hour, 24f), spot = spot, act = act });
            }
            plan.Sort((a, b) => a.hour.CompareTo(b.hour));
        }
        /// <summary>The part of the day the hour falls in: before the day's first, the last one carries on over midnight.</summary>
        int Now(float hour)
        {
            if (plan.Count == 0) return -1;
            int at = plan.Count - 1;
            for (int i = 0; i < plan.Count; i++) { if (plan[i].hour <= hour) at = i; else break; }
            return at;
        }
        TownSpot SpotAt(int spot) => Life.spots[Mathf.Clamp(spot, 0, Life.spots.Length - 1)];

        void Snap(int index)
        {
            current = index; walking = roaming = false; route.Clear();
            Planned p = plan[index];
            atSpot = p.spot; atAct = p.act;
            TownSpot s = SpotAt(p.spot);
            Vector3 at = s.at; float yaw = s.yaw;
            if (p.act == TownActivity.Patrol && rounds.Length > 0)
            {
                patrolAt = Mathf.Abs(Hash(id) + planDay) % rounds.Length;
                TownSpot round = SpotAt(rounds[patrolAt]); at = round.at; yaw = round.yaw;
            }
            transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            Work(p.act);
            Settle(p.act);
        }
        void Begin(int index)
        {
            current = index;
            Planned p = plan[index];
            // The same place and doing, carried on over midnight when the plan is drawn again.
            if (p.spot == atSpot && p.act == atAct) return;
            bool leaving = indoors;
            atSpot = p.spot; atAct = p.act;
            Work(p.act);
            Show(true);
            if (leaving) OpenDoor(transform.position);
            Pose(Upright);
            GoTo(p.spot);
        }
        void GoTo(int spot)
        {
            // Mid-walk (on a bridge, on the stairs), on first to the point they were stepping to (it was reached straight from
            // where they were), and on from there.
            bool mid = walking && leg < route.Count;
            Vector3 from = mid ? route[leg] : transform.position;
            bool way = Life.Route(from, spot, route) >= 0f;
            // No way there along the paths: they stop there (never straight over water or through a wall), facing as they
            // were, and try again when the next part of the day begins.
            if (!way) { route.Clear(); if (mid) route.Add(from); }
            else if (mid && (route.Count == 0 || (route[0] - from).sqrMagnitude > .0025f)) route.Insert(0, from);
            goalYaw = way ? SpotAt(spot).yaw : transform.eulerAngles.y;
            leg = 0; walking = route.Count > 0; roaming = false;
            if (!walking) Arrive();
        }
        void Arrive()
        {
            walking = false;
            transform.rotation = Quaternion.Euler(0f, goalYaw, 0f);
            if (atAct == TownActivity.Inside) OpenDoor(transform.position);
            Settle(atAct);
        }
        /// <summary>The house door by them, if there is one, opened for a moment as they go in or come out.</summary>
        void OpenDoor(Vector3 at)
        {
            if (doors == null || System.Array.Exists(doors, d => !d)) doors = FindObjectsByType<HingedDoor>(FindObjectsSortMode.None);
            HingedDoor nearest = null; float best = 3.2f * 3.2f;
            foreach (HingedDoor door in doors)
            {
                float d = (door.transform.position - at).sqrMagnitude;
                if (d < best) { best = d; nearest = door; }
            }
            if (!nearest) return;
            if (!nearest.IsOpen) { nearest.SetOpen(true); doorHeld = nearest; doorShutAt = Time.time + 1.6f; }
        }
        /// <summary>Garden work is not left half done: the day's bed being picked, the basket not yet sold at the stall, the
        /// bed being sown again; each until its hour (when the clock finishes it), and the day goes on after.</summary>
        bool Unfinished(float hour)
        {
            if (!garden || indoors) return false;
            if (atAct == TownActivity.Sell) return !sold && hour < garden.deliveredBy;
            if (atAct != TownActivity.Garden) return false;
            Vector3 at = transform.position;
            return garden.Next(false, at) >= 0 && hour < garden.pickedBy || garden.Delivered && garden.Next(true, at) >= 0 && hour < garden.sownBy;
        }
        /// <summary>A part of the day begins: no plant in hand; to market with the whole pick in the basket.</summary>
        void Work(TownActivity act)
        {
            workBed = workTile = -1; working = false; sold = false;
            if (sowing) { sowing = false; Pose(Upright); }
            if (!garden) return;
            if (act == TownActivity.Sell) basketLoad = Mathf.Max(basketLoad, garden.PickedToday);
            else if (act == TownActivity.Garden && !garden.Delivered) basketLoad = garden.PickedToday;
            else basketLoad = 0;
        }
        void Settle(TownActivity act)
        {
            Show(act != TownActivity.Inside);
            Pose(act switch
            {
                TownActivity.SitGround or TownActivity.Read => SitFloor, TownActivity.SitBench => SitChair, TownActivity.Hammer => Hammering,
                TownActivity.Dig => Digging, TownActivity.Chop => Chopping, TownActivity.Sweep => Sweeping, _ => Upright,
            });
            nextGesture = Time.time + Random.Range(2f, 6f);
            idleUntil = Time.time + (act == TownActivity.Garden ? Random.Range(.5f, 1.5f) : Random.Range(2f, 6f));
            sellAt = Time.time + Random.Range(1.5f, 3f);
            lookYaw = transform.eulerAngles.y; lookUntil = Time.time + Random.Range(3f, 7f);
            roaming = false;
        }

        // ---- Each frame: walking, or doing what they came to do.
        void Tick(float dt)
        {
            float speed = 0f;
            if (doorHeld && Time.time > doorShutAt) { doorHeld.SetOpen(false); doorHeld = null; }
            if (!indoors && Time.time < faceUntil && listener && pose == Upright)
            {
                // Turned to whoever is talking to them, for a moment.
                Vector3 to = listener.position - transform.position; to.y = 0f;
                if (to.sqrMagnitude > .01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), 1f - Mathf.Exp(-8f * dt));
            }
            else if (walking) speed = Walk(route[leg], child ? pace * 1.15f : pace, dt, true);
            else if (roaming) speed = Walk(roamGoal, roamPace, dt, false);
            else if (!indoors) Act();
            if (!animator || !animator.isActiveAndEnabled) return;
            animator.SetFloat(SpeedId, speed, .1f, dt);
            if (carryLayer > 0 && carryLayer < animator.layerCount)
            {
                bool steady = pose == Upright && animator.GetCurrentAnimatorStateInfo(0).IsName("Move") && !animator.IsInTransition(0);
                carry = Mathf.MoveTowards(carry, steady ? 1f : 0f, dt * 5f);
                animator.SetLayerWeight(carryLayer, carry);
            }
            Greet();
        }
        float Walk(Vector3 goal, float speed, float dt, bool onRoute)
        {
            Vector3 at = transform.position, to = new Vector3(goal.x - at.x, 0f, goal.z - at.z);
            float step = speed * dt, left = to.magnitude;
            if (left <= step)
            {
                transform.position = new Vector3(goal.x, at.y, goal.z);
                Walked += left;
                if (onRoute)
                {
                    leg++;
                    if (leg >= route.Count) { transform.position = goal; Arrive(); return 0f; }
                }
                else
                {
                    roaming = false;
                    if (atAct == TownActivity.Play) { idleUntil = Time.time + Random.Range(1f, 3f); if (Random.value < .4f) Gesture(Cheer); }
                }
            }
            else
            {
                transform.position = at + to / left * step;
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), 1f - Mathf.Exp(-8f * dt));
                Walked += step;
            }
            Ground();
            return speed;
        }
        void Act()
        {
            switch (atAct)
            {
                case TownActivity.Play:
                    if (Time.time > idleUntil)
                    {
                        // Somewhere about the spot they can run to straight, round the fountain and the benches, not through.
                        TownSpot s = SpotAt(atSpot);
                        roamPace = 2.4f;
                        for (int tries = 0; tries < 4 && !roaming; tries++)
                        {
                            Vector2 r = Random.insideUnitCircle * Mathf.Max(s.roam, .5f);
                            roamGoal = s.at + new Vector3(r.x, 0f, r.y);
                            roaming = Life.Straight(transform.position, roamGoal, false, .25f, height) && Life.Walkable(roamGoal)
                                && Solidity.Room(roamGoal, .25f, height);
                        }
                        if (!roaming) idleUntil = Time.time + Random.Range(.5f, 1.5f);
                    }
                    break;
                case TownActivity.Patrol:
                    if (Time.time > idleUntil && rounds.Length > 0) { patrolAt = (patrolAt + 1) % rounds.Length; GoTo(rounds[patrolAt]); }
                    break;
                case TownActivity.Tend: LookAbout(40f); Sometimes(Wave, 5f, 10f); break;
                case TownActivity.Chat: Converse(); Sometimes(Random.value < .6f ? Wave : Cheer, 5f, 11f); break;
                case TownActivity.Stand: LookAbout(70f); Sometimes(Wave, 10f, 20f); break;
                case TownActivity.Fish: Sometimes(Use, 8f, 15f); break;
                case TownActivity.Garden: Garden(); break;
                case TownActivity.Sell: Sell(); break;
            }
        }
        // ---- Their garden (FolkGarden): the day's ripe plants picked into the basket one by one; once the pick is sold, the
        // bare soil sown again; else hoeing between the young plants now and then. Each plant from the furrow beside it,
        // walked to straight inside the fence (never through anything; one they cannot reach is left to the clock).
        void Garden()
        {
            if (!garden) { LookAbout(40f); return; }
            if (workTile >= 0)
            {
                if (!working)
                {
                    Turn(workYaw);
                    if (Mathf.Abs(Mathf.DeltaAngle(transform.eulerAngles.y, workYaw)) > 14f) return;
                    working = true;
                    if (workKind == PickIt) { Gesture(PickUp); workUntil = Time.time + 1.5f; }
                    else { sowing = true; Pose(Digging); workUntil = Time.time + (workKind == SowIt ? 2.4f : Random.Range(3f, 6f)); }
                    return;
                }
                Turn(workYaw);
                if (Time.time < workUntil) return;
                if (workKind == PickIt && garden.Pick(workTile)) basketLoad++;
                else if (workKind == SowIt) garden.Sow(workTile);
                if (sowing) { sowing = false; Pose(Upright); }
                workBed = workTile = -1; working = false;
                idleUntil = Time.time + Random.Range(.3f, .9f);
                return;
            }
            if (Time.time < idleUntil) return;
            // The nearest of the day's work they can walk to straight from here; with work left but none of it in a straight
            // line, back to the place by the gate first (or, there already, it is left to the clock).
            Vector3 here = transform.position;
            int bed = garden.DueBed, kind = PickIt, tile = garden.Next(false, here, t => Reaches(bed, t));
            if (tile < 0) { tile = garden.Next(true, here, t => Reaches(bed, t)); kind = SowIt; }
            if (tile < 0 && (garden.Next(false, here) >= 0 || garden.Next(true, here) >= 0))
            {
                TownSpot place = SpotAt(atSpot);
                if (new Vector2(place.at.x - here.x, place.at.z - here.z).sqrMagnitude > .16f) GoTo(atSpot); else garden.SkipAll();
                return;
            }
            if (tile < 0 && basketLoad > 0 && !garden.Delivered) { LookAbout(60f); return; }
            if (tile < 0)
            {
                // Nothing due (and no basket to take to market): now and then to a young plant elsewhere, to hoe round it.
                idleUntil = Time.time + Random.Range(4f, 9f);
                if (garden.beds.Length < 2 || Random.value < .3f) return;
                bed = Random.Range(0, garden.beds.Length);
                if (bed == garden.DueBed) return;
                GoWork(bed, Random.Range(0, garden.beds[bed].tiles), Hoe);
                return;
            }
            if (!GoWork(bed, tile, kind)) { garden.Skip(tile); idleUntil = Time.time + .2f; }
        }
        /// <summary>Whether the furrow beside a plant (either side) is walked to straight from here.</summary>
        bool Reaches(int bed, int tile)
        {
            Vector3 at = transform.position;
            foreach (int side in new[]{ -1, 1 })
            {
                if (!garden.Stand(bed, tile, side, out Vector3 stand, out _)) continue;
                float dx = stand.x - at.x, dz = stand.z - at.z;
                if (dx * dx + dz * dz < .12f * .12f || Life.Walkable(stand) && Life.Straight(at, stand, false, .25f, height)) return true;
            }
            return false;
        }
        /// <summary>To the furrow beside a plant, the nearer side first, if it is walked to straight.</summary>
        bool GoWork(int bed, int tile, int kind)
        {
            Vector3 at = transform.position;
            bool south = garden.Stand(bed, tile, -1, out Vector3 a, out float ya), north = garden.Stand(bed, tile, 1, out Vector3 b, out float yb);
            if (south && north && (b - at).sqrMagnitude < (a - at).sqrMagnitude) { (a, b) = (b, a); (ya, yb) = (yb, ya); (south, north) = (north, south); }
            foreach (var (ok, stand, yaw) in new[]{ (south, a, ya), (north, b, yb) })
            {
                if (!ok) continue;
                float dx = stand.x - at.x, dz = stand.z - at.z;
                bool there = dx * dx + dz * dz < .12f * .12f;
                if (!there && !(Life.Walkable(stand) && Life.Straight(at, stand, false, .25f, height))) continue;
                workBed = bed; workTile = tile; workKind = kind; workYaw = yaw; working = false;
                if (!there) { roamGoal = new Vector3(stand.x, at.y, stand.z); roamPace = pace * .8f; roaming = true; }
                return true;
            }
            return false;
        }
        // At the stall: the basket handed over a moment after they come (the pick goes onto the counter), then they stay and
        // sell, looking about them.
        void Sell()
        {
            if (garden && !sold && Time.time > sellAt)
            {
                sold = true; basketLoad = 0;
                garden.Deliver();
                Gesture(Use);
            }
            LookAbout(40f); Sometimes(Wave, 6f, 12f);
        }
        // The basket hangs from the hand, upright, while the pick is carried; what is in it shows over its rim.
        void LateUpdate()
        {
            if (!basket) return;
            bool carry = garden && !indoors && (atAct == TownActivity.Sell ? !sold
                : atAct == TownActivity.Garden && !garden.Delivered && (basketLoad > 0 || garden.Next(false, transform.position) >= 0));
            if (basket.gameObject.activeSelf != carry) basket.gameObject.SetActive(carry);
            if (!carry) return;
            Vector3 hand = basketHand ? basketHand.position : transform.position + transform.right * -.3f + Vector3.up * .9f;
            basket.SetPositionAndRotation(hand + Vector3.down * basketDrop, Quaternion.Euler(0f, transform.eulerAngles.y, 0f));
            CropType crop = basketLoad > 0 ? garden.Picking : null;
            if (crop == null || !crop.single) return;
            RenderParams how = garden.FoodDraw;
            int shown = Mathf.Clamp((basketLoad + 1) / 2, 1, 5);
            for (int i = 0; i < shown; i++)
            {
                Vector3 at = new Vector3(Mathf.Cos(i * 2.4f) * .06f * (i > 0 ? 1f : 0f), .12f + (i > 2 ? .04f : 0f), Mathf.Sin(i * 2.4f) * .05f * (i > 0 ? 1f : 0f));
                FolkGarden.Draw(crop, basket.localToWorldMatrix, at, i * 97f, .13f, how);
            }
        }
        // Standing at something, they look about them now and then and back to it.
        void LookAbout(float most)
        {
            if (Time.time > lookUntil)
            {
                lookUntil = Time.time + Random.Range(3f, 8f);
                lookYaw = SpotAt(atSpot).yaw + (Random.value < .45f ? 0f : Random.Range(-most, most));
            }
            Turn(lookYaw);
        }
        // Chatting: turned to the nearest other chatting close by (or the way the spot faces, alone), and now and then one
        // of them says something, heard when the wanderer is near enough and nobody else is speaking.
        void Converse()
        {
            Townsfolk partner = null; float best = 3.8f * 3.8f;
            foreach (Townsfolk other in All)
            {
                if (other == this || other.indoors || other.walking || other.atAct != TownActivity.Chat) continue;
                float d = (other.transform.position - transform.position).sqrMagnitude;
                if (d < best) { best = d; partner = other; }
            }
            if (!partner) { Turn(SpotAt(atSpot).yaw); return; }
            Vector3 to = partner.transform.position - transform.position;
            Turn(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
            if (chatAfter == 0f) chatAfter = Time.time + Random.Range(3f, 12f);
            VillagePlayer player = Life ? Life.player : null;
            if (Time.time < chatAfter || TownBubble.Busy || !player) return;
            chatAfter = Time.time + Random.Range(10f, 22f);
            if ((player.transform.position - transform.position).sqrMagnitude > 9f * 9f) return;
            TownBubble.Show(this, Line(), 3.5f);
            Gesture(Random.value < .5f ? Wave : Use);
            partner.chatAfter = Mathf.Max(partner.chatAfter, Time.time + 4f);
        }
        void Turn(float yaw) =>
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, yaw, 0f), 1f - Mathf.Exp(-4f * Time.deltaTime));
        // A gesture now and then, while standing.
        void Sometimes(int gesture, float least, float most)
        {
            if (Time.time < nextGesture) return;
            nextGesture = Time.time + Random.Range(least, most);
            Gesture(gesture);
        }
        void Gesture(int gesture)
        {
            if (!animator || pose != Upright || indoors) return;
            animator.SetInteger(GestureId, gesture);
            animator.SetTrigger(ActId);
        }
        void Pose(int value)
        {
            pose = value;
            if (animator && animator.isActiveAndEnabled) animator.SetInteger(PoseId, value);
        }
        void Show(bool visible)
        {
            indoors = !visible;
            foreach (Renderer r in shown) if (r) r.enabled = visible;
            foreach (Collider c in talk) if (c) c.enabled = visible;
            foreach (Light l in glows) if (l) l.enabled = visible;
            if (animator && animator.enabled != visible)
            {
                animator.enabled = visible;
                if (visible) animator.SetInteger(PoseId, pose);
            }
        }
        // Feet on whatever is under them while walking: the ground, a path, the footbridge.
        void Ground()
        {
            Vector3 at = transform.position;
            if (Solidity.Floor(at, 2.5f, 1.5f, .6f, out float y)) transform.position = new Vector3(at.x, y, at.z);
        }

        // ---- Talking.
        public string Prompt => Lang.F("town.talk", Name, JobName);
        public bool CanInteract(VillagePlayer player) => player && !indoors;
        public void Interact(VillagePlayer player)
        {
            listener = player.transform; faceUntil = Time.time + 4f;
            TownBubble.Show(this, Line());
            Gesture(Wave);
        }
        /// <summary>What they say, by what they are doing and the time of day.</summary>
        public string Line()
        {
            float hour = VillageClock.Active ? VillageClock.Active.Hour : 12f;
            if (walking) return Lang.T(atAct == TownActivity.Inside && hour >= 17f ? "town.say.home" : Greeting(hour));
            switch (atAct)
            {
                case TownActivity.Hammer: case TownActivity.Dig: case TownActivity.Chop: case TownActivity.Tend:
                case TownActivity.Sweep: case TownActivity.Fish: case TownActivity.Read:
                    return Lang.T(atAct == TownActivity.Tend && TownLife.MarketDay ? "town.say.market" : "town.say.job." + job);
                case TownActivity.SitBench: case TownActivity.SitGround: return Lang.T("town.say.rest");
                case TownActivity.Chat: return Lang.T("town.say.chat" + (1 + Mathf.Abs(Hash(id) + planDay) % 3));
                case TownActivity.Play: return Lang.T("town.say.play");
                case TownActivity.Patrol: return Lang.T(hour >= 20f || hour < 6f ? "town.say.watch" : "town.say.patrol");
                case TownActivity.Garden:
                    CropType crop = garden ? garden.Picking : null;
                    if (crop != null && basketLoad > 0) return Lang.F("town.say.picking", Items.CropName(crop.id, garden.catalog));
                    if (garden && garden.Delivered && garden.Next(true, transform.position) >= 0) return Lang.T("town.say.sowing");
                    return Lang.T("town.say.job." + job);
                case TownActivity.Sell:
                    CropType sale = garden ? garden.Picking : null;
                    return sale != null ? Lang.F("town.say.selling", Items.CropName(sale.id, garden.catalog)) : Lang.T("town.say.market");
            }
            return Lang.T(Greeting(hour));
        }
        static string Greeting(float hour) => hour < 12f ? "town.say.morning" : hour < 17f ? "town.say.afternoon" : hour < 21f ? "town.say.evening" : "town.say.night";
        // Passing close to the wanderer, now and then a hello (never while someone else is speaking).
        void Greet()
        {
            if (indoors || Time.time < greetAfter || TownBubble.Busy) return;
            VillagePlayer player = Life ? Life.player : null;
            if (!player) return;
            Vector3 to = player.transform.position - transform.position;
            if (to.sqrMagnitude > 2.4f * 2.4f) return;
            greetAfter = Time.time + Random.Range(90f, 180f);
            if (Random.value < .6f)
            {
                // A moment's stop, turned to them, and a hello.
                TownBubble.Show(this, Lang.T("town.say.hello"), 2.5f);
                listener = player.transform; faceUntil = Time.time + 1.8f;
                Gesture(Wave);
            }
        }

        /// <summary>A stable number from a name (the same on every machine and every run).</summary>
        public static int Hash(string text)
        {
            unchecked
            {
                int h = (int)2166136261;
                if (text != null) foreach (char c in text) h = (h ^ c) * 16777619;
                return h & 0x7FFFFFFF;
            }
        }
    }
}
