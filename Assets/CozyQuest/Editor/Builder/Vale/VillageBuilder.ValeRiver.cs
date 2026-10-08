using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static CozyQuest.Editor.Sculpt;

namespace CozyQuest.Editor
{
    // ---- The vale's river (VillageBuilder.Vale.cs): it rises in a spring on the upland, runs a few metres in a shallow
    // stony bed, falls over the upland's edge into a round pool, and runs on in a channel of dry-stone walls down the west
    // side and across the south, out under a heap of rocks at the south-east. A stone arch bridge carries the lane south
    // over it; a wooden footbridge crosses to the far bank. Rails too low to see keep the wanderer out of the channel (the
    // walls and fences say where); along the level banks it can be drunk from, and it can be fished in the river and pool.
    public static partial class VillageBuilder
    {
        // Picture space, from the spring downstream. The fall's top is the fourth point; the pool the fifth.
        static readonly float[] ValeRiverPlan =
        {
            -21.6f, 26f, -21.2f, 20f, -20.6f, 14.5f, -20.3f, 10.9f, -21.6f, 7.4f, -24f, 3.6f, -24.6f, -1.2f, -22.4f, -5.4f, -18f, -8.4f,
            -12.6f, -11.1f, -6.6f, -13.9f, -.6f, -16.7f, 5.4f, -19.7f, 11.2f, -23.4f, 16f, -27.6f,
        };
        const float ValeSurface = -1.1f, ValeUplandSurface = 2.72f, ValePoolRadius = 2.9f;
        static Vector2 ValePoolAt => VW(-21.6f, 7.4f);
        static Vector2 ValeFallAt => VW(-20.3f, 10.5f);
        static List<Vector2> valeRiverLine;
        static List<Vector2> ValeRiverLine => valeRiverLine ??= Smooth(ValePlan(ValeRiverPlan), .3f);
        static float valeFallAlong = -1f;
        /// <summary>How far along the river (0 at the spring, 1 at its end) the fall is.</summary>
        static float ValeFallAlong
        {
            get
            {
                if (valeFallAlong < 0f) FromLine(ValeFallAt, ValeRiverLine, out valeFallAlong);
                return valeFallAlong;
            }
        }
        static float ValeRiverSurface(float along) => along < ValeFallAlong ? ValeUplandSurface : ValeSurface;
        /// <summary>Half the water's width: a narrow stream on the upland, the river below, widening after the pool.</summary>
        static float ValeRiverHalf(float along) => along < ValeFallAlong ? .95f : Mathf.Lerp(1.5f, 2f, Mathf.InverseLerp(ValeFallAlong, ValeFallAlong + .12f, along));
        /// <summary>Half the channel's width, wall to wall.</summary>
        static float ValeRiverWall(float along) => ValeRiverHalf(along) + .35f;
        static float ValeRiverLength => (ValeRiverLine.Count - 1) * .3f;

        // The bridges: where each crosses (picture space), how wide its deck is, how high its crown, and of what.
        static readonly (string name, float u, float v, float width, float crown, bool stone)[] ValeBridges =
        {
            ("Stone bridge", -9.4f, -12.55f, 2.5f, .6f, true),
            ("Footbridge", -20.4f, -6.95f, 1.6f, .28f, false),
            // Over the upland stream a metre above the fall, from the watermill's door to the steps down to the west terrace
            // (Manas, 2026-10-01: the mill's folk had no way home but through the water).
            ("Mill footbridge", -20.4f, 11.9f, 1.7f, .22f, false),
        };
        static void ValeBridge(int index, out Vector3 centre, out Vector3 across, out float length, out float along)
        {
            var b = ValeBridges[index];
            Vector2 c = VW(b.u, b.v);
            FromLine(c, ValeRiverLine, out along);
            int i = Mathf.Clamp(Mathf.RoundToInt(along * (ValeRiverLine.Count - 1)), 0, ValeRiverLine.Count - 1);
            Vector2 side = Across(ValeRiverLine, i);
            // On the upland its banks are the upland's height.
            centre = Flat3(c, along < ValeFallAlong ? ValeLevels[0].height : 0f); across = Flat3(side).normalized; length = (ValeRiverWall(along) + 1.1f) * 2f;
        }
        /// <summary>The bridge's two ends, on the banks.</summary>
        static void ValeBridgeEnds(int index, out Vector2 a, out Vector2 b)
        {
            ValeBridge(index, out Vector3 c, out Vector3 across, out float length, out _);
            a = new Vector2(c.x, c.z) + new Vector2(across.x, across.z) * length * .5f; b = new Vector2(c.x, c.z) - new Vector2(across.x, across.z) * length * .5f;
        }
        static bool ValeNearBridge(Vector2 p, float margin)
        {
            for (int i = 0; i < ValeBridges.Length; i++)
            {
                ValeBridge(i, out Vector3 c, out Vector3 across, out float length, out _);
                Vector2 rel = p - new Vector2(c.x, c.z), a = new Vector2(across.x, across.z);
                if (Mathf.Abs(Vector2.Dot(rel, a)) < length * .5f + margin && Mathf.Abs(Vector2.Dot(rel, new Vector2(a.y, -a.x))) < ValeBridges[i].width * .5f + .3f + margin) return true;
            }
            return false;
        }

