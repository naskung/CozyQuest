using UnityEngine;
using static CozyQuest.Editor.Sculpt;

namespace CozyQuest.Editor
{
    // More hand tools, in the KayKit adventurers' look like the rest (VillageBuilder.Crafted.cs): the pickaxe and the
    // shovel on the long shaft the hoe shares, the bug net on a handle of its own, and a hand lantern that hangs from the
    // fist. Authored in the held tool's space (the fist closes at y 0.06, the head leads along +z), each piece fitted into
    // its own box like the others.
    public static partial class VillageBuilder
    {
        // A steel collar round the top of the long shaft, from `low`.
        static void KitCollar(Sculpt s, float low)
        {
            s.At(new Vector3(0f, low, 0f)).Lathe(new[]{ V(.034f, 0f), V(.045f, .012f), V(.046f, .08f), V(.04f, .096f), V(.02f, .104f), V(0f, .106f) }, 8, (t, a) => t > .55f ? KitSteel : KitSteelDark);
            s.At(Matrix4x4.identity);
        }
        // A thick, curved steel bar across the top of the shaft: a point in front, a chisel behind, both bright at the tip.
        static Mesh PickHeadMesh()
        {
            var s = new Sculpt();
            KitCollar(s, .6f);
            var spine = Curve(new Vector3(0f, .6f, -.22f), new Vector3(0f, .72f, .0f), new Vector3(0f, .59f, .26f), 11);
            s.Tube(spine, t => t < .5f ? Mathf.Lerp(.014f, .036f, Mathf.SmoothStep(0f, 1f, t * 2f)) : Mathf.Lerp(.036f, .008f, (t - .5f) * 2f), 8,
                t => t > .86f || t < .08f ? KitEdge : t > .35f && t < .65f ? KitSteelMid : KitSteel);
            return s.Build("Pickaxe head");
        }
        // A broad, rounded steel blade continuing the shaft, on a steel socket, with a ridge up its back and a bright edge.
        static Mesh ShovelBladeMesh()
        {
            var s = new Sculpt();
            s.At(new Vector3(0f, .64f, 0f)).Lathe(new[]{ V(.034f, 0f), V(.042f, .012f), V(.042f, .07f), V(.034f, .11f), V(0f, .122f) }, 8, (t, a) => t > .5f ? KitSteel : KitSteelDark);
            s.At(Matrix4x4.identity);
            s.Pillow(new Vector3(0f, .88f, .008f), new Vector3(.112f, .14f, .018f), 3.2f, 16, 10, d => d.y > .74f ? KitEdge : d.z < -.3f ? KitSteelMid : KitSteel);
            s.Tube(new[]{ new Vector3(0f, .74f, -.012f), new Vector3(0f, .93f, -.016f) }, t => .015f, 8, t => KitSteelMid);
            return s.Build("Shovel blade");
        }
        static Mesh NetHandleMesh()
        {
            var s = new Sculpt();
            // Short below the fist, so the sweep keeps it clear of the body.
            s.Lathe(new[]{ V(0f, -.022f), V(.02f, -.02f), V(.024f, -.008f), V(.02f, .004f), V(.019f, .4f), V(.017f, .8f), V(.014f, .83f), V(0f, .835f) }, 8,
                (t, a) => t < .25f ? KitWoodDark : KitWood);
            KitWrap(s, .019f, .004f, .12f, 3);
            return s.Build("Net handle");
        }
        // A thick gold hoop facing along +z, and the net hanging back from it.
        static Mesh NetHoopMesh()
        {
            var s = new Sculpt();
            Color mesh = Hex("F4EEDF", .05f), mesh2 = Hex("DDD3BF", .05f);
            const float r = .16f;
            Vector3 centre = new Vector3(0f, .83f + r, 0f);
            var ring = new Vector3[25];
            for (int i = 0; i < ring.Length; i++) { float a = i * Mathf.PI * 2f / (ring.Length - 1); ring[i] = centre + new Vector3(Mathf.Sin(a) * r, -Mathf.Cos(a) * r, 0f); }
            s.Tube(ring, t => .013f, 6, t => KitGoldDark, false);
            s.place = Matrix4x4.TRS(centre, Quaternion.Euler(-90f, 0f, 0f), Vector3.one);
            s.Lathe(new[]{ V(r, 0f), V(r * .9f, .08f), V(r * .65f, .18f), V(r * .3f, .27f), V(0f, .3f) }, 14, (t, a) => Odd(a, 14) ? mesh : mesh2);
            s.place = Matrix4x4.TRS(centre, Quaternion.Euler(90f, 0f, 0f), Vector3.one);
            s.Lathe(new[]{ V(0f, -.3f), V(r * .3f, -.27f), V(r * .65f, -.18f), V(r * .9f, -.08f), V(r, 0f) }, 14, (t, a) => Odd(a, 14) ? mesh2 : mesh);
            s.place = Matrix4x4.identity;
            return s.Build("Net hoop");
        }
        // A chunky hand lantern: a steel ring for the fist, a peaked cap, four gold posts round warm glass, a base.
        static Mesh LanternMesh()
        {
            var s = new Sculpt();
            Color glass = Hex("FFE6A0", .9f), glassDeep = Hex("F2B85A", .8f);
            var ring = new Vector3[13];
            for (int i = 0; i < ring.Length; i++) { float a = Mathf.Lerp(-.2f, Mathf.PI + .2f, i / 12f); ring[i] = new Vector3(Mathf.Cos(a) * .035f, .02f + Mathf.Sin(a) * .05f, 0f); }
            s.Tube(ring, t => .009f, 6, t => KitSteelDark, false);
            s.place = Matrix4x4.Translate(new Vector3(0f, -.05f, 0f));
            s.Lathe(new[]{ V(.09f, 0f), V(.095f, .012f), V(.034f, .058f), V(.014f, .072f), V(0f, .074f) }, 8, (t, a) => t < .3f ? KitSteelDark : KitSteelMid);
            s.place = Matrix4x4.identity;
            s.Pillow(new Vector3(0f, -.16f, 0f), new Vector3(.062f, .1f, .062f), 5f, 10, 6, d => Mathf.Abs(d.y) > .7f ? glassDeep : glass);
            foreach (float x in new[]{ -.064f, .064f }) foreach (float z in new[]{ -.064f, .064f }) s.Tube(new[]{ new Vector3(x, -.27f, z), new Vector3(x, -.05f, z) }, t => .012f, 6, t => KitGold);
            s.Pillow(new Vector3(0f, -.275f, 0f), new Vector3(.085f, .018f, .085f), 4f, 12, 6, d => d.y > .5f ? KitSteelMid : KitSteelDark);
            return s.Build("Hand lantern");
        }

        static void InstallHandTools(PlayerToolbelt belt)
        {
            belt.pickHead = ToolPiece("Pickaxe head", PickHeadMesh(), belt.tool);
            belt.shovelBlade = ToolPiece("Shovel blade", ShovelBladeMesh(), belt.tool);
            belt.netHandle = ToolPiece("Net handle", NetHandleMesh(), belt.tool);
            belt.netHoop = ToolPiece("Net hoop", NetHoopMesh(), belt.tool);
            belt.lanternBody = ToolPiece("Hand lantern", LanternMesh(), belt.tool);
            // The lantern's own warm light, on the lantern itself (the swing check treats every piece as solid, so no
            // empty node is added under the tool).
            var light = belt.lanternBody.AddComponent<Light>();
            light.type = LightType.Point; light.color = new Color(1f, .8f, .5f); light.range = 7f; light.intensity = 1.6f; light.shadows = LightShadows.None;
            light.enabled = false;
            foreach (GameObject piece in new[]{ belt.pickHead, belt.shovelBlade, belt.netHandle, belt.netHoop, belt.lanternBody }) piece.SetActive(false);
        }
    }
}
