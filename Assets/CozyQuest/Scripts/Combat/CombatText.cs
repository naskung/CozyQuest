using UnityEngine;

namespace CozyQuest
{
    /// <summary>A number rising from a blow (or coins won), fading as it goes: a TextMesh turned to the camera.</summary>
    public sealed class CombatText : MonoBehaviour
    {
        TextMesh text; float born; Color colour;
        static Font font;
        public static void Show(Vector3 at, string words, Color colour)
        {
            var go = new GameObject("Combat text");
            go.transform.position = at;
            var shown = go.AddComponent<CombatText>();
            shown.text = go.AddComponent<TextMesh>();
            if (!font) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            shown.text.font = font; go.GetComponent<MeshRenderer>().sharedMaterial = font ? font.material : null;
            shown.text.text = words; shown.text.fontSize = 64; shown.text.characterSize = .045f; shown.text.anchor = TextAnchor.MiddleCenter;
            shown.text.fontStyle = FontStyle.Bold; shown.colour = colour; shown.text.color = colour; shown.born = Time.time;
        }
        void Update()
        {
            float age = Time.time - born;
            transform.position += Vector3.up * Time.deltaTime * .9f;
            Camera view = Camera.main;
            if (view) transform.rotation = view.transform.rotation;
            Color c = colour; c.a = Mathf.Clamp01(1.2f - age);
            text.color = c;
            if (age > 1.2f) Destroy(gameObject);
        }
    }
}
