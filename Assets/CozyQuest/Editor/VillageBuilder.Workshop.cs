using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static CozyQuest.Editor.Sculpt;
using Object = UnityEngine.Object;

namespace CozyQuest.Editor
{
    // The workshop: an open-fronted timber shed on a fieldstone plinth, board-and-batten walls, a clay-shingle roof in the
    // cottage's own roof materials (so it fades like the cottage when somebody steps inside), a workbench and tools
    // within, and a work yard round it: sawbench, woodpile, chopping block, grindstone and leaning planks. The pieces are
    // the furniture catalogue's own models, so the workshop matches what the player crafts.
    public static partial class VillageBuilder
    {
        const float WorkshopFloor = .17f, WorkshopPlate = 2.38f, WorkshopRidge = 3.62f, WorkshopEave = .45f;
        static float WorkshopRoofY(float z) => WorkshopRidge - Mathf.Abs(z) * (WorkshopRidge - (WorkshopPlate - .12f)) / (WorkshopDepth * .5f + WorkshopEave);

        // A patch of worn earth in the workshop's space: bare in the middle, the meadow's own colour at its ragged rim.
        static void TroddenEarth(Sculpt s, Vector3 centre, Vector2 radius, int seed)
        {
            const int around = 20;
            float[] rings = { 0f, .55f, .85f, 1.12f };
            var ids = new int[rings.Length, around];
            for (int r = 0; r < rings.Length; r++)
                for (int i = 0; i < around; i++)
                {
                    float a = i * Mathf.PI * 2f / around, wobble = 1f + (Mathf.PerlinNoise(seed + Mathf.Cos(a) * 1.7f, seed * .3f + Mathf.Sin(a) * 1.7f) - .5f) * .45f;
                    var p = centre + new Vector3(Mathf.Cos(a) * radius.x, 0f, Mathf.Sin(a) * radius.y) * rings[r] * (r == 0 ? 0f : wobble);
                    Color meadow = MeadowTone(WorkshopAt.x + p.x, WorkshopAt.z + p.z);
                    Color earth = Mix(ArtPalette.EarthWorn, ArtPalette.EarthPath, Mathf.PerlinNoise(p.x * 1.3f + seed, p.z * 1.3f));
                    Color col = r == rings.Length - 1 ? meadow : r == 2 ? Mix(earth, meadow, .5f) : earth;
                    ids[r, i] = s.Point(new Vector3(p.x, r == rings.Length - 1 ? .004f : .011f, p.z), col);
                }
            for (int r = 0; r < rings.Length - 1; r++)
                for (int i = 0; i < around; i++) s.Quad(ids[r, i], ids[r, (i + 1) % around], ids[r + 1, (i + 1) % around], ids[r + 1, i]);
        }
        static void BuildWorkshop(Transform root)
        {
            Transform shop = Node("Workshop", WorkshopAt, root);
            float W = WorkshopWidth, D = WorkshopDepth, hw = W * .5f, hd = D * .5f;
            var frame = Crafted(288);
            Color board = Mix(ArtPalette.Weathered, ArtPalette.Oak, .45f).Gloss(.06f), boardB = Mix(ArtPalette.Oak, ArtPalette.Pine, .3f).Gloss(.08f);
            Kit(frame, Matrix4x4.identity, 901, () =>
            {
                // The plinth: laid fieldstone round a stone bed, the floor a step up.
                FBox(new Vector3(0f, WorkshopFloor * .5f, 0f), new Vector3(W + .08f, WorkshopFloor, D + .08f), FP.StoneDark, 0f, 5f);
                FStones(new Vector3(0f, WorkshopFloor * .5f, -hd - .02f), new Vector3(W + .1f, WorkshopFloor + .02f, .1f), FP.Stone, FP.StoneWarm, .2f);
                FTop(new Vector3(0f, WorkshopFloor + .015f, 0f), W - .2f, D - .2f, .03f, FP.Pine, 12);
                // The frame: corner and bay posts, plates all round, braces in the front bays.
                foreach (float x in new[]{ -hw + .08f, -1.1f, 1.1f, hw - .08f })
                    FPlank(new Vector3(x, (WorkshopFloor + WorkshopPlate) * .5f, -hd + .08f), new Vector3(.16f, WorkshopPlate - WorkshopFloor, .16f), FP.OakDark);
                foreach (float x in new[]{ -hw + .08f, hw - .08f })
                    FPlank(new Vector3(x, (WorkshopFloor + WorkshopPlate) * .5f, hd - .08f), new Vector3(.16f, WorkshopPlate - WorkshopFloor, .16f), FP.OakDark);
                foreach (float z in new[]{ -hd + .08f, hd - .08f }) FPlank(new Vector3(0f, WorkshopPlate, z), new Vector3(W + .12f, .16f, .16f), FP.OakDark);
                foreach (float x in new[]{ -hw + .08f, hw - .08f }) FPlank(new Vector3(x, WorkshopPlate, 0f), new Vector3(.16f, .16f, D), FP.OakDark);
                foreach (float x in new[]{ -1.75f, 1.75f }) FPlank(new Vector3(x, WorkshopPlate - .32f, -hd + .08f), new Vector3(.1f, .7f, .1f), FP.OakDark, 0f, 0f, x < 0 ? -45f : 45f);
                // Board-and-batten walls, back and sides, the sides carried up into the gables.
                for (float x = -hw + .2f; x < hw - .1f; x += .24f)
                    FPlank(new Vector3(x, (WorkshopFloor + WorkshopPlate) * .5f, hd - .05f), new Vector3(.23f, WorkshopPlate - WorkshopFloor - .08f, .05f), (Mathf.RoundToInt(x * 4f) & 1) == 0 ? board : boardB);
                foreach (float x in new[]{ -hw + .05f, hw - .05f })
                    for (float z = -hd + .2f; z < hd - .1f; z += .24f)
                    {
                        float top = Mathf.Min(WorkshopRoofY(z) - .08f, WorkshopRidge - .1f);
                        FPlank(new Vector3(x, (WorkshopFloor + top) * .5f, z), new Vector3(.05f, top - WorkshopFloor, .23f), (Mathf.RoundToInt(z * 4f) & 1) == 0 ? board : boardB);
                    }
                // A window in the west wall, with its shutters open.
                FBox(new Vector3(-hw - .02f, 1.45f, .35f), new Vector3(.06f, .8f, .92f), FP.OakDark, 0f, 6f);
                FBox(new Vector3(-hw - .05f, 1.45f, .35f), new Vector3(.02f, .64f, .76f), FP.Glass, 0f, 6f);
                FBox(new Vector3(-hw - .07f, 1.45f, .35f), new Vector3(.03f, .66f, .05f), FP.OakDark, 0f, 6f);
                foreach (float z in new[]{ -.2f, .9f }) FPlank(new Vector3(-hw - .08f, 1.45f, z), new Vector3(.04f, .78f, .34f), FP.Green, z < 0 ? -20f : 20f);
                // Inside: shelves over the bench with pots and jars, and a lantern hanging in the front bay.
                foreach (float y in new[]{ 1.62f, 1.98f }) FPlank(new Vector3(.3f, y, hd - .22f), new Vector3(2f, .05f, .28f), FP.Pine);
                FJars(new Vector3(-.5f, 1.65f, hd - .22f), 1.4f, .2f);
                FJars(new Vector3(-.3f, 2.01f, hd - .22f), 1f, .16f);
                FCask(new Vector3(2f, WorkshopFloor, 1.15f), .8f, .3f, FP.Oak, FP.IronDark, FP.OakDark);
                FLamp(new Vector3(1.1f, WorkshopPlate - .75f, -hd + .08f), .3f, FP.IronDark);
            });
            // The furniture catalogue's own workbench and tool rack stand inside; its sawbench, woodpile and grindstone out in the yard.
            var fittings = Crafted(554);
            var catalog = AssetDatabase.LoadAssetAtPath<FurnitureCatalog>(FurnitureCatalogPath);
            var solids = new List<(Vector3 at, Vector3 size, float yaw)>();
            void Piece(string id, Vector3 at, float yaw)
            {
                FurnitureCatalog.Entry entry = catalog ? catalog.Find(id) : null;
                if (entry == null || !entry.mesh) return;
                fittings.At(Matrix4x4.TRS(at, Quaternion.Euler(0f, yaw, 0f), Vector3.one));
                AppendMesh(fittings, entry.mesh);
                fittings.At(Matrix4x4.identity);
                Bounds b = entry.mesh.bounds;
                solids.Add((at + Quaternion.Euler(0f, yaw, 0f) * b.center, b.size, yaw));
            }
            Piece("carpenter_bench", new Vector3(.3f, WorkshopFloor, hd - .62f), 0f);
            Piece("tool_rack", new Vector3(-1.55f, WorkshopFloor, hd - .45f), 0f);
            Piece("sawbench", new Vector3(3.2f, 0f, -.5f), 90f);
            Piece("woodpile", new Vector3(3.05f, 0f, .95f), 90f);
            Piece("tool_sharpening_wheel", new Vector3(-3.05f, 0f, -1.25f), -90f);
            Kit(fittings, Matrix4x4.identity, 908, () =>
            {
                // The chopping block with an axe in it, and chips round it.
                FLathe(new Vector3(3f, 0f, -1.75f), new[]{ V(.3f, 0f), V(.27f, .05f), V(.25f, .42f), V(.16f, .45f), V(0f, .455f) }, FP.Bark, 10,
                    (t, a) => t > .8f ? FP.Birch : Shade(FP.Bark, .9f + .1f * Mathf.Sin(a * 6f)));
                FRod(new Vector3(2.97f, .43f, -1.7f), new Vector3(2.67f, .78f, -1.55f), .02f, FP.Oak);
                FBox(new Vector3(3.01f, .42f, -1.72f), new Vector3(.05f, .12f, .16f), FP.Iron, 30f, 3f, 0f, -20f);
                for (int i = 0; i < 16; i++)
                    FBox(new Vector3(3f + Range(fr, -.6f, .6f), .012f, -1.75f + Range(fr, -.5f, .5f)), new Vector3(Range(fr, .05f, .1f), .02f, Range(fr, .03f, .06f)), Mix(FP.Birch, FP.Pine, (float)fr.NextDouble()), Range(fr, 0f, 180f), 3f);
                // Planks leaning on the west wall.
                for (int i = 0; i < 4; i++)
                    FPlank(new Vector3(-hw - .32f - i * .02f, 1.05f, -.95f - i * .26f), new Vector3(.04f, 2.1f, .22f), Shade(FP.Pine, Range(fr, .88f, 1.05f)), 0f, 0f, -14f);
            });
            // Trodden earth in front of the open bays and round the chopping block, fading into the meadow.
            TroddenEarth(fittings, new Vector3(0f, 0f, -hd - .95f), new Vector2(hw + .5f, 1.05f), 931);
            TroddenEarth(fittings, new Vector3(3.05f, 0f, -1.2f), new Vector2(.95f, 1.2f), 932);
            MeshObject("Workshop frame", SaveMesh("Workshop frame", frame.Build("Workshop frame")), Vector3.zero, Vector3.one, CraftMat, shop);
            MeshObject("Workshop fittings", SaveMesh("Workshop fittings", fittings.Build("Workshop fittings")), Vector3.zero, Vector3.one, CraftMat, shop);
            var floor = Node("Workshop floor", Vector3.zero, shop);
            floor.gameObject.AddComponent<BoxCollider>().center = new Vector3(0f, WorkshopFloor * .5f, 0f);
            floor.GetComponent<BoxCollider>().size = new Vector3(W + .08f, WorkshopFloor, D + .08f);

            // The roof: rows of rounded clay shingles on both slopes, a ridge and barge boards, in the cottage's roof
            // materials. One renderer a material, all of them the fadeable shell.
            var tones = new[]{ Crafted(848), Crafted(861), Crafted(874) }; var trim = Crafted(887);
            var rng = new System.Random(911);
            float run = hd + WorkshopEave, fall = WorkshopRidge - (WorkshopPlate - .12f), slope = Mathf.Sqrt(run * run + fall * fall), pitch = Mathf.Atan2(fall, run) * Mathf.Rad2Deg;
            foreach (float side in new[]{ -1f, 1f })
            {
                // The boards under the shingles, so no gap shows the sky.
                trim.Block(new Vector3(0f, (WorkshopRidge + WorkshopPlate - .12f) * .5f - .04f, side * run * .5f), new Vector3(W + .6f, .05f, slope + .05f), Quaternion.Euler(side * pitch, 0f, 0f), Color.white);
                int rows = Mathf.RoundToInt(slope / .25f);
                for (int r = 0; r < rows; r++)
                {
                    float u = (r + .5f) / rows, z = side * run * (1f - u), y = WorkshopRoofY(z) + .02f;
                    for (float x = -hw - .3f + (r % 2) * .17f; x < hw + .3f; x += .34f)
                    {
                        Sculpt tile = tones[rng.Next(3)];
                        tile.At(Matrix4x4.TRS(new Vector3(x, y, z), Quaternion.Euler(side * pitch + Range(rng, -1.5f, 1.5f), Range(rng, -2f, 2f), 0f), Vector3.one));
                        tile.Pillow(Vector3.zero, new Vector3(.17f, .028f, .16f), 3.4f, 6, 4, d => Color.white);
                    }
                }
            }
            foreach (Sculpt tile in tones) tile.At(Matrix4x4.identity);
            trim.At(Matrix4x4.TRS(new Vector3(0f, WorkshopRidge + .05f, 0f), Quaternion.Euler(0f, 0f, 90f), Vector3.one));
            trim.Lathe(new[]{ V(0f, -hw - .35f), V(.1f, -hw - .35f), V(.1f, hw + .35f), V(0f, hw + .35f) }, 8, (t, a) => Color.white);
            trim.At(Matrix4x4.identity);
            foreach (float x in new[]{ -hw - .31f, hw + .31f }) foreach (float side in new[]{ -1f, 1f })
                trim.Block(new Vector3(x, (WorkshopRidge + WorkshopPlate - .12f) * .5f + .02f, side * run * .5f), new Vector3(.06f, .16f, slope + .1f), Quaternion.Euler(side * pitch, 0f, 0f), Color.white);
            var shell = new List<Renderer>();
            string[] clays = { "Clay sunlit", "Clay rose", "Clay aged" };
            for (int i = 0; i < 3; i++)
                shell.Add(MeshObject("Workshop roof " + clays[i], SaveMesh("Workshop roof " + i, tones[i].Build("Workshop roof " + i)), Vector3.zero, Vector3.one, clays[i], shop).GetComponent<Renderer>());
            shell.Add(MeshObject("Workshop roof trim", SaveMesh("Workshop roof trim", trim.Build("Workshop roof trim")), Vector3.zero, Vector3.one, "Roof trim", shop).GetComponent<Renderer>());

            // Solid: the plinth to step up on, the walls and posts, the bench and the yard's pieces.
            void Solid(string name, Vector3 at, Vector3 size, float yaw = 0f)
            {
                var node = Node(name, at, shop); node.localRotation = Quaternion.Euler(0f, yaw, 0f);
                node.gameObject.AddComponent<BoxCollider>().size = size;
            }
            Solid("Workshop back wall", new Vector3(0f, 1.4f, hd - .05f), new Vector3(W, 2.8f, .12f));
            foreach (float x in new[]{ -hw + .05f, hw - .05f }) Solid("Workshop side wall", new Vector3(x, 1.4f, 0f), new Vector3(.12f, 2.8f, D));
            foreach (float x in new[]{ -1.1f, 1.1f }) Solid("Workshop post", new Vector3(x, 1.3f, -hd + .08f), new Vector3(.18f, 2.6f, .18f));
            foreach (var piece in solids) Solid("Workshop piece", piece.at + Vector3.up * .02f, Vector3.Max(piece.size * .92f, new Vector3(.2f, .2f, .2f)), piece.yaw);
            Solid("Chopping block", new Vector3(3f, .3f, -1.75f), new Vector3(.55f, .6f, .55f));

            var light = Glow("Lantern glow", new Vector3(1.1f, WorkshopPlate - .6f, -hd + .08f), shop, 4.2f, .5f);
            var daylight = Object.FindAnyObjectByType<VillageDaylight>();
            if (daylight)
            {
                var lamps = new List<Light>(daylight.lamps);
                lamps.RemoveAll(l => !l);
                if (!lamps.Contains(light)) lamps.Add(light);
                daylight.lamps = lamps.ToArray();
                EditorUtility.SetDirty(daylight);
            }
            var cutaway = shop.gameObject.AddComponent<BuildingCutaway>();
            cutaway.shell = shell.ToArray();
            cutaway.room = new Bounds(new Vector3(0f, 1.3f, .1f), new Vector3(W - .2f, 2.6f, D - .1f));
            cutaway.fadeTime = .32f;
        }
    }
}
