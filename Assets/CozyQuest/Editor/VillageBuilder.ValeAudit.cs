using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace CozyQuest.Editor
{
    // ---- A check on how the vale's things are placed (Manas, 2026-10-01: "placed oddly, not lined up, on top of each
    // other"): every pair of things whose boxes overlap by much, things standing in the river, things floating over the
    // ground or sunk into it. Library/CozyQuestValeAudit.request → Library/CozyQuestValeAudit.result (the report).
    public static partial class VillageBuilder
    {
        // Spread over the ground or meant to meet other things: not checked.
        static readonly string[] AuditSkip = { "ground", "grass", "flagstone", "water", "rock face", "plants", "drift", "flower", "tuft", "carpet",
            "leaves", "sunbeam", "smoke", "lit windows", "bunting", "rocks", "boulders", "fence", "field", "rails", "axle", "steps", "shadow", "glow", "mote" };

        public static void ValeAudit()
        {
            Transform root = GameObject.Find(ValeGroup)?.transform, details = GameObject.Find("Village details")?.transform;
            if (!root) { File.WriteAllText("Library/CozyQuestValeAudit.result", "FAIL: no " + ValeGroup + " in the open scene\n"); return; }
            valeLevels = null; valeRiverLine = null;
            // A thing: the topmost object under its group whose renderers make one model (a house with its windows, a prop).
            var things = new Dictionary<Transform, Bounds>();
            foreach (Transform top in new[]{ root, details })
            {
                if (!top) continue;
                foreach (Renderer r in top.GetComponentsInChildren<Renderer>(true))
                {
                    if (!r.enabled || !r.gameObject.activeInHierarchy || r is ParticleSystemRenderer) continue;
                    Transform t = r.transform;
                    while (t.parent && t.parent != top && t.parent.parent != top && t.parent.GetComponent<Renderer>()) t = t.parent;
                    string name = t.name.ToLowerInvariant();
                    if (AuditSkip.Any(name.Contains)) continue;
                    // Trees (a trunk in its crown) and the props' merged clusters (checked one by one as they are placed,
                    // VillageBuilder.ValePlacing.cs) are not things to compare box to box.
                    if (name.Contains("tree") || name.Contains("crown") || name.Contains("trunk") || name.Contains("canopy")) continue;
                    if (t.parent && t.parent.name == "Dressing" && t.GetComponent<TownModels>()) continue;
                    Bounds b = r.bounds;
                    if (b.size.x * b.size.z > 120f) continue;                 // spread over the land: not a thing
                    things[t] = things.TryGetValue(t, out Bounds was) ? Encapsulated(was, b) : b;
                }
            }
            var report = new StringBuilder();
            var list = things.ToList();
            int overlaps = 0, wet = 0, floating = 0, sunk = 0;
            for (int i = 0; i < list.Count; i++)
                for (int j = i + 1; j < list.Count; j++)
                {
                    Bounds a = list[i].Value, b = list[j].Value;
                    if (!a.Intersects(b)) continue;
                    Vector3 lo = Vector3.Max(a.min, b.min), hi = Vector3.Min(a.max, b.max), size = hi - lo;
                    float both = size.x * size.z, smaller = Mathf.Min(a.size.x * a.size.z, b.size.x * b.size.z);
                    if (smaller < .01f || both / smaller < .25f || size.y < .1f) continue;
                    if (list[i].Key.IsChildOf(list[j].Key) || list[j].Key.IsChildOf(list[i].Key)) continue;
                    report.AppendLine("overlap " + Mathf.RoundToInt(both / smaller * 100f) + "%: " + AuditName(list[i].Key) + "  <>  " + AuditName(list[j].Key) + "  at " + Flat(lo + size * .5f));
                    overlaps++;
                }
            foreach (var (t, b) in list)
            {
                string name = t.name.ToLowerInvariant();
                Vector2 c = new Vector2(b.center.x, b.center.z);
                bool bridge = name.Contains("bridge") || name.Contains("wheel") || name.Contains("reed");
                if (!bridge && (FromLine(c, ValeRiverLine, out float along) < ValeRiverWall(along) - .2f || Vector2.Distance(c, ValePoolAt) < ValePoolRadius))
                { report.AppendLine("in the river: " + AuditName(t) + " at " + Flat(b.center)); wet++; }
                if (name.Contains("eagle") || name.Contains("lantern") && b.min.y > 1.5f) continue;
                float ground = ValeHeight(c.x, c.y);
                if (b.min.y > ground + .3f && !bridge) { report.AppendLine("floating " + (b.min.y - ground).ToString("F2") + " m: " + AuditName(t) + " at " + Flat(b.center)); floating++; }
                else if (b.max.y < ground + .05f) { report.AppendLine("sunk: " + AuditName(t) + " at " + Flat(b.center)); sunk++; }
            }
            string head = "PASS: " + list.Count + " things checked: " + overlaps + " overlapping pairs, " + wet + " in the river, " + floating + " floating, " + sunk + " sunk\n";
            File.WriteAllText("Library/CozyQuestValeAudit.result", head + report);
        }
        static Bounds Encapsulated(Bounds a, Bounds b) { a.Encapsulate(b); return a; }
        static string AuditName(Transform t) => t.parent ? t.parent.name + "/" + t.name : t.name;
        static string Flat(Vector3 p) => "(" + p.x.ToString("F1") + ", " + p.z.ToString("F1") + ")";
    }
}
