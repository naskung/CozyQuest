using System;
using System.Collections.Generic;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>What a stretch of the map is, for the environment's rules (<see cref="EnvironmentRules"/>).</summary>
    public enum EnvironmentAreaKind
    {
        /// <summary>A village or town: few trees, more flowers and grass, the wild kept off its paths, buildings and fields.</summary>
        Settlement,
        /// <summary>Laid out by hand (the starter village's meadow, the highland, the lanes out of it): left as it is.</summary>
        Handmade,
        /// <summary>A path, street or square: nothing in it; grass, flowers and pebbles along its edges.</summary>
        Path,
        /// <summary>A building or a solid prop: nothing on it; grass and flowers round its foot.</summary>
        Building,
        /// <summary>A field or plot: its soil kept clear; its margins grown over.</summary>
        Farm,
        /// <summary>Water: nothing grows in it.</summary>
        Water,
        /// <summary>Kept clear, nothing more.</summary>
        Clear,
    }

    /// <summary>Marks a part of the scene as a kind of area for the environment: its boxes (world space), or, with none
    /// given, the bounds of each of its colliders (or, failing those, its renderers). Found by the
    /// <see cref="EnvironmentSystem"/> wherever it is in the scene.</summary>
    public sealed class EnvironmentArea : MonoBehaviour
    {
        public EnvironmentAreaKind kind;
        [Tooltip("The area as boxes in world space. None: the bounds of each collider on this object and under it (each "
            + "renderer's when there are none).")]
        public Bounds[] boxes = Array.Empty<Bounds>();
        [Tooltip("A name for the Inspector and the checks (\"town\", \"village meadow\"…).")] public string label;

        public void Shapes(List<Bounds> into)
        {
            if (boxes.Length > 0) { into.AddRange(boxes); return; }
            int before = into.Count;
            foreach (Collider c in GetComponentsInChildren<Collider>())
                if (c.enabled && !c.isTrigger) into.Add(c.bounds);
            if (into.Count > before) return;
            foreach (Renderer r in GetComponentsInChildren<Renderer>()) into.Add(r.bounds);
        }
    }
}
