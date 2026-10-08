using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CozyQuest
{
    /// <summary>The wanderer's fighting (Manas, 2026-10-02: "basic attacks by left click only, each weapon's moves varied"):
    /// a click plays the weapon's next move (Weapons) — the combo runs on while each click comes before the last move has
    /// long finished, and a click near a move's end is kept for the next — turned to where the pointer is. When a move's
    /// blow lands, every creature (Monster) in its reach and arc is struck (a slam or a nova strikes all round where it
    /// lands); a shooting move lets fly an arrow, a bolt, a bolt of magic or the hand axe (Projectile), an arrow or a bolt
    /// taken from the bag each shot. Bare-handed, the wanderer fights with the fists.</summary>
    [RequireComponent(typeof(VillagePlayer))]
    public sealed class PlayerCombat : MonoBehaviour
    {
        [Tooltip("What flies (laid out and put away; copies of them fly): an arrow, a crossbow bolt, a bolt of magic, the hand axe.")]
        public Projectile arrow, bolt, magic, axe;
        VillagePlayer player; PlayerToolbelt belt; AnimatedWanderer animated; CharacterController body;
        /// <summary>How many moves have been played, and how many of their blows have struck something (for the checks).</summary>
        public int Moves { get; private set; }
        public int Landed { get; private set; }
        /// <summary>The weapon fought with last, and which move of its combo was played last.</summary>
        public WeaponType Weapon { get; private set; }
        public int Step { get; private set; } = -1;
        public WeaponMove Move => Weapon != null && Step >= 0 && Step < Weapon.moves.Length ? Weapon.moves[Step] : null;
        /// <summary>In the middle of a move.</summary>
        public bool Busy => Time.time < busyUntil;
        /// <summary>A click this close to a move's end is kept and played as the next; after a move, the combo runs on so long.</summary>
        public const float Buffer = .35f, Grace = .6f;
        float busyUntil, comboUntil;
        WeaponType queued; Vector3? queuedAim;

        void Awake()
        {
            player = GetComponent<VillagePlayer>();
            belt = GetComponent<PlayerToolbelt>();
            animated = GetComponent<AnimatedWanderer>();
            body = GetComponent<CharacterController>();
        }

        /// <summary>Plays the weapon's next move, turned to a point if one is given. Why not, if it cannot (no arrows),
        /// else null; a click in the middle of a move is kept for the next one.</summary>
        public string Attack(WeaponType weapon, Vector3? aim)
        {
            if (weapon == null || weapon.moves.Length == 0) return null;
            if (Busy)
            {
                if (busyUntil - Time.time <= Buffer) { queued = weapon; queuedAim = aim; }
                return null;
            }
            return Begin(weapon, aim);
        }
        void Update()
        {
            if (queued != null && !Busy)
            {
                WeaponType next = queued; queued = null;
                // Still in hand (or still bare-handed).
                WeaponType now = belt ? belt.SelectedWeapon ?? (belt.HasSelectedTool ? null : Weapons.Fists) : Weapons.Fists;
                if (now == next) { string why = Begin(next, queuedAim); if (why != null && belt) belt.Say(why); }
            }
        }
        string Begin(WeaponType weapon, Vector3? aim)
        {
            int step = weapon == Weapon && Time.time <= comboUntil ? (Step + 1) % weapon.moves.Length : 0;
            WeaponMove move = weapon.moves[step];
            // A bow or a crossbow shoots what is in the bag, one a shot.
            if ((move.shot == Shot.Arrow || move.shot == Shot.Bolt) && weapon.ammo != null)
            {
                PlayerBag bag = player ? player.Bag : null;
                if (!bag || bag.Count(weapon.ammo) <= 0) { VillageSounds.Play(Sfx.Bump, .3f); return Lang.F("weapon.no_ammo", Items.Name(weapon.ammo, null)); }
                bag.Take(weapon.ammo, 1);
            }
            Weapon = weapon; Step = step; Moves++;
            busyUntil = Time.time + move.time * .9f;
            comboUntil = Time.time + move.time + Grace;
            Transform model = player && player.model ? player.model : transform;
            if (aim.HasValue) player.FaceToward(aim.Value, move.time);
            animated?.Strike(move.act);
            // Its swing now (a blow, the axe hurled, a spell cast); a bow's or a crossbow's shot as it looses (Fire).
            if (move.shot != Shot.Arrow && move.shot != Shot.Bolt) VillageSounds.Play(weapon.swing, .6f, weapon.pitch);
            StartCoroutine(Run(weapon, move, aim));
            return null;
        }
        IEnumerator Run(WeaponType weapon, WeaponMove move, Vector3? aim)
        {
            float start = Time.time;
            foreach (float at in move.hits)
            {
                // Stepping in until the blow lands.
                while (Time.time - start < at)
                {
                    if (move.lunge > 0f && body && body.enabled && player && player.model)
                    {
                        Vector3 ahead = Vector3.ProjectOnPlane(player.model.forward, Vector3.up).normalized;
                        body.Move(ahead * move.lunge * Time.deltaTime / Mathf.Max(.05f, move.hits[0]));
                    }
                    yield return null;
                }
                if (move.shot != Shot.None) Fire(weapon, move, aim);
                else if (Strike(weapon, move) > 0) Landed++;
            }
        }
        /// <summary>The blow: every creature in reach and arc before the wanderer, and all round where a slam or nova lands.</summary>
        int Strike(WeaponType weapon, WeaponMove move)
        {
            Transform model = player && player.model ? player.model : transform;
            Vector3 at = transform.position, forward = Vector3.ProjectOnPlane(model.forward, Vector3.up).normalized;
            Vector3 burst = move.reach > 0f ? at + forward * move.reach * .75f : at;
            int hits = 0; bool bony = false;
            Vector3 struck = burst;
            foreach (Monster monster in Monster.All.ToArray())
            {
                if (!monster || !monster.Alive) continue;
                Vector3 to = monster.transform.position - at; to.y = 0f;
                float apart = to.magnitude;
                bool inArc = apart <= move.reach + monster.radius && (move.arc >= 360f || apart < .4f || Vector3.Angle(forward, to) <= move.arc * .5f);
                Vector3 fromBurst = monster.transform.position - burst; fromBurst.y = 0f;
                bool inBlast = move.blast > 0f && fromBurst.magnitude <= move.blast + monster.radius;
                if (!inArc && !inBlast) continue;
                monster.Hurt(weapon.damage * move.power * Random.Range(.85f, 1.15f), inBlast && !inArc ? burst : at, move.knock);
                if (hits == 0) struck = monster.Centre;
                bony |= monster.Bony;
                hits++;
            }
            foreach (TrainingDummy dummy in TrainingDummy.All.ToArray())
            {
                if (!dummy) continue;
                Vector3 to = dummy.transform.position - at; to.y = 0f;
                float apart = to.magnitude;
                bool inArc = apart <= move.reach + dummy.radius && (move.arc >= 360f || apart < .4f || Vector3.Angle(forward, to) <= move.arc * .5f);
                Vector3 fromBurst = dummy.transform.position - burst; fromBurst.y = 0f;
                if (!inArc && !(move.blast > 0f && fromBurst.magnitude <= move.blast + dummy.radius)) continue;
                dummy.Hit(weapon.damage * move.power * Random.Range(.85f, 1.15f), at);
                if (hits == 0) struck = dummy.Centre;
                hits++;
            }
            // The blow landing: the weapon's own sound, once however many it meets; metal on bone rings; a slam or a nova
            // lands with a heavy thud (or bursts, for magic) where it strikes.
            if (hits > 0)
            {
                VillageSounds.PlayAt(weapon.hit, struck, .85f, weapon.pitch);
                if (bony && weapon.hit == Sfx.HitBlade) VillageSounds.PlayAt(Sfx.Clang, struck, .5f, weapon.pitch);
            }
            if (move.blast > 0f)
            {
                bool magic = weapon.hit == Sfx.MagicHit;
                VillageSounds.PlayAt(magic ? Sfx.MagicHit : Sfx.HitBlunt, burst, .8f, .7f);
                if (!magic) VillageSounds.PlayAt(Sfx.RockBreak, burst, .5f, .7f);
            }
            return hits;
        }
        /// <summary>Lets fly what the move shoots, from the chest, at the creature nearest where it is aimed (or straight ahead).</summary>
        void Fire(WeaponType weapon, WeaponMove move, Vector3? aim)
        {
            Projectile template = move.shot switch { Shot.Arrow => arrow, Shot.Bolt => bolt, Shot.Magic => magic, Shot.Axe => axe, _ => null };
            if (!template) return;
            Transform model = player && player.model ? player.model : transform;
            Vector3 from = transform.position + Vector3.up * 1.15f + Vector3.ProjectOnPlane(model.forward, Vector3.up).normalized * .5f;
            Vector3 dir = Vector3.ProjectOnPlane(model.forward, Vector3.up).normalized;
            Vector3? mark = Target(from, dir, move.reach);
            if (mark.HasValue) dir = (mark.Value - from).normalized;
            float size = move.power > 1.5f ? 1.6f : 1f;
            Projectile.Fire(template, from, dir, weapon.damage * move.power * Random.Range(.9f, 1.1f), move.reach, move.knock, size, this);
            if (move.shot == Shot.Arrow || move.shot == Shot.Bolt) VillageSounds.Play(weapon.swing, .75f, weapon.pitch);
        }
        /// <summary>The middle of the creature (or straw man) nearest the line of a shot (within 18° of it and its range), for a
        /// little help aiming.</summary>
        static Vector3? Target(Vector3 from, Vector3 dir, float range)
        {
            Vector3? best = null; float bestAngle = 18f;
            void Consider(Vector3 centre)
            {
                Vector3 to = centre - from;
                if (to.magnitude > range) return;
                float angle = Vector3.Angle(dir, Vector3.ProjectOnPlane(to, Vector3.up));
                if (angle < bestAngle) { bestAngle = angle; best = centre; }
            }
            foreach (Monster monster in Monster.All) if (monster && monster.Alive) Consider(monster.Centre);
            foreach (TrainingDummy dummy in TrainingDummy.All) if (dummy) Consider(dummy.Centre);
            return best;
        }
        /// <summary>A shot of the wanderer's has struck (Projectile), for the count.</summary>
        public void Struck() => Landed++;

        /// <summary>Where on the ground the pointer is, at the wanderer's height, or none (no mouse, or off the screen).</summary>
        public Vector3? Pointer()
        {
            Mouse mouse = Mouse.current;
            Camera view = Camera.main;
            if (mouse == null || !view) return null;
            Vector2 at = mouse.position.ReadValue();
            if (at.x < 0f || at.y < 0f || at.x > Screen.width || at.y > Screen.height) return null;
            Ray ray = view.ScreenPointToRay(at);
            var plane = new Plane(Vector3.up, transform.position + Vector3.up * .5f);
            return plane.Raycast(ray, out float along) ? ray.GetPoint(along) : (Vector3?)null;
        }
        static BuildTool screenFurniture;
        /// <summary>Whether the pointer is over a window, the tool belt or another part of the screen's furniture.</summary>
        public static bool OverUi()
        {
            if (VillageWindows.AnyOpen) return true;
            Mouse mouse = Mouse.current;
            if (!screenFurniture) screenFurniture = FindAnyObjectByType<BuildTool>();
            BuildTool build = screenFurniture;
            if (mouse == null || !build) return false;
            Vector2 at = mouse.position.ReadValue();
            foreach (RectTransform area in build.ignoreAreas)
                if (area && area.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(area, at, null)) return true;
            return false;
        }
    }
}
