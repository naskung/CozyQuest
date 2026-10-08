using UnityEngine;

namespace CozyQuest
{
    /// <summary>A tree grown by a streamed chunk. Standing, it is drawn as part of its chunk's one flora mesh and is only
    /// this collider; the first blow of the axe lifts it out into a model of its own, so it can shake under the blows
    /// and topple the way a village tree does, breaking up into two or three logs where it lands. Felled, it leaves a
    /// stump in the flora mesh and its chunk remembers the day, until it has grown back. The shovel digs the stump out
    /// (two strikes, a log): then nothing stands there until the tree grows back, or ever again when it stood inside a
    /// homestead's claim (<see cref="HomesteadClaim"/>; its chunk remembers that for good).</summary>
    public sealed class ChunkTree : MonoBehaviour, IChoppable
    {
        public int hits = 3, logs = 2;
        public const int RegrowDays = 3, Blows = 3, StumpDigs = 2;
        public const float FallTime = 1.2f, LandAngle = 80f;
        public string Id { get; private set; }
        public WorldChunk Chunk { get; private set; }
        /// <summary>Where it stands in its chunk's layout.</summary>
        public int Index { get; private set; }
        public bool IsStump => hits <= 0;
        public int Hits => hits;
        public bool DugOut { get; private set; }
        int stumpLeft = StumpDigs;
        /// <summary>Drawn on its own (being chopped, or falling) rather than in the chunk's flora mesh.</summary>
        public bool Lifted { get; private set; }
        public bool Felling => fallClock >= 0f;
        public float FallAngle { get; private set; }
        CapsuleCollider trunk;
        Mesh look, stumpLook;
        Transform model;
        MeshFilter modelFilter;
        MeshRenderer modelRenderer;
        Vector3 foot, hinge, fallAxis, landedCentre, away;
        Quaternion standing;
        float scale, height, feedback, fallClock = -1f;
        bool landed, clearing;
        VillageToolAudio sound;
        int pieces;
        PlayerBag cutter;
        /// <summary>How many logs the tree being felled breaks into.</summary>
        public int Pieces => pieces;

        void Awake()
        {
            trunk = GetComponent<CapsuleCollider>();
            if (!trunk) trunk = gameObject.AddComponent<CapsuleCollider>();
        }
        /// <summary>Stands this pooled collider where a chunk's tree grows.</summary>
        public void Plant(WorldChunk chunk, int index, string id, Vector3 at, float yaw, float size, float tall, bool stump, Mesh look = null, Mesh stumpLook = null, bool dug = false)
        {
            Chunk = chunk; Index = index; Id = id; this.look = look; this.stumpLook = stumpLook;
            foot = at; scale = size; height = tall;
            standing = Quaternion.Euler(0f, yaw, 0f);
            transform.SetPositionAndRotation(at, standing);
            hits = stump || dug ? 0 : Blows;
            DugOut = dug; stumpLeft = StumpDigs;
            Drop();
            Shape();
        }
        /// <summary>Back to the pool: nothing shown, nothing falling.</summary>
        public void Clear()
        {
            // Put away while it was still falling (its chunk let go): its logs still drop.
            if (Felling && !clearing) Split();
            Drop(); Chunk = null; Id = null;
        }
        // The trunk, and as far round it as the crown and the low branches reach at body height (a fir's skirts); the stump
        // as big as it is drawn.
        void Shape()
        {
            // Dug out, nothing stands there to bump into or to strike.
            trunk.enabled = !DugOut;
            trunk.direction = 1;
            if (IsStump) { if (!Solidity.Fit(trunk, stumpLook, scale, .3f * scale)) { trunk.radius = .3f * scale; trunk.height = .6f * scale; trunk.center = new Vector3(0f, .2f, 0f); } return; }
            float top = Mathf.Max(2.4f, height * .6f);
            if (!Solidity.Fit(trunk, look, scale, .3f * scale)) { trunk.radius = .3f * scale; trunk.height = top; trunk.center = new Vector3(0f, top * .5f, 0f); return; }
            // Still as tall as the trunk was, for whatever looks for it up there.
            float bottom = trunk.center.y - trunk.height * .5f; top = Mathf.Max(top, trunk.center.y + trunk.height * .5f);
            trunk.height = top - bottom; trunk.center = new Vector3(trunk.center.x, (top + bottom) * .5f, trunk.center.z);
        }

