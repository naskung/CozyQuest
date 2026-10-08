using System.Collections.Generic;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>A creature of the woods that bites (Manas, 2026-10-02: "add simple combat"): a Quaternius slime, skeleton or
    /// bat (CC0). It wanders about where it was put; when the wanderer comes within sight outside the village it comes for
    /// them, and in reach it winds up and strikes (PlayerVitals.Harm). Struck (PlayerCombat) it is knocked back a little,
    /// shows the blow as a number and its health over its head, and turns on the wanderer from wherever it was; at no health
    /// it dies, drops coins and what it leaves behind, and its spawner brings another in a while. It never goes into the
    /// village (MonsterSpawner.Safe), never into water or through anything (TownLife's ground). No colliders: nothing
    /// bumps into it but blows.</summary>
    public sealed class Monster : MonoBehaviour
    {
        [Tooltip("Its kind, for its name (monster.{kind}) and its sounds.")] public string kind = "slime";
        public float maxHealth = 20f, damage = 6f;
        [Tooltip("Metres a second wandering, and coming for the wanderer.")] public float walk = 1f, run = 2.4f;
        [Tooltip("How far it sees the wanderer, and how far from where it was put it will follow them.")] public float sight = 7f, leash = 16f;
        [Tooltip("How close it strikes from, how long its wind-up takes, and how long between strikes.")] public float reach = 1.2f, windUp = .45f, cooldown = 1.5f;
        [Tooltip("Its body's half width, for blows, and its height (for shots at its middle).")] public float radius = .45f, tall = 1f;
        [Tooltip("Flies (a bat): so high over the ground, bobbing.")] public bool flies;
        public float hover = 1.5f;
        public int coins = 2;
        [Tooltip("What it leaves behind (a goods id), and the odds.")] public string loot = "slime_gel";
        [Range(0, 1)] public float lootChance = .6f;
        public float roam = 4f;
        public Animator animator;
        [Tooltip("Its health bar over its head (a back and a fill), shown once it is hurt.")] public Transform bar, barFill;
        public static readonly List<Monster> All = new List<Monster>();
        public static readonly int MovingId = Animator.StringToHash("Moving"), AttackId = Animator.StringToHash("Attack"), DeadId = Animator.StringToHash("Dead"), HitId = Animator.StringToHash("Hit"),
            ChasingId = Animator.StringToHash("Chasing");
        /// <summary>The wide lands' kind it is (MonsterKinds: a body in a form), or none for the vale's own slimes, skeletons and bats.</summary>
        public MonsterKind Kind { get; private set; }
        bool canRun;

        public float Health { get; private set; }
        public bool Alive => Health > 0f && gameObject.activeInHierarchy;
        public bool Chasing { get; private set; }
        public Vector3 Home { get; set; }
        public float DiedAt { get; private set; } = -999f;
        public string Name => Kind != null ? Kind.Name : Lang.T("monster." + kind, kind);
        /// <summary>Takes on a wild kind's strength, pace, reach, coins and leavings (WildMonsters, before it brings it in).</summary>
        public void Become(MonsterKind k)
        {
            Kind = k; kind = k.body.id; voiced = false;
            maxHealth = k.health; damage = k.damage; walk = k.walk; run = k.run; sight = k.sight; reach = k.reach;
            coins = k.coins; loot = k.loot; lootChance = k.lootChance;
        }
        // ---- Its voice by what it is (2026-10-08): slimes and slimy blobs squelch, bones rattle, small flyers squeak, the rest
        // grunt and growl — deeper the bigger it stands.
        Sfx hurtVoice, dieVoice, growlVoice;
        float voicePitch = 1f;
        bool voiced;
        void Voice()
        {
            if (voiced) return;
            voiced = true;
            string k = kind ?? "";
            bool slimy = k == "slime" || k == "blob_green" || k == "blob_pink" || k == "blob_spiky" || k.StartsWith("blob_mushnub") || k.StartsWith("fly_glub");
            bool bony = k == "skeleton" || k.EndsWith("_skull");
            bool small = k == "bat" || k is "fly_pigeon" or "fly_armabee" or "fly_hywirl" or "blob_pigeon" or "blob_chicken" or "blob_birb";
            (hurtVoice, dieVoice, growlVoice) = slimy ? (Sfx.SlimeHurt, Sfx.SlimeDie, Sfx.SlimeHurt) : bony ? (Sfx.BoneHurt, Sfx.BoneDie, Sfx.BoneHurt)
                : small ? (Sfx.Squeak, Sfx.Squeak, Sfx.Squeak) : (Sfx.MonsterHurt, Sfx.MonsterDie, Sfx.MonsterGrowl);
            float size = Kind != null ? Kind.body.tall * Kind.scale : tall;
            voicePitch = Mathf.Clamp(1.3f - .35f * (size - 1f), .7f, 1.4f);
        }
        /// <summary>Made of bones (a blade rings on it).</summary>
        public bool Bony { get { Voice(); return hurtVoice == Sfx.BoneHurt; } }
        /// <summary>Its middle, what a shot is aimed at (a bat's is where it flies).</summary>
        public Vector3 Centre => transform.position + Vector3.up * (flies ? .25f : tall * .5f);
        VillagePlayer target; PlayerVitals vitals;
        Vector3 goal, shove;
        bool going;
        float wait, speed, nextStrike, strikeAt = -1f, hurtUntil, barShownUntil, bob;

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }
        /// <summary>Put back alive and whole where it was put (a spawner bringing it in).</summary>
        public void Revive(Vector3 at)
        {
            Home = at; transform.position = at; Health = maxHealth; Chasing = false; going = false; strikeAt = -1f; shove = Vector3.zero;
            wait = Random.Range(.5f, 3f); bob = Random.value * 10f;
            if (animator) { animator.SetBool(DeadId, false); animator.SetBool(MovingId, flies); }
            if (bar) bar.gameObject.SetActive(false);
        }
        void Start()
        {
            if (Health <= 0f && DiedAt < 0f) Revive(transform.position);
            target = FindAnyObjectByType<VillagePlayer>();
            vitals = target ? target.GetComponent<PlayerVitals>() : null;
            if (animator && animator.runtimeAnimatorController)
                foreach (AnimatorControllerParameter p in animator.parameters) if (p.nameHash == ChasingId) canRun = true;
        }

        void Update()
        {
            if (Health <= 0f) return;
            float dt = Time.deltaTime;
            Vector3 at = transform.position;
            // The wanderer: seen within sight while out of the village, followed until they are far off, back in the village,
            // fainted, or it is too far from home.
            bool canSee = target && vitals && !vitals.Fainting && !MonsterSpawner.Safe(target.transform.position);
            float apart = target ? Flat.Length(target.transform.position - at) : 999f;
            if (!Chasing && canSee && apart < sight) Chasing = true;
            if (Chasing && (!canSee || apart > sight * 1.8f || Flat.Length(at - Home) > leash)) { Chasing = false; going = false; wait = Random.Range(1f, 2.5f); }
            float want = 0f;
            Vector3 heading = transform.forward;
            if (Time.time < hurtUntil) want = 0f;
            else if (Chasing)
            {
                Vector3 to = target.transform.position - at; to.y = 0f;
                if (apart > reach * .85f) { heading = to.normalized; want = run; }
                else heading = to.normalized;
                // In reach: wind up, then strike if they are still there.
                if (apart <= reach && strikeAt < 0f && Time.time >= nextStrike)
                {
                    strikeAt = Time.time + windUp; nextStrike = Time.time + cooldown;
                    if (animator) animator.SetTrigger(AttackId);
                    // Most wind-ups with a growl (a warning to step back).
                    Voice();
                    if (Random.value < .65f) VillageSounds.PlayAt(growlVoice, transform.position, .6f, voicePitch * Random.Range(.95f, 1.05f));
                }
            }
            else
            {
                if (going)
                {
                    Vector3 to = goal - at; to.y = 0f;
                    if (to.magnitude < .2f) { going = false; wait = Random.Range(2f, 6f); }
                    else { heading = to.normalized; want = walk; }
                }
                else if ((wait -= dt) <= 0f)
                {
                    for (int tries = 0; tries < 6 && !going; tries++)
                    {
                        Vector2 r = Random.insideUnitCircle * roam;
                        Vector3 next = Home + new Vector3(r.x, 0f, r.y);
                        if (Open(next) && Way(at, next)) { goal = next; going = true; }
                    }
                    if (!going) wait = Random.Range(1f, 3f);
                }
            }
            if (strikeAt > 0f && Time.time >= strikeAt)
            {
                strikeAt = -1f;
                if (target && Flat.Length(target.transform.position - transform.position) <= reach + .45f && vitals && !vitals.Fainting)
                {
                    vitals.Harm(damage);
                    VillageSounds.PlayAt(Sfx.Hurt, target.transform.position, .85f, Random.Range(.92f, 1.05f));
                }
            }
            // Turned to where it goes, eased into its pace; a step at a time where it may.
            if (heading.sqrMagnitude > .01f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(heading), 300f * dt);
            speed = Mathf.MoveTowards(speed, want, 6f * dt);
            Vector3 step = transform.forward * speed * dt + shove * dt;
            shove = Vector3.MoveTowards(shove, Vector3.zero, 12f * dt);
            if (step.sqrMagnitude > 1e-6f)
            {
                Vector3 next = at + step;
                if (Open(next) && (flies || Solidity.Clear(at, next, radius * .6f, 1f))) at = next;
                else { going = false; speed = 0f; }
            }
            // Its feet on the ground; a bat over it, bobbing.
            if (Solidity.Floor(at + Vector3.up * .5f, 2f, 3f, 1f, out float ground)) at.y = ground;
            if (flies) { bob += dt; at.y += hover + Mathf.Sin(bob * 2.2f) * .18f; }
            transform.position = at;
            if (animator) animator.SetBool(MovingId, flies || speed > .1f);
            if (animator && canRun) animator.SetBool(ChasingId, Chasing && speed > walk * 1.2f);
            ShowBar();
        }
        static bool Open(Vector3 p) => !MonsterSpawner.Safe(p) && (!TownLife.Active || TownLife.Active.Walkable(p)) && WildOpen(p);
        /// <summary>Out in the wide lands: never into water deeper than a paw, nor up a cliff.</summary>
        public static bool WildOpen(Vector3 p)
        {
            if (!WideLands.Loaded || !WideLands.Inside(p.x, p.z) || EnvironmentRules.OnOwnGround(p.x, p.z)) return true;
            if (WideLands.Water(p.x, p.z, out float level) && level > WideLands.Height(p.x, p.z) + .15f) return false;
            return WideLands.Slope(p.x, p.z) < .85f;
        }
        bool Way(Vector3 a, Vector3 b) => TownLife.Active ? TownLife.Active.Straight(a, b, false, radius * .6f, 1f) : Solidity.Clear(a, b, radius * .6f, 1f);

        /// <summary>Struck by the wanderer from a point: the blow as a number, knocked back, turned on them; dead at nought.</summary>
        public void Hurt(float amount, Vector3 from, float knock = 1f)
        {
            if (Health <= 0f) return;
            Health -= amount;
            CombatText.Show(transform.position + Vector3.up * (flies ? hover + .9f : 1.1f), Mathf.RoundToInt(amount).ToString(), new Color(1f, .92f, .55f));
            Vector3 away = transform.position - from; away.y = 0f;
            shove = away.sqrMagnitude > .01f ? away.normalized * 4.5f * knock : Vector3.zero;
            hurtUntil = Time.time + .22f; strikeAt = -1f;
            Chasing = true; barShownUntil = Time.time + 6f;
            Voice();
            VillageSounds.PlayAt(hurtVoice, transform.position, .8f, voicePitch * Random.Range(.95f, 1.06f));
            if (animator) animator.SetTrigger(HitId);
            if (Health <= 0f) Die();
        }
        void Die()
        {
            Health = 0f; DiedAt = Time.time; Chasing = false;
            if (animator) { animator.SetBool(DeadId, true); animator.SetBool(MovingId, false); }
            if (bar) bar.gameObject.SetActive(false);
            Voice();
            VillageSounds.PlayAt(dieVoice, transform.position, .9f, voicePitch * .95f);
            // Coins straight into the wallet; what it leaves on the ground, gathered by walking over it.
            var wallet = target ? target.GetComponent<PlayerWallet>() : null;
            if (wallet && coins > 0)
            {
                wallet.Earn(coins);
                CombatText.Show(transform.position + Vector3.up * 1.4f, "+" + coins, new Color(1f, .82f, .3f));
            }
            if (!string.IsNullOrEmpty(loot) && Random.value < lootChance && GroundItems.Active)
            {
                Vector3 at = transform.position; at.y -= flies ? hover : 0f;
                Vector2 r = Random.insideUnitCircle * .6f;
                GroundItems.Active.Scatter(Goods.Item(loot), null, at + Vector3.up * .5f, at + new Vector3(r.x, 0f, r.y), Random.Range(0f, 360f));
            }
            Invoke(nameof(Gone), 2.2f);
        }
        void Gone() { if (Health <= 0f) gameObject.SetActive(false); }

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        MaterialPropertyBlock barColour;
        // The bar over its head: turned to the camera, its fill as long as its health, green to red.
        void ShowBar()
        {
            if (!bar || !barFill) return;
            bool show = Health < maxHealth && Time.time < barShownUntil;
            if (bar.gameObject.activeSelf != show) bar.gameObject.SetActive(show);
            if (!show) return;
            Camera view = Camera.main;
            if (view) bar.rotation = view.transform.rotation;
            float f = Mathf.Clamp01(Health / maxHealth);
            barFill.localScale = new Vector3(f, 1f, 1f);
            barFill.localPosition = new Vector3((f - 1f) * .43f, 0f, -.01f);
            var fill = barFill.GetComponentInChildren<Renderer>();
            if (fill)
            {
                barColour ??= new MaterialPropertyBlock();
                barColour.SetColor(BaseColorId, Color.Lerp(new Color(.85f, .25f, .2f), new Color(.45f, .82f, .35f), f));
                fill.SetPropertyBlock(barColour);
            }
        }
    }

}
