using System;
using System.Collections.Generic;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>The model and picture of every furnishing, baked in the editor (`VillageBuilder.Furniture.cs`): one
    /// vertex-coloured mesh each in the storybook craft style, so a placed piece is one renderer.</summary>
    [CreateAssetMenu(menuName = "CozyQuest/Furniture catalogue")]
    public sealed class FurnitureCatalog : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            public string id;
            public Mesh mesh;
            public Sprite icon;
            [Tooltip("Walked through, under or over (an arch, a pergola, a rug, a path): its collider only finds it for picking up.")]
            public bool open;
        }
        public Entry[] entries = Array.Empty<Entry>();
        [Tooltip("Vertex-coloured, like every prop.")] public Material material;
        [Tooltip("See-through, while placing: where it fits, and where it does not.")] public Material ghostGood, ghostBad;
        [Tooltip("Which set of designs was baked; the builder bakes again when its own number is newer.")] public int version;
        Dictionary<string, Entry> lookup;

        public Entry Find(string id)
        {
            if (lookup == null || lookup.Count != entries.Length)
            {
                lookup = new Dictionary<string, Entry>(entries.Length);
                foreach (Entry entry in entries) if (entry != null && !string.IsNullOrEmpty(entry.id)) lookup[entry.id] = entry;
            }
            return id != null && lookup.TryGetValue(id, out Entry found) ? found : null;
        }
        public Sprite Icon(string id) => Find(id)?.icon;
    }
}
