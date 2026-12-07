using System.Collections.Generic;
using UnityEngine;
using static CozyQuest.Editor.Sculpt;

namespace CozyQuest.Editor
{
    // The creatures' models: one body plan each, a few frames apiece. Every model faces +z with its feet (or, for a
    // flier, its middle) at the origin, and is drawn a little larger than life so it reads from the village camera.
    public static partial class VillageBuilder
    {
        static bool Has(WildSpec w, Look look) => (w.look & look) != 0;
        static Mesh[] CreatureFrames(WildSpec w)
        {
            var frames = new List<Mesh>();
            int count = w.plan switch
            {
                Plan.Bird => w.move == CreatureMove.Paddle || w.move == CreatureMove.Wade ? 1 : 4,
                Plan.Butterfly or Plan.Moth => 4,
                Plan.Bee or Plan.Dragonfly or Plan.Damselfly or Plan.Cicada or Plan.Mayfly or Plan.Bat => 3,
                Plan.Beetle => w.move == CreatureMove.Crawl ? 1 : 3,
                Plan.Hopper or Plan.Caterpillar or Plan.Rabbit or Plan.Squirrel or Plan.Frog or Plan.Mouse or Plan.Fox or Plan.Lizard => 2,
                _ => 1,
            };
            for (int frame = 0; frame < count; frame++)
            {
                var s = new Sculpt();
                var rng = new System.Random(Seed(w.id) + frame);
                switch (w.plan)
                {
                    case Plan.Bird: Bird(s, w, frame, rng); break;
                    case Plan.Butterfly: Butterfly(s, w, frame, false, rng); break;
                    case Plan.Moth: Butterfly(s, w, frame, true, rng); break;
                    case Plan.Bee: Bee(s, w, frame, rng); break;
                    case Plan.Dragonfly: Dragonfly(s, w, frame, false, rng); break;
                    case Plan.Damselfly: Dragonfly(s, w, frame, true, rng); break;
                    case Plan.Beetle: Beetle(s, w, frame, rng); break;
                    case Plan.Hopper: Hopper(s, w, frame, rng); break;
                    case Plan.Cicada: Cicada(s, w, frame, rng); break;
                    case Plan.Strider: Strider(s, w, rng); break;
                    case Plan.Mayfly: Mayfly(s, w, frame, rng); break;
                    case Plan.Snail: Snail(s, w, rng); break;
                    case Plan.Caterpillar: Caterpillar(s, w, frame, rng); break;
                    case Plan.Rabbit: Rabbit(s, w, frame, rng); break;
                    case Plan.Squirrel: Squirrel(s, w, frame, rng); break;
                    case Plan.Hedgehog: Hedgehog(s, w, rng); break;
                    case Plan.Frog: Frog(s, w, frame, rng); break;
                    case Plan.Turtle: Turtle(s, w, rng); break;
                    case Plan.Mouse: Mouse(s, w, frame, rng); break;
                    case Plan.Fox: Fox(s, w, frame, rng); break;
                    case Plan.Bat: Bat(s, w, frame, rng); break;
                    case Plan.Lizard: Lizard(s, w, frame, rng); break;
                }
                frames.Add(s.Build(w.id + " " + frame));
            }
            return frames.ToArray();
        }

        // A flat shape in the current place's XZ plane, both faces a hair apart, fanned from its middle.
        static void FlatShape(Sculpt s, Vector2[] outline, Color color, float lift = 0f)
        {
            Vector2 middle = Vector2.zero;
            foreach (Vector2 p in outline) middle += p;
            middle /= outline.Length;
            for (int face = 0; face < 2; face++)
            {
                float y = lift + (face == 0 ? .0012f : -.0012f);
                int centre = s.Point(new Vector3(middle.x, y, middle.y), color);
                var rim = new int[outline.Length];
                for (int i = 0; i < outline.Length; i++) rim[i] = s.Point(new Vector3(outline[i].x, y, outline[i].y), color);
                for (int i = 0; i < outline.Length; i++)
                {
                    int n = (i + 1) % outline.Length;
                    if (face == 0) s.Triangle(centre, rim[n], rim[i]); else s.Triangle(centre, rim[i], rim[n]);
                }
            }
        }
        static Vector2[] Scaled(Vector2[] shape, float sx, float sz)
        {
            var result = new Vector2[shape.Length];
            for (int i = 0; i < shape.Length; i++) result[i] = new Vector2(shape[i].x * sx, shape[i].y * sz);
            return result;
        }
        static Vector2[] Disc(Vector2 centre, float radius, int sides = 8)
        {
            var result = new Vector2[sides];
            for (int i = 0; i < sides; i++) { float a = i * Mathf.PI * 2f / sides; result[i] = centre + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius; }
            return result;
        }
        static Vector2[] Oval(float halfX, float halfZ, Vector2 centre, int sides = 10)
        {
            var result = new Vector2[sides];
            for (int i = 0; i < sides; i++) { float a = i * Mathf.PI * 2f / sides; result[i] = centre + new Vector2(Mathf.Cos(a) * halfX, Mathf.Sin(a) * halfZ); }
            return result;
        }
        static Color Dark => Hex("1E1A18", .6f);
        static Color Eye => Hex("141210", .9f);

