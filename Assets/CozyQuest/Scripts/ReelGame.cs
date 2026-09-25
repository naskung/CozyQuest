using UnityEngine;

namespace CozyQuest
{
    /// <summary>Reeling in: the fish darts up and down a bar; holding {Tool} lifts a catch zone, letting go lets it fall.
    /// While the zone covers the fish the catch meter fills; while it does not, it drains. Full, the fish is landed;
    /// empty, it gets away. Keeping the fish in the zone the whole time is a perfect catch, worth a star.</summary>
    public sealed class ReelGame
    {
        public float Fish { get; private set; } = .5f;
        public float Zone { get; private set; }
        public float Size { get; private set; }
        public float Progress { get; private set; } = .3f;
        public bool Perfect { get; private set; } = true;
        public bool Over => Progress <= 0f || Progress >= 1f;
        public bool Caught => Progress >= 1f;
        readonly int difficulty;
        readonly System.Random rng;
        float target = .5f, zoneSpeed, nextTurn;
        public ReelGame(int difficulty, int seed)
        {
            this.difficulty = Mathf.Clamp(difficulty, 1, 5);
            rng = new System.Random(seed);
            Size = .34f - .035f * this.difficulty;
            Zone = .5f - Size * .5f;
        }
        public bool Covers => Fish >= Zone && Fish <= Zone + Size;
        /// <summary>One step of the fight. Returns true while it goes on.</summary>
        public bool Step(bool holding, float dt)
        {
            if (Over) return false;
            // The fish picks somewhere new to swim now and then, sooner and further the harder it fights.
            nextTurn -= dt;
            if (nextTurn <= 0f)
            {
                nextTurn = Mathf.Lerp(1.4f, .55f, (difficulty - 1) / 4f) * (.6f + (float)rng.NextDouble() * .8f);
                float reach = Mathf.Lerp(.25f, .7f, (difficulty - 1) / 4f);
                target = Mathf.Clamp01(Fish + ((float)rng.NextDouble() * 2f - 1f) * reach);
            }
            Fish = Mathf.MoveTowards(Fish, target, dt * (.18f + .1f * difficulty));
            zoneSpeed += (holding ? 2.4f : -2f) * dt;
            zoneSpeed = Mathf.Clamp(zoneSpeed, -1.2f, 1.2f);
            Zone += zoneSpeed * dt;
            if (Zone < 0f) { Zone = 0f; zoneSpeed = Mathf.Max(0f, zoneSpeed) * .3f; }
            if (Zone > 1f - Size) { Zone = 1f - Size; zoneSpeed = Mathf.Min(0f, zoneSpeed) * .3f; }
            if (Covers) Progress += dt * .3f;
            else { Progress -= dt * (.2f + .03f * difficulty); Perfect = false; }
            Progress = Mathf.Clamp01(Progress);
            return !Over;
        }
    }
}
