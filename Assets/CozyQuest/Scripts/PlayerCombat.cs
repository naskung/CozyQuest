using System.Collections;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>The wanderer's swing with a weapon in hand (PlayerToolbelt, {Tool}): at the moment the blade comes round,
    /// every creature of the woods (Monster) within the weapon's reach and in its arc before the wanderer is struck for its
    /// damage, a little more or less each time.</summary>
    [RequireComponent(typeof(VillagePlayer))]
    public sealed class PlayerCombat : MonoBehaviour
    {
        VillagePlayer player;
        /// <summary>How many swings have landed on something, for the checks.</summary>
        public int Landed { get; private set; }
        void Awake() => player = GetComponent<VillagePlayer>();

        public void Swing(WeaponType weapon)
        {
            if (weapon == null) return;
            VillageSounds.Play(Sfx.Swing, .55f, weapon.heavy ? .8f : weapon.id == "dagger" ? 1.35f : 1.1f);
            StartCoroutine(Strike(weapon));
        }
        IEnumerator Strike(WeaponType weapon)
        {
            // When the edge comes round in the swing's animation (AnimatedWanderer: slash, stab, heavy chop).
            yield return new WaitForSeconds(weapon.heavy ? .42f : weapon.id == "dagger" ? .18f : .27f);
            Transform body = player && player.model ? player.model : transform;
            Vector3 at = transform.position, forward = Vector3.ProjectOnPlane(body.forward, Vector3.up).normalized;
            int hits = 0;
            foreach (Monster monster in Monster.All.ToArray())
            {
                if (!monster || !monster.Alive) continue;
                Vector3 to = monster.transform.position - at; to.y = 0f;
                float apart = to.magnitude;
                if (apart > weapon.reach + monster.radius) continue;
                if (apart > .4f && Vector3.Angle(forward, to) > weapon.arc * .5f) continue;
                monster.Hurt(weapon.damage * Random.Range(.85f, 1.15f), at);
                hits++;
            }
            if (hits > 0) Landed++;
        }
    }
}
