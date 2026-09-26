using UnityEngine;

namespace CozyQuest
{
    /// <summary>A villager in the imported KayKit style: stands at their post and now and then gestures, strolls a round of
    /// points and pauses at each, or sits on the grass. Moved by hand (no physics, no colliders), feet on the ground or on
    /// the highland, so they never get in the wanderer's way or the play checks'.</summary>
    public sealed class VillageNpc : MonoBehaviour
    {
        public enum Mode { Stand, Stroll, Sit }
        public Mode mode;
        [Tooltip("The round a strolling villager walks, in world space; the first is where they start.")] public Vector3[] route = new Vector3[0];
        [Tooltip("Walking pace, in metres a second.")] public float pace = 1.3f;
        [Tooltip("Gestures (the Villager controller's Gesture numbers) this villager makes while standing or pausing.")] public int[] gestures = { 1 };
        public Animator animator;
        [Tooltip("The Villager controller's layer that holds the right arm steady for what is carried in it, while standing or walking "
            + "(1 a tool held forward, 2 a cup held up; 0 none). Gestures and sitting use the whole body.")] public int carryLayer;
        public static readonly int SpeedId = Animator.StringToHash("Speed"), SeatedId = Animator.StringToHash("Seated"),
            GestureId = Animator.StringToHash("Gesture"), ActId = Animator.StringToHash("Act");
        /// <summary>How far this villager has walked since they appeared, for the checks.</summary>
        public float Walked { get; private set; }
        public int Gestured { get; private set; }
        int leg;
        float wait, nextGesture, carry;

        void Start()
        {
            if (!animator) animator = GetComponentInChildren<Animator>();
            wait = Random.Range(.5f, 2f);
            nextGesture = Time.time + Random.Range(2f, 5f);
            if (animator) animator.SetBool(SeatedId, mode == Mode.Sit);
        }
        void Update()
        {
            if (!animator) return;
            float speed = 0f;
            if (mode == Mode.Stroll && route.Length > 1)
            {
                if (wait > 0f) wait -= Time.deltaTime;
                else
                {
                    Vector3 goal = route[leg], at = transform.position;
                    Vector3 to = new Vector3(goal.x - at.x, 0f, goal.z - at.z);
                    float step = pace * Time.deltaTime;
                    if (to.magnitude <= step)
                    {
                        transform.position = new Vector3(goal.x, at.y, goal.z);
                        leg = (leg + 1) % route.Length;
                        wait = Random.Range(1.5f, 4f);
                        Gesture();
                    }
                    else
                    {
                        transform.position = at + to.normalized * step;
                        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), 1f - Mathf.Exp(-8f * Time.deltaTime));
                        speed = pace; Walked += step;
                    }
                    Ground();
                }
            }
            else if (mode == Mode.Stand && Time.time > nextGesture) { Gesture(); nextGesture = Time.time + Random.Range(6f, 12f); }
            animator.SetFloat(SpeedId, speed, .1f, Time.deltaTime);
            if (carryLayer > 0 && carryLayer < animator.layerCount)
            {
                bool steady = animator.GetCurrentAnimatorStateInfo(0).IsName("Move") && !animator.IsInTransition(0);
                carry = Mathf.MoveTowards(carry, steady ? 1f : 0f, Time.deltaTime * 5f);
                animator.SetLayerWeight(carryLayer, carry);
            }
        }
        void Gesture()
        {
            if (gestures.Length == 0) return;
            animator.SetInteger(GestureId, gestures[Random.Range(0, gestures.Length)]);
            animator.SetTrigger(ActId);
            Gestured++;
        }
        // Feet on whatever is under them: the meadow, a path, the highland.
        void Ground()
        {
            Vector3 at = transform.position;
            if (Physics.Raycast(at + Vector3.up * RaisedGround.Highest, Vector3.down, out RaycastHit hit, RaisedGround.Highest + 1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && !hit.collider.GetComponentInParent<VillagePlayer>() && hit.normal.y > .6f)
                transform.position = new Vector3(at.x, hit.point.y, at.z);
        }
    }
}
