using UnityEngine;
using static CozyQuest.Editor.Sculpt;

namespace CozyQuest.Editor
{
    // More hand tools: the pickaxe and the shovel on the long shaft the hoe and the axe share, the bug net on a thin
    // handle of its own, and a hand lantern that hangs from the fist. Authored in the held tool's space (the fist closes
    // at y 0.06, the head leads along +z), each piece fitted into its own box like the others.
    public static partial class VillageBuilder
    {
        static readonly Color ToolIron = Hex("50555C", .55f), ToolIronDark = Hex("3A3E44", .5f), ToolBright = Hex("C8CED4", .9f);
        // A curved iron bar across the top of the shaft: a point in front, a chisel behind.
        static Mesh PickHeadMesh()
        {
            var s = new Sculpt();
            s.Lathe(new[]{ V(0f, .6f), V(.036f, .6f), V(.04f, .61f), V(.04f, .675f), V(.034f, .69f), V(0f, .69f) }, 10, (t, a) => ToolIronDark);
            var spine = Curve(new Vector3(0f, .6f, -.21f), new Vector3(0f, .7f, .0f), new Vector3(0f, .59f, .25f), 9);
            s.Tube(spine, t => t < .5f ? Mathf.Lerp(.022f, .03f, t * 2f) : Mathf.Lerp(.03f, .004f, (t - .5f) * 2f), 7, t => t > .88f || t < .06f ? ToolBright : ToolIron);
            return s.Build("Pickaxe head");
        }
        // A rounded steel blade continuing the shaft, on an iron socket.
        static Mesh ShovelBladeMesh()
        {
            var s = new Sculpt();
            s.Lathe(new[]{ V(0f, .64f), V(.03f, .64f), V(.032f, .7f), V(.026f, .75f), V(0f, .76f) }, 10, (t, a) => ToolIronDark);
            s.Pillow(new Vector3(0f, .87f, .006f), new Vector3(.105f, .13f, .011f), 3.4f, 14, 8, d => d.y > .75f ? ToolBright : Mathf.Abs(d.z) > .5f ? ToolIron : Shade(ToolIron, .85f));
            s.Tube(new[]{ new Vector3(0f, .74f, .012f), new Vector3(0f, .9f, .016f) }, t => .012f, 5, t => Shade(ToolIron, 1.1f), false);
            return s.Build("Shovel blade");
        }
        static Mesh NetHandleMesh()
        {
            var s = new Sculpt();
            Color ash = Hex("D0A870", .18f), grain = Hex("B08850", .12f), wrap = Hex("6E4631", .1f);
            // Short below the fist, so the sweep keeps it clear of the body.
            s.Lathe(new[]{ V(0f, -.02f), V(.016f, -.018f), V(.018f, -.005f), V(.016f, .4f), V(.014f, .8f), V(.012f, .83f), V(0f, .835f) }, 8,
                (t, a) => Mix(ash, grain, .5f + .5f * Mathf.Sin(a * 3f + t * 17f)));
            for (int band = 0; band < 3; band++) { float low = .0f + band * .035f; s.Lathe(new[]{ V(.017f, low), V(.02f, low + .004f), V(.02f, low + .032f), V(.017f, low + .036f) }, 8, (t, a) => wrap); }
            return s.Build("Net handle");
        }
        // A wire hoop facing along +z, and the net hanging back from it.
        static Mesh NetHoopMesh()
        {
            var s = new Sculpt();
            Color wire = Hex("7A7E84", .6f), mesh = Hex("F0ECE0", .1f), mesh2 = Hex("D8D2C4", .1f);
            const float r = .16f;
            Vector3 centre = new Vector3(0f, .83f + r, 0f);
            var ring = new Vector3[25];
            for (int i = 0; i < ring.Length; i++) { float a = i * Mathf.PI * 2f / (ring.Length - 1); ring[i] = centre + new Vector3(Mathf.Sin(a) * r, -Mathf.Cos(a) * r, 0f); }
            s.Tube(ring, t => .008f, 5, t => wire, false);
            s.place = Matrix4x4.TRS(centre, Quaternion.Euler(-90f, 0f, 0f), Vector3.one);
            s.Lathe(new[]{ V(r, 0f), V(r * .9f, .08f), V(r * .65f, .18f), V(r * .3f, .27f), V(0f, .3f) }, 14, (t, a) => Odd(a, 14) ? mesh : mesh2);
            s.place = Matrix4x4.TRS(centre, Quaternion.Euler(90f, 0f, 0f), Vector3.one);
            s.Lathe(new[]{ V(0f, -.3f), V(r * .3f, -.27f), V(r * .65f, -.18f), V(r * .9f, -.08f), V(r, 0f) }, 14, (t, a) => Odd(a, 14) ? mesh2 : mesh);
            s.place = Matrix4x4.identity;
            return s.Build("Net hoop");
        }
        // A small hand lantern: a ring for the fist, a peaked cap, four posts round warm glass, a base.
        static Mesh LanternMesh()
        {
            var s = new Sculpt();
            Color glass = Hex("FFE6A0", .9f), glassDeep = Hex("F2B85A", .8f), brass = Hex("C9A15A", .8f);
            var ring = new Vector3[13];
            for (int i = 0; i < ring.Length; i++) { float a = Mathf.Lerp(-.2f, Mathf.PI + .2f, i / 12f); ring[i] = new Vector3(Mathf.Cos(a) * .035f, .02f + Mathf.Sin(a) * .05f, 0f); }
            s.Tube(ring, t => .006f, 5, t => ToolIronDark, false);
            s.place = Matrix4x4.Translate(new Vector3(0f, -.05f, 0f));
            s.Lathe(new[]{ V(.085f, 0f), V(.09f, .01f), V(.03f, .055f), V(.012f, .07f), V(0f, .072f) }, 4, (t, a) => ToolIronDark);
            s.place = Matrix4x4.identity;
            s.Pillow(new Vector3(0f, -.16f, 0f), new Vector3(.06f, .1f, .06f), 5f, 10, 6, d => Mathf.Abs(d.y) > .7f ? glassDeep : glass);
            foreach (float x in new[]{ -.062f, .062f }) foreach (float z in new[]{ -.062f, .062f }) s.Block(new Vector3(x, -.16f, z), new Vector3(.014f, .22f, .014f), brass);
            s.Block(new Vector3(0f, -.275f, 0f), new Vector3(.15f, .025f, .15f), ToolIronDark);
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
