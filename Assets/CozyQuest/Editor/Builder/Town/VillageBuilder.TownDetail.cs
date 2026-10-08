using UnityEngine;

namespace CozyQuest.Editor
{
    // The town kit supplies the solid, reusable structure. This layer gives each visible frontage the same close-up care
    // as the starter cottage: irregular plinth stones, timber framing, real window trim, shutters, planter boxes, tiled
    // eaves, and market awnings. It deliberately has no colliders, so doors, cutaways and the player's build footprint
    // continue to be owned by the kit below.
    public static partial class VillageBuilder
    {
        static void DetailTownArchitecture(Transform town, Transform houses)
        {
            foreach (TownLot lot in TownLots)
            {
                Transform house = houses.Find(lot.id);
                if (house) TownFacadeDetail(lot, house);
            }
            TownMarketDetails(town);
            TownBunting(town);
        }

        static void TownFacadeDetail(TownLot lot, Transform house)
        {
            var rng = new System.Random((int)(StableHash.Full(lot.id) & 0x7fffffff));
            var facade = Crafted((int)(StableHash.Full(lot.id) & 0x7fffffff), true, .025f);
            float front = -lot.d * .5f - .055f;
            float half = lot.w * .5f;
            float height = lot.storeys * 3f;
            bool framed = lot.style != "stone" && lot.style != "brick";
            Color wall = lot.style == "stone" ? ArtPalette.StonePale.Gloss(.055f)
                : lot.style == "brick" ? ArtPalette.ClayAged.Gloss(.045f)
                : ArtPalette.Plaster.Gloss(.04f);

            // A thin front skin lets the old kit stay behind it for interiors and occlusion, while the facade becomes
            // readable from the isometric camera instead of a collection of bare three-metre modules.
            facade.Block(new Vector3(0f, height * .5f, front), new Vector3(lot.w - .14f, height - .12f, .105f), wall);
            StoneCourse(facade, new Vector3(-half + .04f, 0f, front - .055f), new Vector3(half - .04f, 0f, front - .055f),
                0f, .46f, .19f, rng, at => Mathf.Abs(at.x - DoorX(lot)) < .75f);

            if (framed)
            {
                for (int square = 0; square <= lot.squaresW; square++)
                {
                    float x = -half + square * 3f;
                    Timber(facade, new Vector3(x, .38f, front - .105f), new Vector3(x, height - .04f, front - .105f), .155f, ArtPalette.Timber.Gloss(.075f));
                }
                for (int floor = 0; floor <= lot.storeys; floor++)
                {
                    float y = Mathf.Min(height - .04f, floor * 3f + .42f);
                    Timber(facade, new Vector3(-half, y, front - .11f), new Vector3(half, y, front - .11f), .14f, ArtPalette.Timber.Gloss(.075f));
                }
            }

            for (int storey = 0; storey < lot.storeys; storey++)
            {
                float y = storey * 3f + 1.62f;
                for (int square = 0; square < lot.squaresW; square++)
                {
                    float x = (square - (lot.squaresW - 1) * .5f) * 3f;
                    bool doorway = storey == 0 && square == lot.squaresW / 2;
                    if (doorway) continue;
                    CottageWindow(facade, new Vector3(x, y, front - .09f), Vector3.back, framed && (square + storey) % 2 == 0, rng);
                    if (storey == 0 && framed) FlowerBox(facade, new Vector3(x, y - .78f, front - .17f), Vector3.back, rng);
                }
            }

            TownDoorAndCanopy(facade, lot, front, rng);
            TownTiledRoof(facade, lot, height, rng, wall);
            MeshObject("Crafted facade", SaveMesh("Town facade " + lot.id, facade.Build("Town facade " + lot.id)), Vector3.zero, Vector3.one, CraftMat, house);
        }

