using System.Collections.Generic;
using UnityEngine;
using static CozyQuest.Editor.Sculpt;

namespace CozyQuest.Editor
{
    // ---- The hand tools, all in the look of the KayKit adventurers' own axe (Documentation/FREE_CHARACTER_ASSETS.md,
    // "Tools in the pack's look"). Every handle is the axe's own handle (its curved wooden shaft, blue-grey wrapped grip and
    // flared pommel), stretched or shortened; every head is built as the pack builds its weapons (KitMesh): a few chunky,
    // bevelled parts, soft where faces meet gently and sharp at corners, each painted from a swatch of the Barbarian's
    // atlas, light at the top and darker below. Authored in the held tool's space: the fist closes at y 0.06 and the handle
    // runs up +y; the hoe, sickle, pickaxe, shovel and net lead along +z, the axe and hammer along +x.
    public static partial class VillageBuilder
    {
        // The swatches of the Barbarian's atlas the pack's weapons are painted from.
        const int KitSteel = 11, KitBright = 10, KitDark = 4, KitWood = 13, KitGrip = 18, KitGold = 17, KitCream = 25;
        static KitPaint Steel => new KitPaint(KitSteel, .3f);
        static KitPaint Gold => new KitPaint(KitGold, .4f);
        /// <summary>Where the long tools' shared handle ends (the hoe, pickaxe and shovel sit on it).</summary>
        const float LongHandleTop = .74f;

        /// <summary>The handle of the pack's axe for any tool: its flared pommel, wrapped grip and curved lower shaft as the
        /// pack made them (with the wrapped band under the head for a long tool; cut at the grip for a short one), and a
        /// straight wooden shaft of the same thickness on up to <paramref name="top"/>; turned about its length by
        /// <paramref name="turn"/> degrees so its gentle bow leans the way the tool leads (the axe's leans towards +x). A small
        /// tool's butt below the fist is drawn in by <paramref name="butt"/> and its handle slimmed by <paramref name="girth"/>
        /// (as the pack's daggers have slimmer grips), so it swings clear of the legs.</summary>
        static Mesh KitHandle(float top, float turn, string name, float butt = 1f, float girth = 1f)
        {
            Mesh source = AxeHandleMesh();
            Vector3[] v = source.vertices, n = source.normals; int[] t = source.triangles;
            float fist = VillageWalkAnimation.ToolGripPoint.y;
            if (butt < 1f || girth < 1f)
            {
                for (int i = 0; i < v.Length; i++)
                {
                    float y = v[i].y < fist ? fist + (v[i].y - fist) * butt : v[i].y, ky = v[i].y < fist ? butt : 1f;
                    v[i] = new Vector3(v[i].x * girth, y, v[i].z * girth);
                    n[i] = new Vector3(n[i].x / girth, n[i].y / ky, n[i].z / girth).normalized;
                }
                source.vertices = v; source.normals = n;
            }
            float cut = top >= .5f ? .426f : .205f;
            // How thick the wood is, and where its middle runs, between the grip and the band.
            Vector3 middle = Vector3.zero; int count = 0;
            foreach (Vector3 p in v) if (p.y > .25f && p.y < .38f) { middle += p; count++; }
            middle = count > 0 ? middle / count : Vector3.zero;
            float radius = 0f;
            foreach (Vector3 p in v) if (p.y > .25f && p.y < .38f) radius += new Vector2(p.x - middle.x, p.z - middle.z).magnitude / count;
            // How wide the handle is where it is cut (the band, or the top of the grip): the new shaft starts with a lid that
            // wide, so the cut is closed.
            float lid = radius;
            foreach (Vector3 p in v) if (p.y > cut - .02f && p.y <= cut) lid = Mathf.Max(lid, new Vector2(p.x - middle.x, p.z - middle.z).magnitude);
            var kept = new List<int>();
            for (int i = 0; i < t.Length; i += 3)
                if (v[t[i]].y <= cut && v[t[i + 1]].y <= cut && v[t[i + 2]].y <= cut) { kept.Add(t[i]); kept.Add(t[i + 1]); kept.Add(t[i + 2]); }
            source.SetTriangles(kept, 0);
            var k = new KitMesh();
            k.At(Vector3.zero, Quaternion.Euler(0f, turn, 0f));
            k.Import(source, Matrix4x4.identity);
            Object.DestroyImmediate(source);
            Vector3 foot = new Vector3(middle.x, cut - .003f, middle.z), head = new Vector3(middle.x, top, middle.z);
            var shaft = new[]{ foot, foot + Vector3.up * .006f, Vector3.Lerp(foot, head, .5f), head };
            k.Tube(shaft, u => u < .1f ? lid : radius * Mathf.Lerp(1f, .9f, u), 8, new KitPaint(KitWood, .05f));
            return k.Build(name);
        }

