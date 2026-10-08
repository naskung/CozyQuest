using UnityEngine;

namespace CozyQuest
{
    /// <summary>Stable identity for authored world objects that can change state. Saves use this instead of matching a
    /// nearby position, so moving a tree or rock during an art pass cannot make a previous save alter the wrong object.</summary>
    [DisallowMultipleComponent]
    public sealed class PersistentWorldId : MonoBehaviour
    {
        [SerializeField] string id;
        public string Id => id;

        public void Set(string value) => id = value;

        public static string Of(Component component)
        {
            if (!component) return string.Empty;
            PersistentWorldId marker = component.GetComponent<PersistentWorldId>();
            return marker ? marker.id : string.Empty;
        }
    }
}
