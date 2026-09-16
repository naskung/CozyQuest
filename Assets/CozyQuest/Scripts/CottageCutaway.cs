using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CozyQuest
{
    public sealed class CottageCutaway : MonoBehaviour
    {
        public Renderer[] exterior;
        public Collider[] exteriorColliders;
        public float duration = .22f;
        readonly List<Material> materials = new List<Material>();
        readonly List<Color> colors = new List<Color>();
        bool inside;
        bool changing;
        bool initialized;

        void Awake() => Initialize();

        void Initialize()
        {
            if (initialized) return;
            if (exterior == null) return;
            initialized = true;
            foreach (Renderer renderer in exterior)
            {
                if (!renderer) continue;
                Material[] sources = renderer.sharedMaterials;
                var copies = new Material[sources.Length];
                for (int i = 0; i < sources.Length; i++)
                {
                    Material source = sources[i];
                    if (!source) continue;
                    var material = new Material(source);
                    SetTransparent(material);
                    copies[i] = material;
                    materials.Add(material);
                    colors.Add(material.HasProperty("_BaseColor") ? material.GetColor("_BaseColor") : material.color);
                }
                renderer.sharedMaterials = copies;
            }
            SetOpacity(1f);
        }

        public void Enter(VillagePlayer player, Vector3 destination)
        {
            if (!changing && !inside) StartCoroutine(Change(player, destination, true));
        }

        public void Leave(VillagePlayer player, Vector3 destination)
        {
            if (!changing && inside) StartCoroutine(Change(player, destination, false));
        }

        IEnumerator Change(VillagePlayer player, Vector3 destination, bool entering)
        {
            Initialize();
            changing = true;
            float start = entering ? 1f : 0f;
            float end = entering ? 0f : 1f;
            for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
            {
                SetOpacity(Mathf.Lerp(start, end, elapsed / duration));
                yield return null;
            }
            SetOpacity(end);
            SetColliders(!entering);
            player.TeleportTo(destination);
            if (player.view && player.view.TryGetComponent(out VillageCamera camera)) camera.Snap();
            inside = entering;
            changing = false;
        }

        void SetColliders(bool active)
        {
            foreach (Collider collider in exteriorColliders) if (collider) collider.enabled = active;
        }

        void SetOpacity(float alpha)
        {
            for (int i = 0; i < materials.Count; i++)
            {
                var color = ColorWithAlpha(colors[i], colors[i].a * alpha);
                if (materials[i].HasProperty("_BaseColor")) materials[i].SetColor("_BaseColor", color);
                else materials[i].color = color;
            }
        }

        static Color ColorWithAlpha(Color color, float alpha) { color.a = alpha; return color; }
        static void SetTransparent(Material material)
        {
            material.SetOverrideTag("RenderType", "Transparent");
            if (material.HasProperty("_Surface")) material.SetFloat("_Surface", 1f);
            if (material.HasProperty("_ZWrite")) material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = 3000;
        }
    }
}
