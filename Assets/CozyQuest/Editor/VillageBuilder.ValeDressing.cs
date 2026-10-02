using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static CozyQuest.Editor.Sculpt;
using Object = UnityEngine.Object;

namespace CozyQuest.Editor
{
    // ---- The vale's square, lanes, market, gardens, props and green (VillageBuilder.Vale.cs), and what plays put back on
    // the new map: the well and seed stall, the farm's ground, the hammer's, the world's size, footsteps, the wanderer's
    // spawn, the camera, the villagers and animals, the explore quest's places, the lamps that brighten after dark.
    public static partial class VillageBuilder
    {
        const float ValePlazaRadius = 5.5f;
        // Lanes in picture space, each a spine and a half width; the bridge lanes are finished from the bridges' ends.
        static readonly (float half, float[] plan)[] ValeLanePlan =
        {
            (1.1f, new[]{ -2.6f, 4.8f, -4.4f, 6.8f, -5.5f, 8.3f }),                               // the square to the home's steps
            (1.05f, new[]{ 3.9f, 3.8f, 6.6f, 4.5f, 9f, 4.9f }),                                     // the square to the fields' steps
            (1.15f, new[]{ 5.1f, -1.9f, 8.6f, -3.1f, 13.3f, -4.1f }),                              // the square to the east house
            (1.15f, new[]{ 3.6f, -4.3f, 6.4f, -7.6f, 10.3f, -10.2f, 13.6f, -10.3f }),             // the square past the market to the garden
            (1.05f, new[]{ -5.2f, -1.6f, -7.6f, -3.3f, -11.5f, -4.4f, -16f, -4.6f }),             // the square along the terrace to the footbridge
            // The green's quarter (VillageBuilder.ValeQuarter.cs): on from the east house to the green, round it, and to each door.
            // (Off the east house's lane before its door and round below its south corner: first laid straight on, it ran under it.)
            (1.15f, new[]{ 11.6f, -3.6f, 13.6f, -6.4f, 16.2f, -7.4f, 20f, -6.6f, 25f, -4.6f, 30f, -2.9f, 34.5f, -2.3f }),     // the east house to the green
            (1.05f, PlanRing(ValeGreenU, ValeGreenV, ValeGreenRing, 18)),                         // round the green
            (.95f, new[]{ 40.6f, 3.4f, 41f, 5.4f, 41.4f, 6.2f }),                                   // the green to the inn
            (.95f, new[]{ 30.6f, -2.7f, 30.6f, -.6f }),                                             // the lane to the shop
            (.95f, new[]{ 45.5f, -1.4f, 47.6f, -1.1f, 48.2f, -1f }),                                // the green to the smithy
            (1f, new[]{ 39.6f, -7.5f, 41f, -11.5f, 41.4f, -15.8f, 44.5f, -16.4f, 47.4f, -15.6f }),  // the green to the bakery
            (.95f, new[]{ 41.3f, -16.2f, 39.6f, -17.9f, 36.6f, -17.9f }),                            // to the flower cottage (clear of its corner)
            (1f, new[]{ 45.2f, 1.2f, 47.5f, 4.6f, 51f, 7.4f, 54f, 8.4f }),                          // the green up the lane to the lane house
            // The craftsmen's workshops (ValeHouses): a step off the market street to the tailor's door; on past the lane house
            // to the bowyer's cabin; past the bakery to the apothecary; down past the flower cottage to the carpentry.
            (.9f, new[]{ 22.6f, -4.4f, 22.5f, -.5f }),                                              // the market street to the tailor's
            (.95f, new[]{ 52.4f, 7.9f, 57f, 6.4f, 59.6f, 3.8f, 60.4f, .4f, 62.4f, -.9f, 64f, -.4f }),  // past the lane house to the bowyer's (clear of its corner)
            (.95f, new[]{ 47.2f, -15.8f, 52f, -16.6f, 56.5f, -16.3f, 58.9f, -15f, 59f, -12.6f }),  // past the bakery to the apothecary
            (.95f, new[]{ 36.8f, -18f, 35.6f, -21.6f, 34f, -28.4f, 31.2f, -29.2f, 29.1f, -28.2f }), // down to the carpentry
        };
        /// <summary>A closed ring of points round a centre, picture space (u, v pairs), the first again at the end.</summary>
        static float[] PlanRing(float cu, float cv, float r, int n)
        {
            var p = new float[(n + 1) * 2];
            for (int i = 0; i <= n; i++) { float a = i * Mathf.PI * 2f / n; p[i * 2] = cu + Mathf.Cos(a) * r; p[i * 2 + 1] = cv + Mathf.Sin(a) * r; }
            return p;
        }
        static readonly Vector2 ValePlaza = Vector2.zero;
        // Gardens and fields, world rects: the south-east garden and the far bank's beds are open for farming, the terrace's
        // fields are sown already. The far bank's beds lie south-west of the greenhouse, clear of it, the footbridge's landing
        // and the lane (they once took in the greenhouse and met the bridge at a corner).
        // The terrace's fields well inside its edge, every corner at least 1.4 m in (Manas, 2026-10-01: a corner of the field and
        // its fence hung out over the stone wall, "it has come loose").
        static readonly Rect ValeGardenSE = new Rect(17f, -4f, 9f, 7f), ValeBedsSW = new Rect(-21f, -32.5f, 6.5f, 4.5f), ValeFieldsNE = new Rect(1f, 20.5f, 7f, 5.5f);
        static List<(List<Vector2> line, float half)> valeLanes;
        static List<(List<Vector2> line, float half)> ValeLanes
        {
            get
            {
                if (valeLanes != null) return valeLanes;
                valeLanes = new List<(List<Vector2>, float)>();
                foreach (var (half, plan) in ValeLanePlan) valeLanes.Add((Smooth(ValePlan(plan), .3f), half));
                // To the stone bridge and on over the far bank; from the footbridge's far end along the far bank to the stone
                // bridge's, and to the greenhouse.
                ValeBridgeEnds(0, out Vector2 a0, out Vector2 b0); if (Vector2.Distance(a0, Vector2.zero) > Vector2.Distance(b0, Vector2.zero)) (a0, b0) = (b0, a0);
                ValeBridgeEnds(1, out Vector2 a1, out Vector2 b1); if (Vector2.Distance(a1, Vector2.zero) > Vector2.Distance(b1, Vector2.zero)) (a1, b1) = (b1, a1);
                valeLanes.Add((Smooth(new[]{ VW(-3.3f, -4.4f), VW(-5.6f, -7.3f), a0 + (a0 - b0).normalized * .3f }, .3f), 1.15f));
                valeLanes.Add((Smooth(new[]{ b0 - (a0 - b0).normalized * .3f, VW(-14f, -17.8f), VW(-18.6f, -23.2f), VW(-21f, -27f) }, .3f), 1.05f));
                valeLanes.Add((Smooth(new[]{ VW(-16f, -4.6f), a1 + (a1 - b1).normalized * .3f }, .3f), .95f));
                valeLanes.Add((Smooth(new[]{ b1 - (a1 - b1).normalized * .3f, VW(-24.5f, -10.5f), VW(-21.5f, -15f), VW(-16.5f, -17.6f), VW(-14f, -17.8f) }, .3f), .9f));
                return valeLanes;
            }
        }
        /// <summary>The cobbles of the Medieval kit (its fieldstone in mortar), warm and light, laid in the world's frame.</summary>
        static string CobbleMat()
        {
            Material m = KitMaterialAt("Kit cobbles", MedievalTextures + "T_UnevenBrick_BaseColor.png", MedievalTextures + "Normals/T_UnevenBrick_Normal.png", Hex("E6DCC8"), 0f, false, .05f);
            m.SetFloat("_Wrap", .45f); m.SetFloat("_Rim", .05f); m.SetFloat("_SeeThrough", 0f); m.SetFloat("_BumpScale", .9f);
            palette["Kit cobbles"] = m;
            return "Kit cobbles";
        }
        /// <summary>The square and every lane as one sheet of paving (ValeLaneDistance under nought), its edge where that
        /// distance crosses nought between the corners of a quarter-metre grid (marching squares: each cell's corners on it,
        /// and where its edges cross the line), a few centimetres over the ground it follows, its texture in the world's
        /// frame (1.8 m to a repeat), so where lanes meet and leave the square it runs on unbroken. None in the river.</summary>
        static Mesh ValePaving(out float area)
        {
            const float Step = .25f, Repeat = 1.8f;
            // Where it may be: round the square and each lane's points, a margin out.
            Rect box = new Rect(ValePlaza - Vector2.one * (ValePlazaRadius + 1f), Vector2.one * (ValePlazaRadius + 1f) * 2f);
            var lanes = new List<(List<Vector2> line, float half, Rect bounds)>();
            foreach (var (line, half) in ValeLanes)
            {
                Vector2 lo = line[0], hi = line[0];
                foreach (Vector2 q in line) { lo = Vector2.Min(lo, q); hi = Vector2.Max(hi, q); }
                var r = Rect.MinMaxRect(lo.x - half - 1f, lo.y - half - 1f, hi.x + half + 1f, hi.y + half + 1f);
                lanes.Add((line, half, r));
                box = Rect.MinMaxRect(Mathf.Min(box.xMin, r.xMin), Mathf.Min(box.yMin, r.yMin), Mathf.Max(box.xMax, r.xMax), Mathf.Max(box.yMax, r.yMax));
            }
            float Field(Vector2 p)
            {
                float best = Vector2.Distance(p, ValePlaza) - ValePlazaRadius;
                foreach (var (line, half, r) in lanes) if (r.Contains(p)) best = Mathf.Min(best, FromLine(p, line, out _) - half);
                return best;
            }
            int nx = Mathf.CeilToInt(box.width / Step) + 1, nz = Mathf.CeilToInt(box.height / Step) + 1;
            var f = new float[nx, nz];
            for (int i = 0; i < nx; i++) for (int k = 0; k < nz; k++) f[i, k] = Field(box.min + new Vector2(i, k) * Step);
            var points = new List<Vector3>(); var uvs = new List<Vector2>(); var normals = new List<Vector3>(); var tris = new List<int>();
            area = 0f;
            bool Wet(Vector2 p) => FromLine(p, ValeRiverLine, out float on) < ValeRiverWall(on) || Vector2.Distance(p, ValePoolAt) < ValePoolRadius + .2f;
            var poly = new List<Vector2>(8);
            for (int i = 0; i + 1 < nx; i++)
                for (int k = 0; k + 1 < nz; k++)
                {
                    float f00 = f[i, k], f10 = f[i + 1, k], f11 = f[i + 1, k + 1], f01 = f[i, k + 1];
                    if (f00 >= 0f && f10 >= 0f && f11 >= 0f && f01 >= 0f) continue;
                    Vector2 c = box.min + new Vector2(i, k) * Step;
                    var corners = new[]{ (c, f00), (c + new Vector2(Step, 0f), f10), (c + new Vector2(Step, Step), f11), (c + new Vector2(0f, Step), f01) };
                    poly.Clear();
                    for (int e = 0; e < 4; e++)
                    {
                        var (pa, fa) = corners[e]; var (pb, fb) = corners[(e + 1) % 4];
                        if (fa < 0f) poly.Add(pa);
                        if ((fa < 0f) != (fb < 0f)) poly.Add(Vector2.Lerp(pa, pb, fa / (fa - fb)));
                    }
                    if (poly.Count < 3 || Wet(c + Vector2.one * Step * .5f)) continue;
                    int start = points.Count;
                    foreach (Vector2 q in poly)
                    {
                        points.Add(new Vector3(q.x, ValeHeight(q.x, q.y) + .035f, q.y));
                        uvs.Add(q / Repeat);
                        normals.Add(Vector3.up);
                    }
                    for (int t = 1; t + 1 < poly.Count; t++)
                    {
                        tris.AddRange(new[]{ start, start + t + 1, start + t });
                        area += Mathf.Abs((poly[t].x - poly[0].x) * (poly[t + 1].y - poly[0].y) - (poly[t + 1].x - poly[0].x) * (poly[t].y - poly[0].y)) * .5f;
                    }
                }
            var mesh = new Mesh { name = "Vale cobbles", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(points); mesh.SetNormals(normals); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0);
            var colours = new Color[points.Count]; for (int i = 0; i < colours.Length; i++) colours[i] = Color.white;
            mesh.SetColors(colours);
            mesh.RecalculateTangents(); mesh.RecalculateBounds();
            return mesh;
        }
        /// <summary>How far a point is from the nearest paving (negative on it): the square or a lane.</summary>
        static float ValeLaneDistance(float x, float z)
        {
            var p = new Vector2(x, z);
            float best = Vector2.Distance(p, ValePlaza) - ValePlazaRadius;
            foreach (var (line, half) in ValeLanes) best = Mathf.Min(best, FromLine(p, line, out _) - half);
            return best;
        }
        /// <summary>How far a point is from the nearest garden or field (negative inside).</summary>
        static float ValeFieldDistance(float x, float z)
        {
            float best = float.MaxValue;
            foreach (Rect r in new[]{ ValeGardenSE, ValeBedsSW, ValeFieldsNE })
            {
                float dx = Mathf.Max(r.xMin - x, x - r.xMax), dz = Mathf.Max(r.yMin - z, z - r.yMax);
                best = Mathf.Min(best, dx > 0f || dz > 0f ? new Vector2(Mathf.Max(dx, 0f), Mathf.Max(dz, 0f)).magnitude : Mathf.Max(dx, dz));
            }
            return best;
        }

