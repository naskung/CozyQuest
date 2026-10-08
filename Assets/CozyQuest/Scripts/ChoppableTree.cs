using UnityEngine;

namespace CozyQuest
{
    // Three chops fell a tree. The crown and the trunk above the cut topple away from the woodcutter,
    // gather speed and land with a bounce and a burst of leaves; a moment later the fallen tree breaks up into two or
    // three logs lying along where its trunk fell (one wood each, gathered by walking over them), and the stump remains.
    // The shovel digs the stump out (two strikes, a log); the tree still grows back on its day, but never when it stood
    // inside a homestead's claim (HomesteadClaim): then it is cleared for good.
    public sealed class ChoppableTree : MonoBehaviour, IChoppable
    {
        public Transform crown;
        [Tooltip("The trunk above the cut. Hidden while the tree stands; it rides with the crown as it falls.")]
        public GameObject felledTrunk;
        [Tooltip("Shared leaf particles thrown up where the crown lands.")]
        public ParticleSystem leafBurst;
        public int hits = 3;
        [Tooltip("The fewest logs a felled tree breaks into; it may give one more.")] public int logs = 2;
        public float fallTime = 1.2f;
        /// <summary>Seconds a fallen tree lies whole before it breaks up into logs.</summary>
        public const float SplitDelay = .55f;
        [Range(40f, 90f)] public float landAngle = 80f;
        public const float StumpHeight = .36f;
        public bool IsStump => hits <= 0;
        public int Hits => hits;
        /// <summary>Its stump has been dug out: nothing shows or stands there till it grows back.</summary>
        public bool DugOut { get; private set; }
        /// <summary>Dug out inside a homestead's claim: it never grows back.</summary>
        public bool Cleared { get; private set; }
        int stumpLeft = ChunkTree.StumpDigs;
        public bool Felling => fallClock >= 0f;
        public float FallAngle { get; private set; }
        public float Feedback { get; private set; }
        Vector3 restScale, crownPosition, crownScale, hinge, fallAxis, landedPosition, landedCentre;
        Quaternion crownRotation;
        float fallClock = -1f;
        bool landed, clearing;
        VillageToolAudio sound;
        Vector3 away;
        int pieces;
        PlayerBag cutter;
        /// <summary>How many logs the tree being felled breaks into.</summary>
        public int Pieces => pieces;
        Color[] leafColors;

