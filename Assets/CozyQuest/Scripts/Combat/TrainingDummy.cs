using System.Collections.Generic;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>A straw man on the bowyer's range: struck (PlayerCombat) or shot (Projectile), it shows the blow as a number
    /// and rocks on its post, and never falls — somewhere to try a weapon's moves.</summary>
    public sealed class TrainingDummy : MonoBehaviour
    {
        public static readonly List<TrainingDummy> All = new List<TrainingDummy>();
        public float radius = .35f;
        /// <summary>How many blows it has taken (for the checks).</summary>
        public int Blows { get; private set; }
        public Vector3 Centre => transform.position + Vector3.up * 1f;
        Quaternion rest; Vector3 tilt, tiltSpeed;

        void Awake() => rest = transform.localRotation;
        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);
        public void Hit(float amount, Vector3 from)
        {
            Blows++;
            CombatText.Show(transform.position + Vector3.up * 2f, Mathf.RoundToInt(amount).ToString(), new Color(1f, .92f, .55f));
            Vector3 away = transform.position - from; away.y = 0f;
            if (away.sqrMagnitude > .01f) tiltSpeed += Vector3.Cross(Vector3.up, away.normalized) * Mathf.Clamp(amount * 12f, 60f, 260f);
            VillageSounds.PlayAt(Sfx.Leaves, transform.position, .8f, Random.Range(.8f, 1f));
        }
        void Update()
        {
            // A spring back upright.
            tiltSpeed += -tilt * 60f * Time.deltaTime - tiltSpeed * 6f * Time.deltaTime;
            tilt += tiltSpeed * Time.deltaTime;
            tilt = Vector3.ClampMagnitude(tilt, 25f);
            transform.localRotation = Quaternion.Euler(tilt) * rest;
        }
    }
}