        // ---- The square and the lanes: Quaternius MegaKit square flagstones (VillageBuilder.ValeStone.cs), all one kind and
        // one size, laid level and edge to edge — a grid on the square, end to end down each lane — on the beaten earth the
        // ground is coloured with there; the roofed well in the middle; lanterns, benches, a signpost and flower beds round
        // its edge.
        static string BuildValeSquare(Transform root, List<Bounds> keep)
        {
            Transform group = Node("Square and lanes", Vector3.zero, root);
            var rng = new System.Random(9601);
            // One sheet of cobbles over the square and every lane, edge to edge where they meet (Manas, 2026-10-02: "make the
            // paths continuous" — the nature kit's path slabs, laid end to end, were clusters of stones with grass between).
            foreach (var (line, half) in ValeLanes)
                for (int i = 0; i < line.Count; i += 7) keep.Add(new Bounds(Flat3(line[i], 1f), new Vector3(half * 2f + 1f, 4f, half * 2f + 1f)));
            keep.Add(new Bounds(new Vector3(0f, 1f, 0f), new Vector3(ValePlazaRadius * 2f, 4f, ValePlazaRadius * 2f)));
            Mesh paving = ValePaving(out float paved);
            NoShadow(MeshObject("Cobbled square and lanes", SaveMesh("Vale cobbles", paving), Vector3.zero, Vector3.one, CobbleMat(), group));
            int setts = Mathf.RoundToInt(paved);
            // The well, in the middle (the farm's, where the can is filled; VillageWell is put on it with the stall's seeds).
            Transform details = Node("Village details", Vector3.zero, parent);
            Transform well = Node("Village well", Vector3.zero, details);
            MeshObject("Well", SaveMesh("Vale well", ValeWellMesh()), Vector3.zero, Vector3.one, CraftMat, well);
            var drum = well.gameObject.AddComponent<CapsuleCollider>(); drum.radius = 1.05f; drum.height = 2f; drum.center = new Vector3(0f, 1f, 0f);
            // Water in it (Manas, 2026-10-02: "why is there no water in the well?" — its dark bottom read as an empty hole): the
            // river's water a hand under the rim, its ripples moving, over the dark depth below.
            {
                var v = new List<Vector3> { new Vector3(0f, .74f, 0f) }; var uv = new List<Vector2> { new Vector2(.5f, .5f) }; var t = new List<int>();
                const int sides = 24;
                for (int k = 0; k < sides; k++)
                {
                    float a = k * Mathf.PI * 2f / sides;
                    v.Add(new Vector3(Mathf.Cos(a) * .69f, .74f, Mathf.Sin(a) * .69f)); uv.Add(new Vector2(.5f + Mathf.Cos(a) * .5f, .5f + Mathf.Sin(a) * .5f));
                    t.AddRange(new[]{ 0, 1 + (k + 1) % sides, 1 + k });
                }
                var water = new Mesh { name = "Vale well water" };
                water.SetVertices(v); water.SetUVs(0, uv); water.SetUVs(1, uv); water.SetTriangles(t, 0);
                water.RecalculateNormals(); water.RecalculateTangents(); water.RecalculateBounds();
                var surface = MeshObject("Well water", SaveMesh("Vale well water", water), Vector3.zero, Vector3.one, CraftMat, well);
                surface.GetComponent<MeshRenderer>().sharedMaterial = palette.TryGetValue("Vale river water", out Material river) && river ? river : ValeUberWater("Vale river water (Uber)");
                surface.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            // Lanterns round the square (where no lane leaves it) and by the lanes; a signpost.
            ValeTake(ValePlaza, new Vector2(2.4f, 2.4f));
            // The market's stalls round the well (BuildValeDressing) are spoken for before the lanterns go round the square.
            ValeTake(ValeRingAt(ValeSeedStallDeg, 4.9f), new Vector2(3.6f, 3.6f));
            foreach (var (_, deg) in ValeKitStalls) ValeTake(ValeRingAt(deg, 4.6f), new Vector2(2.6f, 2.6f));
            foreach (float a in ValeEdgeSpots(4, ValePlazaRadius + .5f, 20f))
                VillageLantern(Flat3(ValeClearSpot("a square lantern", new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (ValePlazaRadius + .5f), new Vector2(.5f, .5f))), group);
            foreach (Vector2 at in new[]{ VW(7.2f, 3.2f), VW(12.4f, -12f), VW(-14f, -3.1f), VW(-15.6f, -16.4f) })
                VillageLantern(Flat3(ValeClearSpot("a lane lantern", at, new Vector2(.5f, .5f))), group);
            Signpost(Flat3(ValeClearSpot("the signpost", VW(-5.6f, -4.6f), new Vector2(.6f, .6f))), "WILLOWMERE", group);
            return "Square: " + setts + " m² of cobbles over the square and the lanes, the roofed well, lanterns, a signpost";
        }
        // The well: a drum of the Medieval Village MegaKit's uneven stone with a capstone rim, two posts and a crossbeam with a
        // winch and a crank, the props kit's bucket on its rope, and the Medieval kit's round-tile roof over it (the storybook
        // restyle; VillageBuilder.CraftKit.cs).
        static Mesh ValeWellMesh()
        {
            var s = Crafted(9611);
            s.Lathe(new[]{ V(0f, .42f), V(.72f, .42f) }, 16, (t, a) => Hex("1F3A3E").Gloss(.8f));
            Color post = ArtPalette.OakDark.Gloss(.08f);
            foreach (float x in new[]{ -.98f, .98f }) Timber(s, new Vector3(x, .3f, 0f), new Vector3(x, 2.45f, 0f), .17f, post);
            Timber(s, new Vector3(-1.1f, 1.62f, 0f), new Vector3(1.1f, 1.62f, 0f), .14f, post);
            s.Tube(new[]{ new Vector3(-.9f, 1.62f, 0f), new Vector3(.9f, 1.62f, 0f) }, t => .1f, 8, t => ArtPalette.Oak.Gloss(.08f));
            Timber(s, new Vector3(1.1f, 1.62f, 0f), new Vector3(1.32f, 1.62f, 0f), .06f, ArtPalette.IronDark.Gloss(.4f));
            Timber(s, new Vector3(1.32f, 1.62f, 0f), new Vector3(1.32f, 1.38f, 0f), .06f, ArtPalette.IronDark.Gloss(.4f));
            Timber(s, new Vector3(.1f, 1.55f, 0f), new Vector3(.1f, 1.05f, 0f), .025f, Hex("CDB58A").Gloss(.05f));
            Mesh wood = s.Build("Vale well wood");
            Mesh drum = KitDrum(.7f, 1.04f, .98f, .78f, 1.1f, .92f, CraftUneven);
            Mesh bucket = CraftKitMesh("Vale well bucket", PropModels, "Bucket_Wooden_1", Matrix4x4.TRS(new Vector3(.1f, .78f, 0f), Quaternion.identity, Vector3.one * .9f));
            // The roof: the kit's whole roof for a 4 m square, about half its size, on the posts' tops, its ridge along the
            // crossbeam.
            Mesh roof = CraftKitMesh("Vale well roof", MedievalModels, "Roof_RoundTiles_4x4", Matrix4x4.TRS(new Vector3(0f, 2.38f, 0f), Quaternion.Euler(0f, 90f, 0f), new Vector3(.54f, .42f, .64f)));
            var mesh = new Mesh { name = "Vale well", indexFormat = IndexFormat.UInt32 };
            mesh.CombineMeshes(new[]{ wood, drum, bucket, roof }.Select(m => new CombineInstance { mesh = m, transform = Matrix4x4.identity }).ToArray(), true, true);
            mesh.RecalculateBounds();
            foreach (Mesh m in new[]{ wood, drum, bucket, roof }) Object.DestroyImmediate(m);
            return mesh;
        }
        /// <summary>A round drum of a kit texture (the craft material's slice <paramref name="slice"/>): its wall from radius
        /// <paramref name="foot"/> at the ground in to <paramref name="top"/> at <paramref name="height"/>, a flat rim out to
        /// <paramref name="rim"/> up to <paramref name="rimTop"/>, and its inside wall at <paramref name="inner"/>; the texture
        /// laid 1.6 m to a repeat round it.</summary>
        static Mesh KitDrum(float inner, float foot, float top, float height, float rim, float rimTop, int slice)
        {
            CraftLayers();
            var points = new List<Vector3>(); var normals = new List<Vector3>(); var uv1 = new List<Vector4>(); var tris = new List<int>();
            const int sides = 24;
            void Band((float r, float y)[] ring, bool outward)
            {
                for (int k = 0; k + 1 < ring.Length; k++)
                {
                    int start = points.Count;
                    for (int i = 0; i <= sides; i++)
                    {
                        float a = i * Mathf.PI * 2f / sides; var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                        foreach (var (r, y) in new[]{ ring[k], ring[k + 1] })
                        {
                            points.Add(dir * r + Vector3.up * y);
                            Vector3 n = Mathf.Abs(ring[k].y - ring[k + 1].y) < .01f ? Vector3.up : dir * (outward ? 1f : -1f);
                            normals.Add(n);
                            uv1.Add(new Vector4(slice, a * Mathf.Max(r, .3f) / 1.6f, (Mathf.Abs(ring[k].y - ring[k + 1].y) < .01f ? r : y) / 1.6f, 0f));
                        }
                        if (i < sides)
                        {
                            int b = start + i * 2;
                            if (outward) tris.AddRange(new[]{ b, b + 1, b + 2, b + 2, b + 1, b + 3 });
                            else tris.AddRange(new[]{ b, b + 2, b + 1, b + 2, b + 3, b + 1 });
                        }
                    }
                }
            }
            Band(new[]{ (foot, 0f), (top, height) }, true);
            Band(new[]{ (rim, height), (rim, rimTop) }, true);
            Band(new[]{ (inner, rimTop), (rim, rimTop) }, false);      // flat: wound the other way to face up
            Band(new[]{ (inner, .42f), (inner, rimTop) }, false);
            var mesh = new Mesh { name = "Kit drum" };
            var colours = new Color32[points.Count]; for (int i = 0; i < colours.Length; i++) colours[i] = new Color32(255, 255, 255, 20);
            mesh.SetVertices(points); mesh.SetNormals(normals); mesh.SetColors(colours); mesh.SetUVs(0, new Vector2[points.Count]); mesh.SetUVs(1, uv1); mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        // ---- Props from the furniture catalogue, in clusters put together as they load (one renderer each), each solid as
        // its box where it stands in the way.
        sealed class ValeProps
        {
            readonly FurnitureCatalog furniture; readonly Transform root;
            readonly Dictionary<string, (string material, List<TownModels.Piece> pieces, List<Bounds> boxes)> clusters = new Dictionary<string, (string, List<TownModels.Piece>, List<Bounds>)>();
            public readonly List<Bounds> footprints = new List<Bounds>();
            public int count;
            public ValeProps(FurnitureCatalog furniture, Transform root) { this.furniture = furniture; this.root = root; }
            /// <summary>A furnishing, its front to facing (0 north, 90 east), on the ground there.</summary>
            public void Furnishing(string cluster, string id, Vector2 at, float facing, bool solid = true)
            {
                // The props kit's painted one where it has one (VillageBuilder.ValeProps.cs).
                if (KitForFurnishing.TryGetValue(id, out string[] kits))
                {
                    string kit = kits[Mathf.Abs(Mathf.RoundToInt(at.x * 7f + at.y * 13f)) % kits.Length];
                    string look = KitPropLook(kit, out Mesh mesh);
                    Put(cluster + " " + kit, look, mesh, at, facing + 180f, solid);
                    return;
                }
                FurnitureCatalog.Entry e = furniture ? furniture.Find(id) : null;
                if (e == null || !e.mesh) return;
                Put(cluster, CraftMat, e.mesh, at, facing + 180f, solid && !e.open);
            }
            public void Put(string cluster, string material, Mesh mesh, Vector2 at, float yaw, bool solid, float lift = 0f)
            {
                if (!mesh) return;
                if (!clusters.TryGetValue(cluster, out var c)) clusters[cluster] = c = (material, new List<TownModels.Piece>(), new List<Bounds>());
                // Clear of everything else (VillageBuilder.ValePlacing.cs): its footprint turned with it.
                Bounds m = mesh.bounds; Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
                Vector3 ex = turn * new Vector3(m.extents.x, 0f, 0f), ez = turn * new Vector3(0f, 0f, m.extents.z);
                Vector2 size = new Vector2(Mathf.Abs(ex.x) + Mathf.Abs(ez.x), Mathf.Abs(ex.z) + Mathf.Abs(ez.z)) * 2f;
                Vector3 off = turn * new Vector3(m.center.x, 0f, m.center.z);
                // Off the lanes too when it stands in the way (a barrel by the old market stall stood across the lane).
                at = ValeClearSpot(cluster + " " + mesh.name, at + new Vector2(off.x, off.z), size, solid) - new Vector2(off.x, off.z);
                Vector3 p = Flat3(at, ValeHeight(at.x, at.y) + lift);
                c.pieces.Add(new TownModels.Piece { mesh = mesh, at = p, yaw = yaw });
                valePlaced.Add((cluster, mesh.name, p, yaw, mesh.bounds));
                if (solid)
                {
                    Bounds local = mesh.bounds; var b = new Bounds(p + Quaternion.Euler(0f, yaw, 0f) * local.center, Vector3.zero);
                    foreach (float x in new[]{ -1f, 1f }) foreach (float y in new[]{ -1f, 1f }) foreach (float z in new[]{ -1f, 1f })
                        b.Encapsulate(p + Quaternion.Euler(0f, yaw, 0f) * (local.center + Vector3.Scale(local.extents, new Vector3(x, y, z))));
                    b.size = new Vector3(Mathf.Max(b.size.x - .1f, .1f), b.size.y, Mathf.Max(b.size.z - .1f, .1f));
                    c.boxes.Add(b);
                    footprints.Add(new Bounds(new Vector3(b.center.x, 1f, b.center.z), new Vector3(b.size.x + .4f, 4f, b.size.z + .4f)));
                }
                count++;
            }
            public void Finish()
            {
                foreach (var pair in clusters)
                {
                    var go = new GameObject(pair.Key, typeof(MeshFilter), typeof(MeshRenderer));
                    go.transform.SetParent(root, false);
                    if (kitLooks.TryGetValue(pair.Value.material, out Material[] looks))
                    {
                        // Textured kit models (VillageBuilder.ValeTrees.cs) keep their uvs: put together here, a submesh to each
                        // of their materials.
                        go.GetComponent<MeshFilter>().sharedMesh = SaveMesh("Vale " + pair.Key, KitCluster(pair.Value.pieces, looks.Length));
                        go.GetComponent<MeshRenderer>().sharedMaterials = looks;
                    }
                    else
                    {
                        go.GetComponent<MeshRenderer>().sharedMaterial = palette[pair.Value.material];
                        var models = go.AddComponent<TownModels>(); models.pieces = pair.Value.pieces.ToArray(); models.Build();
                    }
                    foreach (Bounds b in pair.Value.boxes) { var box = go.AddComponent<BoxCollider>(); box.center = b.center; box.size = b.size; }
                }
            }
            static Mesh KitCluster(List<TownModels.Piece> pieces, int materials)
            {
                var subs = new CombineInstance[materials];
                for (int s = 0; s < materials; s++)
                {
                    var parts = new List<CombineInstance>();
                    foreach (TownModels.Piece piece in pieces)
                        if (s < piece.mesh.subMeshCount) parts.Add(new CombineInstance { mesh = piece.mesh, subMeshIndex = s, transform = Matrix4x4.TRS(piece.at, Quaternion.Euler(0f, piece.yaw, 0f), Vector3.one) });
                    var sub = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                    sub.CombineMeshes(parts.ToArray(), true, true);
                    subs[s] = new CombineInstance { mesh = sub, transform = Matrix4x4.identity };
                }
                var whole = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                whole.CombineMeshes(subs, false, false);
                foreach (CombineInstance c in subs) Object.DestroyImmediate(c.mesh);
                return whole;
            }
        }

        static string BuildValeDressing(Transform root, List<Bounds> keep, MeadowFarming field)
        {
            Transform group = Node("Dressing", Vector3.zero, root);
            var rng = new System.Random(9701);
            var props = new ValeProps(AssetDatabase.LoadAssetAtPath<FurnitureCatalog>(FurnitureCatalogPath), group);
            Transform details = parent.Find("Village details");
            // ---- The market round the well (Manas, 2026-10-02: "the middle of the village should be a market, the well in the
            // middle as before"): four stalls in a ring on the square between the lanes, each facing the well — the seed stall
            // (its order board hangs on it) to the north, the fruit stall to the east, the bread and the flower stalls to the
            // south — their goods beside them, their sellers behind them (VillageBuilder.ValeFolk.cs), bunting strung between;
            // the covered cart off by the garden lane.
            float FaceWell(Vector2 at) => Mathf.Atan2(-at.x, -at.y) * Mathf.Rad2Deg;
            Vector2 stallAt = ValeRingAt(ValeSeedStallDeg, 4.55f);
            valeStallAt = stallAt;
            CraftedMarketStall(Flat3(stallAt), details);
            Transform seedStall = details.Find("Village market stall");
            if (seedStall) seedStall.rotation = Quaternion.Euler(0f, FaceWell(stallAt) + 180f, 0f);
            ValeTake(stallAt, new Vector2(3.6f, 3.6f));
            BuildWellAndStall(Object.FindAnyObjectByType<VillageHud>());
            keep.Add(new Bounds(Flat3(stallAt, 1f), new Vector3(4f, 4f, 4f)));
            foreach (var (what, deg) in ValeKitStalls)
            {
                Vector2 at = ValeRingAt(deg, 4.25f);
                float yaw = FaceWell(at);
                GameObject stall = KitPropObject("Stall_Empty", group, Flat3(at, ValeHeight(at.x, at.y)), yaw);
                stall.name = "Market stall " + what;
                ValeTake(at, new Vector2(2.2f, 2.2f));
                keep.Add(new Bounds(Flat3(at, 1f), new Vector3(3f, 4f, 3f)));
                Vector3 side = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
                Vector3 Beside(float s) => Flat3(at, ValeHeight(at.x, at.y)) + side * s;
                string[] goods = what == "fruit" ? new[]{ "Barrel_Apples", "FarmCrate_Apple" } : what == "bread" ? new[]{ "Bag", "FarmCrate_Empty" } : new[]{ "Vase_2", "Vase_4" };
                KitPropObject(goods[0], group, Beside(1.35f), yaw + 15f);
                KitPropObject(goods[1], group, Beside(-1.3f), yaw - 10f);
            }
            BuntingLine(group, "Market bunting", Flat3(ValeRingAt(ValeSeedStallDeg, 4.55f), 2.75f), Flat3(ValeRingAt(ValeKitStalls[0].deg, 4.25f), 2.5f), .3f, 31);
            BuntingLine(group, "Market bunting", Flat3(ValeRingAt(ValeKitStalls[1].deg, 4.25f), 2.5f), Flat3(ValeRingAt(ValeKitStalls[2].deg, 4.25f), 2.5f), .25f, 37);
            Vector2 cartAt = ValeClearSpot("the covered cart", VW(10.9f, -7.4f), new Vector2(2.7f, 2.2f), true);
            Transform cart = Node("Market cart", Flat3(cartAt), group);
            cart.rotation = Quaternion.Euler(0f, -18f, 0f);
            // The props kit's stall cart (VillageBuilder.ValeProps.cs), farm crates of produce by its wheel.
            GameObject cartLook = KitPropObject("Stall_Cart_Empty", cart, Vector3.zero, 0f);
            Bounds cartSize = cartLook.GetComponent<MeshFilter>().sharedMesh.bounds;
            var cartBox = cart.gameObject.AddComponent<BoxCollider>(); cartBox.center = new Vector3(0f, .8f, 0f); cartBox.size = new Vector3(cartSize.size.x - .2f, 1.6f, cartSize.size.z);
            KitPropObject("FarmCrate_Apple", cart, new Vector3(-.4f, 0f, -cartSize.extents.z - .45f), 8f);
            KitPropObject("FarmCrate_Carrot", cart, new Vector3(.45f, 0f, -cartSize.extents.z - .5f), -12f);
            keep.Add(new Bounds(Flat3(cartAt, 1f), new Vector3(4f, 4f, 3f)));
            props.Furnishing("Market", "harvest_basket", cartAt + new Vector2(-1.7f, -.4f), 200f);
            props.Furnishing("Market", "pickling_crock", cartAt + new Vector2(1.6f, .5f), 180f);
            // ---- The houses' doorsteps and corners.
            ValeHouse home = ValeHouses[0], west = ValeHouses[1], east = ValeHouses[2];
            props.Furnishing("Home", "rain_barrel", home.At + new Vector2(home.w * .5f + .4f, -home.d * .5f + .3f), 180f);
            props.Furnishing("Home", "planter_box", home.At + new Vector2(home.doorX - 2.4f, -home.d * .5f - 1.15f), 180f);
            props.Furnishing("Home", "long_bench", home.At + new Vector2(home.doorX + 2.8f, -home.d * .5f - .55f), 180f);
            props.Furnishing("West house", "woodpile", west.At + new Vector2(.4f, -west.w * .5f - .7f), 180f);
            props.Furnishing("West house", "rain_barrel", west.At + new Vector2(west.d * .5f + .5f, west.w * .5f - .4f), 90f);
            props.Furnishing("West house", "delivery_crate", west.At + new Vector2(west.d * .5f + .9f, -1.6f), 90f);
            props.Furnishing("East house", "harvest_basket", east.At + new Vector2(-2.4f, -east.d * .5f - .9f), 180f);
            props.Furnishing("East house", "rain_barrel", east.At + new Vector2(-east.w * .5f - .45f, -east.d * .5f + .5f), 180f);
            props.Furnishing("East house", "delivery_crate", east.At + new Vector2(east.w * .5f + .6f, -1f), 90f);
            props.Furnishing("East house", "planter_box", east.At + new Vector2(-.6f, -east.d * .5f - .55f), 180f);
            // (The square's benches gave way to the market's stalls; the green has benches round its oak.)
            // ---- The south-east garden: a split-rail fence round it with a gate gap toward the lane, its soil open for the
            // hoe; a wheelbarrow, a compost bin and a scarecrow by it.
            Transform fences = Node("Fences", Vector3.zero, group);
            var gates = ValeFenceGates();
            ValeFenceRect(ValeGardenSE, fences, gates[0].gate);
            props.Furnishing("Garden", "wheelbarrow", new Vector2(ValeGardenSE.xMin - 1.1f, ValeGardenSE.yMin + .8f), 120f);
            props.Furnishing("Garden", "compost_bin", new Vector2(ValeGardenSE.xMax + .9f, ValeGardenSE.yMax - 1f), 270f);
            props.Furnishing("Garden", "scarecrow", new Vector2(ValeGardenSE.xMax - 1f, ValeGardenSE.yMax + .9f), 180f);
            props.Furnishing("Garden", "harvest_basket", new Vector2(ValeGardenSE.xMin - .9f, ValeGardenSE.yMax - .6f), 90f);
            // ---- The far bank: beds in a low fence, the greenhouse, an orchard (BuildValeNature).
            ValeFenceRect(ValeBedsSW, fences, gates[1].gate);
            Vector2 glassAt = ValeClearSpot("the greenhouse", VW(-27f, -9.6f), new Vector2(5.4f, 3.8f), true);
            valeGlassAt = glassAt;
            Transform glass = Node("Greenhouse", Flat3(glassAt), group);
            MeshObject("Greenhouse", SaveMesh("Vale greenhouse", ValeGreenhouseMesh()), Vector3.zero, Vector3.one, CraftMat, glass);
            var glassBox = glass.gameObject.AddComponent<BoxCollider>(); glassBox.center = new Vector3(0f, 1.3f, 0f); glassBox.size = new Vector3(5f, 2.6f, 3.4f);
            keep.Add(new Bounds(Flat3(glassAt, 1f), new Vector3(7f, 4f, 5.5f)));
            props.Furnishing("Far bank", "potting_table", glassAt + new Vector2(3.2f, -1.4f), 180f);
            props.Furnishing("Far bank", "rain_barrel", glassAt + new Vector2(-3f, -1.2f), 180f);
            // ---- The fields on the terrace: sown rows in a fence.
            float fieldsY = ValeLevelAt(ValeFieldsNE.center.x, ValeFieldsNE.center.y);
            var fields = NoShadow(MeshObject("Terrace field", SaveMesh("Vale terrace field", Field(new Rect(ValeFieldsNE.x, ValeFieldsNE.y, ValeFieldsNE.width, ValeFieldsNE.height), 9711)), new Vector3(0f, fieldsY, 0f), Vector3.one, CraftMat, group));
            _ = fields;
            ValeFenceRect(ValeFieldsNE, fences, gates[2].gate);
            // ---- The watermill's wheel in the upland stream, turning.
            // In the stream beside the mill's east wall, its plane along the water, the paddles dipping into it, on an axle from
            // the wall.
            ValeHouse mill = ValeHouses[3];
            float streamU = ValeStreamU(mill.v), hub = ValeUplandSurface + 1.57f - .32f;
            Vector2 wheelAt = VW(streamU - .3f, mill.v - .4f);
            var wheel = MeshObject("Mill wheel", SaveMesh("Vale mill wheel", ValeWheelMesh()), Flat3(wheelAt, hub), Vector3.one, CraftMat, group);
            wheel.transform.rotation = Quaternion.Euler(0f, mill.yaw, 0f);
            wheel.AddComponent<VillageSpin>().axis = Vector3.right;
            var axle = Crafted(9742);
            Timber(axle, Flat3(mill.Local(mill.w * .5f - .1f, -.4f), hub), Flat3(wheelAt, hub), .16f, ArtPalette.OakDark.Gloss(.07f));
            MeshObject("Mill axle", SaveMesh("Vale mill axle", axle.Build("Vale mill axle")), Vector3.zero, Vector3.one, CraftMat, group);
            props.Furnishing("Mill", "harvest_basket", mill.Local(-mill.w * .5f - .8f, -1f), mill.yaw + 180f);
            props.Furnishing("Mill", "delivery_crate", mill.Local(-mill.w * .5f - .7f, .9f), mill.yaw + 90f);
            props.Finish();
            keep.AddRange(props.footprints);
            return "Dressing: the seed stall with its order board, the props kit's stall cart, " + props.count + " props (the props kit's barrels, crates and benches, the rest from the furniture catalogue), the Medieval kit's wooden fences round the garden, beds and fields, "
                + "the greenhouse, the mill wheel turning, bunting; placing: " + (valeMoved.Count == 0 ? "everything where planned" : string.Join("; ", valeMoved));
        }
        /// <summary>Angles (radians) round the square, at this distance from the well, where nothing else stands: well clear of
        /// the lanes leaving it (clear metres from their edge), and at least `apart` degrees from each other.</summary>
        static List<float> ValeEdgeSpots(int count, float radius, float apart, float clear = .5f)
        {
            var spots = new List<float>();
            for (float deg = 12f; deg < 372f && spots.Count < count; deg += 7f)
            {
                float a = deg * Mathf.Deg2Rad;
                Vector2 p = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
                bool free = true;
                foreach (var (line, half) in ValeLanes) if (FromLine(p, line, out _) - half < clear) { free = false; break; }
                foreach (float b in spots) if (Mathf.Abs(Mathf.DeltaAngle(deg, b * Mathf.Rad2Deg)) < apart) free = false;
                if (free) spots.Add(a);
            }
            return spots;
        }
        /// <summary>The fenced garden, beds and field, each with its gateway (a 1.6 m gap in the fence) and the way in through
        /// it: the garden's where the lane from the market arrives, the beds' toward the river, the field's facing the steps
        /// up from the lane.</summary>
        static (Rect rect, Vector2 gate, Vector2 inward)[] ValeFenceGates()
        {
            Vector2 laneEnd = ValeLanes[3].line[ValeLanes[3].line.Count - 1];
            return new[]
            {
                (ValeGardenSE, new Vector2(ValeGardenSE.xMin, Mathf.Clamp(laneEnd.y, ValeGardenSE.yMin + 1f, ValeGardenSE.yMax - 1f)), Vector2.right),
                (ValeBedsSW, new Vector2(ValeBedsSW.xMax, ValeBedsSW.center.y), Vector2.left),
                (ValeFieldsNE, new Vector2(ValeFieldsNE.center.x, ValeFieldsNE.yMin), Vector2.up),
            };
        }
        // A split-rail fence round a rect, but a gap of a gateway at one point on its edge.
        static void ValeFenceRect(Rect r, Transform parent, Vector2 gate)
        {
            Vector2[] c = { new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMax), new Vector2(r.xMin, r.yMax) };
            for (int i = 0; i < 4; i++)
            {
                Vector2 a = c[i], b = c[(i + 1) % 4], dir = (b - a).normalized;
                float t = Vector2.Dot(gate - a, dir), across = Mathf.Abs(Vector2.Dot(gate - a, new Vector2(dir.y, -dir.x)));
                float y = ValeHeight(a.x, a.y);
                if (across < .1f && t > 0f && t < Vector2.Distance(a, b))
                {
                    if (t - .8f > .5f) ValeKitFence(Flat3(a, y), Flat3(a + dir * (t - .8f), y), parent);
                    if (Vector2.Distance(a, b) - t - .8f > .5f) ValeKitFence(Flat3(a + dir * (t + .8f), y), Flat3(b, y), parent);
                }
                else ValeKitFence(Flat3(a, y), Flat3(b, y), parent);
            }
        }
        // A greenhouse: a low stone base, a frame of slim posts and glazing bars, glass walls and a glass pitched roof, a
        // door at the front; benches of plants inside.
        static Mesh ValeGreenhouseMesh()
        {
            var s = Crafted(9731); var rng = new System.Random(9731);
            float hw = 2.5f, hd = 1.7f, wall = 2.1f, ridge = 3.1f;
            Color frame = Mix(ArtPalette.Pine, ArtPalette.Oak, .4f).Gloss(.1f), glassC = Mix(ArtPalette.Teal, Color.white, .55f).Gloss(.85f);
            Color footing = Mix(ArtPalette.StoneWarm, ArtPalette.StonePale, .3f).Gloss(.08f);
            foreach (float z in new[]{ -hd, hd }) s.Block(new Vector3(0f, .225f, z), new Vector3(hw * 2f + .22f, .45f, .22f), footing);
            foreach (float x in new[]{ -hw, hw }) s.Block(new Vector3(x, .225f, 0f), new Vector3(.22f, .45f, hd * 2f - .22f), footing);
            s.Block(new Vector3(0f, .45f + (wall - .45f) * .5f, -hd), new Vector3(hw * 2f, wall - .45f, .03f), glassC);
            s.Block(new Vector3(0f, .45f + (wall - .45f) * .5f, hd), new Vector3(hw * 2f, wall - .45f, .03f), glassC);
            foreach (float x in new[]{ -hw, hw })
            {
                s.Block(new Vector3(x, .45f + (wall - .45f) * .5f, 0f), new Vector3(.03f, wall - .45f, hd * 2f), glassC);
                Vector3 l = new Vector3(x, wall, -hd), r = new Vector3(x, wall, hd), p = new Vector3(x, ridge, 0f);
                s.Facet(l, p, r, glassC); s.Facet(l, r, p, glassC);
            }
            float slope = Mathf.Atan2(ridge - wall, hd) * Mathf.Rad2Deg, len = Mathf.Sqrt(hd * hd + (ridge - wall) * (ridge - wall));
            foreach (float side in new[]{ -1f, 1f })
                s.Block(new Vector3(0f, (wall + ridge) * .5f, side * hd * .5f), new Vector3(hw * 2f + .1f, .03f, len), Quaternion.Euler(side * slope, 0f, 0f), glassC);
            for (float x = -hw; x <= hw + .01f; x += hw / 3f)
                foreach (float side in new[]{ -1f, 1f })
                {
                    Timber(s, new Vector3(x, .45f, side * hd), new Vector3(x, wall, side * hd), .06f, frame);
                    Timber(s, new Vector3(x, wall, side * hd), new Vector3(x, ridge, 0f), .06f, frame);
                }
            foreach (float side in new[]{ -1f, 1f }) foreach (float y in new[]{ .45f, 1.3f, wall })
                Timber(s, new Vector3(-hw, y, side * hd), new Vector3(hw, y, side * hd), .06f, frame);
            Timber(s, new Vector3(-hw - .05f, ridge, 0f), new Vector3(hw + .05f, ridge, 0f), .09f, frame);
            foreach (float x in new[]{ -hw, hw }) foreach (float z in new[]{ -hd * .5f, hd * .5f }) Timber(s, new Vector3(x, .45f, z), new Vector3(x, wall + (ridge - wall) * .5f, z), .06f, frame);
            s.Block(new Vector3(0f, 1.05f, -hd - .03f), new Vector3(.9f, 1.9f, .05f), Mix(frame, glassC, .5f));
            for (int k = 0; k < 14; k++)
            {
                Vector3 at = new Vector3(Range(rng, -hw + .4f, hw - .4f), .95f, (k % 2 == 0 ? -1f : 1f) * Range(rng, .7f, 1.1f));
                s.Blob(at, new Vector3(.22f, .3f, .22f), 7, 5, rng, d => (d.y > .2f ? ArtPalette.GrassLight : ArtPalette.GrassDeep).Gloss(.05f), .2f);
                if (k % 3 == 0) s.Blob(at + Vector3.up * .25f, Vector3.one * .07f, 6, 4, rng, d => ArtPalette.CanvasStripe.Gloss(.1f), .1f);
            }
            foreach (float z in new[]{ -1f, 1f }) s.Block(new Vector3(0f, .7f, z * .9f), new Vector3(hw * 2f - .5f, .06f, .55f), ArtPalette.Oak.Gloss(.08f));
            return s.Build("Vale greenhouse");
        }
        // The mill wheel: two rims on spokes round an iron hub, paddles between them; in its own space, turning about x.
        static Mesh ValeWheelMesh()
        {
            var s = Crafted(9741);
            Color wood = ArtPalette.OakDark.Gloss(.07f), paddle = ArtPalette.Oak.Gloss(.07f);
            foreach (float x in new[]{ -.35f, .35f })
            {
                s.At(Matrix4x4.TRS(new Vector3(x, 0f, 0f), Quaternion.Euler(0f, 0f, 90f), Vector3.one));
                s.Lathe(new[]{ V(1.32f, -.05f), V(1.45f, -.05f), V(1.45f, .05f), V(1.32f, .05f) }, 16, (t, a) => wood);
                s.At(Matrix4x4.identity);
                for (int k = 0; k < 8; k++) { float a = k * Mathf.PI / 4f; Timber(s, new Vector3(x, 0f, 0f), new Vector3(x, Mathf.Sin(a) * 1.35f, Mathf.Cos(a) * 1.35f), .07f, wood); }
            }
            s.At(Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0f, 0f, 90f), Vector3.one));
            s.Lathe(new[]{ V(0f, -.55f), V(.16f, -.55f), V(.16f, .55f), V(0f, .55f) }, 10, (t, a) => ArtPalette.IronDark.Gloss(.4f));
            s.At(Matrix4x4.identity);
            for (int k = 0; k < 12; k++)
            {
                float a = k * Mathf.PI / 6f;
                s.Block(new Vector3(0f, Mathf.Sin(a) * 1.4f, Mathf.Cos(a) * 1.4f), new Vector3(.74f, .34f, .07f), Quaternion.Euler(-a * Mathf.Rad2Deg, 0f, 0f), paddle);
            }
            return s.Build("Vale mill wheel");
        }

