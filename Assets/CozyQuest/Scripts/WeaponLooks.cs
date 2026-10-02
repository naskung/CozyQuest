using UnityEngine;

namespace CozyQuest
{
    /// <summary>Each weapon as it is held (Weapons): the KayKit adventurer's own, laid in the held tool's space as the axe is,
    /// in the craft material; and its picture.</summary>
    public sealed class WeaponLooks : ScriptableObject
    {
        public string[] ids = new string[0];
        public Mesh[] meshes = new Mesh[0];
        public Sprite[] icons = new Sprite[0];
        public Mesh Mesh(string id) { int i = System.Array.IndexOf(ids, id); return i >= 0 && i < meshes.Length ? meshes[i] : null; }
        public Sprite Icon(string id) { int i = System.Array.IndexOf(ids, id); return i >= 0 && i < icons.Length ? icons[i] : null; }
    }
}