        // The water itself is Unity's stream water from the Shader Graph package's Production Ready samples (Unity Companion
        // License), copied to Imported/UnityWater and patched there for the orthographic camera and for bending ribbons
        // (its README says how). Its textures sit in the graphs' own slots, filled here the way the samples' materials are.
        const string UnityWater = Root + "/Imported/UnityWater/";
        static Material ValeWater(string name, string graph, Color water, Color deep, float opaqueDepth, Vector2 ripples, float speed)
        {
            string shader = "CozyQuest/Unity water/" + graph;
            Shader found = Shader.Find(shader);
            if (!found) throw new System.Exception("the shader " + shader + " is missing (" + UnityWater + graph + ".shadergraph)");
            if (ShaderUtil.ShaderHasError(found))
                throw new System.Exception("the shader " + shader + " has errors: " + string.Join("; ", System.Linq.Enumerable.Select(ShaderUtil.GetShaderMessages(found), m => m.message)));
            Material m = ShaderMaterial(name, shader);
            var foam = AssetDatabase.LoadAssetAtPath<Texture2D>(UnityWater + "Textures/foam_detail_tiling.png");
            var ripple = AssetDatabase.LoadAssetAtPath<Texture2D>(UnityWater + "Textures/puddle_norm.png");
            var phase = AssetDatabase.LoadAssetAtPath<Texture2D>("Packages/com.unity.shadergraph/GraphTemplates/Subgraphs/SmallNoiseMask.tga");
            foreach (string slot in m.GetTexturePropertyNames())
                if (slot.StartsWith("_MotionChaos") || slot.StartsWith("_Texture2DAsset")) m.SetTexture(slot, foam);
                else if (slot.StartsWith("_SampleTexture2D")) m.SetTexture(slot, ripple);
                else if (slot.StartsWith("_FlowMapTime")) m.SetTexture(slot, phase);
            m.SetColor("_WaterColor", water); m.SetColor("_DepthColor", deep); m.SetFloat("_OpaqueDepth", opaqueDepth);
            m.SetVector("_RippleScale", new Vector4(ripples.x, ripples.y, .17f, .4f)); m.SetFloat("_RippleSpeed", speed);
            m.SetFloat("_RefractionStrength", .02f);
            EditorUtility.SetDirty(m);
            return m;
        }

        // The river, the upland stream and the pool are Uber Stylized Water (MatrixRex, MIT; Imported/UberStylizedWater): its
        // "Tropical" look copied into our own material, with the planar reflection off (that needs a reflection camera this
        // game does not have). Its shader is patched for the orthographic camera (Documentation/Tools/patch_uber_water.py).
        const string UberWater = Root + "/Imported/UberStylizedWater/";
        static Material ValeUberWater(string name)
        {
            string path = Root + "/Materials/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m)
            {
                if (!AssetDatabase.CopyAsset(UberWater + "Template Materials/UWa-Template-Tropical.mat", path))
                    throw new System.Exception("could not copy the Uber water template to " + path);
                m = AssetDatabase.LoadAssetAtPath<Material>(path);
            }
            if (!m.shader || m.shader.name != "CozyQuest/Uber Stylized Water")
                throw new System.Exception("the Uber water material " + path + " is not on CozyQuest/Uber Stylized Water (" + (m.shader ? m.shader.name : "none") + ")");
            if (ShaderUtil.ShaderHasError(m.shader))
                throw new System.Exception("the Uber water shader has errors: " + string.Join("; ", System.Linq.Enumerable.Select(ShaderUtil.GetShaderMessages(m.shader), x => x.message)));
            m.name = name;
            m.DisableKeyword("_ENABLEPLANERREFLECTION"); m.SetFloat("_ENABLEPLANERREFLECTION", 0f);
            // The template's sea blues turned a little towards a village river's teal.
            m.SetColor("_Color_Deep", new Color(0f, .27f, .43f, 1f)); m.SetColor("_Color_Shallow", new Color(.06f, .8f, .82f, .41f));
            EditorUtility.SetDirty(m);
            return m;
        }

