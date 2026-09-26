using UnityEngine;

namespace CozyQuest
{
    /// <summary>Something lying on the ground that can be picked up again: a tool, the seed pouch, or a stack from the
    /// bag. It is tossed from the wanderer's hands and lands, then lies still where it fell. Picked up, the
    /// wanderer bends down for it and the hand carries it into the bag, or a tool to where it rides on the body.</summary>
    public sealed class GroundItem : MonoBehaviour, IInteractable
    {
        [Tooltip("A bag item's name. Empty for a tool.")] public string item;
        public bool isTool;
        public ToolKind tool;
        public int amount = 1;
        [Tooltip("For a seed pouch: the crop it grows.")] public string crop;
        [Tooltip("For fertiliser: what it does.")] public FertiliserMix mix;
        public Transform model;
        Vector3 from, to;
        float toss = 1f;
        const float TossTime = .38f;
        // Being picked up: whose hand, which pick-up, and where it is going.
        VillagePlayer collector;
        int ticket;
        Transform stash, shape;
        Vector3 groundAt, heldOffset;
        Quaternion heldTurn;
        bool collecting, fitsStash, grabbed, arrived;

        public string Name => isTool ? (belt ? belt.ItemLabel(new ToolStack { kind = tool, crop = crop, mix = mix }) : tool.ToString())
            : Items.Label(item, GroundItems.Active ? GroundItems.Active.crops : null);
        public string Prompt => Lang.F("ground.pick_up", Name) + (amount > 1 && !(isTool && tool == ToolKind.WateringCan) ? "  ×" + amount : "");
        PlayerToolbelt belt;
        /// <summary>Landed and lying still, not being picked up: what a save keeps.</summary>
        public bool Resting => toss >= 1f && !collecting;
        public bool CanInteract(VillagePlayer player)
        {
            if (player && !belt) belt = player.GetComponent<PlayerToolbelt>();
            return player && toss >= 1f && !collecting;
        }
        public void Interact(VillagePlayer player)
        {
            if (!player || collecting) return;
            // What is picked up is counted at once; the bending down and putting away that follows is what it looks like.
            if (isTool)
            {
                belt = player.GetComponent<PlayerToolbelt>();
                if (!belt || !belt.Receive(new ToolStack { kind = tool, amount = amount, crop = crop, mix = mix }, out bool onBody)) { belt?.Say(Lang.F("ground.no_room", Name)); return; }
                Vector3 grab = Vector3.zero;
                Transform rides = onBody ? belt.StashFor(tool, out grab) : null;
                Collect(player, rides, grab, onBody && tool != ToolKind.Seeds);
                return;
            }
            int taken = player.Bag ? player.Bag.Add(item, amount) : 0;
            if (taken == 0) { player.GetComponent<PlayerToolbelt>()?.Say(Lang.T("bag.full")); return; }
            amount -= taken;
            // Only part of a stack fitted: the wanderer still reaches for it, and the rest stays where it lies.
            if (amount > 0) { player.PickUp(transform.position, null, Vector3.zero, null); return; }
            Collect(player, null, Vector3.zero, false);
        }
        void Collect(VillagePlayer player, Transform rides, Vector3 grab, bool fits)
        {
            collector = player; stash = rides; fitsStash = fits && rides;
            ticket = player.PickUp(transform.position + Vector3.up * .06f, rides, grab, fitsStash ? tool : (ToolKind?)null);
            collecting = true; grabbed = arrived = false;
            groundAt = model ? model.position : transform.position;
            shape = model && model.childCount > 0 ? model.GetChild(0) : model;
        }

        /// <summary>Throws the item from the hands to where it lands.</summary>
        public void Toss(Vector3 start, Vector3 end)
        {
            from = start; to = end; toss = 0f;
            transform.position = start;
        }
        void Update()
        {
            if (collecting) return;
            if (toss >= 1f) return;
            toss = Mathf.Min(1f, toss + Time.deltaTime / TossTime);
            transform.position = Vector3.Lerp(from, to, toss) + Vector3.up * (Mathf.Sin(toss * Mathf.PI) * .35f);
            if (toss >= 1f) VillageSounds.Play(Sfx.Land, .25f, 1.3f);
        }
        // After the hand has been posed for the frame: the thing lifts into the palm as the hand gets there, rides in it,
        // and either shrinks into the bag or settles exactly where the tool rides on the body.
        void LateUpdate()
        {
            if (!collecting) return;
            if (!collector || !collector.PickingUp || collector.PickupTicket != ticket || !model) { Destroy(gameObject); return; }
            float t = collector.PickupClock;
            Vector3 palm = collector.HoldingPalm;
            if (t < VillageWalkAnimation.ReachTime)
            {
                model.position = Vector3.Lerp(groundAt, palm, Mathf.SmoothStep(.55f, 1f, t / VillageWalkAnimation.ReachTime));
                return;
            }
            if (!grabbed)
            {
                grabbed = true;
                heldOffset = shape.position - model.position; heldTurn = shape.rotation;
                VillageSounds.Play(isTool ? Sfx.Leaves : Sfx.Harvest, .35f, 1.2f);
            }
            model.position = palm;
            float u = Mathf.Clamp01((t - VillageWalkAnimation.ReachTime) / (VillageWalkAnimation.HoldTime + VillageWalkAnimation.StowAwayTime));
            if (fitsStash)
            {
                float w = Mathf.SmoothStep(.3f, 1f, u);
                shape.SetPositionAndRotation(Vector3.Lerp(palm + heldOffset * (1f - u), stash.position, w), Quaternion.Slerp(heldTurn, stash.rotation, w));
                shape.localScale = Vector3.one * Mathf.Lerp(1f, stash.localScale.y, w);
            }
            else model.localScale = Vector3.one * (1f - Mathf.SmoothStep(.65f, 1f, u));
            if (!arrived && u >= .95f)
            {
                arrived = true;
                if (isTool && tool != ToolKind.Seeds) VillageSounds.Play(Sfx.Equip, .7f);
                else VillageSounds.Play(Sfx.BagRustle, .7f);
            }
        }
    }
}