        // ---- Birds. Frame 0 stands (or floats); 1 to 3 fly, wings up, level and down.
        static void Bird(Sculpt s, WildSpec w, int frame, System.Random rng)
        {
            float L = w.size;
            bool duck = Has(w, Look.Duck), owl = Has(w, Look.Owl), longLegs = Has(w, Look.LongLegs), longNeck = Has(w, Look.LongNeck), flying = frame > 0;
            float bodyH = L * (owl ? .24f : duck ? .15f : .16f), bodyW = L * (owl ? .19f : duck ? .17f : .13f), bodyLen = L * (owl ? .22f : duck ? .3f : .28f);
            float leg = duck ? 0f : longLegs ? L * .42f : owl ? L * .06f : L * .09f;
            Vector3 body = new Vector3(0f, duck ? bodyH * .45f : leg + bodyH, 0f);
            Color back = w.a, belly = w.b, head = w.c, accent = w.d;
            bool accentBeak = duck || w.id is "blackbird" or "starling" or "cardinal" or "heron" or "pigeon";
            Color beak = accentBeak ? accent : owl ? Hex("5A4A3A", .3f) : Hex("3A3228", .3f);
            Color wing = w.id is "goldfinch" or "chaffinch" or "jay" ? Shade(back, .8f) : w.id == "magpie" ? accent : Shade(back, .88f);
            Color bar = w.id is "goldfinch" or "chaffinch" or "jay" ? accent : Shade(wing, 1.15f);
            Color Speck(Vector3 d, Color c) => Has(w, Look.Spots) && d.y < .3f && Hash(Mathf.RoundToInt(d.x * 9f), Mathf.RoundToInt(d.z * 9f + d.y * 20f), 5) < .3f ? Shade(back, .7f) : c;
            s.Blob(body, new Vector3(bodyW, bodyH, bodyLen), 12, 8, rng, d => d.y > .2f ? back : Speck(d, d.z > .3f && !duck ? Color.Lerp(belly, head, .15f) : belly), .02f);
            // Neck and head.
            float r = L * (owl ? .15f : duck ? .09f : .1f);
            Vector3 headAt = body + new Vector3(0f, bodyH * (owl ? 1.05f : .85f), bodyLen * (owl ? .35f : .8f));
            if (longNeck)
            {
                headAt = body + new Vector3(0f, L * (duck ? .42f : .5f), bodyLen * (duck ? .75f : 1.1f));
                Vector3 neckFrom = body + new Vector3(0f, bodyH * .4f, bodyLen * .7f);
                s.Tube(Curve(neckFrom, neckFrom + new Vector3(0f, L * .3f, L * (duck ? -.05f : .02f)), headAt - new Vector3(0f, r * .5f, 0f), 7), t => r * .55f, 7, t => Color.Lerp(duck ? back : belly, head, t), false);
            }
            s.Blob(headAt, Vector3.one * r, 10, 7, rng, d =>
            {
                if (owl && d.z > .35f) return Color.Lerp(belly, Color.white, w.id == "barnowl" ? .5f : .1f);
                if (Has(w, Look.Mask) && Mathf.Abs(d.y - .15f) < .22f && Mathf.Abs(d.x) > .55f) return Dark;
                if (w.id is "greattit" or "bluetit" && Mathf.Abs(d.x) > .6f && d.y < .2f && d.y > -.5f) return Hex("F4F2EC", .1f);
                if (w.id is "goldfinch" && d.z < .3f) return Hex("F4F2EC", .1f);
                if (w.id is "mallard" && d.y < -.5f) return Hex("F4F4F0", .1f);
                return d.y > .1f || w.id is "cardinal" or "blackbird" or "crow" ? head : Color.Lerp(head, belly, .5f);
            }, .02f);
            // Eyes: to the sides, or both to the front for an owl.
            foreach (float side in new[]{ -1f, 1f })
            {
                Vector3 eye = owl ? headAt + new Vector3(side * r * .42f, r * .12f, r * .85f) : headAt + new Vector3(side * r * .78f, r * .25f, r * .42f);
                float size = owl ? r * .28f : r * .17f;
                if (owl) s.Blob(eye, Vector3.one * size, 8, 5, rng, d => w.id == "barnowl" ? Eye : Hex("E8B030", .6f), .01f);
                s.Blob(eye + (owl ? new Vector3(0f, 0f, size * .45f) : new Vector3(side * size * .3f, 0f, 0f)), Vector3.one * size * (owl ? .55f : .9f), 6, 4, rng, d => Eye, .01f);
            }
            // The beak: short and stout, long and sharp, or a flat bill.
            Vector3 tip = headAt + new Vector3(0f, -r * .1f, r * .85f);
            float length = L * (Has(w, Look.LongBeak) ? (w.id == "hummingbird" ? .3f : .2f) : duck ? .12f : owl ? .04f : .07f);
            if (duck) s.Pillow(tip + new Vector3(0f, -r * .15f, length * .45f), new Vector3(r * .45f, r * .18f, length * .55f), 2.6f, 8, 5, d => beak);
            else s.Tube(new[]{ tip, tip + new Vector3(0f, -length * .08f, length * .55f), tip + new Vector3(0f, -length * (owl ? .5f : .15f), length) }, t => Mathf.Lerp(r * (owl ? .18f : .26f), r * .03f, t), 6, t => beak);
            if (Has(w, Look.Crest)) s.Leaf(new[]{ headAt + new Vector3(0f, r * .8f, -r * .1f), headAt + new Vector3(0f, r * 1.4f, -r * .5f), headAt + new Vector3(0f, r * 1.7f, -r * 1.1f) }, Vector3.right, t => r * .3f * (1f - t), 0f, (t, e) => head);
            if (owl && w.id == "owl") foreach (float side in new[]{ -1f, 1f }) s.Leaf(new[]{ headAt + new Vector3(side * r * .5f, r * .8f, 0f), headAt + new Vector3(side * r * .6f, r * 1.25f, -r * .1f) }, Vector3.forward, t => r * .18f * (1f - t), 0f, (t, e) => back);
            // The tail: a fan behind, forked for swallows and swifts, long for magpies, cocked up for a wren.
            float tailLength = L * (Has(w, Look.LongTail) ? .55f : owl ? .14f : duck ? .1f : .3f);
            float cock = Has(w, Look.Cocked) ? 55f : duck ? 25f : 8f;
            Vector3 tailRoot = body + new Vector3(0f, bodyH * .15f, -bodyLen * .85f);
            Vector3 tailDir = Quaternion.Euler(-cock, 0f, 0f) * Vector3.back;
            Color tail = w.id == "magpie" ? Hex("2A3A5A", .5f) : Shade(back, .8f);
            if (Has(w, Look.Fork))
                foreach (float side in new[]{ -1f, 1f })
                    s.Leaf(new[]{ tailRoot, tailRoot + tailDir * tailLength * .5f + Vector3.right * side * L * .03f, tailRoot + tailDir * tailLength * 1.2f + Vector3.right * side * L * .09f }, Vector3.up, t => L * .045f * (1f - t * .8f), 0f, (t, e) => tail);
            else s.Leaf(new[]{ tailRoot, tailRoot + tailDir * tailLength * .5f, tailRoot + tailDir * tailLength }, Vector3.up, t => L * (Has(w, Look.LongTail) ? .05f : .08f) * (.6f + t * .6f), .1f, (t, e) => tail);
            // Wings: folded along the sides when standing, spread when flying.
            float span = L * (w.move == CreatureMove.Soar ? 1f : owl ? .75f : duck ? .7f : .66f);
            float chord = L * (w.move == CreatureMove.Soar ? .13f : .17f);
            float[] angles = { 0f, 55f, 8f, -35f };
            foreach (float side in new[]{ -1f, 1f })
            {
                Vector3 shoulder = body + new Vector3(side * bodyW * .75f, bodyH * .35f, bodyLen * .3f);
                if (!flying)
                {
                    s.Leaf(new[]{ shoulder, body + new Vector3(side * bodyW * .95f, bodyH * .2f, -bodyLen * .3f), body + new Vector3(side * bodyW * .6f, bodyH * .1f, -bodyLen * 1.05f) },
                        new Vector3(side, .6f, 0f), t => L * .07f * Arch(t, .5f) + L * .02f, .1f, (t, e) => e > .7f ? bar : wing);
                    continue;
                }
                s.place = Matrix4x4.TRS(shoulder, Quaternion.Euler(0f, 0f, side * angles[frame]), Vector3.one);
                s.Leaf(new[]{ Vector3.zero, new Vector3(side * span * .45f, 0f, -chord * .1f), new Vector3(side * span, 0f, -chord * .9f) }, Vector3.up,
                    t => chord * (1f - t * .55f), .08f, (t, e) => t > .35f && t < .5f ? bar : t > .8f ? Shade(wing, .8f) : wing);
                s.place = Matrix4x4.identity;
            }
            // Legs and toes, when standing.
            if (!flying && !duck)
            {
                Color legs = longLegs ? Hex("C8B060", .2f) : owl ? Hex("D8C8A0", .1f) : Hex("8A6A50", .2f);
                foreach (float side in new[]{ -1f, 1f })
                {
                    Vector3 hip = body + new Vector3(side * bodyW * .35f, -bodyH * .7f, 0f);
                    Vector3 foot = new Vector3(hip.x, 0f, .01f);
                    s.Tube(new[]{ hip, Vector3.Lerp(hip, foot, .5f) + Vector3.back * L * .02f, foot }, t => L * (longLegs ? .012f : .014f), 4, t => legs, false);
                    s.Tube(new[]{ foot, foot + new Vector3(side * L * .02f, 0f, L * .07f) }, t => L * .009f, 3, t => legs, false);
                }
            }
        }

