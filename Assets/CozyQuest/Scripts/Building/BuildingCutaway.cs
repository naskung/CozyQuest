using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CozyQuest
{
    // One building's own cutaway. While somebody stands in the room, the roof and the walls between
    // the room and the camera dissolve where they are. Nobody is teleported, no scene is swapped,
    // and every other building in the village is untouched.
    public sealed class BuildingCutaway : MonoBehaviour
    {
        [Tooltip("Renderers that dissolve: roof, chimney, and the walls facing the camera.")]
        public Renderer[] shell;
        [Tooltip("Left empty, the first player in the scene is tracked.")]
        public Transform occupant;
        [Tooltip("The room, in this building's local space. Standing inside it opens the cutaway.")]
        public Bounds room = new Bounds(Vector3.zero, new Vector3(6f, 3f, 5f));
        [Range(0f, 1f)] public float hiddenAlpha;
        public float fadeTime = .32f;
        public float Opacity { get; private set; } = 1f;
        public bool Occupied { get; private set; }
        readonly List<Material> copies = new List<Material>();
        readonly List<Color> tints = new List<Color>();
        Material[][] solidMaterials;
        Material[][] fadedMaterials;
        ShadowCastingMode[] solidShadows;
        float shown = 1f;
        bool prepared;
        bool wasSolid = true;
        bool wasGone;

        void Awake()
        {
            if (occupant) return;
            var player = FindAnyObjectByType<VillagePlayer>();
            if (player) occupant = player.transform;
        }
        void LateUpdate()
        {
            Occupied = occupant && room.Contains(transform.InverseTransformPoint(occupant.position));
            float target = Occupied ? 0f : 1f;
            if (Mathf.Approximately(shown, target)) return;
            shown = Mathf.MoveTowards(shown, target, Time.deltaTime / Mathf.Max(fadeTime, .01f));
            Apply(Mathf.Lerp(hiddenAlpha, 1f, Mathf.SmoothStep(0f, 1f, shown)));
        }
        void Apply(float alpha)
        {
            Prepare();
            Opacity = alpha;
            bool solid = alpha > .999f;
            bool gone = alpha < .004f;
            // Swapping material arrays is the expensive part, so it happens only when the state flips.
            if (solid != wasSolid || gone != wasGone)
            {
                for (int i = 0; i < shell.Length; i++)
                {
                    Renderer renderer = shell[i];
                    if (!renderer) continue;
                    bool casts = solidShadows[i] != ShadowCastingMode.Off;
                    // A hidden wall keeps casting, so the village outside never notices the cutaway.
                    renderer.shadowCastingMode = gone && casts ? ShadowCastingMode.ShadowsOnly : solidShadows[i];
                    renderer.enabled = !gone || casts;
                    renderer.sharedMaterials = solid ? solidMaterials[i] : fadedMaterials[i];
                }
                wasSolid = solid; wasGone = gone;
            }
            if (solid) return;
            for (int i = 0; i < copies.Count; i++) SetTint(copies[i], ColorWithAlpha(tints[i], tints[i].a * alpha));
        }
        // Transparent copies are made once, shared across this building, and owned by it alone.
        void Prepare()
        {
            if (prepared) return;
            prepared = true;
            solidMaterials = new Material[shell.Length][];
            fadedMaterials = new Material[shell.Length][];
            solidShadows = new ShadowCastingMode[shell.Length];
            var made = new Dictionary<Material, Material>();
            for (int i = 0; i < shell.Length; i++)
            {
                Renderer renderer = shell[i];
                solidMaterials[i] = fadedMaterials[i] = System.Array.Empty<Material>();
                if (!renderer) continue;
                solidShadows[i] = renderer.shadowCastingMode;
                Material[] sources = renderer.sharedMaterials;
                var faded = new Material[sources.Length];
                for (int m = 0; m < sources.Length; m++)
                {
                    Material source = sources[m];
                    if (!source) continue;
                    if (!made.TryGetValue(source, out Material copy))
                    {
                        copy = new Material(source) { name = source.name + " (cutaway)" };
                        MakeTransparent(copy);
                        made.Add(source, copy);
                        copies.Add(copy);
                        tints.Add(Tint(copy));
                    }
                    faded[m] = copy;
                }
                solidMaterials[i] = sources;
                fadedMaterials[i] = faded;
            }
        }
        void OnDestroy()
        {
            if (!prepared) return;
            Apply(1f);
            foreach (Material copy in copies)
            {
                if (!copy) continue;
                if (Application.isPlaying) Destroy(copy); else DestroyImmediate(copy);
            }
            copies.Clear(); tints.Clear();
        }
        void OnDrawGizmosSelected()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(1f, .84f, .48f, .5f);
            Gizmos.DrawWireCube(room.center, room.size);
        }
        static Color Tint(Material material) => material.HasProperty("_BaseColor") ? material.GetColor("_BaseColor") : material.color;
        static void SetTint(Material material, Color color)
        {
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            else material.color = color;
        }
        static Color ColorWithAlpha(Color color, float alpha) { color.a = alpha; return color; }
        // URP decides opacity from the blend state, not from the alpha channel, so switch the whole surface over.
        static void MakeTransparent(Material material)
        {
            material.SetOverrideTag("RenderType", "Transparent");
            if (material.HasProperty("_Surface")) material.SetFloat("_Surface", 1f);
            if (material.HasProperty("_Blend")) material.SetFloat("_Blend", 0f);
            if (material.HasProperty("_AlphaClip")) material.SetFloat("_AlphaClip", 0f);
            if (material.HasProperty("_ZWrite")) material.SetFloat("_ZWrite", 0f);
            if (material.HasProperty("_SrcBlend")) material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (material.HasProperty("_DstBlend")) material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            if (material.HasProperty("_SrcBlendAlpha")) material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            if (material.HasProperty("_DstBlendAlpha")) material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.DisableKeyword("_ALPHATEST_ON");
            material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            material.renderQueue = (int)RenderQueue.Transparent;
        }
    }
}
