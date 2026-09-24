using UnityEngine;

namespace CozyQuest
{
    /// <summary>Something lying on the ground that can be picked up again: a tool, the seed pouch, or a stack from the
    /// bag. It is tossed from the wanderer's hands, lands, and then rocks gently so it catches the eye.</summary>
    public sealed class GroundItem : MonoBehaviour, IInteractable
    {
        [Tooltip("A bag item's name. Empty for a tool.")] public string item;
        public bool isTool;
        public ToolKind tool;
        public int amount = 1;
        public Transform model;
        Vector3 from, to;
        float toss = 1f, phase;
        const float TossTime = .38f;

        public string Name => isTool ? (tool == ToolKind.Seeds ? "turnip seeds" : tool.ToString().ToLowerInvariant()) : item.ToLowerInvariant();
        public string Prompt => "Press {Use} to pick up the " + Name + (amount > 1 ? "  ×" + amount : "");
        public bool CanInteract(VillagePlayer player) => player && toss >= 1f;
        public void Interact(VillagePlayer player)
        {
            if (!player) return;
            if (isTool)
            {
                var belt = player.GetComponent<PlayerToolbelt>();
                if (!belt || !belt.Receive(new ToolStack { kind = tool, amount = amount })) { belt?.Say("No room for the " + Name + ". Empty a slot first."); return; }
                VillageSounds.Play(tool == ToolKind.Seeds ? Sfx.BagRustle : Sfx.Equip, .8f);
                Destroy(gameObject);
                return;
            }
            int taken = player.Bag ? player.Bag.Add(item, amount) : 0;
            if (taken == 0) { player.GetComponent<PlayerToolbelt>()?.Say("Your bag is full."); return; }
            VillageSounds.Play(Sfx.BagRustle, .7f);
            amount -= taken;
            if (amount <= 0) Destroy(gameObject);
        }

        /// <summary>Throws the item from the hands to where it lands.</summary>
        public void Toss(Vector3 start, Vector3 end)
        {
            from = start; to = end; toss = 0f;
            transform.position = start;
            phase = Random.value * 6f;
        }
        void Update()
        {
            if (toss < 1f)
            {
                toss = Mathf.Min(1f, toss + Time.deltaTime / TossTime);
                transform.position = Vector3.Lerp(from, to, toss) + Vector3.up * (Mathf.Sin(toss * Mathf.PI) * .35f);
                if (toss >= 1f) VillageSounds.Play(Sfx.Land, .25f, 1.3f);
            }
            if (!model) return;
            // A slow rock and a small lift, so a dropped thing is easy to spot in the grass.
            phase += Time.deltaTime;
            float settle = toss >= 1f ? 1f : 0f;
            model.localPosition = Vector3.up * ((.02f + Mathf.Sin(phase * 2.2f) * .015f) * settle);
            model.localRotation = Quaternion.Euler(0f, phase * 25f, Mathf.Sin(phase * 1.6f) * 4f * settle);
        }
    }
}