        // ---- Butterflies and moths. Frame 0 at rest (a butterfly's wings closed above it, a moth's swept flat), 1 to 3
        // the beat: up, level, down.
        static readonly Vector2[] Forewing = { new Vector2(0f, .02f), new Vector2(.25f, .28f), new Vector2(.7f, .36f), new Vector2(.98f, .26f), new Vector2(.9f, .05f), new Vector2(.55f, -.05f), new Vector2(.05f, -.06f) };
        static readonly Vector2[] Hindwing = { new Vector2(0f, -.04f), new Vector2(.2f, -.02f), new Vector2(.55f, -.1f), new Vector2(.72f, -.35f), new Vector2(.5f, -.58f), new Vector2(.2f, -.55f), new Vector2(0f, -.3f) };
        static readonly Vector2[] TailedHindwing = { new Vector2(0f, -.04f), new Vector2(.2f, -.02f), new Vector2(.55f, -.1f), new Vector2(.7f, -.35f), new Vector2(.52f, -.52f), new Vector2(.46f, -.95f), new Vector2(.36f, -.56f), new Vector2(.15f, -.55f), new Vector2(0f, -.3f) };
        static void Butterfly(Sculpt s, WildSpec w, int frame, bool moth, System.Random rng)
        {
            float half = w.size * .5f;
            float[] angles = { moth ? 0f : 82f, 60f, 12f, -22f };
            float angle = angles[frame];
            Color wingColour = w.a, second = w.b, body = w.c, spot = w.d;
            foreach (float side in new[]{ -1f, 1f })
            {
                s.place = Matrix4x4.TRS(new Vector3(side * half * .04f, 0f, 0f), Quaternion.Euler(0f, moth && frame == 0 ? side * -28f : 0f, side * angle), new Vector3(side, 1f, 1f));
                FlatShape(s, Scaled(Forewing, half, half), wingColour);
                FlatShape(s, Scaled(Has(w, Look.Tails) ? TailedHindwing : Hindwing, half, half), moth && w.id == "tigermoth" ? second : Color.Lerp(wingColour, second, w.id == "orangetip" || w.id == "commonblue" ? 0f : .15f));
                // Markings, a hair above the wing on each face.
                if (w.id is "cabbagewhite" or "orangetip" or "brimstone" or "commonblue")
                    FlatShape(s, Scaled(new[]{ new Vector2(.62f, .34f), new Vector2(.98f, .26f), new Vector2(.9f, .05f), new Vector2(.72f, .14f) }, half, half), second, .0012f);
                if (Has(w, Look.Bands))
                    FlatShape(s, Scaled(new[]{ new Vector2(.38f, .32f), new Vector2(.58f, .36f), new Vector2(.62f, -.02f), new Vector2(.44f, -.04f) }, half, half), second, .0012f);
                if (Has(w, Look.Spots))
                    for (int i = 0; i < 3; i++) FlatShape(s, Disc(new Vector2(.62f + i * .1f, .18f + (i % 2) * .08f) * half, half * .05f, 6), spot, .0024f);
                if (Has(w, Look.Eyespots))
                {
                    FlatShape(s, Disc(new Vector2(.72f, .2f) * half, half * .14f, 10), spot, .0024f);
                    FlatShape(s, Disc(new Vector2(.72f, .2f) * half, half * .07f, 8), Dark, .0036f);
                    FlatShape(s, Disc(new Vector2(.42f, -.36f) * half, half * .1f, 10), spot, .0024f);
                }
                s.place = Matrix4x4.identity;
            }
            // The body, head, feelers.
            float fat = half * (moth ? .09f : .055f);
            s.Tube(new[]{ new Vector3(0f, 0f, -half * .55f), new Vector3(0f, .002f, 0f), new Vector3(0f, 0f, half * .28f) }, t => fat * (moth && Has(w, Look.Fuzzy) ? 1.2f : 1f) * (1f - Mathf.Abs(t - .45f) * .6f), 6, t => body);
            s.Blob(new Vector3(0f, 0f, half * .32f), Vector3.one * fat * 1.1f, 6, 4, rng, d => body, .02f);
            foreach (float side in new[]{ -1f, 1f })
            {
                Vector3 root = new Vector3(side * fat * .5f, fat * .5f, half * .36f), end = root + new Vector3(side * half * .18f, half * .12f, half * .42f);
                s.Tube(new[]{ root, Vector3.Lerp(root, end, .5f), end }, t => moth ? half * .018f * (1f - t * .5f) : half * .008f, 3, t => body, false);
                if (!moth) s.Blob(end, Vector3.one * half * .025f, 5, 3, rng, d => body, .01f);
            }
        }

