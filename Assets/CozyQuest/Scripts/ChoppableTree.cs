using UnityEngine;

namespace CozyQuest
{
    // Three chops fell a tree. The crown and the trunk above the cut topple away from the woodcutter,
    // gather speed, land with a bounce and a burst of leaves, lie on the meadow a moment, then clear
    // and leave the stump.
    public sealed class ChoppableTree : MonoBehaviour, IChoppable
    {
        public Transform crown;
        [Tooltip("The trunk above the cut. Hidden while the tree stands; it rides with the crown as it falls.")]
        public GameObject felledTrunk;
        [Tooltip("Shared leaf particles thrown up where the crown lands.")]
        public ParticleSystem leafBurst;
        public int hits = 3;
        public int logs = 2;
        public float fallTime = 1.2f;
        public float lieTime = 3f;
        [Range(40f, 90f)] public float landAngle = 80f;
        public const float StumpHeight = .36f;
        public bool IsStump => hits <= 0;
        public int Hits => hits;
        public bool Felling => fallClock >= 0f;
        public float FallAngle { get; private set; }
        public float Feedback { get; private set; }
        Vector3 restScale, crownPosition, crownScale, hinge, fallAxis, landedPosition, landedCentre;
        Quaternion crownRotation;
        float fallClock = -1f;
        bool landed, clearing;
        VillageToolAudio sound;
        Color[] leafColors;

        [Tooltip("Days after felling before the stump has grown back into a tree.")] public int regrowDays = 3;
        Vector3 restPosition, crownRestPosition, crownRestScale;
        Quaternion crownRestRotation;
        int felledOn = -1;
        public int FelledOn => felledOn;
        void Awake()
        {
            restScale = transform.localScale; restPosition = transform.position;
            if (crown) { crownRestPosition = crown.position; crownRestRotation = crown.rotation; crownRestScale = crown.localScale; }
        }
        void Update()
        {
            Feedback = Mathf.MoveTowards(Feedback, 0f, Time.deltaTime * 3f);
            if (IsStump && !Felling && felledOn >= 0 && VillageClock.Active && VillageClock.Active.DayNumber >= felledOn + regrowDays) Regrow();
            if (!IsStump) transform.localScale = restScale + Vector3.one * (Mathf.Sin(Feedback * 18f) * Feedback * .035f);
            if (Felling) Fall(Time.deltaTime);
        }
        public string Chop(PlayerBag bag)
        {
            if (IsStump) return Lang.T("tree.stump");
            if (hits == 1 && (!bag || bag.Space < logs)) return Lang.F("tree.bag_full", logs);
            Wildlife.Alert(transform.position, 10f, WildlifeStimulus.ToolImpact);
            hits = Mathf.Max(hits == 1 || bag && bag.Space >= logs ? 0 : 1, hits - PlayerBuffs.Blows); Feedback = 1f;
            if (!IsStump) return Lang.F("tree.chop", hits);
            Vector3 foot = transform.position - Vector3.up * restScale.y;
            Topple(foot, bag.transform.position, bag.GetComponent<VillageToolAudio>());
            transform.localScale = new Vector3(restScale.x, StumpHeight * .5f, restScale.z);
            transform.position = foot + Vector3.up * StumpHeight * .5f;
            bag.Add(Items.Wood, logs);
            felledOn = VillageClock.Active ? VillageClock.Active.DayNumber : 0;
            return Lang.F("tree.felled", logs);
        }
        /// <summary>Leaves this tree as a stump at once, with no fall: for loading a save.</summary>
        public void MakeStump(int day = -1)
        {
            if (restScale == Vector3.zero) restScale = transform.localScale;
            if (day >= 0) felledOn = day;
            if (IsStump) return;
            Vector3 foot = transform.position - Vector3.up * restScale.y;
            hits = 0; fallClock = -1f;
            transform.localScale = new Vector3(restScale.x, StumpHeight * .5f, restScale.z);
            transform.position = foot + Vector3.up * StumpHeight * .5f;
            if (crown) crown.gameObject.SetActive(false);
            if (felledTrunk) felledTrunk.SetActive(false);
        }
        /// <summary>The stump has grown back into a whole tree.</summary>
        public void Regrow()
        {
            hits = 3; felledOn = -1; fallClock = -1f; FallAngle = 0f;
            transform.localScale = restScale; transform.position = restPosition;
            if (felledTrunk) felledTrunk.SetActive(false);
            if (crown)
            {
                crown.gameObject.SetActive(true);
                crown.SetPositionAndRotation(crownRestPosition, crownRestRotation); crown.localScale = crownRestScale;
                var sway = crown.GetComponent<VillageSway>(); if (sway) sway.enabled = true;
            }
        }
        void Topple(Vector3 foot, Vector3 woodcutter, VillageToolAudio audio)
        {
            if (!crown) return;
            Vector3 away = Vector3.ProjectOnPlane(foot - woodcutter, Vector3.up);
            away = away.sqrMagnitude > .0001f ? away.normalized : Vector3.forward;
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
            if (!landed || after < lieTime) return;
            if (!clearing) { clearing = true; Burst(18, 1.2f); if (sound) sound.PlayLogs(); }
            // The fallen tree gathers itself in towards its own middle and is gone, leaving the stump.
            float gone = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((after - lieTime) / .8f));
            crown.localScale = crownScale * (1f - gone);
            crown.position = landedCentre + (landedPosition - landedCentre) * (1f - gone);
            if (gone < 1f) return;
            crown.gameObject.SetActive(false);
            crown.localScale = crownScale;
            fallClock = -1f;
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
