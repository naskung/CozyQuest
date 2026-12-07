using UnityEngine;
using UnityEngine.Rendering;

namespace CozyQuest
{
    /// <summary>A handful of leaves carried across the meadow. Pooled, recycled upwind, and never touched by physics.</summary>
    public sealed class VillageLeafDrift : MonoBehaviour
    {
        [Tooltip("Leaves are recycled around this transform, usually the wanderer.")]
        public Transform follow;
        public Mesh leafMesh;
        public Material[] leafMaterials;
        [Range(0, 80)] public int count = 34;
        [Tooltip("Half-width of the patch of sky leaves are recycled into.")]
        public float radius = 17f;
        public float ceiling = 7.5f;
        public float fallSpeed = .85f;
        public float size = .2f;

        sealed class Leaf { public Transform part; public Vector3 spin; public float phase, fall, scale; }
        Leaf[] leaves;
        bool seeded;
        public int LeafCount => leaves == null ? 0 : leaves.Length;

        void Awake()
        {
            if (!leafMesh || leafMaterials == null || leafMaterials.Length == 0) { enabled = false; return; }
            Transform pool = new GameObject("Drifting leaf pool").transform;
            pool.SetParent(transform, false);
            leaves = new Leaf[Mathf.Max(0, count)];
            for (int i = 0; i < leaves.Length; i++)
            {
                var go = new GameObject("Drifting leaf", typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(pool, false);
                go.GetComponent<MeshFilter>().sharedMesh = leafMesh;
                var renderer = go.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = leafMaterials[i % leafMaterials.Length];
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                leaves[i] = new Leaf { part = go.transform };
            }
        }

        void OnEnable() { seeded = false; }

        void Update()
        {
            float deltaTime = Time.deltaTime;
            if (leaves == null || deltaTime <= 0f) return;
            VillageWind wind = VillageWind.Active;
            Vector3 heading = wind ? wind.Heading : Vector3.forward;
            Vector3 across = Vector3.Cross(Vector3.up, heading);
            float gust = wind ? wind.Gust : 0f;
            Vector3 centre = follow ? follow.position : transform.position;
            centre.y = 0f;
            if (!seeded)
            {
                seeded = true;
                foreach (Leaf leaf in leaves) Respawn(leaf, centre, heading, across, true);
            }
            foreach (Leaf leaf in leaves)
            {
                leaf.phase += deltaTime;
                float bend = wind ? wind.Bend(leaf.part.position) : 1f;
                // Leaves ride the same gust that bends the grass, then flutter sideways as they sink.
                Vector3 drift = heading * (.9f + bend * 1.5f + gust * 1.6f)
                    + across * (Mathf.Sin(leaf.phase * 1.9f) * .55f)
                    + Vector3.up * (Mathf.Sin(leaf.phase * 2.7f) * .24f - leaf.fall);
                leaf.part.position += drift * deltaTime;
                leaf.part.rotation *= Quaternion.Euler(leaf.spin * (deltaTime * (.6f + gust)));
                leaf.part.localScale = Vector3.one * (leaf.scale * size * Mathf.Clamp01(leaf.part.position.y / .8f));
                Vector3 offset = leaf.part.position - centre;
                offset.y = 0f;
                if (leaf.part.position.y < .05f || Vector3.Dot(offset, heading) > radius || offset.magnitude > radius * 1.6f)
                    Respawn(leaf, centre, heading, across, false);
            }
        }

        void Respawn(Leaf leaf, Vector3 centre, Vector3 heading, Vector3 across, bool anywhere)
        {
            float along = anywhere ? Random.Range(-radius, radius) : -radius * Random.Range(.8f, 1f);
            Vector3 point = centre + heading * along + across * Random.Range(-radius, radius);
            point.y = anywhere ? Random.Range(.7f, ceiling) : Random.Range(ceiling * .45f, ceiling);
            leaf.part.position = point;
            leaf.part.rotation = Random.rotation;
            leaf.spin = new Vector3(Random.Range(-160f, 160f), Random.Range(-220f, 220f), Random.Range(-160f, 160f));
            leaf.fall = fallSpeed * Random.Range(.7f, 1.35f);
            leaf.scale = Random.Range(.75f, 1.35f);
            leaf.phase = Random.Range(0f, 20f);
            leaf.part.localScale = Vector3.one * (leaf.scale * size);
        }
    }
}