        // ---- Bees and hoverflies: head, a furry thorax, a banded belly, and small clear wings.
        static void Bee(Sculpt s, WildSpec w, int frame, System.Random rng)
        {
            float L = w.size;
            bool fly = w.id == "hoverfly";
            s.Blob(new Vector3(0f, 0f, L * .32f), new Vector3(L * .13f, L * .12f, L * .12f), 8, 5, rng, d => fly && Mathf.Abs(d.x) > .4f && d.z > 0f ? w.d : w.b, .03f);
            s.Blob(new Vector3(0f, L * .02f, L * .1f), new Vector3(L * .17f, L * .16f, L * .16f), 9, 6, rng, d => Has(w, Look.Fuzzy) ? Shade(w.a, .9f) : w.b, Has(w, Look.Fuzzy) ? .12f : .03f);
            s.Blob(new Vector3(0f, -L * .02f, -L * .2f), new Vector3(L * (fly ? .16f : .18f), L * (fly ? .1f : .16f), L * .26f), 10, 6, rng,
                d => Has(w, Look.Stripes) && Mathf.Repeat((d.z + 1f) * 2.2f, 1f) < .45f ? w.b : w.id == "bumblebee" && d.z < -.7f ? w.d : w.a, Has(w, Look.Fuzzy) ? .08f : .02f);
            float[] angles = { -8f, 38f, -12f };
            foreach (float side in new[]{ -1f, 1f })
            {
                s.place = Matrix4x4.TRS(new Vector3(side * L * .08f, L * .15f, L * .1f), Quaternion.Euler(0f, side * (frame == 0 ? -35f : -10f), side * angles[frame]), new Vector3(side, 1f, 1f));
                FlatShape(s, Oval(L * .26f, L * .1f, new Vector2(L * .24f, -L * .05f)), w.c);
                s.place = Matrix4x4.identity;
            }
        }

        // ---- Dragonflies and damselflies: big eyes, a long thin body, four long wings (a damselfly folds its wings
        // over its back at rest).
        static void Dragonfly(Sculpt s, WildSpec w, int frame, bool damsel, System.Random rng)
        {
            float L = w.size;
            float thin = L * (damsel ? .022f : .034f);
            s.Blob(new Vector3(0f, 0f, L * .3f), new Vector3(L * .07f, L * .055f, L * .05f), 8, 5, rng, d => Mathf.Abs(d.x) > .3f ? w.d : w.b, .02f);
            s.Blob(new Vector3(0f, 0f, L * .2f), new Vector3(thin * 1.8f, thin * 2f, L * .08f), 8, 5, rng, d => w.a, .02f);
            var spine = new List<Vector3>();
            for (int i = 0; i <= 8; i++) spine.Add(new Vector3(0f, -L * .02f * Mathf.Sin(i / 8f * Mathf.PI), L * .12f - i * L * .085f));
            s.Tube(spine.ToArray(), t => thin * (1f - t * .3f), 6, t => Has(w, Look.Stripes) && Mathf.Repeat(t * 8f, 1f) < .3f ? w.b : w.a);
            float[] angles = damsel ? new[]{ 80f, 30f, -10f } : new[]{ 2f, 20f, -14f };
            foreach (float side in new[]{ -1f, 1f })
                for (int pair = 0; pair < 2; pair++)
                {
                    s.place = Matrix4x4.TRS(new Vector3(side * thin, thin * 1.5f, L * (.22f - pair * .07f)), Quaternion.Euler(0f, side * (pair == 0 ? -4f : 6f) + (damsel && frame == 0 ? side * -60f : 0f), side * angles[frame]), new Vector3(side, 1f, 1f));
                    FlatShape(s, Oval(L * .24f, L * .045f, new Vector2(L * .24f, 0f)), w.c);
                    if (Has(w, Look.Bands)) FlatShape(s, Oval(L * .08f, L * .04f, new Vector2(L * .3f, 0f)), w.b, .0012f);
                    s.place = Matrix4x4.identity;
                }
        }

        // ---- Beetles: a domed back with its spots, a head, six legs; flying ones open their wing cases.
        static void Beetle(Sculpt s, WildSpec w, int frame, System.Random rng)
        {
            float L = w.size;
            bool flying = frame > 0;
            bool firefly = w.id == "firefly";
            Vector3 middle = new Vector3(0f, flying ? 0f : L * .2f, 0f);
            s.Pillow(middle + new Vector3(0f, 0f, -L * .05f), new Vector3(L * .3f, L * .2f, L * (firefly ? .42f : .36f)), 2.4f, 12, 7, d =>
            {
                if (firefly && d.z < -.5f) return w.d;
                if (Has(w, Look.Spots) && d.y > 0f && Hash(Mathf.RoundToInt(d.x * 4f), Mathf.RoundToInt(d.z * 4f), 3) < .35f) return w.b;
                if (d.y < -.3f) return Shade(w.a, .6f);
                return Mathf.Abs(d.x) < .05f && d.y > .5f ? Shade(w.a, .7f) : w.a;
            });
            s.Blob(middle + new Vector3(0f, -L * .02f, L * .36f), new Vector3(L * .16f, L * .12f, L * .12f), 8, 5, rng, d => w.id == "ladybird" && Mathf.Abs(d.x) > .5f && d.y > 0f ? Hex("F4F0E8", .2f) : w.b, .02f);
            if (Has(w, Look.Crest))
                foreach (float side in new[]{ -1f, 1f })
                    s.Tube(Curve(middle + new Vector3(side * L * .06f, 0f, L * .44f), middle + new Vector3(side * L * .2f, L * .08f, L * .62f), middle + new Vector3(side * L * .04f, L * .06f, L * .78f), 6), t => L * .03f * (1f - t * .6f), 4, t => w.c);
            if (!flying)
                foreach (float side in new[]{ -1f, 1f })
                    for (int k = 0; k < 3; k++)
                    {
                        Vector3 hip = middle + new Vector3(side * L * .2f, -L * .1f, L * (.2f - k * .2f));
                        s.Tube(new[]{ hip, hip + new Vector3(side * L * .16f, L * .02f, L * (k - 1) * .05f), new Vector3(hip.x + side * L * .24f, 0f, hip.z + L * (k - 1) * .1f) }, t => L * .02f, 3, t => Dark, false);
                    }
            if (!flying) return;
            // Wing cases lifted, and the flying wings beneath them.
            float[] angles = { 0f, 35f, -10f };
            foreach (float side in new[]{ -1f, 1f })
            {
                s.place = Matrix4x4.TRS(middle + new Vector3(side * L * .05f, L * .15f, L * .1f), Quaternion.Euler(0f, side * -20f, side * angles[frame]), new Vector3(side, 1f, 1f));
                FlatShape(s, Oval(L * .38f, L * .14f, new Vector2(L * .38f, -L * .05f)), Hex("E8ECE8", .3f));
                s.place = Matrix4x4.identity;
            }
        }

