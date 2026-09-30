using UnityEngine;

namespace CozyQuest
{
    /// <summary>A wild berry bush grown by a streamed chunk. It is drawn in its chunk's flora mesh (laden with berries, or
    /// bare once picked or out of season) and is only this reach, pooled like the chunk's trees. {Use} picks it: a
    /// handful of berries into the bag, and a scratch from the thorny ones for bare hands. Its chunk remembers the day it
    /// was picked until it has fruited again.</summary>
    public sealed class BerryBush : MonoBehaviour, IInteractable
    {
        public WorldChunk Chunk { get; private set; }
        public string Id { get; private set; }
        public BerryKind Kind { get; private set; }
        /// <summary>Where it stands in its chunk's layout.</summary>
        public int Index { get; private set; }
        /// <summary>The day it was last picked, or -1.</summary>
        public int PickedOn { get; private set; } = -1;
        public bool Picked => PickedOn >= 0;
        /// <summary>Berries on it now: not picked since it last fruited, and in its season.</summary>
        public bool Ripe => Kind != null && !Picked && Kind.InSeason(VillageClock.CurrentSeason);
        SphereCollider reach;
        CapsuleCollider body;

        void Awake()
        {
            reach = GetComponent<SphereCollider>();
            if (!reach) reach = gameObject.AddComponent<SphereCollider>();
            reach.isTrigger = true; reach.center = new Vector3(0f, .45f, 0f); reach.radius = .8f;
            body = GetComponent<CapsuleCollider>();
            if (!body) body = gameObject.AddComponent<CapsuleCollider>();
        }
        /// <summary>Stands this pooled reach where a chunk's berry bush grows, solid as far as its laden
        /// <paramref name="look"/> reaches.</summary>
        public void Plant(WorldChunk chunk, int index, string id, BerryKind kind, Vector3 at, float yaw, float scale, int pickedOn, Mesh look)
        {
            Chunk = chunk; Index = index; Id = id; Kind = kind; PickedOn = pickedOn;
            transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            transform.localScale = Vector3.one * scale;
            body.enabled = Solidity.Fit(body, look, scale);
        }
        /// <summary>Back to the pool.</summary>
        public void Clear() { Chunk = null; Id = null; Kind = null; PickedOn = -1; }
        /// <summary>Fruited again since it was picked (a new day has come): true when it changed.</summary>
        public bool Regrow(int today)
        {
            if (!Picked || Kind == null || today < PickedOn + Kind.regrowDays) return false;
            PickedOn = -1;
            return true;
        }

        public string Name => Kind != null ? Berries.BushName(Kind) : "";
        public string Prompt
        {
            get
            {
                if (Kind == null) return "";
                if (Ripe) return Lang.F(Kind.thorny ? "berry.pick_thorny" : "berry.pick", Goods.Name(Kind.id));
                if (Picked) return Lang.F("berry.picked", Name, Mathf.Max(1, PickedOn + Kind.regrowDays - WorldStreamer.Today));
                return Lang.F("berry.out_of_season", Name);
            }
        }
        public bool CanInteract(VillagePlayer player) => player && Kind != null && Chunk;
        public void Interact(VillagePlayer player) => Pick(player);
        /// <summary>Picks the bush into the wanderer's bag. Returns how many berries were picked.</summary>
        public int Pick(VillagePlayer player)
        {
            var belt = player ? player.GetComponent<PlayerToolbelt>() : null;
            if (!player || Kind == null) return 0;
            if (!Ripe) { belt?.Refuse(Prompt); return 0; }
            // Rested hands pick a little more.
            int count = Random.Range(Kind.least, Kind.most + 1) + (PlayerBuffs.HarvestStars > 0 ? 1 : 0);
            int taken = player.Bag ? player.Bag.Add(Kind.Item, count) : 0;
            if (taken == 0) { belt?.Refuse(Lang.T("bag.full")); return 0; }
            PickedOn = WorldStreamer.Today;
            if (Chunk) Chunk.Picked(this);
            VillageSounds.PlayAt(Sfx.Leaves, transform.position, .55f, 1.15f);
            VillageSounds.Play(Sfx.Harvest, .5f, 1.2f);
            Wildlife.Alert(transform.position, 4f, WildlifeStimulus.ToolImpact);
            // What was picked shows in the pickup feed as it goes into the bag.
            belt?.Say(Lang.F("berry.got", taken, Goods.Name(Kind.id)));
            // Thorns scratch bare hands; gloves keep them off.
            var wardrobe = player.GetComponent<Wardrobe>();
            if (Kind.thorny && (!wardrobe || string.IsNullOrEmpty(wardrobe.gloves)) && PlayerVitals.Active)
            {
                PlayerVitals.Active.Harm(Berries.Scratch);
                belt?.Notify(Lang.T("berry.scratched"));
            }
            return taken;
        }
    }
}