        static void TownDoorAndCanopy(Sculpt facade, TownLot lot, float front, System.Random rng)
        {
            float doorX = DoorX(lot);
            Color board = lot.style == "stone" ? ArtPalette.OakDark.Gloss(.07f) : ArtPalette.Oak.Gloss(.07f);
            for (int plank = 0; plank < 5; plank++)
            {
                float x = doorX - .5f + plank * .25f;
                facade.Block(new Vector3(x, 1.4f, front - .16f), new Vector3(.22f, 2.1f, .09f), Quaternion.Euler(0f, 0f, Range(rng, -1f, 1f)), board);
            }
            Timber(facade, new Vector3(doorX - .72f, .42f, front - .22f), new Vector3(doorX - .72f, 2.72f, front - .22f), .16f, ArtPalette.Timber.Gloss(.08f));
            Timber(facade, new Vector3(doorX + .72f, .42f, front - .22f), new Vector3(doorX + .72f, 2.72f, front - .22f), .16f, ArtPalette.Timber.Gloss(.08f));
            Timber(facade, new Vector3(doorX - .86f, 2.72f, front - .22f), new Vector3(doorX + .86f, 2.72f, front - .22f), .18f, ArtPalette.Timber.Gloss(.08f));
            facade.Block(new Vector3(doorX, 2.93f, front - .4f), new Vector3(1.95f, .13f, .68f), Quaternion.Euler(22f, 0f, 0f), ArtPalette.RoofRed.Gloss(.045f));
            facade.Block(new Vector3(doorX + .42f, 1.4f, front - .23f), new Vector3(.12f, .12f, .07f), ArtPalette.Brass.Gloss(.2f));
        }

        // Overlap proper terracotta shingles across the whole visible roof instead of drawing only a coloured eave. The
        // tile courses stagger like brickwork, their warm tones stay close enough to read as one roof, and the rounded
        // ridge caps catch the sun at the camera's usual high isometric angle.
        static void TownTiledRoof(Sculpt facade, TownLot lot, float height, System.Random rng, Color wall)
        {
            Color[] tiles =
            {
                ArtPalette.RoofRed.Gloss(.075f), ArtPalette.Clay.Gloss(.075f), ArtPalette.ClaySun.Gloss(.075f),
                ArtPalette.ClayRose.Gloss(.075f), ArtPalette.RoofRed.Gloss(.075f), ArtPalette.ClayAged.Gloss(.075f)
            };
            float halfWidth = lot.w * .5f + .28f;
            float front = -lot.d * .5f - .3f, back = lot.d * .5f + .3f;
            float eaveY = height + .08f;
            float rise = Mathf.Clamp(lot.w * .22f, .72f, 1.58f);
            float slope = Mathf.Atan2(rise, halfWidth) * Mathf.Rad2Deg;
            int rows = Mathf.Max(3, Mathf.CeilToInt(halfWidth / .4f));
            for (int sideIndex = 0; sideIndex < 2; sideIndex++)
            {
                float side = sideIndex == 0 ? -1f : 1f;
                for (int row = 0; row < rows; row++)
                {
                    float u = (row + .5f) / rows;
                    float x = side * Mathf.Lerp(halfWidth - .14f, .1f, u);
                    float y = eaveY + rise * u + .04f;
                    float stagger = row % 2 == 0 ? 0f : .27f;
                    for (float z = front + .26f - stagger; z < back - .06f; z += .54f)
                    {
                        if (z < front + .04f || z > back - .04f) continue;
                        Color tone = tiles[rng.Next(tiles.Length)];
                        // A few weathered lower tiles keep the roof lived-in without turning it green or noisy.
                        if (row < 2 && rng.NextDouble() < .07f) tone = Color.Lerp(tone, ArtPalette.StoneMoss, .35f).Gloss(.075f);
                        facade.Block(new Vector3(x, y, z), new Vector3(.52f, .085f, .62f),
                            Quaternion.Euler(Range(rng, -1.4f, 1.4f), Range(rng, -1.2f, 1.2f), -side * slope + Range(rng, -1.4f, 1.4f)), tone);
                    }
                }
            }
            for (float z = front + .22f; z < back; z += .43f)
            {
                facade.At(new Vector3(0f, eaveY + rise + .1f, z), Quaternion.Euler(90f, 0f, 0f));
                facade.Lathe(new[]
                {
                    new Vector2(0f, -.22f), new Vector2(.13f, -.22f), new Vector2(.16f, -.15f),
                    new Vector2(.16f, .15f), new Vector2(.13f, .22f), new Vector2(0f, .22f)
                }, 8, (t, a) => ArtPalette.RoofRed.Gloss(.1f));
                facade.At(Matrix4x4.identity);
            }
            // The gable ends under it, in the walls' own colour: this is the house's only roof (the kit's is left out,
            // KitLotPieces), so nothing else closes the triangle between the wall tops and the tiles.
            foreach (float z in new[] { -lot.d * .5f, lot.d * .5f })
            {
                Vector3 left = new Vector3(-lot.w * .5f, height, z), right = new Vector3(lot.w * .5f, height, z), peak = new Vector3(0f, eaveY + rise - .02f, z);
                facade.Facet(left, peak, right, wall); facade.Facet(left, right, peak, wall);
            }
            foreach (float z in new[] { front, back })
            {
                Timber(facade, new Vector3(-halfWidth, eaveY, z), new Vector3(0f, eaveY + rise, z), .13f, ArtPalette.RoofTrim.Gloss(.08f));
                Timber(facade, new Vector3(0f, eaveY + rise, z), new Vector3(halfWidth, eaveY, z), .13f, ArtPalette.RoofTrim.Gloss(.08f));
            }
        }

