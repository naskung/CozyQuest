using UnityEngine;

namespace CozyQuest
{
    /// <summary>Something the wanderer lets fly (PlayerCombat): an arrow or a crossbow bolt (dropping a little, stuck where
    /// it lands for a moment), a bolt of magic (straight, bursting where it strikes), or the hand axe (spinning out and back
    /// to the hand). It strikes the first creature (Monster) it comes to; a wall, a tree or the ground stops it.</summary>
    public sealed class Projectile : MonoBehaviour
    {
        public Shot kind;
        [Tooltip("Metres a second, and how fast it drops (m/s²).")] public float speed = 22f, drop = 2f;
        [Tooltip("How near a creature's middle it strikes it.")] public float radius = .35f;
        [Tooltip("Degrees a second it turns over in flight (the thrown axe).")] public float spin;
        float damage, range, knock, travelled, stuckUntil = -1f, burst = -1f;
        Vector3 velocity, home, baseScale;
        bool returning;
        PlayerCombat by;
        /// <summary>How the last shot ended, and where (for the checks).</summary>
        public static string LastEnd { get; private set; } = "";

        /// <summary>A copy of the template let fly from a point along a direction.</summary>
        public static Projectile Fire(Projectile template, Vector3 from, Vector3 dir, float damage, float range, float knock, float size, PlayerCombat by)
        {
            Projectile p = Instantiate(template, from, Quaternion.LookRotation(dir));
            p.gameObject.SetActive(true);
            p.baseScale = template.transform.localScale * size;
            p.transform.localScale = p.baseScale;
            p.damage = damage; p.range = range; p.knock = knock; p.by = by;
            p.velocity = dir.normalized * p.speed; p.home = from;
            return p;
        }
        void Update()
        {
            float dt = Time.deltaTime;
            if (burst >= 0f)
            {
                // A bolt of magic bursting: swelling and gone.
                burst += dt;
                transform.localScale = baseScale * (1f + burst * 9f);
                if (burst > .18f) Destroy(gameObject);
                return;
            }
            if (stuckUntil > 0f) { if (Time.time > stuckUntil) Destroy(gameObject); return; }
            if (returning && by)
            {
                // The axe comes back to the hand.
                Vector3 hand = by.transform.position + Vector3.up * 1.1f;
                velocity = (hand - transform.position).normalized * speed;
                if (Vector3.Distance(hand, transform.position) < .6f) { Destroy(gameObject); return; }
            }
            velocity += Vector3.down * drop * dt;
            Vector3 from = transform.position, step = velocity * dt;
            // Whatever solid stands in the way (not the wanderer, nor anything one walks through).
            if (!returning && Physics.Raycast(from, step.normalized, out RaycastHit hit, step.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && !hit.collider.GetComponentInParent<VillagePlayer>())
            {
                transform.position = hit.point;
                // A straw man is struck where it is met (its post is solid, and the village's solid bodies stand apart from it;
                // a creature has nothing solid to meet).
                TrainingDummy met = hit.collider.GetComponentInParent<TrainingDummy>();
                if (!met) foreach (TrainingDummy d in TrainingDummy.All)
                    if (d && Vector2.Distance(new Vector2(d.transform.position.x, d.transform.position.z), new Vector2(hit.point.x, hit.point.z)) < d.radius + .4f) met = d;
                if (met) { met.Hit(damage, from); if (by) by.Struck(); }
                LastEnd = kind + " met " + hit.collider.name + " at " + hit.point.ToString("F1") + " after " + travelled.ToString("0.0") + " m";
                Stop(met ? .85f : .45f);
                return;
            }
            transform.position = from + step;
            travelled += step.magnitude;
            if (kind == Shot.Axe) transform.Rotate(Vector3.right, spin * dt, Space.Self);
            else if (velocity.sqrMagnitude > .01f) transform.rotation = Quaternion.LookRotation(velocity);
            if (!returning)
                foreach (Monster monster in Monster.All.ToArray())
                {
                    if (!monster || !monster.Alive) continue;
                    if (Vector3.Distance(monster.Centre, transform.position) > radius + monster.radius) continue;
                    monster.Hurt(damage, transform.position - velocity.normalized, knock);
                    if (by) by.Struck();
                    LastEnd = kind + " struck " + monster.name;
                    Stop(.85f);
                    return;
                }
            if (!returning)
                foreach (TrainingDummy dummy in TrainingDummy.All.ToArray())
                {
                    if (!dummy || Vector3.Distance(dummy.Centre, transform.position) > radius + dummy.radius + .3f) continue;
                    dummy.Hit(damage, transform.position - velocity.normalized);
                    if (by) by.Struck();
                    LastEnd = kind + " struck " + dummy.name;
                    Stop(.85f);
                    return;
                }
            if (travelled > range) { LastEnd = kind + " flew its range to " + transform.position.ToString("F1"); Stop(.3f); }
        }
        // Where it ends: the axe turns for home, magic bursts, an arrow stays stuck a moment (or falls, at the end of its flight);
        // each with its sound, louder on a creature or a straw man than on the ground.
        void Stop(float loud)
        {
            if (kind == Shot.Axe)
            {
                if (returning) return;
                returning = true;
                if (loud > .5f) VillageSounds.PlayAt(Sfx.HitBlade, transform.position, loud, .95f);
                VillageSounds.PlayAt(Sfx.Swing, transform.position, .4f, 1.3f);
                return;
            }
            if (kind == Shot.Magic) { burst = 0f; VillageSounds.PlayAt(Sfx.MagicHit, transform.position, Mathf.Max(loud, .6f)); return; }
            stuckUntil = Time.time + 2.5f;
            VillageSounds.PlayAt(Sfx.ArrowHit, transform.position, loud, kind == Shot.Bolt ? .9f : 1.05f);
        }
    }
}
