using UnityEngine;

namespace CozyQuest
{
    /// <summary>An imported CC0 animal or monster (Quaternius) living round one spot: on the ground it rests and ambles to a
    /// nearby point now and then; in the air it circles overhead. It turns to where it is going before it sets off, eases
    /// into its pace and out of it, and its walk plays as fast as it goes (Manas, 2026-10-01: the dog and cat "walk
    /// strangely"), so its feet keep to the ground. A dog may tag along after the wanderer and trot back home; a cat keeps
    /// its distance. No physics and no colliders: it is scenery that moves. The village's own wildlife (Wildlife) is
    /// separate and unchanged.</summary>
    public sealed class AmbientCreature : MonoBehaviour
    {
        [Tooltip("How far from where it was put it wanders (or the radius it circles, flying).")] public float roam = 2f;
        [Tooltip("Metres a second.")] public float pace = .8f;
        [Tooltip("Circles overhead instead of walking.")] public bool flies;
        public Animator animator;
        [Tooltip("How fast its walk carries it at this size when played at its own speed, in metres a second: the walk is "
            + "played faster or slower to keep its feet on the ground.")] public float stride = .8f;
        [Tooltip("Seconds it rests between ambles, least and most.")] public Vector2 rest = new Vector2(2.5f, 7f);
        [Tooltip("Tags along after the wanderer when they come near (a dog), and goes home when they are far.")] public bool follows;
        [Tooltip("Keeps a little way off the wanderer (a cat).")] public bool shy;
        public static readonly int MovingId = Animator.StringToHash("Moving");
        public float Travelled { get; private set; }
        Vector3 home, goal;
        float wait, angle, speed;
        bool going;
        Transform wanderer;

        void Start()
        {
            home = transform.position;
            goal = home;
            wait = Random.Range(1f, 4f);
            angle = Random.Range(0f, Mathf.PI * 2f);
            if (!animator) animator = GetComponentInChildren<Animator>();
            if (animator && flies) animator.SetBool(MovingId, true);
            var player = FindAnyObjectByType<VillagePlayer>();
            if (player) wanderer = player.transform;
        }
        void Update()
        {
            if (flies) { Fly(); return; }
            float dt = Time.deltaTime, want = 0f;
            Choose(dt);
            if (going)
            {
                Vector3 to = goal - transform.position; to.y = 0f;
                float left = to.magnitude;
                if (left < .08f) { going = false; wait = Random.Range(rest.x, rest.y); }
                else
                {
                    // Turn first, then go: it sets off once it faces near enough the way.
                    Quaternion facing = Quaternion.LookRotation(to / left);
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, facing, 220f * dt);
                    float off = Quaternion.Angle(transform.rotation, facing);
                    float hurry = follows && wanderer && Flat(wanderer.position - transform.position) > 3.5f ? 1.7f : 1f;
                    want = off < 35f ? pace * hurry * Mathf.Clamp01(left / .6f + .25f) : 0f;
                }
            }
            // Eased in and out of its pace.
            speed = Mathf.MoveTowards(speed, want, (want > speed ? 2.5f : 4f) * dt);
            if (speed > .01f)
            {
                Vector3 step = transform.forward * speed * dt;
                Vector3 next = transform.position + step;
                if (Solidity.Clear(transform.position, next, .18f, .5f) && Open(next))
                {
                    transform.position = next; Travelled += step.magnitude;
                    if (Solidity.Floor(next, RaisedGround.Highest, 1f, RaisedGround.Highest, out float y)) transform.position = new Vector3(next.x, y, next.z);
                }
                else { going = false; speed = 0f; wait = Random.Range(.5f, 1.5f); }
            }
            if (animator)
            {
                bool moving = speed > .05f;
                animator.SetBool(MovingId, moving);
                animator.speed = moving ? Mathf.Clamp(speed / Mathf.Max(stride, .05f), .4f, 3.2f) : 1f;
            }
        }
        /// <summary>Where it goes next: after the wanderer (a dog, when they are near), away from them (a cat, when they come
        /// close), or after a rest somewhere about its home it can walk to straight.</summary>
        void Choose(float dt)
        {
            Vector3 at = transform.position;
            if (wanderer)
            {
                Vector3 them = wanderer.position; float apart = Flat(them - at);
                if (follows && apart < 7f && Flat(them - home) < 14f)
                {
                    // After them only where it can trot straight there (not over the river after them on the bridge).
                    Vector3 to = them + (at - them).normalized * 1.6f;
                    if (apart <= 2.4f) { if (going && apart < 1.8f) going = false; return; }
                    if (Way(at, to)) { Head(to); return; }
                }
                if (shy && apart < 1.3f)
                {
                    Vector3 away = at - them; away.y = 0f;
                    if (away.sqrMagnitude < .01f) away = transform.forward;
                    Vector3 to = at + away.normalized * 1.8f;
                    if (Way(at, to)) { Head(to); return; }
                }
            }
            if (going) return;
            if (wait > 0f) { wait -= dt; return; }
            // Back home first when it has strayed (after the wanderer), else somewhere about home.
            if (Flat(at - home) > roam * 1.5f) { Head(home); return; }
            for (int tries = 0; tries < 6; tries++)
            {
                Vector2 r = Random.insideUnitCircle * roam;
                Vector3 next = home + new Vector3(r.x, 0f, r.y); next.y = at.y;
                if (Flat(next - at) > .6f && Way(at, next) && Solidity.Room(next, .18f, .5f)) { Head(next); return; }
            }
            wait = Random.Range(.8f, 2f);
        }
        void Head(Vector3 to) { goal = to; going = true; }
        // Never into water, up a wall or through anything solid: the village's ground map where there is one (TownLife).
        static bool Open(Vector3 at) => !TownLife.Active || TownLife.Active.Walkable(at);
        static bool Way(Vector3 from, Vector3 to) => TownLife.Active ? TownLife.Active.Straight(from, to, false, .18f, .5f) : Solidity.Clear(from, to, .18f, .5f);
        static float Flat(Vector3 v) => Mathf.Sqrt(v.x * v.x + v.z * v.z);
        // A slow, banking circle, gently rising and falling.
        void Fly()
        {
            angle += pace / Mathf.Max(roam, .1f) * Time.deltaTime;
            Vector3 next = home + new Vector3(Mathf.Cos(angle) * roam, Mathf.Sin(angle * .7f) * .6f, Mathf.Sin(angle) * roam);
            Vector3 heading = next - transform.position;
            Travelled += heading.magnitude;
            transform.position = next;
            if (heading.sqrMagnitude > 1e-6f) transform.rotation = Quaternion.LookRotation(heading.normalized) * Quaternion.Euler(0f, 0f, -18f);
        }
    }
}