        static string BuildValeRiver(Transform root, List<Bounds> keep)
        {
            Transform river = Node("River", Vector3.zero, root);
            palette["Vale river water"] = ValeUberWater("Vale river water (Uber)");
            palette["Vale waterfall"] = ValeWater("Vale waterfall", "WaterStreamFalls", Hex("D2F0EA"), Hex("3C8C8E"), 1.2f, new Vector2(.9f, .5f), 1.6f);
            List<Vector2> line = ValeRiverLine;
            int n = line.Count, fall = Mathf.RoundToInt(ValeFallAlong * (n - 1));
            var rng = new System.Random(9301);
            // ---- The water: Uber Stylized Water (ValeUberWater, world-space ripples and foam) on ribbons that follow the
            // river, reaching in under the rock faces so its shoreline foam and soft edge land where water meets stone. The
            // uvs are what Unity's stream water (ValeWater, still the fall's) reads: uv0.x 0 to 1 across, uv0.y its end fade,
            // uv1 metres across and upstream.
            Mesh Ribbon(string name, int from, int to, float surface, bool fadeIn, bool fadeOut)
            {
                var v = new List<Vector3>(); var flow = new List<Vector2>(); var metres = new List<Vector2>(); var t = new List<int>();
                const int across = 8; const float fadeOver = 8.8f;     // the end fade is whole a metre in (uv0.y .113)
                for (int i = from; i <= to; i++)
                {
                    float along = i / (float)(n - 1), w = ValeRiverWall(along) - .04f;
                    float fromStart = (i - from) * .3f, fromEnd = (to - i) * .3f, end = .5f;
                    if (fadeIn) end = Mathf.Min(end, fromStart / fadeOver);
                    if (fadeOut && fromEnd < fadeOver * .5f) end = 1f - fromEnd / fadeOver;
                    Vector2 mid = line[i], side = Across(line, i);
                    for (int k = 0; k <= across; k++)
                    {
                        float x = k / (float)across * 2f - 1f;
                        Vector2 p = mid + side * x * w;
                        v.Add(new Vector3(p.x, surface, p.y));
                        flow.Add(new Vector2(k / (float)across, end));
                        metres.Add(new Vector2(x * w, -i * .3f));
                        if (i > from && k > 0)
                        {
                            int a = v.Count - 1, b = a - 1, d = a - (across + 1), e = d - 1;
                            t.AddRange(new[]{ e, b, a, e, a, d });
                        }
                    }
                }
                var mesh = new Mesh { name = name };
                mesh.SetVertices(v); mesh.SetUVs(0, flow); mesh.SetUVs(1, metres); mesh.SetTriangles(t, 0);
                mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
                return mesh;
            }
            GameObject Water(string name, Mesh mesh, string material)
            {
                var go = MeshObject(name, SaveMesh("Vale " + name, mesh), Vector3.zero, Vector3.one, material, river);
                go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                return go;
            }
            // The river leaves the pool at its rim: two water surfaces over each other would show twice.
            int pool = fall;
            while (pool < n - 1 && Vector2.Distance(line[pool], ValePoolAt) < ValePoolRadius + .25f) pool++;
            Water("Upland stream water", Ribbon("Vale upland stream", 0, fall, ValeUplandSurface, true, false), "Vale river water");
            Water("River water", Ribbon("Vale river water", pool, n - 1, ValeSurface, true, true), "Vale river water");
            // ---- The pool: a disc of the same water, still at its rim and drifting towards the river in the middle.
            {
                var v = new List<Vector3>(); var flow = new List<Vector2>(); var metres = new List<Vector2>(); var t = new List<int>();
                Vector2 o = ValePoolAt, outflow = (line[Mathf.Min(pool + 4, n - 1)] - o).normalized, side = new Vector2(outflow.y, -outflow.x);
                const int sides = 36, rings = 6;
                float reach = ValePoolRadius + .3f;
                v.Add(new Vector3(o.x, ValeSurface, o.y)); flow.Add(new Vector2(.5f, .5f)); metres.Add(Vector2.zero);
                for (int r = 1; r <= rings; r++)
                    for (int k = 0; k < sides; k++)
                    {
                        float a = k * Mathf.PI * 2f / sides, rad = reach * r / rings;
                        Vector2 rel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rad;
                        v.Add(new Vector3(o.x + rel.x, ValeSurface, o.y + rel.y));
                        flow.Add(new Vector2(.5f - .42f * r / rings, .5f));
                        metres.Add(new Vector2(Vector2.Dot(rel, side), -Vector2.Dot(rel, outflow)));
                        int here = 1 + (r - 1) * sides + k, next = 1 + (r - 1) * sides + (k + 1) % sides;
                        if (r == 1) t.AddRange(new[]{ 0, next, here });
                        else
                        {
                            int inHere = here - sides, inNext = next - sides;
                            t.AddRange(new[]{ inHere, next, here, inHere, inNext, next });
                        }
                    }
                var mesh = new Mesh { name = "Vale pool water" };
                mesh.SetVertices(v); mesh.SetUVs(0, flow); mesh.SetUVs(1, metres); mesh.SetTriangles(t, 0);
                mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
                Water("Pool water", mesh, "Vale river water");
            }
            // ---- The fall: a curtain over the upland's lip, arcing out and dropping almost straight into the pool. Unity's
            // falls water foams where it is steep; vertex red fades it in at the lip and out under the pool's surface.
            {
                var v = new List<Vector3>(); var c = new List<Color>(); var flow = new List<Vector2>(); var metres = new List<Vector2>(); var normals = new List<Vector3>(); var t = new List<int>();
                Vector2 lip = line[fall], outward = (ValePoolAt - lip).normalized, side = new Vector2(outward.y, -outward.x);
                const int across = 10, down = 16;
                float drop = ValeUplandSurface - ValeSurface + .12f, half = ValeRiverHalf(0f) + .1f, run = 0f;
                Vector3 last = Vector3.zero;
                for (int r = 0; r <= down; r++)
                {
                    float f = r / (float)down;
                    float y = ValeUplandSurface + .02f - drop * f, reach = .05f + .62f * Mathf.Sqrt(f);
                    // Square to the curtain: it leaves the lip near level and hangs almost straight lower down.
                    Vector3 normal = (Flat3(outward) * drop + Vector3.up * .31f / Mathf.Sqrt(Mathf.Max(f, .02f))).normalized;
                    Vector3 here = new Vector3(lip.x + outward.x * reach, y, lip.y + outward.y * reach);
                    if (r > 0) run += Vector3.Distance(here, last);
                    last = here;
                    float red = Mathf.Min(Mathf.Clamp01(f * down / 1.5f), Mathf.Clamp01((1f - f) * down / 2f));
                    for (int k = 0; k <= across; k++)
                    {
                        float x = k / (float)across * 2f - 1f, width = (half + f * .3f) * (1f + .04f * Mathf.Sin(k * 1.7f + f * 3f));
                        Vector2 p = new Vector2(here.x, here.z) + side * x * width;
                        v.Add(new Vector3(p.x, y, p.y)); normals.Add(normal);
                        c.Add(new Color(red * Mathf.Clamp01((1f - Mathf.Abs(x)) * 6f), 1f, 1f, 1f));
                        flow.Add(new Vector2(k / (float)across, .5f));
                        metres.Add(new Vector2(x * width, -run));
                        if (r > 0 && k > 0)
                        {
                            int a = v.Count - 1, b = a - 1, d = a - (across + 1), e = d - 1;
                            t.AddRange(new[]{ e, b, a, e, a, d });
                        }
                    }
                }
                var mesh = new Mesh { name = "Vale fall" };
                if (Vector3.Dot(Vector3.Cross(v[across + 1] - v[0], v[across + 2] - v[0]), normals[0]) < 0f)
                    for (int i = 0; i < t.Count; i += 3) (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]);      // face the pool and the camera
                mesh.SetVertices(v); mesh.SetNormals(normals); mesh.SetColors(c); mesh.SetUVs(0, flow); mesh.SetUVs(1, metres); mesh.SetTriangles(t, 0);
                mesh.RecalculateTangents(); mesh.RecalculateBounds();
                Water("Waterfall water", mesh, "Vale waterfall");
            }
            // ---- The upland stream's walls: Kenney rock faces (VillageBuilder.ValeStone.cs) from the bed up to the bank on
            // both sides, a lip of grass over the top; reeds along the level banks.
            var plants = Crafted(9313);
            var uplandFace = new List<Facet>(); var lowerFace = new List<Facet>(); var rocks = new List<Facet>();
            // Below the fall the banks are the ground's own grassy slope into the water (the Kenney faces made a brown
            // sawtooth along them, Manas 2026-10-01: "the whole village"), with the Stylized Nature MegaKit's painted
            // boulders standing in the water here and there.
            var bankStones = new List<(Vector3 at, float yaw, float scale, int kind)>();
            void BankStone(Vector2 at, float water)
            {
                if (ValeNearBridge(at, 1.2f) || ValeLaneDistance(at.x, at.y) < 1f) return;
                float scale = Range(rng, .32f, .55f);
                bankStones.Add((Flat3(at, water - scale * 2.26f * .5f), Range(rng, 0f, 360f), scale, rng.Next(3)));
            }
            for (int i = 1; i < n; i += 5)
            {
                int j = Mathf.Min(i + 5, n - 1);
                float alongA = i / (float)(n - 1), alongB = j / (float)(n - 1), mid = (alongA + alongB) * .5f;
                if (Vector2.Distance(line[i], ValePoolAt) < ValePoolRadius + .6f && i > fall) continue;
                if (alongA < ValeFallAlong && alongB > ValeFallAlong) continue;
                foreach (float sign in new[]{ -1f, 1f })
                {
                    Vector2 pa = line[i] + Across(line, i) * sign * ValeRiverWall(alongA), pb = line[j] + Across(line, j) * sign * ValeRiverWall(alongB);
                    Vector2 m = (pa + pb) * .5f, outward = Across(line, (i + j) / 2) * sign;
                    float top = ValeLevelAt((m + outward * .4f).x, (m + outward * .4f).y);
                    float bed = ValeRiverSurface(mid) - .6f;
                    // Set half a metre into the water and over a metre deep: the ground's half-metre grid slopes the bank
                    // down the slant of the channel in a zigzag, which showed in front of a face set at the wall as dark
                    // teeth; out here the face stands in the water and its top covers that slope.
                    if (mid < ValeFallAlong) CliffRun(uplandFace, pa, pb, bed, top + .02f, -outward, rng, true, 1.1f, 1.4f, .55f);
                    else if (rng.NextDouble() < .3) BankStone(Vector2.Lerp(pa, pb, Range(rng, .2f, .8f)) - outward * Range(rng, .1f, .4f), ValeRiverSurface(mid));
                    if (top < .3f && rng.NextDouble() < .45)
                    {
                        Vector2 at = Vector2.Lerp(pa, pb, Range(rng, 0f, 1f)) + outward * Range(rng, .15f, .5f);
                        if (!ValeNearBridge(at, .5f) && ValeLaneDistance(at.x, at.y) > .6f) Reeds(plants, Flat3(at, top), rng, rng.NextDouble() < .3);
                    }
                }
            }
            // The pool's rim: a boulder here and there round it, none where the fall comes in or the river goes out.
            for (int k = 0; k < 20; k++)
            {
                float a0 = k * Mathf.PI * 2f / 20f, a1 = (k + 1) * Mathf.PI * 2f / 20f;
                Vector2 pa = ValePoolAt + new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * (ValePoolRadius + .25f), pb = ValePoolAt + new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * (ValePoolRadius + .25f);
                Vector2 m = (pa + pb) * .5f, outward = (m - ValePoolAt).normalized;
                if (Vector2.Dot(outward, (ValeFallAt - ValePoolAt).normalized) > .82f) continue;
                if (FromLine(m, ValeRiverLine, out float along) < ValeRiverWall(along) - .1f && along > ValeFallAlong + .02f) continue;
                float top = ValeLevelAt((m + outward * .5f).x, (m + outward * .5f).y);
                if (rng.NextDouble() < .4) BankStone(Vector2.Lerp(pa, pb, Range(rng, .2f, .8f)) - outward * Range(rng, .1f, .35f), ValeSurface);
            }
            // Kenney rocks round the fall's lip and its foot, the spring's ring of rocks, and the heap the river goes under.
            Vector2 lipAt = line[fall];
            for (int k = 0; k < 9; k++)
            {
                Vector2 at = lipAt + Across(line, fall) * (k % 2 == 0 ? -1f : 1f) * Range(rng, 1.1f, 1.9f) + (ValePoolAt - lipAt).normalized * Range(rng, -.6f, 2.4f);
                float y = k < 5 ? ValeUplandSurface + .1f : ValeSurface + .1f;
                Boulder(rocks, k < 5 ? ValeTallRockShapes : ValeBoulderShapes, Flat3(at, y), Range(rng, .6f, 1.25f), Range(rng, 0f, 360f), rng);
            }
            Vector2 spring = line[0];
            for (int k = 0; k < 8; k++)
            {
                float a = k * Mathf.PI * 2f / 8f + Range(rng, -.2f, .2f);
                Vector2 at = spring + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Range(rng, 1.2f, 1.8f);
                if (Vector2.Dot((at - spring).normalized, (line[4] - spring).normalized) > .7f) continue;
                Boulder(rocks, ValeBoulderShapes, Flat3(at, ValeUplandSurface + .2f), Range(rng, .7f, 1.4f), Range(rng, 0f, 360f), rng);
            }
            Vector2 end = line[n - 1], endDir = (line[n - 1] - line[n - 8]).normalized;
            for (int k = 0; k < 10; k++)
            {
                Vector2 at = end - endDir * Range(rng, -.5f, 2.2f) + new Vector2(endDir.y, -endDir.x) * Range(rng, -2.8f, 2.8f);
                Boulder(rocks, k % 3 == 0 ? ValeTallRockShapes : ValeBoulderShapes, Flat3(at, ValeSurface + .1f), Range(rng, 1f, 2f), Range(rng, 0f, 360f), rng);
            }
            ValeRock("Upland stream rock face", uplandFace, river, 9312);
            ValeRock("River rock face", lowerFace, river, 9314);
            if (bankStones.Count > 0)
            {
                var parts = new List<CombineInstance>();
                foreach (var stone in bankStones)
                    parts.Add(new CombineInstance { mesh = KitModelMesh(StylizedModels, "Rock_Medium_" + (stone.kind + 1), 1f, true, out _), transform = Matrix4x4.TRS(stone.at, Quaternion.Euler(0f, stone.yaw, 0f), Vector3.one * stone.scale) });
                var whole = new Mesh { name = "Vale bank stones", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                whole.CombineMeshes(parts.ToArray(), true, true);
                var look = new GameObject("Bank stones", typeof(MeshFilter), typeof(MeshRenderer));
                look.transform.SetParent(river, false);
                look.GetComponent<MeshFilter>().sharedMesh = SaveMesh("Vale bank stones", whole);
                Material rockLook = KitMaterialAt("Kit rock", StylizedTextures + "Rocks_Diffuse.png", null, Color.white, 0f, false, .06f);
                rockLook.SetFloat("_SeeThrough", 0f);
                look.GetComponent<MeshRenderer>().sharedMaterial = rockLook;
            }
            ValeRock("River rocks", rocks, river, 9316, true);
            NoShadow(MeshObject("River plants", SaveMesh("Vale river plants", plants.Build("Vale river plants")), Vector3.zero, Vector3.one, FoliageMat, river));

            for (int i = 0; i < ValeBridges.Length; i++) ValeBuildBridge(i, river, keep);

            // ---- Rails the wanderer cannot pass, along both walls and round the pool, open where the bridges land.
            Transform rails = Node("River rails", Vector3.zero, river);
            int railCount = 0;
            void Rail(Vector2 a, Vector2 b)
            {
                Vector2 m = (a + b) * .5f;
                if (ValeNearBridge(m, .1f)) return;
                var node = Node("Rail", Flat3(m, 1f), rails);
                node.rotation = Quaternion.LookRotation(Flat3(b - a));
                node.gameObject.AddComponent<BoxCollider>().size = new Vector3(.3f, 7f, Vector2.Distance(a, b) + .1f);
                railCount++;
            }
            for (int i = 0; i < n - 1; i += 4)
            {
                int j = Mathf.Min(i + 4, n - 1);
                float alongA = i / (float)(n - 1), alongB = j / (float)(n - 1);
                foreach (float sign in new[]{ -1f, 1f })
                {
                    Vector2 a = line[i] + Across(line, i) * sign * (ValeRiverWall(alongA) + .05f), b = line[j] + Across(line, j) * sign * (ValeRiverWall(alongB) + .05f);
                    if (Vector2.Distance((a + b) * .5f, ValePoolAt) < ValePoolRadius + .2f) continue;
                    Rail(a, b);
                }
            }
            for (int k = 0; k < 24; k++)
            {
                float a0 = k * Mathf.PI * 2f / 24f, a1 = (k + 1) * Mathf.PI * 2f / 24f;
                Rail(ValePoolAt + new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * (ValePoolRadius + .35f), ValePoolAt + new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * (ValePoolRadius + .35f));
            }
            Rail(end + new Vector2(endDir.y, -endDir.x) * 3f, end - new Vector2(endDir.y, -endDir.x) * 3f);
            Rail(spring + new Vector2(-1f, -1f) * 1.8f, spring + new Vector2(1f, 1f) * 1.8f);

            // ---- Water to drink along the level banks, and water to fish in: the river from the pool down, and the pool.
            Transform drink = Node("Drinking water", Vector3.zero, parent);
            int drinks = 0;
            for (int i = pool + 6; i < n - 6; i += 12)
                foreach (float sign in new[]{ -1f, 1f })
                {
                    float along = i / (float)(n - 1);
                    Vector2 at = line[i] + Across(line, i) * sign * (ValeRiverWall(along) - .1f);
                    Vector2 bank = at + Across(line, i) * sign;
                    if (ValeLevelAt(bank.x, bank.y) > .3f || ValeNearBridge(at, .3f)) continue;
                    var node = Node("River bank", Flat3(at, .2f), drink);
                    var reach = node.gameObject.AddComponent<SphereCollider>(); reach.isTrigger = true; reach.radius = .9f;
                    node.gameObject.AddComponent<DrinkingWater>().place = "water.brook";
                    drinks++;
                }
            var fish = new List<Vector2>();
            for (int i = pool; i < n; i += 3) fish.Add(line[i] + Across(line, i) * ValeRiverHalf(i / (float)(n - 1)));
            for (int i = n - 1; i >= pool; i -= 3) fish.Add(line[i] - Across(line, i) * ValeRiverHalf(i / (float)(n - 1)));
            var fishing = Node("Fishing river", Vector3.zero, river).gameObject.AddComponent<FishingWater>();
            fishing.outline = fish.ToArray(); fishing.surface = ValeSurface;
            var poolFish = new List<Vector2>();
            for (int k = 0; k < 20; k++) { float a = k * Mathf.PI * 2f / 20f; poolFish.Add(ValePoolAt + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * ValePoolRadius); }
            var poolWater = Node("Fishing pool", Vector3.zero, river).gameObject.AddComponent<FishingWater>();
            poolWater.outline = poolFish.ToArray(); poolWater.surface = ValeSurface;
            for (int i = 0; i < n; i += 6)
            {
                float w = ValeRiverWall(i / (float)(n - 1)) + 1f;
                keep.Add(new Bounds(Flat3(line[i]), new Vector3(w * 2f, 8f, w * 2f)));
            }
            keep.Add(new Bounds(Flat3(ValePoolAt), new Vector3(ValePoolRadius * 2f + 2f, 8f, ValePoolRadius * 2f + 2f)));
            return "River: " + ValeRiverLength.ToString("F0") + " m from the spring, a " + (ValeUplandSurface - ValeSurface).ToString("F1") + " m fall into the pool, "
                + ValeBridges.Length + " bridges, " + railCount + " rails, " + drinks + " places to drink, fish in the river and the pool";
        }

