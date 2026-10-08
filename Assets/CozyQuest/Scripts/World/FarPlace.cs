using UnityEngine;

namespace CozyQuest
{
    /// <summary>A place out in the wide lands (a hamlet, an abandoned house): what it draws and the people who live there are
    /// put away while the wanderer is far off (renderers, colliders, people walking their days unseen), and come back as they
    /// near it, the people where the hour puts them (Townsfolk catch up after a jump in time). Checked twice a second.</summary>
    public sealed class FarPlace : MonoBehaviour
    {
        [Tooltip("Metres from its middle within which it is there.")] public float reach = 110f;
        [Tooltip("What is put away while the wanderer is far.")] public GameObject[] parts = new GameObject[0];
        Transform wanderer;
        float next;
        bool shown = true;
        public bool Shown => shown;

        void Start() { Apply(Near()); }
        void Update()
        {
            if (Time.time < next) return;
            next = Time.time + .5f + Random.value * .1f;
            bool near = Near();
            if (near != shown) Apply(near);
        }
        bool Near()
        {
            if (!wanderer) { var p = FindAnyObjectByType<VillagePlayer>(); wanderer = p ? p.transform : null; }
            if (!wanderer) return true;
            Vector3 d = wanderer.position - transform.position; d.y = 0f;
            // A little further to go away than to come, so it does not flicker at the edge.
            return d.magnitude < (shown ? reach + 10f : reach);
        }
        void Apply(bool show)
        {
            shown = show;
            foreach (GameObject part in parts) if (part && part.activeSelf != show) part.SetActive(show);
        }
    }
}
