using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static CozyQuest.Editor.Sculpt;
using Object = UnityEngine.Object;

namespace CozyQuest.Editor
{
    // ---- The wide lands' waterfalls and bridges (2026-10-05), from World/Wide lands.json: each fall a curtain of the vale's
    // falls water over its lip, arcing out and dropping into the water below, with spray at its foot; each place a path
    // crosses a river, a wooden footbridge from bank to bank (walked over on ramps; its sides stop the wanderer; the chunks
    // leave its deep water open under it).
    public static partial class VillageBuilder
    {
        const string LandsGroup = "Wide lands";

        static Material LandsMaterial(string name)
        {
            if (!palette.TryGetValue(name, out Material m) || !m) palette[name] = m = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/" + name + ".mat");
            return m;
        }

        static string BuildLandsFalls(Transform root, WideLandsPlaces places)
        {
            Transform group = Node("Waterfalls", Vector3.zero, root);
            if (!LandsMaterial("Vale waterfall")) return "Falls: no Vale waterfall material (build the vale first)";
            Material puff = ShaderMaterial("Smoke puff", "CozyQuest/Smoke puff");
            int n = 0;
            foreach (WideLandsPlaces.Fall f in places.falls)
            {
                Vector2 dir = new Vector2(f.dirx, f.dirz).normalized, side = new Vector2(dir.y, -dir.x);
                Vector2 lip = new Vector2(f.x, f.z) - dir * .7f;
                float drop = f.top - f.bottom + .35f, half = f.width * .5f + .7f, throwOut = Mathf.Clamp(drop / 6f, .6f, 1.7f);
                Transform node = Node("Waterfall " + (n + 1) + " (" + f.river + ")", new Vector3(lip.x, f.top, lip.y), group);
                var v = new List<Vector3>(); var c = new List<Color>(); var flow = new List<Vector2>(); var metres = new List<Vector2>(); var normals = new List<Vector3>(); var t = new List<int>();
                const int across = 12, down = 20;
                float run = 0f; Vector3 last = Vector3.zero;
                for (int r = 0; r <= down; r++)
                {
                    float k = r / (float)down;
                    float y = .02f - drop * k, reach = (.08f + .62f * Mathf.Sqrt(k)) * throwOut;
                    Vector3 normal = (new Vector3(dir.x, 0f, dir.y) * drop + Vector3.up * .31f * throwOut / Mathf.Sqrt(Mathf.Max(k, .02f))).normalized;
                    Vector3 here = new Vector3(dir.x * reach, y, dir.y * reach);
                    if (r > 0) run += Vector3.Distance(here, last);
                    last = here;
                    float red = Mathf.Min(Mathf.Clamp01(k * down / 1.5f), Mathf.Clamp01((1f - k) * down / 2f));
                    for (int q = 0; q <= across; q++)
                    {
                        float x = q / (float)across * 2f - 1f, width = (half + k * .4f) * (1f + .05f * Mathf.Sin(q * 1.7f + k * 3f));
                        Vector3 p = here + new Vector3(side.x, 0f, side.y) * x * width;
                        v.Add(p); normals.Add(normal);
                        c.Add(new Color(red * Mathf.Clamp01((1f - Mathf.Abs(x)) * 6f), 1f, 1f, 1f));
                        flow.Add(new Vector2(q / (float)across, .5f)); metres.Add(new Vector2(x * width, -run));
                        if (r > 0 && q > 0) { int a = v.Count - 1, b = a - 1, d = a - (across + 1), e = d - 1; t.AddRange(new[]{ e, b, a, e, a, d }); }
                    }
                }
                // Facing out over the fall, toward the camera's side.
                if (Vector3.Dot(Vector3.Cross(v[across + 1] - v[0], v[across + 2] - v[0]), normals[0]) < 0f)
                    for (int i = 0; i < t.Count; i += 3) (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]);
                var mesh = new Mesh { name = "Wide lands fall " + n };
                mesh.SetVertices(v); mesh.SetNormals(normals); mesh.SetColors(c); mesh.SetUVs(0, flow); mesh.SetUVs(1, metres); mesh.SetTriangles(t, 0);
                mesh.RecalculateTangents(); mesh.RecalculateBounds();
                Mesh front = SaveMesh("Wide lands fall " + n, mesh);
                var curtain = MeshObject("Falling water", front, Vector3.zero, Vector3.one, "Vale waterfall", node);
                curtain.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                // The back of the curtain too, for a view from below the lip.
                var back = Object.Instantiate(front); var bt = back.triangles;
                for (int i = 0; i < bt.Length; i += 3) (bt[i + 1], bt[i + 2]) = (bt[i + 2], bt[i + 1]);
                back.triangles = bt;
                var behind = MeshObject("Falling water (back)", SaveMesh("Wide lands fall back " + n, back), Vector3.zero, Vector3.one, "Vale waterfall", node);
                behind.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                // Spray rising where it lands.
                Vector3 foot = last + Vector3.up * .15f;
                FallSpray(node, foot, f.width, drop, puff);
                Node("Sound", foot, node).gameObject.AddComponent<FallSound>();
                // Boulders shoulder the lip and the foot on both sides, and lean on the rock step beside it.
                var rng = new System.Random(9701 + n);
                for (int k = 0; k < 8; k++)
                {
                    float sideOf = k % 2 == 0 ? -1f : 1f, alongFlow = k < 4 ? Range(rng, -1.5f, .2f) : Range(rng, 1.2f, 3.2f) * throwOut;
                    Vector2 p = lip + side * sideOf * (half + Range(rng, .1f, 1.4f)) + dir * alongFlow;
                    float ground = WideLands.Height(p.x, p.y);
                    LandsBoulder(node, new Vector3(p.x, ground - .3f, p.y), Range(rng, 1.4f, 2.6f) * (k < 4 ? 1f : 1.2f), Range(rng, 0f, 360f), k);
                }
                n++;
            }
            return "Falls: " + n + " waterfalls (curtains of falling water, spray and the sound of it where they land)";
        }
        /// <summary>A boulder of the wild kit's rocks (drawn in its texture array), solid at body height.</summary>
        static GameObject LandsBoulder(Transform parent, Vector3 world, float size, float yaw, int which)
        {
            var streamer = Object.FindAnyObjectByType<WorldStreamer>();
            ChunkKit kit = streamer ? streamer.kit : null;
            if (!kit || kit.rocks.Length == 0) return null;
            Mesh look = kit.rocks[Mathf.Abs(which) % kit.rocks.Length];
            var go = new GameObject("Boulder", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(world, Quaternion.Euler(0f, yaw, 0f));
            go.transform.localScale = Vector3.one * size;
            go.GetComponent<MeshFilter>().sharedMesh = look; go.GetComponent<MeshRenderer>().sharedMaterial = kit.stone;
            var solid = go.AddComponent<CapsuleCollider>();
            if (!Solidity.Fit(solid, look, 1f)) { Bounds b = look.bounds; solid.direction = 1; solid.radius = Mathf.Max(b.extents.x, b.extents.z); solid.height = b.size.y; solid.center = b.center; }
            go.AddComponent<SolidBody>();
            return go;
        }
        static void FallSpray(Transform parent, Vector3 at, float width, float drop, Material puff)
        {
            var go = new GameObject("Spray");
            go.transform.SetParent(parent, false); go.transform.localPosition = at;
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = system.main;
            main.duration = 3f; main.loop = true; main.prewarm = true; main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.6f, 1.4f + drop * .08f);
            main.startSize = new ParticleSystem.MinMaxCurve(.5f, 1.1f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(.97f, .99f, 1f, .5f), new Color(.88f, .95f, .97f, .4f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 90; main.gravityModifier = .05f;
            ParticleSystem.EmissionModule emission = system.emission; emission.rateOverTime = 10f + width * 3f;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(width * .8f, .1f, 1f); shape.rotation = new Vector3(-90f, 0f, 0f);
            ParticleSystem.SizeOverLifetimeModule grow = system.sizeOverLifetime;
            grow.enabled = true; grow.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, .5f), new Keyframe(.4f, 1.3f), new Keyframe(1f, 2f)));
            ParticleSystem.ColorOverLifetimeModule fade = system.colorOverLifetime;
            var gradient = new Gradient();
            gradient.SetKeys(new[]{ new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]{ new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, .15f), new GradientAlphaKey(.5f, .6f), new GradientAlphaKey(0f, 1f) });
            fade.enabled = true; fade.color = new ParticleSystem.MinMaxGradient(gradient);
            ParticleSystem.NoiseModule noise = system.noise;
            noise.enabled = true; noise.strength = .3f; noise.frequency = .6f; noise.quality = ParticleSystemNoiseQuality.Low;
            var look = go.GetComponent<ParticleSystemRenderer>();
            look.sharedMaterial = puff; look.renderMode = ParticleSystemRenderMode.Billboard;
            look.shadowCastingMode = ShadowCastingMode.Off; look.receiveShadows = false; look.maxParticleSize = 1.5f;
            system.Play();
        }

        /// <summary>A wooden footbridge over a river where a path crosses it: from bank to bank (its ends on the ground there),
        /// rising a little to its middle, planks on two beams, posts in the water, a post-and-rail each side.</summary>
        static string BuildLandsBridges(Transform root, WideLandsPlaces places)
        {
            Transform group = Node("Bridges", Vector3.zero, root);
            int n = 0;
            foreach (WideLandsPlaces.Bridge b in places.bridges)
            {
                Vector3 along = Quaternion.Euler(0f, b.yaw, 0f) * Vector3.forward;
                float half = b.length * .5f + 1f, w = 1.1f, crown = .35f, water = b.y - .9f;
                Vector3 a = new Vector3(b.x, 0f, b.z) - along * half, e = new Vector3(b.x, 0f, b.z) + along * half;
                float ha = WideLands.Height(a.x, a.z), he = WideLands.Height(e.x, e.z), mid = (ha + he) * .5f;
                Transform node = Node("Footbridge " + (n + 1) + " (" + b.path + " over the " + b.river + ")", new Vector3(b.x, mid, b.z), group);
                node.rotation = Quaternion.LookRotation(along);
                float Deck(float z) => Mathf.Lerp(ha, he, (z + half) / (2f * half)) - mid + crown * (1f - (z / half) * (z / half));
                float Tilt(float z) => -Mathf.Atan((Deck(z + .05f) - Deck(z - .05f)) / .1f) * Mathf.Rad2Deg;
                var s = Crafted(9601 + n); var rng = new System.Random(9601 + n);
                Color plank = ArtPalette.Oak.Gloss(.08f), beam = ArtPalette.OakDark.Gloss(.08f);
                foreach (float x in new[]{ -w + .15f, w - .15f })
                    for (float z = -half; z < half - .01f; z += .6f)
                        Timber(s, new Vector3(x, Deck(z) - .12f, z), new Vector3(x, Deck(z + .6f) - .12f, z + .6f), .16f, beam);
                for (float z = -half + .1f; z < half - .05f; z += .24f)
                    s.Block(new Vector3(Range(rng, -.03f, .03f), Deck(z) + .02f, z), new Vector3(w * 2f + Range(rng, -.06f, .08f), .06f, .21f), Quaternion.Euler(Tilt(z), Range(rng, -2f, 2f), 0f), Shade(plank, Range(rng, .85f, 1.05f)));
                foreach (float x in new[]{ -w, w })
                {
                    for (float z = -half + .2f; z < half; z += 1.2f) Timber(s, new Vector3(x, Deck(z) - .1f, z), new Vector3(x, Deck(z) + .95f, z), .12f, beam);
                    for (float z = -half + .2f; z < half - 1f; z += 1.2f)
                    {
                        Timber(s, new Vector3(x, Deck(z) + .9f, z), new Vector3(x, Deck(z + 1.2f) + .9f, z + 1.2f), .09f, plank);
                        Timber(s, new Vector3(x, Deck(z) + .5f, z), new Vector3(x, Deck(z + 1.2f) + .5f, z + 1.2f), .07f, plank);
                    }
                }
                // Posts standing in the river, down to its bed.
                foreach (float x in new[]{ -w + .15f, w - .15f }) foreach (float z in new[]{ -b.length * .25f, b.length * .25f })
                    Timber(s, new Vector3(x, water - mid - 1.4f, z), new Vector3(x, Deck(z) - .1f, z), .18f, beam);
                MeshObject("Footbridge deck", SaveMesh("Wide lands footbridge " + n, s.Build("Wide lands footbridge " + n)), Vector3.zero, Vector3.one, CraftMat, node);
                // Walked over: a ramp up each half to the crown; its sides stop the wanderer.
                foreach (float sign in new[]{ -1f, 1f })
                {
                    Vector3 low = new Vector3(0f, Deck(sign * half), sign * half), high = new Vector3(0f, Deck(0f), 0f);
                    var ramp = Node("Bridge ramp", (low + high) * .5f, node);
                    ramp.localRotation = Quaternion.LookRotation(high - low, Vector3.up);
                    var box = ramp.gameObject.AddComponent<BoxCollider>(); box.size = new Vector3(w * 2f, .5f, (high - low).magnitude + .1f); box.center = new Vector3(0f, -.25f, 0f);
                    ramp.gameObject.AddComponent<RaisedGround>();
                }
                foreach (float x in new[]{ -w - .12f, w + .12f })
                {
                    var sideNode = Node("Bridge side", new Vector3(x, Deck(0f) + 1f, 0f), node);
                    sideNode.gameObject.AddComponent<BoxCollider>().size = new Vector3(.2f, 2f, half * 2f - .6f);
                    sideNode.gameObject.AddComponent<SolidBody>();
                }
                n++;
            }
            return "Bridges: " + n + " footbridges where the paths cross the rivers";
        }
    }
}