        // ---- Trees (every one an ordinary village tree: felled with the axe, a stump that grows again, thinning out over the
        // wanderer, swaying; drawn from the Stylized Nature MegaKit, VillageBuilder.ValeTrees.cs), an orchard of apple trees
        // on the far bank, bushes (the kit's too) and flowers in drifts against the houses, walls and fences, grass along
        // them, and rocks to break for stone.
        static string BuildValeNature(Transform root, List<Bounds> keep)
        {
            Transform group = Node("Green", Vector3.zero, root);
            Transform trees = Node("Trees", Vector3.zero, group);
            var rng = new System.Random(9801);
            bool Clear(Vector2 p, float r) => !ValeUnderHouse(p.x, p.y, r) && ValeLaneDistance(p.x, p.y) > r && ValeFieldDistance(p.x, p.y) > r
                && FromLine(p, ValeRiverLine, out float along) > ValeRiverWall(along) + r && Vector2.Distance(p, ValePoolAt) > ValePoolRadius + r && !ValeOnSteps(p, r)
                && !ValeNearBridge(p, r + .4f) && !ValeKeptWay(p, r) && keep.TrueForAll(b => !b.Contains(new Vector3(p.x, 1f, p.y)));
            var placed = new List<Vector2>();
            int count = 0;
            void PlantTree(Vector2 p, float scale, TreeKind? kind = null, string tone = null)
            {
                if (!Clear(p, 1.2f) || placed.Exists(q => Vector2.Distance(q, p) < 3.2f)) return;
                placed.Add(p);
                // From the Stylized Nature MegaKit (VillageBuilder.ValeTrees.cs): firs where the village's trees would be
                // firs, broadleaves for the rest.
                Vector3 at = Flat3(p, ValeHeight(p.x, p.y));
                bool fir = (kind ?? KindOfTree(at)) == TreeKind.Pine;
                KitTree(at, scale, trees, fir, rng.Next(5), tone ?? KitTone(fir ? KitNeedleTones : KitLeafTones, rng));
                count++;
            }
            // The oak on the green (VillageBuilder.ValeQuarter.cs), then the trees round the quarter.
            PlantTree(ValeGreenAt, 1.45f, TreeKind.Broadleaf, "fresh");
            foreach (var (u, v) in ValeQuarterTrees)
                for (int k = 0; k < 3; k++)
                    PlantTree(VW(u + Range(rng, -2.5f, 2.5f), v + Range(rng, -2.5f, 2.5f)), Range(rng, .95f, 1.3f));
            // Round the village's edge in clusters, as the picture frames it, and a few nearer in.
            foreach (var (u, v) in new[]{ (-30f, 20f), (-27f, 24f), (-33f, 15f), (-12f, 22f), (-6f, 24f), (2f, 25f), (14f, 26f), (24f, 20f), (27f, 12f), (25f, 3f), (28f, -6f),
                (24f, -16f), (20f, -22f), (6f, -26f), (-4f, -24f), (-31f, 2f), (-33f, -6f), (-12f, -27f), (-27f, -20f), (17f, 8.6f), (-9.5f, 18f), (3.5f, 17f) })
                for (int k = 0; k < 3; k++)
                    PlantTree(VW(u + Range(rng, -2.5f, 2.5f), v + Range(rng, -2.5f, 2.5f)), Range(rng, .95f, 1.25f));
            // The orchard: apple trees in loose rows on the far bank.
            var orchard = new List<Transform>();
            foreach (var (u, v) in new[]{ (-29.5f, -3.5f), (-31f, -9f), (-28.5f, -14.5f), (-24.5f, -19f), (-31.5f, -15.5f), (-26f, -24f) })
            {
                Vector2 p = VW(u, v);
                int before = count;
                PlantTree(p, Range(rng, .8f, .92f), TreeKind.Broadleaf, rng.NextDouble() < .5 ? "fresh" : "deep");
                if (count > before) orchard.Add(trees.GetChild(trees.childCount - 1));
            }
            foreach (Transform crown in orchard)
            {
                if (crown.name != "Tree crown") continue;
                var a = new Sculpt(); var arng = new System.Random(crown.GetInstanceID());
                Renderer leaves = crown.GetComponentInChildren<Renderer>();
                Bounds b = leaves ? leaves.bounds : new Bounds(crown.position + Vector3.up * 3f, Vector3.one * 3f);
                for (int k = 0; k < 18; k++)
                {
                    Vector3 dir = new Vector3(Range(arng, -1f, 1f), Range(arng, -.3f, 1f), Range(arng, -1f, 1f)).normalized;
                    Vector3 at = b.center - crown.position + Vector3.Scale(dir, b.extents * .92f);
                    a.Blob(at, Vector3.one * Range(arng, .09f, .12f), 7, 5, arng, d => (d.y > .4f ? Hex("E85A3C") : Hex("B8302A")).Gloss(.3f), .05f);
                }
                MeshObject("Apples", SaveMesh("Vale apples " + orchard.IndexOf(crown), a.Build("Vale apples")), Vector3.zero, Vector3.one, CraftMat, crown);
            }
            // A forest round the village's edge, so it sits in a clearing as in a storybook: trees on a loose grid along the inside
            // of the village core's border (the streamed woods fill the band outside it), a third of them firs.
            for (float x = ValeCore.xMin + 1.5f; x < ValeCore.xMax - 1f; x += 3.3f)
                for (float z = ValeCore.yMin + 1.5f; z < ValeCore.yMax - 1f; z += 3.3f)
                {
                    float edge = Mathf.Min(Mathf.Min(x - ValeCore.xMin, ValeCore.xMax - x), Mathf.Min(z - ValeCore.yMin, ValeCore.yMax - z));
                    // The ground the vale grew by (2026-10-02) is woods too, but for the green's quarter's clearing.
                    var here = new Vector2(x, z);
                    bool grown = !ValeOldCore.Contains(here) && !ValeQuarterClearing(here);
                    if (!grown && edge > 7f || rng.NextDouble() < (grown ? .35 : .2)) continue;
                    PlantTree(new Vector2(x + Range(rng, -1.2f, 1.2f), z + Range(rng, -1.2f, 1.2f)), Range(rng, .9f, 1.3f), rng.NextDouble() < .33 ? TreeKind.Pine : (TreeKind?)null);
                }
            // Every tree is a resource: its felled trunk, its leaves when it falls.
            Mesh felled = SaveMesh("Felled trunk", FelledTrunkMesh());
            ParticleSystem leafBurst = FellingLeaves();
            foreach (ChoppableTree tree in trees.GetComponentsInChildren<ChoppableTree>(true)) { DressFelledTrunk(tree, felled); tree.leafBurst = leafBurst; EditorUtility.SetDirty(tree); }
            // Bushes, flowers and grass in drifts: against the houses, along the walls and fences, at the square's edge.
            if (!palette.ContainsKey(FoliageMat) || !palette[FoliageMat]) palette[FoliageMat] = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/" + FoliageMat + ".mat");
            var green = new ValeProps(null, group);
            Mesh Asset(string name) => AssetDatabase.LoadAssetAtPath<Mesh>(Root + "/Meshes/" + name + ".asset");
            // The bushes from the Stylized Nature MegaKit too: leafy ones in the greens, now and then one in flower.
            Mesh leafyBush = KitBushMesh("Bush_Common", .6f, out _), floweringBush = KitBushMesh("Bush_Common_Flowers", .6f, out string[] floweringParts);
            foreach (var t in KitBushTones) kitLooks["Kit bush " + t.name] = new[]{ KitLeaves("Leaves_TwistedTree", "bush leaves", KitBushTones, t.name) };
            kitLooks["Kit bush in flower"] = System.Array.ConvertAll(floweringParts, n => n.Contains("Flower") ? KitFlowers() : KitLeaves("Leaves_NormalTree", "leaves", KitLeafTones, "fresh"));
            int drifts = 0;
            void Drift(Vector2 c, float reach, int bushes, int flowers, int grass)
            {
                for (int k = 0; k < bushes + flowers + grass; k++)
                {
                    Vector2 p = c + new Vector2(Range(rng, -reach, reach), Range(rng, -reach, reach));
                    bool bush = k < bushes, flower = !bush && k < bushes + flowers;
                    if (!Clear(p, bush ? .55f : .15f)) continue;
                    if (bush)
                    {
                        bool blooming = rng.NextDouble() < .3;
                        string tone = blooming ? "in flower" : KitTone(KitBushTones, rng);
                        green.Put("Bushes " + tone, "Kit bush " + tone, blooming ? floweringBush : leafyBush, p, Range(rng, 0f, 360f), true);
                        continue;
                    }
                    // The nature kit's flowers and grass (VillageBuilder.ValeTrees.cs), in their painted textures.
                    var (plant, size) = flower ? KitFlowerKinds[rng.Next(KitFlowerKinds.Length)] : KitGrassKinds[rng.Next(KitGrassKinds.Length)];
                    string look = KitPlantLook(plant, size, out Mesh m);
                    green.Put((flower ? "Flowers " : "Grass ") + plant, look, m, p, Range(rng, 0f, 360f), false);
                }
                drifts++;
            }
            foreach (ValeHouse h in ValeHouses)
            {
                Vector2 half = h.Half;
                foreach (Vector2 corner in new[]{ new Vector2(-half.x - .9f, -half.y - .9f), new Vector2(half.x + .9f, -half.y - .9f), new Vector2(half.x + .9f, half.y + .9f), new Vector2(-half.x - .9f, half.y + .9f) })
                    Drift(h.At + corner, 1.1f, 2, 4, 2);
            }
            foreach (ValeLevel level in ValeLevels)
                for (int i = 0; i < level.edge.Length; i++)
                {
                    Vector2 a = level.edge[i], b = level.edge[(i + 1) % level.edge.Length];
                    for (float t = .15f; t < 1f; t += 3.5f / Mathf.Max(Vector2.Distance(a, b), 3.5f))
                    {
                        Vector2 p = Vector2.Lerp(a, b, t), dir = (b - a).normalized, outward = new Vector2(dir.y, -dir.x);
                        if (InPolygon(p + outward * .5f, level.edge)) outward = -outward;
                        if (IntoValeGround(p.x, p.y) < 6f) continue;
                        Drift(p + outward * 1.1f, .8f, 1, 3, 2);
                    }
                }
            foreach (Rect r in new[]{ ValeGardenSE, ValeBedsSW, ValeFieldsNE })
                for (float t = 0f; t < 1f; t += .25f)
                {
                    Drift(new Vector2(Mathf.Lerp(r.xMin, r.xMax, t), r.yMin - .9f), .6f, 0, 3, 2);
                    Drift(new Vector2(r.xMax + .9f, Mathf.Lerp(r.yMin, r.yMax, t)), .6f, 1, 2, 1);
                }
            for (int k = 0; k < 10; k++) { float a = k * 36f * Mathf.Deg2Rad + .3f; Drift(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (ValePlazaRadius + 1.2f), .5f, k % 3 == 0 ? 1 : 0, 3, 1); }
            for (int k = 0; k < 40; k++) Drift(VW(Range(rng, -32f, 28f), Range(rng, -28f, 26f)), 1.4f, 1, 4, 3);
            // Flowers down both sides of every lane, every few steps.
            foreach (var (line, half) in ValeLanes)
                for (int i = 0; i + 1 < line.Count; i += 9)
                {
                    Vector2 dir = (line[i + 1] - line[i]).normalized, side = new Vector2(dir.y, -dir.x);
                    foreach (float sign in new[]{ -1f, 1f }) Drift(line[i] + side * sign * (half + .75f), .4f, 0, 3, 1);
                }
            green.Finish();
            keep.AddRange(green.footprints);
            // Rocks to break for stone: a few on the far bank, the upland and by the east woods.
            Transform rocks = Node("Rocks", Vector3.zero, group);
            ParticleSystem chips = ValeRockChips(rocks);
            int rockCount = 0;
            foreach (var (u, v) in new[]{ (-30f, -1f), (-22f, -21f), (-26f, 18f), (-31f, 9f), (22f, -9f), (21f, 14f), (-8f, -22f), (15f, -18f) })
            {
                Vector2 p = VW(u + Range(rng, -1f, 1f), v + Range(rng, -1f, 1f));
                if (!Clear(p, 1f)) continue;
                var node = Node("Meadow rock", Flat3(p, ValeHeight(p.x, p.y)), rocks);
                node.rotation = Quaternion.Euler(0f, Range(rng, 0f, 360f), 0f);
                // The nature kit's rock (VillageBuilder.ValeStone.cs), about the old one's size.
                Mesh rock = KitModelMesh(StylizedModels, "Rock_Medium_" + (rockCount % 3 + 1), 1f, true, out _);
                var look = new GameObject("Rock", typeof(MeshFilter), typeof(MeshRenderer));
                look.transform.SetParent(node, false); look.transform.localPosition = Vector3.down * .12f;
                look.transform.localScale = Vector3.one * (1.35f / Mathf.Max(rock.bounds.size.x, rock.bounds.size.z));
                look.GetComponent<MeshFilter>().sharedMesh = rock;
                look.GetComponent<MeshRenderer>().sharedMaterial = KitMaterialAt("Kit rock", StylizedTextures + "Rocks_Diffuse.png", null, Color.white, 0f, false, .06f);
                var solid = node.gameObject.AddComponent<SphereCollider>(); solid.center = new Vector3(0f, .35f, 0f); solid.radius = .68f;
                var resource = node.gameObject.AddComponent<BreakableRock>(); resource.chips = chips;
                SetWorldId(resource, "rock", node.position);
                rockCount++;
            }
            ValeSunbeams(group);
            return "Green: " + count + " trees (" + orchard.Count + " apple trees in the orchard), " + drifts + " drifts of bushes, flowers and grass, " + rockCount + " rocks to break, sunbeams";
        }
        // Shafts of the afternoon sun slanting down through the trees at the village's edge (the Sunbeam shader; VillageDaylight
        // fades them with the sun), along the vale's 15:00 light.
        static void ValeSunbeams(Transform root)
        {
            Vector3 light = Quaternion.Euler(40f, ValeSunBearing, 0f) * Vector3.forward;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var width = new List<Vector2>(); var c = new List<Color>(); var t = new List<int>();
            var feet = new[]{ new Vector4(-27f, 12f, 2.4f, .7f), new Vector4(-16f, 21f, 2.8f, .6f), new Vector4(-4f, 23f, 2.2f, .55f), new Vector4(9f, 22f, 2.6f, .6f),
                new Vector4(20f, 16f, 2f, .5f), new Vector4(-30f, -4f, 2.6f, .65f), new Vector4(-24f, -16f, 2.2f, .55f), new Vector4(12f, -14f, 1.8f, .45f), new Vector4(-6f, 9f, 1.6f, .35f) };
            foreach (Vector4 foot in feet)
            {
                Vector2 at = VW(foot.x, foot.y);
                Vector3 bottom = Flat3(at, ValeHeight(at.x, at.y)), top = bottom - light * 30f;
                Color tint = Color.Lerp(Hex("FFD08A"), Hex("FFE9C0"), foot.w); tint.a = foot.w;
                int i = v.Count;
                foreach (var (p, along) in new[]{ (top, 0f), (bottom, 1f) })
                    foreach (float side in new[]{ -1f, 1f })
                    { v.Add(p); n.Add(light); uv.Add(new Vector2(side, along)); width.Add(new Vector2(foot.z * .55f, foot.z)); c.Add(tint); }
                t.AddRange(new[]{ i, i + 2, i + 1, i + 1, i + 2, i + 3 });
            }
            var mesh = new Mesh { name = "Vale sunbeams" };
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetUVs(1, width); mesh.SetColors(c); mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds(); var bounds = mesh.bounds; bounds.Expand(8f); mesh.bounds = bounds;
            palette["Sunbeam"] = ShaderMaterial("Sunbeam", "CozyQuest/Sunbeam");
            var beams = MeshObject("Sunbeams", SaveMesh("Vale sunbeams", mesh), Vector3.zero, Vector3.one, "Sunbeam", root);
            var r = beams.GetComponent<MeshRenderer>(); r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
        }
        // Grey chips for every blow of the pickaxe, as the meadow rocks had.
        static ParticleSystem ValeRockChips(Transform under)
        {
            var go = new GameObject("Rock chips"); go.transform.SetParent(under, false);
            var chips = go.AddComponent<ParticleSystem>();
            chips.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = chips.main;
            main.loop = false; main.playOnAwake = false; main.maxParticles = 160; main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.5f, .9f); main.startSpeed = 0f; main.gravityModifier = 1.4f;
            main.startRotation3D = true; main.startRotationX = main.startRotationY = main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            var emission = chips.emission; emission.rateOverTime = 0f;
            var shape = chips.shape; shape.enabled = false;
            var look = go.GetComponent<ParticleSystemRenderer>();
            look.renderMode = ParticleSystemRenderMode.Mesh; look.alignment = ParticleSystemRenderSpace.World;
            look.mesh = SaveMesh("Rock chip", StoneChipMesh()); look.sharedMaterial = palette[CraftMat]; look.shadowCastingMode = ShadowCastingMode.Off;
            return chips;
        }

        // ---- What plays, on the new map.
        static string RebindValePlay(Transform root, VillagePlayer player, MeadowFarming field, List<Bounds> keep)
        {
            var notes = new List<string>();
            // The ground under it all: the meadow's box, the world's size, drawn by the vale's own ground.
            Transform meadow = field && field.meadow ? field.meadow.transform : parent.Find("Landscape/Village meadow");
            if (meadow)
            {
                meadow.localPosition = new Vector3(ValeGround.center.x, -.45f, ValeGround.center.y); meadow.localRotation = Quaternion.identity;
                meadow.localScale = new Vector3(ValeGround.width, .9f, ValeGround.height);
                var box = meadow.GetComponent<BoxCollider>(); if (box) { box.center = Vector3.zero; box.size = Vector3.one; box.enabled = true; }
                var look = meadow.GetComponent<MeshRenderer>(); if (look) look.enabled = false;
                var ground = meadow.GetComponent<EnvironmentGround>() ?? meadow.gameObject.AddComponent<EnvironmentGround>();
                ground.ownsGround = true; ground.extent = new Bounds(Flat3(ValeGround.center), new Vector3(ValeGround.width, 0f, ValeGround.height)); EditorUtility.SetDirty(ground);
                // The village is left as built; the band round it inside the world's edge grows wild woods.
                var area = meadow.GetComponent<EnvironmentArea>() ?? meadow.gameObject.AddComponent<EnvironmentArea>();
                area.kind = EnvironmentAreaKind.Handmade; area.label = "vale village";
                area.boxes = new[]{ new Bounds(Flat3(ValeCore.center), new Vector3(ValeCore.width, 10f, ValeCore.height)) };
                EditorUtility.SetDirty(area);
                notes.Add("ground " + ValeGround.width + " x " + ValeGround.height + " m");
            }
            var env = Object.FindAnyObjectByType<EnvironmentSystem>();
            if (env)
            {
                env.streamedGround = false; env.streamedArea = ValeGround; env.chunkSize = 32;
                env.Scan(); EnvironmentPreview.Clear(env); EditorUtility.SetDirty(env);
                notes.Add("world " + env.worldBounds + ", " + (env.chunkMax.x - env.chunkMin.x + 1) + " x " + (env.chunkMax.y - env.chunkMin.y + 1) + " chunks of 32 m, woods in the band round the village");
            }
            // The farm: its well, and where it may not dig; the hammer, where it may not build.
            if (field)
            {
                field.well = parent.Find("Village details/Village well");
                field.protectedGround = keep.ToArray();
                var plots = new List<FarmPlot>(); foreach (FarmPlot plot in field.plots) if (plot) plots.Add(plot);
                field.plots = plots.ToArray();
                EditorUtility.SetDirty(field);
            }
            var world = Object.FindAnyObjectByType<BuildWorld>();
            if (world) { world.keepClear = keep.ToArray(); EditorUtility.SetDirty(world); }
            // Footsteps: stone on the square and lanes, masonry on the steps and the stone bridge, wood on the footbridge and
            // the home's floor.
            var surfaces = Object.FindAnyObjectByType<VillageGround>();
            if (surfaces)
            {
                var patches = new List<VillageGround.Patch>();
                void Add(Surface surface, Vector3 centre, Vector2 half, float yaw = 0f) => patches.Add(new VillageGround.Patch { surface = surface, centre = centre, half = half, yaw = yaw });
                Add(Surface.Stone, new Vector3(0f, .05f, 0f), new Vector2(ValePlazaRadius * .9f, ValePlazaRadius * .9f));
                foreach (var (line, half) in ValeLanes)
                    for (int i = 0; i + 3 < line.Count; i += 3)
                    {
                        Vector2 a = line[i], b = line[i + 3], dir = b - a;
                        Add(Surface.Stone, Flat3((a + b) * .5f, .05f), new Vector2(half, dir.magnitude * .5f + .1f), Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg);
                    }
                for (int i = 0; i < ValeStepList.Count; i++)
                {
                    ValeStep(i, out Vector3 foot, out Vector3 top, out Vector3 down, out float width, out _);
                    Add(Surface.Masonry, (foot + top) * .5f, new Vector2(width * .5f, Vector3.Distance(foot, top) * .5f), Mathf.Atan2(down.x, down.z) * Mathf.Rad2Deg);
                }
                for (int i = 0; i < ValeBridges.Length; i++)
                {
                    ValeBridge(i, out Vector3 c, out Vector3 across, out float length, out _);
                    Add(ValeBridges[i].stone ? Surface.Masonry : Surface.Wood, c + Vector3.up * ValeBridges[i].crown, new Vector2(ValeBridges[i].width * .5f, length * .5f), Mathf.Atan2(across.x, across.z) * Mathf.Rad2Deg);
                }
                ValeHouse home = ValeHouses[0];
                Add(Surface.Wood, ValeHouseBase(home) + Vector3.up * .05f, new Vector2(home.w * .5f - .2f, home.d * .5f - .2f));
                surfaces.patches = patches.ToArray(); EditorUtility.SetDirty(surfaces);
            }
            // The wanderer starts on the square, by the well; the camera looks over the village from high up.
            if (player) { player.transform.position = VP(-2.2f, -2.6f, .05f); player.transform.rotation = Quaternion.identity; EditorUtility.SetDirty(player.transform); }
            var follow = Object.FindAnyObjectByType<VillageCamera>();
            if (follow)
            {
                follow.offset = Quaternion.Euler(ValePitch, ValeYaw, 0f) * Vector3.back * 45f;
                follow.zoom = ValeZoom; follow.ZoomTo(ValeZoom); follow.Snap(); EditorUtility.SetDirty(follow);
                notes.Add("camera isometric: " + ValePitch + "° down, looking " + (360f + ValeYaw) + "°, " + ValeZoom + " m half-height");
            }
            // The villagers: one at the stall, one strolling the lanes to the far bank and back, one on a bench by the well.
            foreach (VillageNpc npc in Object.FindObjectsByType<VillageNpc>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                foreach (Renderer r in npc.GetComponentsInChildren<Renderer>(true)) r.enabled = true;
                if (npc.name.Contains("Baker")) { npc.mode = VillageNpc.Mode.Stand; npc.transform.SetPositionAndRotation(Flat3(VW(6.6f, -3.1f)), Quaternion.Euler(0f, 180f, 0f)); }
                else if (npc.name.Contains("Woodcutter"))
                {
                    npc.mode = VillageNpc.Mode.Stroll;
                    // Along the lanes and straight over each bridge, end to end (cutting a corner took him over the
                    // river's rails, up in the air).
                    ValeBridgeEnds(0, out Vector2 s0, out Vector2 s1); if (Vector2.Distance(s0, Vector2.zero) > Vector2.Distance(s1, Vector2.zero)) (s0, s1) = (s1, s0);
                    ValeBridgeEnds(1, out Vector2 f0, out Vector2 f1); if (Vector2.Distance(f0, Vector2.zero) > Vector2.Distance(f1, Vector2.zero)) (f0, f1) = (f1, f0);
                    Vector3 G(Vector2 p) => Flat3(p, ValeHeight(p.x, p.y));
                    Vector2 Out(Vector2 end, Vector2 other) => end + (end - other).normalized * .8f;
                    npc.route = new[]{ G(VW(-2f, -4.6f)), G(VW(-3.3f, -4.4f)), G(VW(-5.6f, -7.3f)), G(Out(s0, s1)), Flat3((s0 + s1) * .5f, ValeBridges[0].crown), G(Out(s1, s0)),
                        G(VW(-14f, -17.8f)), G(VW(-16.5f, -17.6f)), G(VW(-21.5f, -15f)), G(VW(-24.5f, -10.5f)), G(Out(f1, f0)), Flat3((f0 + f1) * .5f, ValeBridges[1].crown), G(Out(f0, f1)),
                        G(VW(-16f, -4.6f)), G(VW(-11.5f, -4.4f)), G(VW(-7.6f, -3.3f)), G(VW(-5.2f, -1.6f)) };
                    npc.transform.position = npc.route[0];
                }
                else
                {
                    npc.mode = VillageNpc.Mode.Sit;
                    float rad = ValeEdgeSpots(2, ValePlazaRadius - 1.1f, 65f, 1.4f)[0]; Vector2 at = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * (ValePlazaRadius - 1.1f);
                    npc.transform.SetPositionAndRotation(Flat3(at), Quaternion.Euler(0f, Mathf.Atan2(-at.x, -at.y) * Mathf.Rad2Deg, 0f));
                }
                EditorUtility.SetDirty(npc);
            }
            // The animals: the dog by the home, the cat on the square, the slime by the greenhouse, the wolf off in the woods,
            // the eagle circling over the upland.
            foreach (AmbientCreature c in Object.FindObjectsByType<AmbientCreature>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                foreach (Renderer r in c.GetComponentsInChildren<Renderer>(true)) r.enabled = true;
                Vector3 at = c.name.Contains("Dog") ? VP(2f, 7.5f) : c.name.Contains("Cat") ? VP(3f, 2.4f) : c.name.Contains("Slime") ? VP(-25f, -13f) : c.name.Contains("Wolf") ? VP(26f, 18f)
                    : VP(-22f, 18f, 9f);
                if (!c.flies) at.y = ValeHeight(at.x, at.z);
                c.transform.position = at; EditorUtility.SetDirty(c.transform);
            }
            // The explore quest's three places: the home, the garden, the mill.
            var hud = Object.FindAnyObjectByType<VillageHud>();
            if (hud && hud.landmarks != null)
            {
                ValeHouse home = ValeHouses[0], mill = ValeHouses[3];
                Vector3[] spots = { Flat3(home.At + new Vector2(home.doorX, -home.d * .5f - 2.5f)), Flat3(ValeGardenSE.center), Flat3(mill.Local(0f, -mill.d * .5f - 1.5f), ValeLevelAt(mill.At.x, mill.At.y)) };
                for (int i = 0; i < hud.landmarks.Length && i < spots.Length; i++) if (hud.landmarks[i]) { hud.landmarks[i].position = spots[i]; EditorUtility.SetDirty(hud.landmarks[i]); }
            }
            // The lamps that brighten after dark: every light in the village.
            var daylight = Object.FindAnyObjectByType<VillageDaylight>();
            if (daylight)
            {
                var lamps = new List<Light>();
                foreach (Light l in root.GetComponentsInChildren<Light>(true)) if (l.type == LightType.Point) lamps.Add(l);
                daylight.lamps = lamps.ToArray(); daylight.bearing = ValeSunBearing;
                daylight.sunbeams = null;
                foreach (Renderer beam in root.GetComponentsInChildren<Renderer>(true)) if (beam.name == "Sunbeams") daylight.sunbeams = beam;
                EditorUtility.SetDirty(daylight);
                // The sun as the editor shows it: the mid-afternoon pose from the same bearing.
                if (daylight.sun) { daylight.sun.transform.rotation = Quaternion.Euler(40f, ValeSunBearing, 0f); EditorUtility.SetDirty(daylight.sun.transform); }
                notes.Add(lamps.Count + " lamps");
            }
            Physics.SyncTransforms();
            return "Play: " + string.Join("; ", notes) + "; the farm's well and protected ground, the hammer's keep-clear, footsteps, spawn by the well, villagers, animals, the explore quest's places";
        }
    }
}
