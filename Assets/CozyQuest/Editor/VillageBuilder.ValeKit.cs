using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static CozyQuest.Editor.Sculpt;

namespace CozyQuest.Editor
{
    // ---- The vale's houses from Quaternius's Medieval Village MegaKit (CC0, Imported/Quaternius/MedievalVillageMegaKit):
    // step three of the storybook restyle (Manas, 2026-10-01: "do every step"). Each house is put together on the kit's 2 m
    // grid — walls with doors and windows, corner posts, a floor to every storey (the ceiling of the one below), a whole
    // round-tile roof the footprint's size with its gables, a chimney, shutters and vines — as one mesh with a submesh to
    // each of the kit's materials, drawn in painted textures (Shaders/StorybookKit.shader). The houses differ in their walls
    // (plaster, uneven brick, a timber grid), the tint of their roofs and plaster, their storeys and their vines.
    public static partial class VillageBuilder
    {
        const string MedievalModels = MegaKitImport.VillageFolder + "Models/";
        const string MedievalTextures = MegaKitImport.VillageFolder + "Textures/";
        const float KitStorey = 3.12f, KitCell = 2f;

        /// <summary>A kit piece: its meshes with the names of their materials, in the piece's own frame (y up, x along a wall,
        /// +z out of the house), however the import turned it.</summary>
        sealed class KitPiece { public List<(Mesh mesh, string[] materials, Matrix4x4 to)> parts = new List<(Mesh, string[], Matrix4x4)>(); public Bounds bounds; }
        static readonly Dictionary<string, KitPiece> kitPieces = new Dictionary<string, KitPiece>();
        static Matrix4x4? kitFix;

