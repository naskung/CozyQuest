using System;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>A house opened up while the wanderer is in it (Manas, 2026-10-01: "when I walk into a house its roof should
    /// go, not fade like the other things"): the roof, the storey above and the walls on the camera's side are gone at
    /// once, leaving the floor, the far walls, the furniture and the door in its frame (Manas, 2026-10-02: "inside I can't
    /// find the door"), and they are back the moment the wanderer steps out. What goes takes its shadow with it, so the
    /// room is in the day's light and can be seen. A house of two storeys opens by
    /// the floor the wanderer is on (Manas: "two storeys outside, so why only one floor inside?"): downstairs everything
    /// above goes, upstairs only the roof and the upper walls facing the camera.</summary>
    public sealed class HouseCutaway : MonoBehaviour
    {
        /// <summary>One floor: standing in its room, what goes.</summary>
        [Serializable]
        public struct Level
        {
            [Tooltip("The floor's room, in the house's own frame (the wanderer's feet in it).")] public Bounds room;
            public Renderer[] hidden;
            [Tooltip("What is there only while the wanderer is on this floor (the door's frame, standing in for the wall gone).")]
            public Renderer[] shown;
        }
        [Tooltip("By floor, from the ground up. Empty: one room (room) and what goes from it (shell).")]
        public Level[] levels = Array.Empty<Level>();
        [Tooltip("What goes while somebody is in the house: the roof, the upper storey, the walls facing the camera.")]
        public Renderer[] shell;
        [Tooltip("The rooms, in the house's own frame. Standing in them opens the house up.")]
        public Bounds room = new Bounds(Vector3.up, new Vector3(6f, 3f, 4f));
        [Tooltip("Left empty, the wanderer.")] public Transform occupant;
        public bool Open => at >= 0;
        /// <summary>The floor the wanderer is on (0 the ground), or -1 outside.</summary>
        public int Floor => at;
        int at = -1;

        void Awake()
        {
            if (!occupant) { var player = FindAnyObjectByType<VillagePlayer>(); if (player) occupant = player.transform; }
            if (levels != null) foreach (Level l in levels) if (l.shown != null) foreach (Renderer part in l.shown) if (part) part.enabled = false;
        }
        void LateUpdate()
        {
            int now = -1;
            if (occupant)
            {
                Vector3 local = transform.InverseTransformPoint(occupant.position);
                if (levels != null && levels.Length > 0) { for (int i = 0; i < levels.Length; i++) if (levels[i].room.Contains(local)) { now = i; break; } }
                else if (room.Contains(local)) now = 0;
            }
            if (now != at) Show(now);
        }
        void OnDisable() { if (at >= 0) Show(-1); }
        void Show(int floor)
        {
            at = floor;
            if (levels != null && levels.Length > 0)
            {
                foreach (Level l in levels)
                {
                    foreach (Renderer part in l.hidden) if (part) part.enabled = true;
                    if (l.shown != null) foreach (Renderer part in l.shown) if (part) part.enabled = false;
                }
                if (floor < 0) return;
                foreach (Renderer part in levels[floor].hidden) if (part) part.enabled = false;
                if (levels[floor].shown != null) foreach (Renderer part in levels[floor].shown) if (part) part.enabled = true;
                return;
            }
            foreach (Renderer part in shell) if (part) part.enabled = floor < 0;
        }
        void OnDrawGizmosSelected()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(1f, .84f, .48f, .5f);
            if (levels != null && levels.Length > 0) foreach (Level l in levels) Gizmos.DrawWireCube(l.room.center, l.room.size);
            else Gizmos.DrawWireCube(room.center, room.size);
        }
    }
}
