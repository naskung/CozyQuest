using UnityEngine;

namespace CozyQuest
{
    /// <summary>A tree grown by a streamed chunk. Standing, it is drawn as part of its chunk's one flora mesh and is only
    /// this collider; the first blow of the axe lifts it out into a model of its own, so it can shake under the blows
    /// and topple the way a village tree does. Felled, it leaves a stump in the flora mesh and its chunk remembers the
    /// day, until it has grown back.</summary>
    public sealed class ChunkTree : MonoBehaviour, IChoppable
    {
        public int hits = 3, logs = 2;
        public const int RegrowDays = 3, Blows = 3;
        public const float FallTime = 1.2f, LieTime = 3f, LandAngle = 80f;
        public string Id { get; private set; }
        public WorldChunk Chunk { get; private set; }
        /// <summary>Where it stands in its chunk's layout.</summary>
        public int Index { get; private set; }
        public bool IsStump => hits <= 0;
        public int Hits => hits;
        /// <summary>Drawn on its own (being chopped, or falling) rather than in the chunk's flora mesh.</summary>
        public bool Lifted { get; private set; }
        public bool Felling => fallClock >= 0f;
        public float FallAngle { get; private set; }
        CapsuleCollider trunk;
        Transform model;
        MeshFilter modelFilter;
        MeshRenderer modelRenderer;
        Vector3 foot, hinge, fallAxis, landedCentre;
        Quaternion standing;
        float scale, height, feedback, fallClock = -1f;
        bool landed, clearing;
        VillageToolAudio sound;

        void Awake()
        {
            trunk = GetComponent<CapsuleCollider>();
            if (!trunk) trunk = gameObject.AddComponent<CapsuleCollider>();
        }
        /// <summary>Stands this pooled collider where a chunk's tree grows.</summary>
        public void Plant(WorldChunk chunk, int index, string id, Vector3 at, float yaw, float size, float tall, bool stump)
        {
            Chunk = chunk; Index = index; Id = id;
            foot = at; scale = size; height = tall;
            standing = Quaternion.Euler(0f, yaw, 0f);
            transform.SetPositionAndRotation(at, standing);
            hits = stump ? 0 : Blows;
            Drop();
            Shape();
        }
        /// <summary>Back to the pool: nothing shown, nothing falling.</summary>
        public void Clear() { Drop(); Chunk = null; Id = null; }
        void Shape()
        {
            trunk.direction = 1;
            if (IsStump) { trunk.radius = .3f * scale; trunk.height = .6f * scale; trunk.center = new Vector3(0f, .2f, 0f); }
            else { trunk.radius = .3f * scale; trunk.height = Mathf.Max(2.4f, height * .6f); trunk.center = new Vector3(0f, trunk.height * .5f, 0f); }
        }

        public string Chop(PlayerBag bag)
        {
            if (IsStump) return Lang.T("tree.stump");
            if (hits == 1 && (!bag || bag.Space < logs)) return Lang.F("tree.bag_full", logs);
            if (!Lifted) Lift();
            Wildlife.Alert(foot, 10f, WildlifeStimulus.ToolImpact);
            hits = Mathf.Max(hits == 1 || bag && bag.Space >= logs ? 0 : 1, hits - PlayerBuffs.Blows); feedback = 1f;
            if (!IsStump) return Lang.F("tree.chop", hits);
            bag.Add(Items.Wood, logs);
            Topple(bag.transform.position, bag.GetComponent<VillageToolAudio>());
            Shape();
            if (Chunk) Chunk.Felled(this);
            return Lang.F("tree.felled", logs);
        }
        /// <summary>Grown back: whole again, drawn in the flora mesh.</summary>
        public void Regrow() { hits = Blows; Drop(); Shape(); }

        // Takes the tree out of the flora mesh into a model of its own.
        void Lift()
        {
            if (!model)
            {
                var go = new GameObject("Chopped tree", typeof(MeshFilter), typeof(MeshRenderer));
                model = go.transform; model.SetParent(transform, false);
                modelFilter = go.GetComponent<MeshFilter>(); modelRenderer = go.GetComponent<MeshRenderer>();
            }
            WorldStreamer streamer = WorldStreamer.Active;
            if (streamer && streamer.kit) { modelFilter.sharedMesh = streamer.TreeMesh(Chunk, Index); modelRenderer.sharedMaterial = streamer.kit.flora; }
            model.SetPositionAndRotation(foot, standing); model.localScale = Vector3.one * scale;
            model.gameObject.SetActive(true);
            Lifted = true; enabled = true;
            if (Chunk) Chunk.RebuildFlora();
        }
        // Back into the flora mesh (or gone, for a stump that has finished falling).
        void Drop()
        {
            fallClock = -1f; FallAngle = 0f; feedback = 0f; landed = clearing = false;
            if (model) model.gameObject.SetActive(false);
            // Standing in the flora mesh, it has nothing to do each frame.
            Lifted = false; enabled = false;
        }

        void Update()
        {
            if (!Lifted || !model) return;
            if (Felling) { Fall(Time.deltaTime); return; }
            feedback = Mathf.MoveTowards(feedback, 0f, Time.deltaTime * 3f);
            model.localScale = Vector3.one * scale * (1f + Mathf.Sin(feedback * 18f) * feedback * .035f);
        }
        void Topple(Vector3 woodcutter, VillageToolAudio audio)
        {
            Vector3 away = Vector3.ProjectOnPlane(foot - woodcutter, Vector3.up);
            away = away.sqrMagnitude > .0001f ? away.normalized : Vector3.forward;
            fallAxis = Vector3.Cross(Vector3.up, away);
            // It hinges on the far lip of the cut, so the trunk rolls off the stump instead of through it.
            hinge = foot + Vector3.up * ChoppableTree.StumpHeight + away * .3f * scale;
            model.localScale = Vector3.one * scale;
            sound = audio;
            if (sound) sound.PlayTreeCreak();
            Wildlife.Alert(foot, 16f, WildlifeStimulus.TreeFall);
            fallClock = 0f; landed = clearing = false;
        }
        void Fall(float deltaTime)
        {
            fallClock += deltaTime;
            float t = fallClock / FallTime, after = fallClock - FallTime;
            FallAngle = t < 1f ? LandAngle * t * t : LandAngle - 7f * Mathf.Sin(Mathf.Clamp01(after / .4f) * Mathf.PI);
            Quaternion turn = Quaternion.AngleAxis(FallAngle, fallAxis);
            model.SetPositionAndRotation(hinge + turn * (foot - hinge), turn * standing);
            if (t >= 1f && !landed)
            {
                landed = true; landedCentre = modelRenderer.bounds.center;
                if (sound) sound.PlayTreeFall();
                WorldStreamer.Active?.Leaves(modelRenderer.bounds, modelFilter.sharedMesh, 46, 2.6f);
            }
            if (!landed || after < LieTime) return;
            if (!clearing) { clearing = true; WorldStreamer.Active?.Leaves(modelRenderer.bounds, modelFilter.sharedMesh, 18, 1.2f); if (sound) sound.PlayLogs(); }
            // The fallen tree gathers itself in towards its own middle and is gone, leaving the stump.
            float gone = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((after - LieTime) / .8f));
            Vector3 lying = hinge + turn * (foot - hinge);
            model.localScale = Vector3.one * scale * (1f - gone);
            model.position = landedCentre + (lying - landedCentre) * (1f - gone);
            if (gone >= 1f) Drop();
        }
    }
}
