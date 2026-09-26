using UnityEngine;

namespace CozyQuest
{
    /// <summary>An imported CC0 animal or monster (Quaternius) living round one spot: on the ground it idles and ambles to
    /// a nearby point now and then; in the air it circles overhead. No physics and no colliders: it is scenery that moves.
    /// The village's own wildlife (Wildlife) is separate and unchanged.</summary>
    public sealed class AmbientCreature : MonoBehaviour
    {
        [Tooltip("How far from where it was put it wanders (or the radius it circles, flying).")] public float roam = 2f;
        [Tooltip("Metres a second.")] public float pace = .8f;
        [Tooltip("Circles overhead instead of walking.")] public bool flies;
        public Animator animator;
        public static readonly int MovingId = Animator.StringToHash("Moving");
        public float Travelled { get; private set; }
        Vector3 home, goal;
        float wait, angle;

        void Start()
        {
            home = transform.position;
            goal = home;
            wait = Random.Range(1f, 4f);
            angle = Random.Range(0f, Mathf.PI * 2f);
            if (!animator) animator = GetComponentInChildren<Animator>();
            if (animator && flies) animator.SetBool(MovingId, true);
        }
        void Update()
        {
            if (flies)
            {
                // A slow, banking circle, gently rising and falling.
                angle += pace / Mathf.Max(roam, .1f) * Time.deltaTime;
                Vector3 next = home + new Vector3(Mathf.Cos(angle) * roam, Mathf.Sin(angle * .7f) * .6f, Mathf.Sin(angle) * roam);
                Vector3 heading = next - transform.position;
                Travelled += heading.magnitude;
                transform.position = next;
                if (heading.sqrMagnitude > 1e-6f) transform.rotation = Quaternion.LookRotation(heading.normalized) * Quaternion.Euler(0f, 0f, -18f);
                return;
            }
            bool moving = false;
            if (wait > 0f) wait -= Time.deltaTime;
            else
            {
                Vector3 to = goal - transform.position; to.y = 0f;
                float step = pace * Time.deltaTime;
                if (to.magnitude <= step)
                {
                    wait = Random.Range(2.5f, 7f);
                    Vector2 r = Random.insideUnitCircle * roam;
                    goal = home + new Vector3(r.x, 0f, r.y);
                }
                else
                {
                    transform.position += to.normalized * step;
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), 1f - Mathf.Exp(-6f * Time.deltaTime));
                    Travelled += step; moving = true;
                    Vector3 at = transform.position;
                    if (Physics.Raycast(at + Vector3.up * RaisedGround.Highest, Vector3.down, out RaycastHit hit, RaisedGround.Highest + 1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                        && !hit.collider.GetComponentInParent<VillagePlayer>() && hit.normal.y > .6f) transform.position = new Vector3(at.x, hit.point.y, at.z);
                }
            }
            if (animator) animator.SetBool(MovingId, moving);
        }
    }
}