        // ---- Grasshoppers and crickets: a long body, feelers, and big hind legs folded (frame 0) or kicked out (1).
        static void Hopper(Sculpt s, WildSpec w, int frame, System.Random rng)
        {
            float L = w.size;
            float lift = L * .14f;
            s.Pillow(new Vector3(0f, lift, -L * .05f), new Vector3(L * .12f, L * .11f, L * .38f), 2.2f, 10, 6, d => d.y > .3f ? w.a : d.y < -.3f ? w.c : w.b);
            s.Blob(new Vector3(0f, lift + L * .02f, L * .34f), new Vector3(L * .11f, L * .12f, L * .1f), 8, 5, rng, d => Mathf.Abs(d.x) > .6f && d.y > .2f ? Eye : w.a, .02f);
            foreach (float side in new[]{ -1f, 1f })
            {
                Vector3 root = new Vector3(side * L * .04f, lift + L * .08f, L * .42f);
                s.Tube(Curve(root, root + new Vector3(side * L * .15f, L * .25f, L * .3f), root + new Vector3(side * L * .35f, L * .2f, L * .55f), 6), t => L * .008f, 3, t => w.d, false);
                Vector3 hip = new Vector3(side * L * .1f, lift + L * .06f, -L * .02f);
                Vector3 knee = frame == 0 ? hip + new Vector3(side * L * .06f, L * .18f, -L * .3f) : hip + new Vector3(side * L * .08f, L * .08f, -L * .42f);
                Vector3 foot = frame == 0 ? new Vector3(hip.x + side * L * .08f, 0f, hip.z - L * .1f) : new Vector3(hip.x + side * L * .1f, -L * .05f, hip.z - L * .7f);
                s.Tube(new[]{ hip, knee }, t => L * .045f * (1f - t * .5f), 5, t => w.b, false);
                s.Tube(new[]{ knee, foot }, t => L * .016f, 4, t => w.d, false);
                for (int k = 0; k < 2; k++)
                {
                    Vector3 front = new Vector3(side * L * .09f, lift - L * .02f, L * (.25f - k * .15f));
                    s.Tube(new[]{ front, new Vector3(front.x + side * L * .12f, 0f, front.z + L * .05f) }, t => L * .012f, 3, t => w.d, false);
                }
            }
        }
        static void Cicada(Sculpt s, WildSpec w, int frame, System.Random rng)
        {
            float L = w.size;
            s.Pillow(new Vector3(0f, 0f, -L * .05f), new Vector3(L * .16f, L * .13f, L * .32f), 2.3f, 10, 6, d => d.y > 0f ? w.a : w.b);
            s.Blob(new Vector3(0f, 0f, L * .3f), new Vector3(L * .2f, L * .11f, L * .1f), 8, 5, rng, d => Mathf.Abs(d.x) > .6f ? w.d : w.a, .02f);
            float[] angles = { -25f, 35f, -20f };
            foreach (float side in new[]{ -1f, 1f })
            {
                s.place = Matrix4x4.TRS(new Vector3(side * L * .05f, L * .1f, L * .15f), Quaternion.Euler(0f, side * (frame == 0 ? -12f : 0f), side * angles[frame]), new Vector3(side, 1f, 1f));
                FlatShape(s, Oval(frame == 0 ? L * .14f : L * .32f, frame == 0 ? L * .4f : L * .13f, frame == 0 ? new Vector2(L * .08f, -L * .32f) : new Vector2(L * .3f, -L * .05f)), w.c);
                s.place = Matrix4x4.identity;
            }
        }
        static void Strider(Sculpt s, WildSpec w, System.Random rng)
        {
            float L = w.size;
            s.Tube(new[]{ new Vector3(0f, L * .05f, -L * .2f), new Vector3(0f, L * .06f, 0f), new Vector3(0f, L * .05f, L * .18f) }, t => L * .025f, 5, t => w.a);
            foreach (float side in new[]{ -1f, 1f })
                for (int k = 0; k < 3; k++)
                {
                    Vector3 hip = new Vector3(side * L * .02f, L * .05f, L * (.1f - k * .08f));
                    float reach = k == 0 ? .25f : .55f;
                    Vector3 far = new Vector3(side * L * reach, 0f, hip.z + L * (k == 0 ? .2f : k == 1 ? .1f : -.35f));
                    s.Tube(new[]{ hip, Vector3.Lerp(hip, far, .4f) + Vector3.up * L * .08f, far }, t => L * .008f, 3, t => w.b, false);
                }
        }
        static void Mayfly(Sculpt s, WildSpec w, int frame, System.Random rng)
        {
            float L = w.size;
            s.Tube(Curve(new Vector3(0f, 0f, L * .25f), new Vector3(0f, -L * .03f, 0f), new Vector3(0f, L * .06f, -L * .3f), 6), t => L * .028f * (1f - t * .5f), 5, t => Color.Lerp(w.a, w.b, t));
            for (int k = -1; k <= 1; k++) s.Tube(new[]{ new Vector3(0f, L * .06f, -L * .3f), new Vector3(k * L * .06f, L * .12f, -L * .6f), new Vector3(k * L * .1f, L * .18f, -L * .85f) }, t => L * .005f, 3, t => w.b, false);
            float[] angles = { 80f, 55f, 10f };
            foreach (float side in new[]{ -1f, 1f })
            {
                s.place = Matrix4x4.TRS(new Vector3(side * L * .02f, L * .03f, L * .12f), Quaternion.Euler(0f, 0f, side * angles[frame]), new Vector3(side, 1f, 1f));
                FlatShape(s, Scaled(new[]{ new Vector2(0f, .05f), new Vector2(.28f, .12f), new Vector2(.34f, -.02f), new Vector2(.05f, -.1f) }, L, L), w.c);
                s.place = Matrix4x4.identity;
            }
        }
        static void Snail(Sculpt s, WildSpec w, System.Random rng)
        {
            float L = w.size;
            s.Pillow(new Vector3(0f, L * .06f, 0f), new Vector3(L * .11f, L * .06f, L * .42f), 2.4f, 10, 6, d => w.c);
            foreach (float side in new[]{ -1f, 1f })
            {
                Vector3 stalk = new Vector3(side * L * .04f, L * .1f, L * .36f);
                s.Tube(new[]{ stalk, stalk + new Vector3(side * L * .04f, L * .14f, L * .06f) }, t => L * .012f, 3, t => w.c, false);
                s.Blob(stalk + new Vector3(side * L * .04f, L * .15f, L * .06f), Vector3.one * L * .025f, 5, 3, rng, d => w.d, .01f);
            }
            // The shell: a spiral of shrinking lumps, banded.
            for (int i = 0; i < 16; i++)
            {
                float t = i / 15f, a = t * Mathf.PI * 3.2f, radius = Mathf.Lerp(L * .2f, L * .03f, t);
                Vector3 at = new Vector3(0f, L * .26f + Mathf.Sin(a) * radius, -L * .05f + Mathf.Cos(a) * radius);
                s.Blob(at, new Vector3(L * .16f * (1f - t * .6f), Mathf.Lerp(L * .12f, L * .04f, t), Mathf.Lerp(L * .12f, L * .04f, t)), 8, 5, rng, d => i % 3 == 0 ? w.b : w.a, .02f);
            }
        }
        static void Caterpillar(Sculpt s, WildSpec w, int frame, System.Random rng)
        {
            float L = w.size;
            for (int i = 0; i < 9; i++)
            {
                float t = i / 8f;
                float arch = frame == 1 ? Mathf.Sin(t * Mathf.PI) * L * .22f : 0f;
                Vector3 at = new Vector3(0f, L * .06f + arch, Mathf.Lerp(-L * .5f, L * .4f, t) * (frame == 1 ? .75f : 1f));
                s.Blob(at, Vector3.one * L * (i == 8 ? .085f : .075f), 8, 5, rng, d => i == 8 ? w.c : Has(w, Look.Spots) && d.y > .3f && i % 2 == 0 ? w.b : w.a, .02f);
            }
        }