        public string Chop(PlayerBag bag)
        {
            if (IsStump) return Lang.T("tree.stump");
            if (!Lifted) Lift();
            Wildlife.Alert(foot, 10f, WildlifeStimulus.ToolImpact);
            hits = Mathf.Max(0, hits - PlayerBuffs.Blows); feedback = 1f;
            if (!IsStump) return Lang.F("tree.chop", hits);
            cutter = bag;
            pieces = Random.Range(logs, logs + 2);
            Topple(bag ? bag.transform.position : foot - Vector3.forward, bag ? bag.GetComponent<VillageToolAudio>() : null);
            Shape();
            if (Chunk) Chunk.Felled(this);
            return Lang.F("tree.felled", pieces);
        }
        /// <summary>Grown back: whole again, drawn in the flora mesh.</summary>
        public void Regrow() { hits = Blows; DugOut = false; stumpLeft = StumpDigs; Drop(); Shape(); }

        /// <summary>One strike of the shovel at the stump: two take it out, roots and all, with a log for the wood in it.</summary>
        public string DigStump(PlayerBag bag, bool forGood, out bool done)
        {
            done = false;
            if (!IsStump || Felling) return Lang.T("stump.fell_first");
            if (DugOut) return Lang.T("stump.none");
            Wildlife.Alert(foot, 8f, WildlifeStimulus.ToolImpact);
            if (--stumpLeft > 0) return Lang.F("stump.dig", stumpLeft);
            done = true; DugOut = true;
            Shape();
            // The log tossed out of the hole away from the digger, so it lies there to be gathered.
            Vector3 away = bag ? Vector3.ProjectOnPlane(foot - bag.transform.position, Vector3.up) : transform.right;
            away = away.sqrMagnitude > .01f ? away.normalized : Vector3.forward;
            if (GroundItems.Active) GroundItems.Active.Scatter(Items.Wood, "log", foot + Vector3.up * .5f, foot + away * 1.1f, Random.Range(0f, 360f));
            else bag?.Add(Items.Wood, 1);
            if (Chunk) Chunk.DugOut(this, forGood);
            return Lang.T(forGood ? "stump.out_claimed" : "stump.out");
        }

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
            away = Vector3.ProjectOnPlane(foot - woodcutter, Vector3.up);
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
            if (!landed || after < ChoppableTree.SplitDelay) return;
            // It breaks up: a puff of leaves, the logs roll out along where the trunk lay, and the rest is gone.
            if (!clearing) { clearing = true; WorldStreamer.Active?.Leaves(modelRenderer.bounds, modelFilter.sharedMesh, 30, 1.6f); if (sound) sound.PlayLogs(); Split(); }
            float gone = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((after - ChoppableTree.SplitDelay) / .35f));
            Vector3 lying = hinge + turn * (foot - hinge);
            model.localScale = Vector3.one * scale * (1f - gone);
            model.position = landedCentre + (lying - landedCentre) * (1f - gone);
            if (gone >= 1f) Drop();
        }
        // The logs, one for each wood the tree gives, along the line its trunk fell.
        void Split()
        {
            if (!GroundItems.Active) { cutter?.Add(Items.Wood, pieces); return; }
            float length = Mathf.Clamp(height * .5f, 3.6f, 4.8f), step = Mathf.Max(1.3f, length / Mathf.Max(1, pieces));
            float yaw = Quaternion.LookRotation(away).eulerAngles.y;
            Vector3 side = Vector3.Cross(Vector3.up, away);
            for (int i = 0; i < pieces; i++)
            {
                Vector3 at = foot + away * (1f + i * step) + side * Random.Range(-.4f, .4f);
                GroundItems.Active.Scatter(Items.Wood, "log", at + Vector3.up * .5f, at, yaw + Random.Range(-28f, 28f));
            }
        }
    }
}