        /// <summary>Every hand tool standing in a row beside the pack's own axe, from the front and from above, rendered to
        /// Library/CozyQuestToolLineup.png without touching the scene (Library/CozyQuestToolPreview.request).</summary>
        [UnityEditor.MenuItem("CozyQuest/Tools: render the lineup")]
        static void ToolLineup()
        {
            LoadPalette();
            string[] names = { "Axe", "Hoe", "Pickaxe", "Shovel", "Sickle", "Hammer", "BugNet", "Lantern", "FishingRod", "WateringCan" };
            var root = new GameObject("Tool lineup") { hideFlags = HideFlags.HideAndDontSave }.transform;
            root.position = IconStudio + Vector3.right * 40f;
            var made = new List<Mesh>();
            for (int i = 0; i < names.Length; i++)
            {
                var tool = new GameObject(names[i]).transform;
                tool.SetParent(root, false);
                // Upright, leading to the right; the rod laid shorter so the row fits.
                bool across = names[i] is "Axe" or "Hammer";
                tool.localPosition = new Vector3(i * .5f, names[i] == "Lantern" ? .4f : 0f, 0f);
                tool.localRotation = across ? Quaternion.identity : Quaternion.Euler(0f, 90f, 0f);
                BuildIconModel(names[i], tool, made);
                if (names[i] == "FishingRod") tool.localScale = new Vector3(1f, .55f, 1f);
            }
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var camera = new GameObject("Lineup camera") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<Camera>();
            camera.orthographic = true; camera.orthographicSize = .8f; camera.aspect = 3.4f;
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.92f, .89f, .82f);
            var data = camera.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); data.renderPostProcessing = false;
            Vector3 middle = root.position + new Vector3(names.Length * .5f * .5f - .2f, .45f, 0f);
            var shots = new List<Texture2D>();
            foreach (Vector3 from in new[]{ new Vector3(0f, .35f, -1f), new Vector3(.35f, .9f, -.8f) })
            {
                camera.transform.SetPositionAndRotation(middle + from.normalized * 6f, Quaternion.LookRotation(-from.normalized, Vector3.up));
                var target = new RenderTexture(2040, 600, 24);
                camera.targetTexture = target; camera.Render(); camera.targetTexture = null;
                RenderTexture.active = target;
                var shot = new Texture2D(2040, 600, TextureFormat.RGB24, false); shot.ReadPixels(new Rect(0, 0, 2040, 600), 0, 0); shot.Apply();
                RenderTexture.active = null; target.Release(); Object.DestroyImmediate(target);
                shots.Add(shot);
            }
            var sheet = new Texture2D(2040, 1200, TextureFormat.RGB24, false);
            sheet.SetPixels(0, 600, 2040, 600, shots[0].GetPixels()); sheet.SetPixels(0, 0, 2040, 600, shots[1].GetPixels()); sheet.Apply();
            System.IO.File.WriteAllBytes("Library/CozyQuestToolLineup.png", sheet.EncodeToPNG());
            foreach (Texture2D t in shots) Object.DestroyImmediate(t);
            Object.DestroyImmediate(sheet); Object.DestroyImmediate(camera.gameObject); Object.DestroyImmediate(root.gameObject);
            foreach (Mesh m in made) Object.DestroyImmediate(m);
            Debug.Log("CozyQuest: tool lineup rendered to Library/CozyQuestToolLineup.png");
        }

        // ---- The long tools, on one shared handle.
        static Mesh ToolHandleMesh() => KitHandle(LongHandleTop, -90f, "Tool handle");
        /// <summary>The middle of the hoe, foot of the handle to top of the head, up its length (where it is slung from).</summary>
        static float HoeMiddle
        {
            get
            {
                Mesh handle = ToolHandleMesh(), head = HoeHeadMesh();
                float y = (Mathf.Min(handle.bounds.min.y, head.bounds.min.y) + Mathf.Max(handle.bounds.max.y, head.bounds.max.y)) * .5f;
                Object.DestroyImmediate(handle); Object.DestroyImmediate(head);
                return y;
            }
        }
        // A socket round the top of the long handle.
        static void KitSocket(KitMesh k) => k.Box(new Vector3(0f, LongHandleTop - .04f, 0f), new Vector3(.09f, .13f, .1f), .02f, Steel);
        /// <summary>The hoe: a thick neck forward from the socket and a broad blade widening to its edge, tipped a little
        /// down, brightest along the edge.</summary>
        static Mesh HoeHeadMesh()
        {
            var k = new KitMesh();
            KitSocket(k);
            k.Box(new Vector3(0f, LongHandleTop - .04f, .07f), new Vector3(.056f, .056f, .08f), .014f, Steel);
            // Tipped well down from the neck, like a 7, so it reads as a hoe from above.
            k.At(new Vector3(0f, LongHandleTop - .05f, .095f), Quaternion.Euler(52f, 0f, 0f) * Quaternion.Euler(90f, 0f, 0f));
            k.Slab(new[]{ V(-.07f, -.01f), V(.07f, -.01f), V(.12f, .1f), V(.125f, .15f), V(-.125f, .15f), V(-.12f, .1f) }, .034f, .012f,
                new KitPaint(KitSteel, .3f, new Vector3(0f, -.4f, 1f)));
            return k.Build("Hoe head");
        }
        /// <summary>The pickaxe: a thick curved bar across the socket, a point in front and a chisel behind.</summary>
        static Mesh PickHeadMesh()
        {
            var k = new KitMesh();
            KitSocket(k);
            float y = LongHandleTop - .03f;
            var spine = Curve(new Vector3(0f, y - .03f, -.25f), new Vector3(0f, y + .1f, 0f), new Vector3(0f, y - .04f, .29f), 11);
            k.Tube(spine, t => t < .5f ? Mathf.Lerp(.02f, .05f, Mathf.SmoothStep(0f, 1f, t * 2f)) : Mathf.Lerp(.05f, .012f, (t - .5f) * 2f), 6, Steel, true, .5f);
            return k.Build("Pickaxe head");
        }
        /// <summary>The shovel: a broad, pointed spade continuing the handle, on a socket, with a ridge up its back.</summary>
        static Mesh ShovelBladeMesh()
        {
            var k = new KitMesh();
            float y = LongHandleTop;
            k.Box(new Vector3(0f, y - .05f, 0f), new Vector3(.08f, .12f, .06f), .016f, Steel);
            k.Slab(new[]{ V(-.13f, y - .02f), V(.13f, y - .02f), V(.14f, y + .17f), V(.095f, y + .27f), V(0f, y + .31f), V(-.095f, y + .27f), V(-.14f, y + .17f) }, .028f, .011f, Steel);
            k.Box(new Vector3(0f, y + .06f, -.016f), new Vector3(.036f, .15f, .02f), .008f, Steel);
            return k.Build("Shovel blade");
        }

        // ---- The sickle: the axe's handle cut short, a gold collar, and a thick crescent of steel curling forward and back.
        static Mesh SickleHandleMesh()
        {
            var k = new KitMesh();
            Mesh handle = KitHandle(.34f, -90f, "Sickle handle wood", .4f, .62f);
            k.Import(handle, Matrix4x4.identity);
            Object.DestroyImmediate(handle);
            k.Box(new Vector3(0f, .33f, 0f), new Vector3(.055f, .06f, .055f), .012f, Gold);
            return k.Build("Sickle handle");
        }
        static Mesh SickleBladeMesh()
        {
            var k = new KitMesh();
            // Along the crescent's middle, in (forward, up): out from the collar, up, and curling back over.
            var spine = new List<Vector2>();
            foreach (Vector3 p in Curve(new Vector3(0f, .34f, 0f), new Vector3(.24f, .36f, 0f), new Vector3(.27f, .52f, 0f), 7)) spine.Add(p);
            Vector3[] over = Curve(new Vector3(.27f, .52f, 0f), new Vector3(.29f, .68f, 0f), new Vector3(.08f, .65f, 0f), 7);
            for (int i = 1; i < over.Length; i++) spine.Add(over[i]);
            var outer = new List<Vector2>(); var inner = new List<Vector2>();
            for (int i = 0; i < spine.Count; i++)
            {
                float t = i / (float)(spine.Count - 1), w = .045f * (1f - t) + .012f * t;
                Vector2 d = (spine[Mathf.Min(i + 1, spine.Count - 1)] - spine[Mathf.Max(i - 1, 0)]).normalized, side = new Vector2(-d.y, d.x);
                outer.Add(spine[i] - side * w); inner.Add(spine[i] + side * w);
            }
            inner.Reverse(); outer.AddRange(inner);
            // The outline is in the plane of the handle and the lead: x of the slab along +z, its depth along x.
            k.At(Vector3.zero, Quaternion.Euler(0f, -90f, 0f));
            k.Slab(outer.ToArray(), .024f, .005f, new KitPaint(KitSteel, .3f, new Vector3(0f, 1f, .4f)));
            return k.Build("Sickle blade");
        }

        // ---- The hammer: the axe's handle a little shorter, and a chunky steel block across its top, the striking face
        // bright towards +x and a short peen behind.
        static Mesh HammerHandleMesh() => KitHandle(.6f, 0f, "Hammer handle");
        static Mesh HammerHeadMesh()
        {
            var k = new KitMesh();
            k.Box(new Vector3(.015f, .58f, 0f), new Vector3(.24f, .11f, .11f), .024f, Steel);
            k.Box(new Vector3(.15f, .58f, 0f), new Vector3(.035f, .13f, .13f), .014f, new KitPaint(KitBright, .4f));
            k.Box(new Vector3(-.13f, .58f, 0f), new Vector3(.04f, .08f, .08f), .012f, Steel);
            return k.Build("Hammer head");
        }

        // ---- The bug net: the axe's handle drawn long, a thick gold hoop facing forward and a cream net hanging behind.
        const float NetTop = .82f, NetRadius = .17f;
        static Mesh NetHandleMesh() => KitHandle(NetTop, -90f, "Net handle");
        static Mesh NetHoopMesh()
        {
            var k = new KitMesh();
            Vector3 centre = new Vector3(0f, NetTop + NetRadius, 0f);
            var ring = new Vector3[25];
            for (int i = 0; i < ring.Length; i++) { float a = i * Mathf.PI * 2f / (ring.Length - 1); ring[i] = centre + new Vector3(Mathf.Sin(a) * NetRadius, -Mathf.Cos(a) * NetRadius, 0f); }
            k.Tube(ring, t => .016f, 6, Gold, false);
            k.Box(new Vector3(0f, NetTop, 0f), new Vector3(.05f, .07f, .05f), .012f, Gold);
            var net = new[]{ V(NetRadius - .005f, 0f), V(NetRadius * .88f, .07f), V(NetRadius * .6f, .15f), V(NetRadius * .25f, .21f), V(0f, .23f) };
            k.At(centre, Quaternion.Euler(-90f, 0f, 0f));
            k.Lathe(net, 10, new KitPaint(KitCream, .05f));
            k.Lathe(net, 10, new KitPaint(KitCream, .05f), 0f, true);
            return k.Build("Net hoop");
        }

        // ---- The hand lantern: a steel ring for the fist, a peaked cap, warm glass between four gold posts, a base.
        static Mesh LanternMesh()
        {
            var k = new KitMesh();
            var ring = new Vector3[13];
            for (int i = 0; i < ring.Length; i++) { float a = Mathf.Lerp(-.2f, Mathf.PI + .2f, i / 12f); ring[i] = new Vector3(Mathf.Cos(a) * .042f, .02f + Mathf.Sin(a) * .05f, 0f); }
            k.Tube(ring, t => .011f, 6, new KitPaint(KitDark, .25f), true);
            k.Lathe(new[]{ V(.1f, -.05f), V(.1f, -.036f), V(.035f, .008f), V(0f, .024f) }, 4, Steel, .5f);
            k.Box(new Vector3(0f, -.165f, 0f), new Vector3(.12f, .19f, .12f), .02f, KitPaint.Between(Hex("FFF3C4"), Hex("F2B85A"), .6f, Vector3.up));
            foreach (float x in new[]{ -.068f, .068f }) foreach (float z in new[]{ -.068f, .068f })
                k.Box(new Vector3(x, -.165f, z), new Vector3(.03f, .22f, .03f), .008f, Gold);
            k.Box(new Vector3(0f, -.058f, 0f), new Vector3(.17f, .028f, .17f), .01f, Steel);
            k.Box(new Vector3(0f, -.28f, 0f), new Vector3(.18f, .04f, .18f), .014f, Steel);
            return k.Build("Hand lantern");
        }

        // ---- The rod: the axe's grip and pommel with a short shaft, a steel reel under it (towards +z, which is down while
        // fishing), and a long tapered cane with gold guides.
        const float RodFrom = .27f;
        static Mesh RodButtMesh()
        {
            var k = new KitMesh();
            Mesh grip = KitHandle(.3f, -90f, "Rod grip");
            k.Import(grip, Matrix4x4.identity);
            Object.DestroyImmediate(grip);
            k.Box(new Vector3(0f, .08f, .032f), new Vector3(.02f, .04f, .04f), .006f, new KitPaint(KitDark, .25f));
            k.At(new Vector3(0f, .08f, .075f), Quaternion.Euler(0f, 0f, 90f));
            k.Lathe(new[]{ V(0f, -.024f), V(.034f, -.024f), V(.042f, -.016f), V(.042f, .016f), V(.034f, .024f), V(0f, .024f) }, 8, Steel);
            k.Lathe(new[]{ V(0f, -.03f), V(.012f, -.03f), V(.012f, .03f), V(0f, .03f) }, 6, Gold);
            k.At(Matrix4x4.identity);
            k.Tube(new[]{ new Vector3(.03f, .08f, .075f), new Vector3(.046f, .08f, .075f), new Vector3(.046f, .104f, .09f) }, t => .005f, 5, Gold, false);
            k.Box(new Vector3(.046f, .11f, .094f), new Vector3(.018f, .018f, .018f), .006f, new KitPaint(KitWood, .05f));
            return k.Build("Rod butt");
        }
        public const float RodTop = 2.05f;
        static Mesh RodShaftMesh()
        {
            var k = new KitMesh();
            float Radius(float y) => Mathf.Lerp(.015f, .0045f, Mathf.Pow(Mathf.InverseLerp(RodFrom, RodTop, y), .8f));
            var profile = new List<Vector2> { V(0f, RodFrom), V(Radius(RodFrom), RodFrom) };
            for (int i = 1; i <= 10; i++) { float y = Mathf.Lerp(RodFrom, RodTop - .02f, i / 10f); profile.Add(V(Radius(y), y)); }
            profile.Add(V(0f, RodTop - .02f));
            k.Lathe(profile.ToArray(), 6, new KitPaint(KitWood, .08f));
            k.Lathe(new[]{ V(0f, RodTop - .025f), V(Radius(RodTop) + .001f, RodTop - .025f), V(Radius(RodTop), RodTop - .004f), V(0f, RodTop) }, 6, Gold);
            // Line guides: gold rings standing off the side the reel hangs on, bound in the blue-grey leather.
            foreach (float y in new[]{ .5f, .85f, 1.15f, 1.45f, 1.72f, 1.95f })
            {
                float r = Radius(y), g = Mathf.Lerp(.009f, .005f, Mathf.InverseLerp(RodFrom, RodTop, y));
                k.Lathe(new[]{ V(r, y - .012f), V(r + .002f, y - .01f), V(r + .002f, y + .01f), V(r, y + .012f) }, 6, new KitPaint(KitGrip, .08f));
                var hoop = new Vector3[11];
                for (int i = 0; i < hoop.Length; i++) { float a = i * Mathf.PI * 2f / (hoop.Length - 1); hoop[i] = new Vector3(0f, y + Mathf.Sin(a) * g, r + g + .002f + Mathf.Cos(a) * g); }
                k.Tube(hoop, t => .0022f, 5, Gold, false);
            }
            return k.Build("Rod shaft");
        }

        // ---- The watering can, in three pieces kept in their boxes (VillageBuilder.Watering.cs): tinned steel with a gold
        // band, a dark rim and handle, a steel spout and a gold rose.
        static Mesh WateringCanMesh(Matrix4x4 place, bool body, bool spout, bool handle, string name)
        {
            var k = new KitMesh();
            if (body)
            {
                k.place = place * Matrix4x4.Translate(new Vector3(0f, 0f, .19f));
                k.Lathe(new[]{ V(0f, -.158f), V(.09f, -.158f), V(.104f, -.145f), V(.106f, -.12f), V(.106f, .04f), V(.1f, .062f), V(.075f, .085f), V(.05f, .092f), V(0f, .092f) }, 8, Steel, .5f);
                k.Lathe(new[]{ V(.106f, -.07f), V(.111f, -.066f), V(.111f, -.034f), V(.106f, -.03f) }, 8, Gold, .5f);
                k.Lathe(new[]{ V(.046f, .088f), V(.054f, .094f), V(.052f, .106f), V(.042f, .108f), V(.04f, .094f) }, 8, new KitPaint(KitDark, .25f), .5f);
            }
            if (handle)
            {
                k.place = place;
                var loop = new[]{ new Vector3(0, .08f, .11f), new Vector3(0, .112f, .05f), new Vector3(0, .1f, 0), new Vector3(0, .06f, -.012f), new Vector3(0, 0f, -.014f),
                    new Vector3(0, -.06f, .004f), new Vector3(0, -.1f, .075f) };
                k.Tube(loop, t => .013f, 6, new KitPaint(KitDark, .25f));
            }
            if (spout)
            {
                k.place = place * Matrix4x4.TRS(SpoutFrom, SpoutTurn, Vector3.one);
                float l = SpoutLength;
                k.Lathe(new[]{ V(0f, -.01f), V(.017f, -.01f), V(.015f, .05f), V(.013f, l * .7f), V(.012f, l - .004f), V(0f, l - .004f) }, 6, Steel);
                k.Lathe(new[]{ V(0f, l - .006f), V(.016f, l - .006f), V(.03f, l + .01f), V(.031f, l + .016f), V(.026f, l + .02f), V(0f, l + .019f) }, 8, Gold);
            }
            return k.Build(name);
        }
    }
}