        // A bridge: the deck rising to its crown and down again; for the stone bridge an arch of voussoirs under it, spandrels
        // and parapets with capstones, for the footbridge planks on beams with a post-and-rail each side. Its deck is walked on
        // (a ramp each half), its sides stop the wanderer, and lanterns stand at the stone bridge's ends.
        static void ValeBuildBridge(int index, Transform river, List<Bounds> keep)
        {
            ValeBridge(index, out Vector3 centre, out Vector3 across, out float length, out float along);
            var spec = ValeBridges[index];
            Transform node = Node(spec.name, centre, river);
            node.rotation = Quaternion.LookRotation(across);
            var s = Crafted(9401 + index); var rng = new System.Random(9401 + index);
            float half = length * .5f, w = spec.width * .5f;
            float Deck(float z) => spec.crown * (1f - (z / half) * (z / half));
            float Tilt(float z) => -Mathf.Atan(-2f * spec.crown * z / (half * half)) * Mathf.Rad2Deg;
            // Grey field stone, as the paths' flagstones are (a pale sandstone read as wood beside them).
            Color stone = Mix(ArtPalette.StoneCool, ArtPalette.StoneWarm, .35f).Gloss(.08f);
            if (spec.stone)
            {
                // A deck of broad slabs the bridge's width (no small setts), the arch's ring of voussoirs, and solid walls
                // and parapets following its curve.
                for (float z = -half; z < half - .01f; z += .55f)
                {
                    Color c = Shade(Mix(ArtPalette.StoneCool, ArtPalette.StonePale, Range(rng, .2f, .5f)), Range(rng, .9f, 1.02f)).Gloss(.1f);
                    s.Block(new Vector3(0f, Deck(z + .275f) + .03f, z + .275f), new Vector3(spec.width - .06f, .09f, .56f), Quaternion.Euler(Tilt(z + .275f), 0f, 0f), c);
                }
                float span = ValeRiverWall(along) + .2f, bed = ValeSurface - .6f, spring = ValeSurface + .25f, rise = Deck(0f) - .3f - spring;
                for (int k = 0; k < 13; k++)
                {
                    float am = Mathf.PI * (k + .5f) / 13f;
                    Vector3 c = new Vector3(0f, spring + Mathf.Sin(am) * rise, -Mathf.Cos(am) * span);
                    s.Block(c, new Vector3(spec.width + .1f, .3f, span * Mathf.PI / 13f + .02f), Quaternion.Euler(-am * Mathf.Rad2Deg + 90f, 0f, 0f), Shade(stone, Range(rng, .85f, 1f)));
                }
                Color wall = Shade(stone, .92f), parapet = Shade(stone, .97f);
                foreach (float x in new[]{ -w, w })
                    for (float z = -half; z < half; z += .25f)
                    {
                        float zm = z + .125f, under = Mathf.Abs(zm) < span ? spring + Mathf.Sqrt(Mathf.Max(0f, 1f - (zm / span) * (zm / span))) * rise + .15f : bed;
                        float top = Deck(zm);
                        if (top - under < .12f) continue;
                        s.Block(new Vector3(x, (under + top) * .5f, zm), new Vector3(.3f, top - under, .27f), wall);
                    }
                foreach (float x in new[]{ -w - .1f, w + .1f })
                    for (float z = -half; z < half - .01f; z += .5f)
                    {
                        float y = Deck(z + .25f);
                        s.Block(new Vector3(x, y + .25f, z + .25f), new Vector3(.24f, .5f, .53f), Quaternion.Euler(Tilt(z + .25f), 0f, 0f), parapet);
                        s.Block(new Vector3(x, y + .55f, z + .25f), new Vector3(.32f, .1f, .54f), Quaternion.Euler(Tilt(z + .25f), 0f, 0f), Mix(ArtPalette.StonePale, ArtPalette.StoneCool, .4f).Gloss(.1f));
                    }
            }
            else
            {
                Color plank = ArtPalette.Oak.Gloss(.08f), beam = ArtPalette.OakDark.Gloss(.08f);
                foreach (float x in new[]{ -w + .15f, w - .15f })
                    for (float z = -half; z < half - .01f; z += .6f)
                        Timber(s, new Vector3(x, Deck(z) - .12f, z), new Vector3(x, Deck(z + .6f) - .12f, z + .6f), .16f, beam);
                for (float z = -half + .1f; z < half - .05f; z += .24f)
                    s.Block(new Vector3(Range(rng, -.03f, .03f), Deck(z) + .02f, z), new Vector3(spec.width + Range(rng, -.06f, .08f), .06f, .21f), Quaternion.Euler(Tilt(z), Range(rng, -2f, 2f), 0f), Shade(plank, Range(rng, .85f, 1.05f)));
                foreach (float x in new[]{ -w, w })
                {
                    for (float z = -half + .2f; z < half; z += 1.2f) Timber(s, new Vector3(x, Deck(z) - .1f, z), new Vector3(x, Deck(z) + .95f, z), .12f, beam);
                    for (float z = -half + .2f; z < half - 1f; z += 1.2f)
                    {
                        Timber(s, new Vector3(x, Deck(z) + .9f, z), new Vector3(x, Deck(z + 1.2f) + .9f, z + 1.2f), .09f, plank);
                        Timber(s, new Vector3(x, Deck(z) + .5f, z), new Vector3(x, Deck(z + 1.2f) + .5f, z + 1.2f), .07f, plank);
                    }
                }
                foreach (float x in new[]{ -w + .15f, w - .15f }) foreach (float z in new[]{ -.9f, .9f })
                    Timber(s, new Vector3(x, ValeSurface - .4f, z), new Vector3(x, Deck(z) - .1f, z), .16f, beam);
            }
            MeshObject(spec.stone ? "Stone bridge deck" : "Footbridge deck", SaveMesh("Vale " + spec.name, s.Build("Vale " + spec.name)), Vector3.zero, Vector3.one, spec.stone ? ValeStoneMat() : CraftMat, node);
            foreach (float sign in new[]{ -1f, 1f })
            {
                Vector3 low = new Vector3(0f, 0f, sign * half), high = new Vector3(0f, spec.crown, 0f);
                var ramp = Node("Bridge ramp", (low + high) * .5f, node);
                ramp.localRotation = Quaternion.LookRotation(high - low, Vector3.up);
                var box = ramp.gameObject.AddComponent<BoxCollider>(); box.size = new Vector3(spec.width, .5f, (high - low).magnitude + .1f); box.center = new Vector3(0f, -.25f, 0f);
                ramp.gameObject.AddComponent<RaisedGround>();
            }
            foreach (float x in new[]{ -w - .12f, w + .12f })
                Node("Bridge side", new Vector3(x, 1f, 0f), node).gameObject.AddComponent<BoxCollider>().size = new Vector3(.2f, 2f, length - .4f);
            if (spec.stone)
                foreach (float z in new[]{ -half - .25f, half + .25f })
                    VillageLantern(node.TransformPoint(new Vector3(z < 0f ? -w - .55f : w + .55f, 0f, z)), river);
            keep.Add(new Bounds(centre + Vector3.up, new Vector3(length + 1.5f, 3f, length + 1.5f)));
        }
    }
}
