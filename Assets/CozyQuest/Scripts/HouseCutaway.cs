using UnityEngine;

namespace CozyQuest
{
    /// <summary>A house opened up while the wanderer is in it (Manas, 2026-10-01: "when I walk into a house its roof should
    /// go, not fade like the other things"): the roof, the storey above and the walls on the camera's side are gone at
    /// once, leaving the floor, the far walls and the furniture, and they are back the moment the wanderer steps out. What
    /// goes takes its shadow with it, so the room is in the day's light and can be seen.</summary>
    public sealed class HouseCutaway : MonoBehaviour
    {
        [Tooltip("What goes while somebody is in the house: the roof, the upper storey, the walls facing the camera.")]
        public Renderer[] shell;
        [Tooltip("The rooms, in the house's own frame. Standing in them opens the house up.")]
        public Bounds room = new Bounds(Vector3.up, new Vector3(6f, 3f, 4f));
        [Tooltip("Left empty, the wanderer.")] public Transform occupant;
        public bool Open { get; private set; }

        void Awake()
        {
            if (!occupant) { var player = FindAnyObjectByType<VillagePlayer>(); if (player) occupant = player.transform; }
        }
        void LateUpdate()
        {
            bool inside = occupant && room.Contains(transform.InverseTransformPoint(occupant.position));
            if (inside != Open) Show(!inside);
        }
        void OnDisable() { if (Open) Show(true); }
        void Show(bool whole)
        {
            Open = !whole;
            foreach (Renderer part in shell) if (part) part.enabled = whole;
        }
        void OnDrawGizmosSelected()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(1f, .84f, .48f, .5f);
            Gizmos.DrawWireCube(room.center, room.size);
        }
    }
}