        static void TownMarketDetails(Transform town)
        {
            Transform group = Node("Crafted market fronts", Vector3.zero, town);
            var stalls = Crafted(8281, true, .025f);
            for (int i = 0; i < 3; i++)
            {
                float z = MarketStallZ(i);
                Matrix4x4 was = stalls.place;
                stalls.place = was * Matrix4x4.TRS(new Vector3(7.3f, 0f, z), Yaw(90f), Vector3.one);
                TownMarketStall(stalls, i);
                stalls.place = was;
            }
            MeshObject("Crafted market awnings", SaveMesh("Town crafted market fronts", stalls.Build("Town crafted market fronts")), Vector3.zero, Vector3.one, CraftMat, group);
        }

        static void TownMarketStall(Sculpt stalls, int variant)
        {
            Color stripe = variant % 2 == 0 ? ArtPalette.CanvasStripe.Gloss(.035f) : ArtPalette.ShutterBlue.Gloss(.035f);
            foreach (float x in new[] { -1.52f, 1.52f }) foreach (float z in new[] { -.78f, .78f })
                Timber(stalls, new Vector3(x, .12f, z), new Vector3(x, 2.95f, z), .12f, ArtPalette.OakDark.Gloss(.075f));
            stalls.Block(new Vector3(0f, .98f, -.62f), new Vector3(3.22f, .12f, .74f), ArtPalette.Oak.Gloss(.07f));
            for (int stripeIndex = 0; stripeIndex < 8; stripeIndex++)
            {
                float x = -1.65f + stripeIndex * .47f;
                stalls.Block(new Vector3(x, 2.93f, 0f), new Vector3(.46f, .075f, 2.04f), Quaternion.Euler(0f, 0f, 3f), stripeIndex % 2 == 0 ? ArtPalette.Canvas.Gloss(.035f) : stripe);
                stalls.Block(new Vector3(x, 2.72f, -1.05f), new Vector3(.29f, .17f, .05f), stripeIndex % 2 == 0 ? ArtPalette.Canvas.Gloss(.035f) : stripe);
            }
            for (int crate = 0; crate < 3; crate++)
            {
                float x = -1.05f + crate * 1.05f;
                stalls.Block(new Vector3(x, .28f, -.05f), new Vector3(.83f, .5f, .68f), ArtPalette.OakDark.Gloss(.065f));
                stalls.Block(new Vector3(x, .57f, -.05f), new Vector3(.67f, .1f, .52f), crate == 1 ? ArtPalette.Buttercup.Gloss(.06f) : ArtPalette.GrassLight.Gloss(.06f));
            }
        }
    }
}