        [Tooltip("Days after felling before the stump has grown back into a tree.")] public int regrowDays = 3;
        Vector3 restPosition, crownRestPosition, crownRestScale;
        Quaternion crownRestRotation;
        int felledOn = -1;
        public int FelledOn => felledOn;
        CapsuleCollider body;
        float thinRadius, thinHeight;
        Vector3 thinCentre;
        void Awake()
        {
            restScale = transform.localScale; restPosition = transform.position;
            if (crown) { crownRestPosition = crown.position; crownRestRotation = crown.rotation; crownRestScale = crown.localScale; }
            body = GetComponent<CapsuleCollider>();
            if (body) { thinRadius = body.radius; thinHeight = body.height; thinCentre = body.center; }
            Skirts(true);
        }
        /// <summary>Standing, the trunk's collider reaches as far round as the crown and its low branches do at body height
        /// (a fir's skirts; <see cref="Solidity"/>), so nobody walks into its leaves; a stump is only its trunk.</summary>
        void Skirts(bool standing)
        {
            if (!body || body.direction != 1) return;
            body.radius = thinRadius; body.height = thinHeight; body.center = thinCentre;
            if (standing) Skirt(body, crown, felledTrunk);
        }
        /// <summary>Widens an upright trunk capsule, as thin as the trunk, to as far round as the crown reaches at body
        /// height. The capsule's object stands where the trunk does, a trunk two units tall round its middle.</summary>
        public static void Skirt(CapsuleCollider body, Transform crown, GameObject felledTrunk)
        {
            if (!body || body.direction != 1 || !crown) return;
            float thinRadius = body.radius, thinHeight = body.height; Vector3 thinCentre = body.center;
            Transform trunk = body.transform;
            Vector3 scale = trunk.lossyScale;
            float thin = thinRadius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z)), ground = -Mathf.Abs(scale.y);
            Matrix4x4 frame = Matrix4x4.TRS(trunk.position, trunk.rotation, Vector3.one).inverse;
            float widest = 0f, radius = 0f, height = 0f; Vector3 centre = Vector3.zero;
            foreach (MeshFilter part in crown.GetComponentsInChildren<MeshFilter>())
            {
                if (!part.sharedMesh || (felledTrunk && part.transform.IsChildOf(felledTrunk.transform))) continue;
                if (!Solidity.Fit(body, part.sharedMesh, frame * part.transform.localToWorldMatrix, ground, thin) || body.radius <= widest) continue;
                widest = radius = body.radius; height = body.height; centre = body.center;
            }
            if (widest <= 0f) { body.radius = thinRadius; body.height = thinHeight; body.center = thinCentre; return; }
            // Still as tall as the trunk, for whatever looks for it up there.
            float bottom = centre.y - height * .5f, top = Mathf.Max(thinCentre.y + thinHeight * .5f, centre.y + height * .5f);
            body.radius = radius; body.height = top - bottom; body.center = new Vector3(centre.x, (top + bottom) * .5f, centre.z);
        }
        void Update()
        {
            Feedback = Mathf.MoveTowards(Feedback, 0f, Time.deltaTime * 3f);
            if (IsStump && !Felling && !Cleared && felledOn >= 0 && VillageClock.Active && VillageClock.Active.DayNumber >= felledOn + regrowDays) Regrow();
            if (!IsStump) transform.localScale = restScale + Vector3.one * (Mathf.Sin(Feedback * 18f) * Feedback * .035f);
            if (Felling) Fall(Time.deltaTime);
        }
        public string Chop(PlayerBag bag)
        {
            if (IsStump) return Lang.T("tree.stump");
            Wildlife.Alert(transform.position, 10f, WildlifeStimulus.ToolImpact);
            hits = Mathf.Max(0, hits - PlayerBuffs.Blows); Feedback = 1f;
            if (!IsStump) return Lang.F("tree.chop", hits);
            Skirts(false);
            Vector3 foot = transform.position - Vector3.up * restScale.y;
            cutter = bag;
            pieces = Random.Range(logs, logs + 2);
            Topple(foot, bag ? bag.transform.position : foot - transform.forward, bag ? bag.GetComponent<VillageToolAudio>() : null);
            transform.localScale = new Vector3(restScale.x, StumpHeight * .5f, restScale.z);
            transform.position = foot + Vector3.up * StumpHeight * .5f;
            felledOn = VillageClock.Active ? VillageClock.Active.DayNumber : 0;
            // Without a crown to fall, the logs drop at once.
            if (!crown) Split(foot);
            return Lang.F("tree.felled", pieces);
        }
        /// <summary>Leaves this tree as a stump at once, with no fall: for loading a save. <paramref name="dug"/> 1: its stump
        /// dug out too; 2: dug out inside a homestead's claim, gone for good.</summary>
        public void MakeStump(int day = -1, int dug = 0)
        {
            if (restScale == Vector3.zero) restScale = transform.localScale;
            if (day >= 0) felledOn = day;
            if (dug > 0) { Cleared = dug == 2; DigOut(); }
            if (IsStump) return;
            Vector3 foot = transform.position - Vector3.up * restScale.y;
            hits = 0; fallClock = -1f;
            Skirts(false);
            transform.localScale = new Vector3(restScale.x, StumpHeight * .5f, restScale.z);
            transform.position = foot + Vector3.up * StumpHeight * .5f;
            if (crown) crown.gameObject.SetActive(false);
            if (felledTrunk) felledTrunk.SetActive(false);
        }
        /// <summary>One strike of the shovel at the stump: two take it out, roots and all, with a log for the wood in it.</summary>
        public string DigStump(PlayerBag bag, bool forGood, out bool done)
        {
            done = false;
            if (!IsStump || Felling) return Lang.T("stump.fell_first");
            if (DugOut) return Lang.T("stump.none");
            Vector3 foot = transform.position - Vector3.up * transform.localScale.y;
            Wildlife.Alert(foot, 8f, WildlifeStimulus.ToolImpact);
            Feedback = 1f;
            if (--stumpLeft > 0) return Lang.F("stump.dig", stumpLeft);
            done = true; Cleared = forGood;
            DigOut();
            // The log tossed out of the hole away from the digger, so it lies there to be gathered.
            Vector3 away = bag ? Vector3.ProjectOnPlane(foot - bag.transform.position, Vector3.up) : transform.right;
            away = away.sqrMagnitude > .01f ? away.normalized : Vector3.forward;
            if (GroundItems.Active) GroundItems.Active.Scatter(Items.Wood, "log", foot + Vector3.up * .5f, foot + away * 1.1f, Random.Range(0f, 360f));
            else bag?.Add(Items.Wood, 1);
            return Lang.T(forGood ? "stump.out_claimed" : "stump.out");
        }
        // The stump goes: nothing drawn, nothing to bump into, till the tree grows back.
        void DigOut()
        {
            if (hits > 0) { hits = 0; Skirts(false); }
            DugOut = true;
            foreach (Renderer r in GetComponents<Renderer>()) r.enabled = false;
            foreach (Collider c in GetComponents<Collider>()) c.enabled = false;
            if (crown && !Felling) crown.gameObject.SetActive(false);
        }
        /// <summary>The stump has grown back into a whole tree.</summary>
        public void Regrow()
        {
            if (Cleared) return;
            if (DugOut)
            {
                DugOut = false;
                foreach (Renderer r in GetComponents<Renderer>()) r.enabled = true;
                foreach (Collider c in GetComponents<Collider>()) c.enabled = true;
            }
            stumpLeft = ChunkTree.StumpDigs;
            hits = 3; felledOn = -1; fallClock = -1f; FallAngle = 0f;
            transform.localScale = restScale; transform.position = restPosition;
            if (felledTrunk) felledTrunk.SetActive(false);
            if (crown)
            {
                crown.gameObject.SetActive(true);
                crown.SetPositionAndRotation(crownRestPosition, crownRestRotation); crown.localScale = crownRestScale;
                var sway = crown.GetComponent<VillageSway>(); if (sway) sway.enabled = true;
            }
            Skirts(true);
        }
        void Topple(Vector3 foot, Vector3 woodcutter, VillageToolAudio audio)
        {
            away = Vector3.ProjectOnPlane(foot - woodcutter, Vector3.up);
            away = away.sqrMagnitude > .0001f ? away.normalized : Vector3.forward;
            if (!crown) return;
            fallAxis = Vector3.Cross(Vector3.up, away);
            // It hinges on the far lip of the cut, so the trunk rolls off the stump instead of through it.
            hinge = foot + Vector3.up * StumpHeight + away * restScale.x * .5f;
            var sway = crown.GetComponent<VillageSway>();
            if (sway) sway.enabled = false;
            crownPosition = crown.position; crownRotation = crown.rotation; crownScale = crown.localScale;
            if (felledTrunk) felledTrunk.SetActive(true);
            sound = audio;
            if (sound) sound.PlayTreeCreak();
            Wildlife.Alert(foot, 16f, WildlifeStimulus.TreeFall);
            fallClock = 0f; landed = clearing = false;
        }
        void Fall(float deltaTime)
        {
            fallClock += deltaTime;
            float t = fallClock / fallTime, after = fallClock - fallTime;
            // Slow to start, then gathering speed like a real fall, and one small rebound off the ground.
            FallAngle = t < 1f ? landAngle * t * t : landAngle - 7f * Mathf.Sin(Mathf.Clamp01(after / .4f) * Mathf.PI);
            Quaternion turn = Quaternion.AngleAxis(FallAngle, fallAxis);
            crown.SetPositionAndRotation(hinge + turn * (crownPosition - hinge), turn * crownRotation);
            if (t >= 1f && !landed)
            {
                landed = true;
                landedPosition = crown.position; landedCentre = CrownBounds().center;
                if (sound) sound.PlayTreeFall();
                Burst(46, 2.6f);
            }
            if (!landed || after < SplitDelay) return;
            // It breaks up: a puff of leaves, the logs roll out along where the trunk lay, and the rest is gone.
            if (!clearing) { clearing = true; Burst(30, 1.6f); if (sound) sound.PlayLogs(); Split(transform.position - Vector3.up * StumpHeight * .5f); }
            float gone = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((after - SplitDelay) / .35f));
            crown.localScale = crownScale * (1f - gone);
            crown.position = landedCentre + (landedPosition - landedCentre) * (1f - gone);
            if (gone < 1f) return;
            crown.gameObject.SetActive(false);
            crown.localScale = crownScale;
            fallClock = -1f;
        }
        // The logs, one for each wood the tree gives, along the line its trunk fell: tossed a little from where they lay.
        void Split(Vector3 foot)
        {
            Vector3 dir = away.sqrMagnitude > .01f ? away : Vector3.forward;
            float length = Mathf.Max(3.6f, restScale.y * 2f), step = Mathf.Max(1.3f, length / Mathf.Max(1, pieces));
            if (!GroundItems.Active) { cutter?.Add(Items.Wood, pieces); return; }
            float yaw = Quaternion.LookRotation(dir).eulerAngles.y;
            Vector3 side = Vector3.Cross(Vector3.up, dir);
            for (int i = 0; i < pieces; i++)
            {
                Vector3 at = foot + dir * (1f + i * step) + side * Random.Range(-.4f, .4f);
                GroundItems.Active.Scatter(Items.Wood, "log", at + Vector3.up * .5f, at, yaw + Random.Range(-28f, 28f));
            }
        }
        Bounds CrownBounds()
        {
            var bounds = new Bounds(crown.position, Vector3.zero); bool first = true;
            foreach (Renderer part in crown.GetComponentsInChildren<Renderer>())
            {
                if (first) { bounds = part.bounds; first = false; } else bounds.Encapsulate(part.bounds);
            }
            return bounds;
        }
        void Burst(int count, float speed)
        {
            if (!leafBurst) return;
            if (leafColors == null)
                foreach (MeshFilter canopy in crown.GetComponentsInChildren<MeshFilter>())
                    if ((!felledTrunk || canopy.gameObject != felledTrunk) && canopy.sharedMesh && canopy.sharedMesh.isReadable) { leafColors = canopy.sharedMesh.colors; break; }
            Bounds bounds = CrownBounds();
            for (int i = 0; i < count; i++)
            {
                Vector3 at = bounds.center + Vector3.Scale(Random.insideUnitSphere, bounds.extents * .8f);
                at.y = Mathf.Max(at.y, .2f);
                Color leaf = leafColors != null && leafColors.Length > 0 ? leafColors[Random.Range(0, leafColors.Length)].gamma : new Color(.45f, .62f, .3f);
                leaf.a = .15f;
                var emit = new ParticleSystem.EmitParams { position = at, velocity = (Random.insideUnitSphere + Vector3.up * 1.1f) * speed, startColor = leaf, applyShapeToPosition = false };
                leafBurst.Emit(emit, 1);
            }
        }
    }
}