        static KitPiece RawKitPiece(string name, string folder = MedievalModels)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(folder + name + ".fbx");
            if (!go) throw new System.Exception("the kit piece " + name + " is missing (" + folder + ")");
            var piece = new KitPiece();
            bool first = true;
            foreach (MeshFilter f in go.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!f.sharedMesh) continue;
                var r = f.GetComponent<MeshRenderer>();
                string[] names = new string[f.sharedMesh.subMeshCount];
                for (int s = 0; s < names.Length; s++) names[s] = r && s < r.sharedMaterials.Length && r.sharedMaterials[s] ? r.sharedMaterials[s].name : "MI_WoodTrim";
                // The import's own turn and scale (its root holds the FBX's ×100 and its z-up turn) are kept; only the
                // root's position is taken off.
                Matrix4x4 to = Matrix4x4.Translate(-go.transform.position) * f.transform.localToWorldMatrix;
                piece.parts.Add((f.sharedMesh, names, to));
                Bounds b = f.sharedMesh.bounds;
                foreach (float x in new[]{ -1f, 1f }) foreach (float y in new[]{ -1f, 1f }) foreach (float z in new[]{ -1f, 1f })
                {
                    Vector3 p = to.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3(x, y, z)));
                    if (first) { piece.bounds = new Bounds(p, Vector3.zero); first = false; } else piece.bounds.Encapsulate(p);
                }
            }
            return piece;
        }
        /// <summary>How the import holds the kit, worked out once from a plain wall (2 m along, 3.12 m up, its outside the
        /// side its shutters stand on) and turned into the frame the builder works in.</summary>
        static Matrix4x4 KitFix
        {
            get
            {
                if (kitFix.HasValue) return kitFix.Value;
                KitPiece wall = RawKitPiece("Wall_Plaster_Straight"), shutters = RawKitPiece("WindowShutters_Wide_Round_Open");
                Matrix4x4 fix = Matrix4x4.identity;
                Vector3 size = wall.bounds.size;
                if (size.z > size.y * 1.5f) fix = Matrix4x4.Rotate(Quaternion.Euler(-90f, 0f, 0f));          // came in z-up
                Bounds up = Transformed(wall.bounds, fix);
                if (up.center.y < 0f) fix = Matrix4x4.Rotate(Quaternion.Euler(180f, 0f, 0f)) * fix;          // upside down
                if (Transformed(shutters.bounds, fix).center.z < 0f) fix = Matrix4x4.Rotate(Quaternion.Euler(0f, 180f, 0f)) * fix;   // outside to +z
                kitFix = fix;
                return fix;
            }
        }
        static Bounds Transformed(Bounds b, Matrix4x4 m)
        {
            var o = new Bounds(m.MultiplyPoint3x4(b.center), Vector3.zero);
            foreach (float x in new[]{ -1f, 1f }) foreach (float y in new[]{ -1f, 1f }) foreach (float z in new[]{ -1f, 1f })
                o.Encapsulate(m.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3(x, y, z))));
            return o;
        }
        static KitPiece MedievalPart(string name)
        {
            if (kitPieces.TryGetValue(name, out KitPiece piece)) return piece;
            piece = RawKitPiece(name);
            Matrix4x4 fix = KitFix;
            for (int i = 0; i < piece.parts.Count; i++) piece.parts[i] = (piece.parts[i].mesh, piece.parts[i].materials, fix * piece.parts[i].to);
            piece.bounds = Transformed(piece.bounds, fix);
            kitPieces[name] = piece;
            return piece;
        }

        /// <summary>Pieces put together into one mesh, a submesh to each kit material.</summary>
        sealed class KitBuilder
        {
            readonly List<Vector3> points = new List<Vector3>(), normals = new List<Vector3>();
            readonly List<Vector4> tangents = new List<Vector4>(); readonly List<Vector2> uvs = new List<Vector2>();
            readonly Dictionary<string, List<int>> triangles = new Dictionary<string, List<int>>();
            readonly List<Color32> tags = new List<Color32>();
            public int pieces;
            public void Add(string name, Vector3 at, float yaw, float scale = 1f) => Add(name, Matrix4x4.TRS(at, Quaternion.Euler(0f, yaw, 0f), Vector3.one * scale));
            public void Add(string name, Matrix4x4 place)
            {
                KitPiece piece = MedievalPart(name);
                // Two numbers of the piece's own (from where it stands) for its lamplight's hours (Shaders/WindowGlow.shader).
                Vector3 o = place.GetColumn(3);
                uint hash = unchecked((uint)Mathf.RoundToInt(o.x * 4f) * 73856093u ^ (uint)Mathf.RoundToInt(o.y * 4f) * 19349663u ^ (uint)Mathf.RoundToInt(o.z * 4f) * 83492791u);
                hash = unchecked((hash ^ (hash >> 13)) * 0x5bd1e995u); hash ^= hash >> 15;
                var tag = new Color32((byte)(hash & 255), (byte)((hash >> 8) & 255), (byte)((hash >> 16) & 255), 255);
                foreach (var (mesh, materials, to) in piece.parts)
                {
                    Matrix4x4 m = place * to;
                    Vector3[] v = mesh.vertices, n = mesh.normals; Vector4[] t = mesh.tangents; Vector2[] uv = mesh.uv;
                    int start = points.Count;
                    for (int i = 0; i < v.Length; i++)
                    {
                        points.Add(m.MultiplyPoint3x4(v[i]));
                        normals.Add(i < n.Length ? m.MultiplyVector(n[i]).normalized : Vector3.up);
                        if (i < t.Length) { Vector3 d = m.MultiplyVector(new Vector3(t[i].x, t[i].y, t[i].z)).normalized; tangents.Add(new Vector4(d.x, d.y, d.z, t[i].w)); }
                        else tangents.Add(new Vector4(1f, 0f, 0f, 1f));
                        uvs.Add(i < uv.Length ? uv[i] : Vector2.zero);
                        tags.Add(tag);
                    }
                    bool mirrored = m.determinant < 0f;
                    for (int s = 0; s < mesh.subMeshCount; s++)
                    {
                        string key = s < materials.Length ? materials[s] : materials[materials.Length - 1];
                        if (!triangles.TryGetValue(key, out List<int> list)) triangles[key] = list = new List<int>();
                        int[] tri = mesh.GetTriangles(s);
                        for (int i = 0; i + 2 < tri.Length; i += 3)
                        {
                            list.Add(start + tri[i]);
                            list.Add(start + (mirrored ? tri[i + 2] : tri[i + 1]));
                            list.Add(start + (mirrored ? tri[i + 1] : tri[i + 2]));
                        }
                    }
                }
                pieces++;
            }
            public Mesh Build(string name, out string[] materials)
            {
                var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
                mesh.SetVertices(points); mesh.SetNormals(normals); mesh.SetTangents(tangents); mesh.SetUVs(0, uvs);
                materials = new string[triangles.Count];
                mesh.subMeshCount = triangles.Count;
                int k = 0;
                foreach (var pair in triangles) { materials[k] = pair.Key; mesh.SetTriangles(pair.Value, k); k++; }
                mesh.RecalculateBounds();
                return mesh;
            }
            /// <summary>The glass a hair in front of itself, each window tagged with its hours, for the Window glow material;
            /// none where there is no glass.</summary>
            public Mesh Glow(string name)
            {
                List<int> glass = null;
                foreach (var pair in triangles) if (pair.Key.Contains("Glass")) glass = pair.Value;
                if (glass == null || glass.Count == 0) return null;
                var p = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color32>(); var t = new List<int>();
                foreach (int i in glass) { t.Add(p.Count); p.Add(points[i] + normals[i] * .004f); n.Add(normals[i]); c.Add(tags[i]); }
                var mesh = new Mesh { name = name, indexFormat = p.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(p); mesh.SetNormals(n); mesh.SetColors(c); mesh.SetTriangles(t, 0);
                mesh.RecalculateBounds();
                return mesh;
            }
        }

        // ---- The kit's materials, in the Storybook kit shader, tinted per house where a house asks.
        static Material KitMaterial(string name, string texture, string normal, Color tint, float cutoff = 0f, bool twoSided = false, float gloss = .12f) =>
            KitMaterialAt(name, MedievalTextures + texture + ".png", normal != null ? MedievalTextures + "Normals/" + normal + ".png" : null, tint, cutoff, twoSided, gloss);
        static Material KitMaterialAt(string name, string texture, string normal, Color tint, float cutoff = 0f, bool twoSided = false, float gloss = .12f)
        {
            Material m = ShaderMaterial(name, "CozyQuest/Storybook kit");
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texture));
            m.SetTexture("_BumpMap", normal != null ? AssetDatabase.LoadAssetAtPath<Texture2D>(normal) : null);
            m.SetColor("_BaseColor", tint); m.SetFloat("_Cutoff", cutoff); m.SetFloat("_Cull", twoSided ? 0f : 2f); m.SetFloat("_Gloss", gloss);
            m.SetFloat("_SeeThrough", 1f);
            if (cutoff > 0f) m.EnableKeyword("_ALPHATEST_ON");
            EditorUtility.SetDirty(m);
            return m;
        }
        static readonly Dictionary<string, float> kitLuma = new Dictionary<string, float>();
        /// <summary>A kit texture's average brightness in linear light, read from its file.</summary>
        static float KitTextureLuma(string path)
        {
            if (kitLuma.TryGetValue(path, out float luma)) return luma;
            var image = new Texture2D(2, 2);
            image.LoadImage(System.IO.File.ReadAllBytes(path));
            Color32[] px = image.GetPixels32();
            double sum = 0; int count = 0;
            for (int i = 0; i < px.Length; i += 7)
            {
                sum += .2126 * Mathf.GammaToLinearSpace(px[i].r / 255f) + .7152 * Mathf.GammaToLinearSpace(px[i].g / 255f) + .0722 * Mathf.GammaToLinearSpace(px[i].b / 255f);
                count++;
            }
            Object.DestroyImmediate(image);
            return kitLuma[path] = (float)(sum / Mathf.Max(1, count));
        }
        /// <summary>The material for one of the kit's material names, for a house (its roof and plaster tints).</summary>
        static Material KitMaterialFor(string kitName, ValeHouse h)
        {
            string n = kitName.Replace(" (Instance)", "");
            // The kit's tiles are red clay; the other roofs are its tiles recoloured (their light and dark kept): blue-grey
            // slate, sage moss (the kit has no thatch), dark weathered wood.
            Color roof = h.roof == ValeRoof.Slate ? Hex("6F8296") : h.roof == ValeRoof.Thatch ? Hex("7F9466") : h.roof == ValeRoof.Shingle ? Hex("7A5A42") : Color.white;
            string roofName = h.roof == ValeRoof.Clay ? "Kit roof tiles" : "Kit roof tiles " + h.roof.ToString().ToLowerInvariant();
            Color plaster = Mix(h.plaster, Color.white, .55f);
            if (n.Contains("RoundTiles"))
            {
                Material tiles = KitMaterial(roofName, "T_RoundTiles_BaseColor", "T_RoundTiles_Normal", Color.white);
                tiles.SetColor("_Recolour", new Color(roof.r, roof.g, roof.b, h.roof == ValeRoof.Clay ? 0f : .92f));
                tiles.SetFloat("_RecolourLuma", KitTextureLuma(MedievalTextures + "T_RoundTiles_BaseColor.png"));
                return tiles;
            }
            if (n.Contains("Plaster")) return KitMaterial("Kit plaster " + h.id, "T_Plaster_BaseColor", "T_Plaster_Normal", plaster);
            if (n.Contains("UnevenBrick")) return KitMaterial("Kit uneven brick", "T_UnevenBrick_BaseColor", "T_UnevenBrick_Normal", Color.white);
            if (n.Contains("RedBrick")) return KitMaterial("Kit red brick", "T_RedBrick_BaseColor", "T_Brick_Normal", Color.white);
            if (n.Contains("Brick")) return KitMaterial("Kit brick", "T_Brick_BaseColor", "T_Brick_Normal", Color.white);
            if (n.Contains("RockTrim")) return KitMaterial("Kit stone", "T_RockTrim_BaseColor", "T_RockTrim_Normal", Color.white);
            if (n.Contains("Glass")) return KitMaterial("Kit glass", "T_WindowGradient", null, Hex("CFE6EE"), 0f, false, .7f);
            if (n.Contains("Vine")) return KitMaterial("Kit vine", "T_VineLeaf", null, Color.white, .45f, true, .05f);
            if (n.Contains("Metal")) return KitMaterial("Kit metal", "T_MetalOrnaments_BaseColor", null, Color.white, 0f, false, .3f);
            return KitMaterial("Kit wood", "T_WoodTrim_BaseColor", "T_WoodTrim_Normal", Color.white);
        }

        /// <summary>A kit house in its parts (Manas, 2026-10-01: "walking in, the roof should go; open the door with E"; then
        /// "some houses are two storeys outside, so why is there only one floor inside?"): what always stands (the ground
        /// floor, the walls away from the camera, the stairs), what goes while the wanderer is inside (HouseCutaway): the
        /// ground storey's walls facing the camera, the upper storey's walls (those facing the camera apart), its floor with
        /// the stairwell's rails, and the roof; and the door's leaf, in its own frame with the hinge at its origin.</summary>
        sealed class KitHouseParts
        {
            public readonly KitBuilder stays = new KitBuilder(), front = new KitBuilder(), upper = new KitBuilder(), upperFront = new KitBuilder(),
                upperFloor = new KitBuilder(), roof = new KitBuilder(), stairs = new KitBuilder(), leaf = new KitBuilder(), doorway = new KitBuilder();
            public Vector3 chimneyTop, hinge;
            public float doorYaw;
            public Bounds leafBounds;
            public bool doorInFront;
        }
        /// <summary>A two-storey house's stairs, in its frame: up along the back wall from west to east, to an edge of the
        /// 2 m floor grid (top) far enough east that there is a landing beyond it and room at the foot to step on; the
        /// stairwell is the two back-row floor cells before the top. NaN: a storey only, or no room.</summary>
        static float ValeStairTop(ValeHouse h)
        {
            if (h.storeys < 2) return float.NaN;
            int nx = Mathf.Max(2, Mathf.RoundToInt(h.w / KitCell));
            float hw = nx * KitCell * .5f;
            for (int i = nx; i >= 0; i--)
            {
                float b = -hw + i * KitCell;
                if (b <= hw - KitCell && b - StairRun - .8f >= -hw + .3f) return b;
            }
            return float.NaN;
        }
        /// <summary>The kit's interior stairs: how far they run (their foot to their top) and how far their foot reaches back
        /// past their origin; they climb one storey toward their -z.</summary>
        const float StairRun = 4.71f, StairFoot = .35f, StairWidth = 1.77f;
        /// <summary>The middle of the stairs across (z, in the house's frame): against the back wall's inside.</summary>
        static float ValeStairZ(ValeHouse h) => Mathf.Max(2, Mathf.RoundToInt(h.d / KitCell)) * KitCell * .5f - .34f - StairWidth * .5f;

        /// <summary>A house put together from the kit, in its own frame (front to -z, standing on its plinth's top at y = plinth
        /// over the middle of its footprint), split by what the wanderer sees from toCamera (in the house's frame, level).</summary>
        static KitHouseParts ValeKitHouse(ValeHouse h, Vector3 toCamera)
        {
            var house = new KitHouseParts(); var rng = new System.Random(h.seed);
            int nx = Mathf.Max(2, Mathf.RoundToInt(h.w / KitCell)), nz = Mathf.Max(2, Mathf.RoundToInt(h.d / KitCell));
            float W = nx * KitCell, D = nz * KitCell, hw = W * .5f, hd = D * .5f, y0 = h.plinth;
            bool brickGround = h.stoneGround || h.boards, timberUpper = h.storeys > 1;
            int doorCell = Mathf.Clamp(Mathf.RoundToInt((h.doorX + hw - 1f) / KitCell), 0, nx - 1);
            // Which part a piece belongs to: by its storey and which way it faces.
            KitBuilder Part(Vector3 outward, int storey) => Vector3.Dot(outward, toCamera) > .25f ? (storey > 0 ? house.upperFront : house.front) : storey > 0 ? house.upper : house.stays;
            Vector3 Out(float yaw) => Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            // The stairs and their well (a two-storey house): the back row's two cells before the stairs' top are open.
            float stairTop = ValeStairTop(h);
            bool Well(float x, int k) => !float.IsNaN(stairTop) && k == nz - 1 && x > stairTop - 2f * KitCell && x < stairTop;
            // Floors: one to every storey (the upper ones round the stairwell), and the ceiling of the top one.
            for (int st = 0; st <= h.storeys; st++)
                for (int i = 0; i < nx; i++)
                    for (int k = 0; k < nz; k++)
                    {
                        float x = -hw + 1f + i * KitCell;
                        if (st > 0 && st < h.storeys && Well(x, k)) continue;
                        (st == 0 ? house.stays : st == h.storeys ? house.roof : house.upperFloor).Add("Floor_WoodLight", new Vector3(x, y0 + st * KitStorey + (st == 0 ? .005f : 0f), -hd + 1f + k * KitCell), 0f);
                    }
            if (!float.IsNaN(stairTop))
            {
                // The kit's wooden stairs, a storey high, up along the back wall to the stairwell's east edge.
                Bounds sb = MedievalPart("Stair_Interior_Solid").bounds;
                float sy = KitStorey / Mathf.Max(sb.size.y, .1f);
                house.stairs.Add("Stair_Interior_Solid", Matrix4x4.TRS(new Vector3(stairTop - (StairRun - StairFoot), y0, ValeStairZ(h)), Quaternion.Euler(0f, -90f, 0f), new Vector3(1f, sy, 1f)));
                // Round the well upstairs: its edge trimmed, and rails along its open sides (the front and the west end).
                float yu = y0 + KitStorey, zb = hd - 1f;
                foreach (float x in new[]{ stairTop - 3f, stairTop - 1f })
                {
                    house.upperFloor.Add("HoleCover_Straight", new Vector3(x, yu, zb), 0f);
                    house.upperFloor.Add("Balcony_Simple_Straight", new Vector3(x, yu, zb - 2f), 0f);
                }
                house.upperFloor.Add("HoleCover_Straight", new Vector3(stairTop - 3f, yu, zb), 90f);
                house.upperFloor.Add("Balcony_Simple_Straight", new Vector3(stairTop - 5f, yu, zb), 90f);
            }
            // Walls, storey by storey: the front (-z), the back, the west (-x) and east sides, their outsides outward.
            for (int st = 0; st < h.storeys; st++)
            {
                float y = y0 + st * KitStorey;
                string body = st == 0 && brickGround ? "UnevenBrick" : "Plaster";
                void Wall(Vector3 at, float yaw, bool door, bool window)
                {
                    KitBuilder kit = Part(Out(yaw), st);
                    string name = door ? "Wall_" + body + "_Door_Round"
                        : window ? "Wall_" + body + (rng.NextDouble() < .5 ? "_Window_Wide_Round" : "_Window_Wide_Flat")
                        : body == "Plaster" && (st > 0 || timberUpper) && rng.NextDouble() < .6 ? "Wall_Plaster_WoodGrid" : "Wall_" + body + "_Straight";
                    if (body == "UnevenBrick" && name.EndsWith("_Window_Wide_Flat")) name = "Wall_UnevenBrick_Window_Wide_Flat";
                    kit.Add(name, at, yaw);
                    if (window)
                    {
                        bool round = name.Contains("Round");
                        kit.Add(round ? "Window_Wide_Round1" : "Window_Wide_Flat1", at, yaw);
                        if (rng.NextDouble() < .45) kit.Add(round ? "WindowShutters_Wide_Round_Open" : "WindowShutters_Wide_Flat_Open", at, yaw);
                    }
                    if (door)
                    {
                        // The leaf on its own, filling the middle of the opening, hung on its left edge (seen from inside) so it
                        // swings in; the kit's own leaf has its pivot at one edge, so it is moved to stand on its hinge.
                        Bounds b = MedievalPart("Door_1_Round").bounds;
                        house.leaf.Add("Door_1_Round", Matrix4x4.Translate(new Vector3(-b.min.x, 0f, -b.center.z)));
                        house.leafBounds = new Bounds(new Vector3(b.size.x * .5f, b.center.y, 0f), b.size);
                        house.hinge = at + Quaternion.Euler(0f, yaw, 0f) * new Vector3(-b.size.x * .5f, 0f, b.center.z);
                        house.doorYaw = yaw;
                        house.doorInFront = kit == house.front;
                        // Its frame on its own, standing in for the wall round it while that wall is gone (inside), so the way
                        // out is seen.
                        house.doorway.Add("DoorFrame_Round_WoodDark", at, yaw);
                    }
                }
                for (int i = 0; i < nx; i++)
                {
                    float x = -hw + 1f + i * KitCell;
                    Wall(new Vector3(x, y, -hd), 180f, st == 0 && i == doorCell, (i + st) % 2 == 1 || (st == 0 && Mathf.Abs(i - doorCell) == 1));
                    Wall(new Vector3(x, y, hd), 0f, false, (i + st) % 2 == 0);
                }
                for (int k = 0; k < nz; k++)
                {
                    float z = -hd + 1f + k * KitCell;
                    Wall(new Vector3(-hw, y, z), -90f, false, k % 2 == 1);
                    Wall(new Vector3(hw, y, z), 90f, false, k % 2 == 0);
                }
                foreach (var (cx, cz) in new[]{ (-hw, -hd), (hw, -hd), (hw, hd), (-hw, hd) })
                    Part(new Vector3(cx, 0f, cz).normalized, st).Add(brickGround && st == 0 ? "Corner_Exterior_Brick" : "Corner_ExteriorWide_Wood", new Vector3(cx, y, cz), Mathf.Atan2(cx, cz) * Mathf.Rad2Deg - 45f);
            }
            // The roof: a whole round-tile roof the footprint's size, its ridge along the front, and its gables.
            float top = y0 + h.storeys * KitStorey;
            int along = Mathf.RoundToInt(W), across = Mathf.RoundToInt(D);
            string roof = "Roof_RoundTiles_" + across + "x" + along;
            if (!AssetDatabase.LoadAssetAtPath<GameObject>(MedievalModels + roof + ".fbx")) roof = "Roof_RoundTiles_6x8";
            house.roof.Add(roof, new Vector3(0f, top, 0f), 90f);
            string gable = "Roof_Front_Brick" + across;
            if (!AssetDatabase.LoadAssetAtPath<GameObject>(MedievalModels + gable + ".fbx")) gable = "Roof_Front_Brick4";
            house.roof.Add(gable, new Vector3(-hw, top, 0f), -90f);
            house.roof.Add(gable, new Vector3(hw, top, 0f), 90f);
            // The chimney up through the back slope, and vines over a few walls (with the wall they hang on).
            Vector3 chimney = new Vector3(Mathf.Clamp(h.chimneyX, -hw + 1f, hw - 1f), top + D * .42f, hd * .45f);    // its top clear of the ridge
            house.roof.Add("Prop_Chimney", chimney, 0f);
            house.chimneyTop = chimney + Vector3.up * 3.1f;
            string[] vines = { "Prop_Vine1", "Prop_Vine2", "Prop_Vine4", "Prop_Vine5", "Prop_Vine6", "Prop_Vine9" };
            int vineCount = h.vines ? 3 + rng.Next(3) : 1;
            for (int v = 0; v < vineCount; v++)
            {
                bool front = rng.NextDouble() < .6;
                float x = -hw + 1f + rng.Next(nx) * KitCell, yv = y0 + KitStorey - .1f;
                if (front) Part(Out(180f), 0).Add(vines[rng.Next(vines.Length)], new Vector3(x, yv, -hd - .1f), 180f);
                else
                {
                    float yaw = rng.NextDouble() < .5 ? -90f : 90f;
                    Part(Out(yaw), 0).Add(vines[rng.Next(vines.Length)], new Vector3(yaw < 0f ? -hw - .1f : hw + .1f, yv, -hd + 1f + rng.Next(nz) * KitCell), yaw);
                }
            }
            return house;
        }
    }
}