        // ---- Small animals.
        static void Rabbit(Sculpt s, WildSpec w, int frame, System.Random rng)
        {
            float L = w.size;
            bool hop = frame == 1;
            Vector3 body = new Vector3(0f, L * (hop ? .34f : .3f), hop ? -L * .02f : -L * .05f);
            s.Blob(body, new Vector3(L * .2f, L * (hop ? .2f : .25f), L * (hop ? .4f : .32f)), 12, 8, rng, d => d.y < -.4f && d.z > 0f ? w.b : w.a, .03f);
            Vector3 head = body + new Vector3(0f, L * (hop ? .1f : .22f), L * (hop ? .42f : .3f));
            s.Blob(head, new Vector3(L * .15f, L * .15f, L * .17f), 10, 7, rng, d => d.z > .6f && d.y < 0f ? w.b : w.a, .02f);
            foreach (float side in new[]{ -1f, 1f })
            {
                s.Blob(head + new Vector3(side * L * .12f, L * .04f, L * .07f), Vector3.one * L * .03f, 6, 4, rng, d => Eye, .01f);
                Vector3 ear = head + new Vector3(side * L * .05f, L * .12f, -L * .02f);
                s.Leaf(new[]{ ear, ear + new Vector3(side * L * .04f, L * .18f, hop ? -L * .15f : -L * .05f), ear + new Vector3(side * L * .06f, L * .34f, hop ? -L * .32f : -L * .1f) }, Vector3.forward, t => L * .06f * Arch(t, .4f) + L * .01f, .3f, (t, e) => e < .5f ? w.c : w.a);
                Vector3 hind = body + new Vector3(side * L * .15f, -L * .2f, -L * .12f);
                s.Blob(hop ? new Vector3(hind.x, L * .1f, -L * .45f) : new Vector3(hind.x, L * .06f, -L * .08f), new Vector3(L * .07f, L * .06f, L * .16f), 7, 4, rng, d => w.a, .02f);
                s.Blob(new Vector3(side * L * .08f, L * .05f, hop ? L * .38f : L * .2f), new Vector3(L * .04f, L * .05f, L * .06f), 6, 4, rng, d => w.b, .02f);
            }
            s.Blob(head + new Vector3(0f, -L * .02f, L * .16f), Vector3.one * L * .025f, 5, 3, rng, d => w.c, .01f);
            s.Blob(body + new Vector3(0f, L * .05f, -L * (hop ? .42f : .34f)), Vector3.one * L * .07f, 6, 4, rng, d => w.b, .08f);
        }
        static void Squirrel(Sculpt s, WildSpec w, int frame, System.Random rng)
        {
            float L = w.size;
            bool run = frame == 1;
            Vector3 body = new Vector3(0f, L * (run ? .18f : .24f), 0f);
            s.Blob(body, new Vector3(L * .13f, L * (run ? .13f : .18f), L * .22f), 10, 7, rng, d => d.y < -.3f || d.z > .6f && d.y < .3f ? w.b : w.a, .03f);
            Vector3 head = body + new Vector3(0f, L * (run ? .08f : .18f), L * .22f);
            s.Blob(head, new Vector3(L * .1f, L * .1f, L * .12f), 8, 6, rng, d => d.z > .6f && d.y < 0f ? w.b : w.a, .02f);
            foreach (float side in new[]{ -1f, 1f })
            {
                s.Blob(head + new Vector3(side * L * .08f, L * .03f, L * .06f), Vector3.one * L * .022f, 5, 3, rng, d => Eye, .01f);
                s.Tube(new[]{ head + new Vector3(side * L * .05f, L * .08f, 0f), head + new Vector3(side * L * .07f, L * .17f, -L * .02f) }, t => L * .025f * (1f - t), 4, t => w.a);
                s.Blob(new Vector3(side * L * .08f, L * .04f, run ? L * .25f : L * .12f), new Vector3(L * .035f, L * .04f, L * .06f), 5, 3, rng, d => w.a, .02f);
            }
            var tail = run ? new[]{ body + new Vector3(0f, 0f, -L * .2f), body + new Vector3(0f, L * .12f, -L * .45f), body + new Vector3(0f, L * .2f, -L * .7f) }
                : new[]{ body + new Vector3(0f, -L * .05f, -L * .2f), body + new Vector3(0f, L * .25f, -L * .42f), body + new Vector3(0f, L * .5f, -L * .3f), body + new Vector3(0f, L * .55f, -L * .1f) };
            s.Tube(tail, t => L * .11f * (.7f + Arch(t, .7f) * .5f), 8, t => Color.Lerp(w.a, w.c, t));
        }
        static void Hedgehog(Sculpt s, WildSpec w, System.Random rng)
        {
            float L = w.size;
            s.Blob(new Vector3(0f, L * .16f, 0f), new Vector3(L * .26f, L * .18f, L * .36f), 10, 7, rng, d => d.y < -.2f ? w.b : w.a, .05f);
            s.Blob(new Vector3(0f, L * .12f, L * .32f), new Vector3(L * .12f, L * .1f, L * .15f), 8, 5, rng, d => w.b, .02f);
            s.Blob(new Vector3(0f, L * .11f, L * .47f), Vector3.one * L * .03f, 5, 3, rng, d => Eye, .01f);
            foreach (float side in new[]{ -1f, 1f }) s.Blob(new Vector3(side * L * .07f, L * .16f, L * .38f), Vector3.one * L * .02f, 5, 3, rng, d => Eye, .01f);
            // Spines all over the back, pointing back and out.
            for (int i = 0; i < 70; i++)
            {
                float u = (float)rng.NextDouble(), v = (float)rng.NextDouble();
                float yaw = Mathf.Lerp(-150f, 150f, u) * Mathf.Deg2Rad, up = Mathf.Lerp(.05f, 1.2f, v);
                Vector3 dir = new Vector3(Mathf.Sin(yaw) * Mathf.Cos(up), Mathf.Sin(up), Mathf.Cos(yaw) * Mathf.Cos(up) - .35f).normalized;
                if (Vector3.Dot(dir, Vector3.forward) > .7f) continue;
                Vector3 root = new Vector3(0f, L * .16f, -L * .02f) + Vector3.Scale(dir, new Vector3(L * .24f, L * .16f, L * .32f));
                s.Tube(new[]{ root, root + (dir + Vector3.back * .5f).normalized * L * .12f }, t => L * .018f * (1f - t), 3, t => t > .6f ? w.c : Shade(w.a, .8f), false);
            }
        }
        static void Frog(Sculpt s, WildSpec w, int frame, System.Random rng)
        {
            float L = w.size;
            bool leap = frame == 1;
            Vector3 body = new Vector3(0f, L * (leap ? .2f : .16f), 0f);
            s.Pillow(body, new Vector3(L * .3f, L * .16f, L * .38f), 2.2f, 10, 6, d =>
                Has(w, Look.Spots) && d.y > .3f && Hash(Mathf.RoundToInt(d.x * 5f), Mathf.RoundToInt(d.z * 5f), 9) < .3f ? w.c : d.y < -.3f ? w.b : w.a);
            if (Has(w, Look.Fuzzy)) for (int i = 0; i < 12; i++) s.Blob(body + new Vector3(Range(rng, -.2f, .2f) * L, L * .13f, Range(rng, -.25f, .25f) * L), Vector3.one * L * .035f, 5, 3, rng, d => w.c, .1f);
            foreach (float side in new[]{ -1f, 1f })
            {
                Vector3 eye = body + new Vector3(side * L * .16f, L * .14f, L * .24f);
                s.Blob(eye, Vector3.one * L * .08f, 7, 5, rng, d => d.z > .4f ? Eye : Has(w, Look.Fuzzy) ? w.d : w.a, .01f);
                Vector3 hip = body + new Vector3(side * L * .22f, -L * .06f, -L * .22f);
                if (leap) s.Tube(new[]{ hip, hip + new Vector3(side * L * .1f, -L * .08f, -L * .3f), hip + new Vector3(side * L * .12f, -L * .1f, -L * .62f) }, t => L * .06f * (1f - t * .6f), 5, t => w.a, false);
                else
                {
                    s.Blob(new Vector3(hip.x + side * L * .06f, L * .08f, hip.z), new Vector3(L * .1f, L * .08f, L * .2f), 7, 4, rng, d => w.a, .02f);
                    s.Blob(new Vector3(hip.x + side * L * .08f, L * .02f, hip.z + L * .18f), new Vector3(L * .06f, L * .02f, L * .12f), 6, 3, rng, d => w.b, .02f);
                }
                s.Tube(new[]{ body + new Vector3(side * L * .18f, -L * .05f, L * .22f), new Vector3(side * L * .26f, 0f, L * .36f) }, t => L * .03f, 4, t => w.a, false);
            }
        }
        static void Turtle(Sculpt s, WildSpec w, System.Random rng)
        {
            float L = w.size;
            s.Pillow(new Vector3(0f, L * .04f, 0f), new Vector3(L * .3f, L * .14f, L * .4f), 2.6f, 12, 7, d =>
                d.y < -.2f ? w.c : (Mathf.RoundToInt(d.x * 3f) + Mathf.RoundToInt(d.z * 3f)) % 2 == 0 ? w.a : w.b);
            s.Blob(new Vector3(0f, L * .02f, L * .48f), new Vector3(L * .1f, L * .09f, L * .13f), 8, 5, rng, d => w.c, .02f);
            foreach (float side in new[]{ -1f, 1f })
            {
                s.Blob(new Vector3(side * L * .06f, L * .06f, L * .56f), Vector3.one * L * .025f, 5, 3, rng, d => Eye, .01f);
                for (int k = 0; k < 2; k++)
                {
                    s.place = Matrix4x4.TRS(new Vector3(side * L * .26f, -L * .02f, L * (k == 0 ? .25f : -.25f)), Quaternion.Euler(0f, side * (k == 0 ? -30f : 30f), 0f), new Vector3(side, 1f, 1f));
                    FlatShape(s, Oval(L * .14f, L * .06f, new Vector2(L * .12f, 0f)), w.c);
                    s.place = Matrix4x4.identity;
                }
            }
        }
        static void Mouse(Sculpt s, WildSpec w, int frame, System.Random rng)
        {
            float L = w.size;
            Vector3 body = new Vector3(0f, L * .22f, 0f);
            s.Blob(body, new Vector3(L * .22f, L * .2f, L * (frame == 1 ? .42f : .34f)), 10, 6, rng, d => d.y < -.3f ? w.b : w.a, .02f);
            Vector3 head = body + new Vector3(0f, L * .08f, L * .38f);
            s.Blob(head, new Vector3(L * .15f, L * .14f, L * .2f), 8, 5, rng, d => w.a, .02f);
            s.Blob(head + new Vector3(0f, -L * .02f, L * .2f), Vector3.one * L * .035f, 5, 3, rng, d => w.c, .01f);
            foreach (float side in new[]{ -1f, 1f })
            {
                s.Blob(head + new Vector3(side * L * .11f, L * .05f, L * .1f), Vector3.one * L * .035f, 5, 3, rng, d => Eye, .01f);
                s.place = Matrix4x4.TRS(head + new Vector3(side * L * .12f, L * .16f, -L * .02f), Quaternion.Euler(90f, side * 20f, 0f), Vector3.one);
                FlatShape(s, Disc(Vector2.zero, L * .1f, 10), w.c);
                s.place = Matrix4x4.identity;
            }
            s.Tube(Curve(body + new Vector3(0f, -L * .05f, -L * .3f), body + new Vector3(L * .1f, -L * .2f, -L * .7f), new Vector3(-L * .1f, L * .02f, -L * 1.1f), 8), t => L * .025f * (1f - t * .5f), 4, t => w.c, false);
        }
        static void Fox(Sculpt s, WildSpec w, int frame, System.Random rng)
        {
            float L = w.size;
            float leg = L * .26f;
            Vector3 body = new Vector3(0f, leg + L * .1f, 0f);
            s.Blob(body, new Vector3(L * .12f, L * .12f, L * .3f), 10, 7, rng, d => d.y < -.4f ? w.b : w.a, .03f);
            Vector3 head = body + new Vector3(0f, L * .1f, L * .34f);
            s.Blob(head, new Vector3(L * .1f, L * .09f, L * .1f), 8, 6, rng, d => d.y < -.2f ? w.b : w.a, .02f);
            s.Tube(new[]{ head + new Vector3(0f, -L * .02f, L * .06f), head + new Vector3(0f, -L * .03f, L * .2f) }, t => L * .05f * (1f - t * .7f), 6, t => t > .85f ? w.d : Color.Lerp(w.a, w.b, .5f));
            foreach (float side in new[]{ -1f, 1f })
            {
                s.Blob(head + new Vector3(side * L * .06f, L * .03f, L * .07f), Vector3.one * L * .016f, 5, 3, rng, d => Eye, .01f);
                s.Tube(new[]{ head + new Vector3(side * L * .05f, L * .06f, -L * .01f), head + new Vector3(side * L * .07f, L * .17f, -L * .03f) }, t => L * .04f * (1f - t), 4, t => t > .6f ? w.c : w.a);
                for (int k = 0; k < 2; k++)
                {
                    float z = k == 0 ? L * .2f : -L * .2f;
                    float swing = frame == 1 ? (k == 0 ? side : -side) * L * .1f : 0f;
                    Vector3 hip = body + new Vector3(side * L * .07f, -L * .06f, z);
                    s.Tube(new[]{ hip, new Vector3(hip.x, leg * .5f, hip.z + swing * .5f), new Vector3(hip.x, 0f, hip.z + swing) }, t => L * .03f * (1f - t * .3f), 5, t => t > .5f ? w.c : w.a, false);
                }
            }
            s.Tube(Curve(body + new Vector3(0f, L * .02f, -L * .28f), body + new Vector3(0f, -L * .02f, -L * .5f), body + new Vector3(0f, -L * .08f, -L * .72f), 7), t => L * .08f * (.6f + Arch(t, .6f) * .6f), 7, t => t > .82f ? w.b : w.a);
        }
        static void Bat(Sculpt s, WildSpec w, int frame, System.Random rng)
        {
            float half = w.size * .5f;
            s.Blob(Vector3.zero, new Vector3(half * .14f, half * .14f, half * .22f), 8, 5, rng, d => w.a, .04f);
            s.Blob(new Vector3(0f, half * .04f, half * .22f), Vector3.one * half * .1f, 6, 4, rng, d => w.a, .02f);
            float[] angles = { 10f, 42f, -30f };
            foreach (float side in new[]{ -1f, 1f })
            {
                s.Tube(new[]{ new Vector3(side * half * .04f, half * .12f, half * .24f), new Vector3(side * half * .07f, half * .26f, half * .2f) }, t => half * .04f * (1f - t), 3, t => w.c);
                s.place = Matrix4x4.TRS(new Vector3(side * half * .08f, half * .04f, half * .05f), Quaternion.Euler(0f, 0f, side * angles[frame]), new Vector3(side, 1f, 1f));
                FlatShape(s, Scaled(new[]{ new Vector2(0f, .12f), new Vector2(.45f, .3f), new Vector2(1f, .1f), new Vector2(.8f, -.1f), new Vector2(.6f, 0f), new Vector2(.45f, -.2f), new Vector2(.25f, -.12f), new Vector2(0f, -.25f) }, half, half), w.b);
                s.place = Matrix4x4.identity;
            }
        }
        static void Lizard(Sculpt s, WildSpec w, int frame, System.Random rng)
        {
            float L = w.size;
            var spine = new List<Vector3>();
            for (int i = 0; i <= 10; i++)
            {
                float t = i / 10f;
                spine.Add(new Vector3(Mathf.Sin(t * 5f + frame * 1.5f) * L * .05f * (1f - t), L * .05f, Mathf.Lerp(L * .4f, -L * .9f, t)));
            }
            s.Tube(spine.ToArray(), t => L * (t < .15f ? .06f : Mathf.Lerp(.07f, .01f, (t - .15f) / .85f)), 6, t => Has(w, Look.Stripes) && Mathf.Repeat(t * 12f, 1f) < .3f ? w.c : w.a);
            foreach (float side in new[]{ -1f, 1f })
            {
                s.Blob(new Vector3(side * L * .04f, L * .08f, L * .34f), Vector3.one * L * .018f, 5, 3, rng, d => Eye, .01f);
                for (int k = 0; k < 2; k++)
                {
                    float z = k == 0 ? L * .22f : -L * .08f;
                    float step = (frame == 1 ? (k == 0 ? side : -side) : 0f) * L * .06f;
                    s.Tube(new[]{ new Vector3(side * L * .05f, L * .05f, z), new Vector3(side * L * .12f, L * .05f, z + step), new Vector3(side * L * .15f, 0f, z + step + L * .04f) }, t => L * .018f, 3, t => w.a, false);
                }
            }
        }
    }
}
