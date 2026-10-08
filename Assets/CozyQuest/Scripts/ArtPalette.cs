using System.Collections.Generic;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>The one palette CozyQuest is painted from: grass, earth, stone, wood, roofs and walls, water, foliage,
    /// flowers, metal and light, in sRGB. The builders (the village, the homestead, the furniture's FP, the chunk kit),
    /// the meadow and the streamed ground take their colours from here, so a change to one family moves the whole world
    /// together. Documentation/ART_DIRECTION.md, "The palette", shows every swatch and what it is for.</summary>
    public static class ArtPalette
    {
        static Color H(uint rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        /// <summary>The same colour with a gloss in its alpha, as the Storybook shaders read vertex colours.</summary>
        public static Color Gloss(this Color color, float gloss) { color.a = gloss; return color; }

        // ---- Grass: layered olive, moss, spring green and dry gold. The meadow and the streamed ground mix these.
        public static readonly Color GrassDeep = H(0x5C963E), GrassLight = H(0x95BF4E), GrassSun = H(0xC2D46E), GrassClover = H(0x4E883A),
            GrassDry = H(0xB9B05A), GrassMoss = H(0x4A7434), GrassHill = H(0x86944E), GrassBlade = H(0x7BB04A), GrassBladeDry = H(0xB0B25C);
        // ---- Earth: trodden paths, damp and wet banks, tilled soil.
        public static readonly Color EarthPath = H(0x8E805F), EarthWorn = H(0xA38E66), EarthDamp = H(0x6A5A3A), EarthWet = H(0x4E3E28),
            Soil = H(0x5B4130), SoilDark = H(0x54361F);
        // ---- The wide lands' ground (2026-10-05): each kind of land's own floor, blended one into the next.
        public static readonly Color LandPineFloor = H(0x55724A), LandLeafLitter = H(0xB4894A), LandMarsh = H(0x667040), LandSteppe = H(0xB8B07C),
            LandSteppeDust = H(0xC8BD98), LandShore = H(0xB8AE84), LandLakeshore = H(0x96B85C), LandRock = H(0x8B8A85), LandRockDark = H(0x6A6966),
            LandSnow = H(0xEDF0F2), LandRiverBed = H(0x7D7056);
        // ---- Stone: warm and cool greys, never a flat grey, with moss where the rain sits.
        public static readonly Color StoneWarm = H(0xB3A48A), StoneCool = H(0x9A968C), StonePale = H(0xC2BAA8), StoneDark = H(0x6F6B64),
            StoneMoss = H(0x6A8A3A), Mortar = H(0xCFC5B0);
        // ---- Wood: oak, pine and walnut for what is made; bark for what grows; weathered grey for what stands outdoors.
        public static readonly Color Oak = H(0xA0703F), OakDark = H(0x6E4A2C), Pine = H(0xC99A5E), Walnut = H(0x5A3A26), Timber = H(0x4B3932),
            Bark = H(0x6E4B34), BarkLight = H(0x8A6444), BirchBark = H(0xE8E0D0), BirchMark = H(0x4A4640), Weathered = H(0x9C9384);
        // ---- Roofs and walls: terracotta in four tones, thatch and slate; cream plaster and lime wash.
        public static readonly Color Clay = H(0xC07B4F), ClaySun = H(0xC17E62), ClayRose = H(0xB36851), ClayAged = H(0x9E594B),
            RoofRed = H(0xB95743), RoofTrim = H(0x7D4038), Thatch = H(0xD9BF7A), Slate = H(0x5F6770), Plaster = H(0xF0D6A2), Lime = H(0xDFD5B9);
        // ---- Water: sandy and clear at the edge, deep teal in the middle (alpha is how much it hides), foam where it
        // breaks round a stone, and the sky it shows at a glancing angle.
        public static readonly Color WaterShallow = new Color(.44f, .7f, .66f, .38f), WaterDeep = new Color(.15f, .38f, .42f, .76f),
            WaterFoam = new Color(.93f, .96f, .9f, .85f), WaterSky = new Color(.72f, .86f, .94f, 1f);
        // ---- Foliage: each crown is its shade, its body and its sunlit tip. Three greens, then three autumns.
        public static readonly Color[][] Crowns =
        {
            new[]{ H(0x2F6A36), H(0x5E9A3E), H(0x9CC45A) }, new[]{ H(0x3E7A35), H(0x79A843), H(0xB6D163) }, new[]{ H(0x587F2E), H(0x9AAE42), H(0xCFD06A) },
            new[]{ H(0xA2461B), H(0xDD7A2A), H(0xF4B04A) }, new[]{ H(0x8E2E1E), H(0xC9502A), H(0xEC8544) }, new[]{ H(0xB47E1F), H(0xE2B53F), H(0xF6DB78) },
        };
        // Conifer needles, birch leaves and the willow's long curtains.
        public static readonly Color NeedleDeep = H(0x26513A), NeedleLight = H(0x4F8454), BirchLeaf = H(0x8CB84E), BirchLeafLight = H(0xD2DC76),
            WillowDeep = H(0x46703A), WillowLight = H(0x98B868);
        // ---- Flowers: daisy, campion, cornflower, buttercup, lavender and poppy, each with its heart.
        public static readonly Color Daisy = H(0xFFFBEE), Campion = H(0xF58FAE), Cornflower = H(0x93B4F2), Buttercup = H(0xFFD95C),
            Lavender = H(0xB9A3D6), Poppy = H(0xE2553A), FlowerHeart = H(0xF2C43C), Stem = H(0x4F7F36), StemLeaf = H(0x5E9444);
        // ---- Painted wood: the soft muted blue of shutters and doors (the one cool note, echoing the water).
        public static readonly Color ShutterBlue = H(0x6F8FA6);
        // ---- Cloth, metal and light.
        public static readonly Color Canvas = H(0xD9BF8A), CanvasStripe = H(0xC8563E), Teal = H(0x4C8C88), Iron = H(0x4E545B), IronDark = H(0x34383D),
            Brass = H(0xC9A15A), LampGlow = H(0xFFD18A), Window = H(0xFFD18A);

        /// <summary>The flat-coloured URP materials the older builders use, by material name.</summary>
        public static readonly IReadOnlyDictionary<string, Color> Materials = new Dictionary<string, Color>
        {
            ["Meadow"] = H(0x86B452), ["Moss"] = H(0x6E9E48), ["Earth"] = H(0x78513A), ["Soil"] = H(0x754530),
            ["Wood"] = H(0x9B623B), ["Dark timber"] = Timber, ["Plaster"] = Plaster, ["Roof"] = RoofRed, ["Roof highlight"] = H(0xD77A58),
            ["Roof trim"] = RoofTrim, ["Stone"] = H(0xA7A294), ["Rock"] = H(0x6F837C), ["Rock light"] = H(0x919A8E),
            ["Leaves"] = H(0x3F7C45), ["Leaves light"] = H(0x86B24E), ["Pine"] = H(0x356557), ["Window"] = Window,
            ["Carrot"] = H(0xF29843), ["Lavender"] = Lavender, ["Flower"] = H(0xF1C66D), ["Cream"] = H(0xFFF0CE),
            ["Coat"] = H(0x3F9997), ["Skin"] = H(0xE8B78B), ["Boots"] = H(0x453934), ["Hat"] = H(0xDBAC64), ["Dark"] = H(0x293E43),
            ["Grass"] = GrassBlade, ["Grass light"] = H(0x9CC35A), ["Grass dry"] = GrassBladeDry,
            ["Bush"] = H(0x4F8A42), ["Leaf drift"] = H(0xD58A4E), ["Canvas"] = Canvas, ["Water"] = H(0x5BA7A2), ["Accent"] = H(0xD67C4D),
            ["Clay sunlit"] = ClaySun, ["Clay rose"] = ClayRose, ["Clay aged"] = ClayAged, ["Old mortar"] = H(0x888C7E), ["Lime plaster"] = Lime,
            ["Oak grain"] = H(0x6E4B35), ["Rose petals"] = H(0xCF8A9F), ["Blue petals"] = H(0x99A9CA), ["Daisy petals"] = H(0xECE6C9), ["Path dust"] = EarthPath,
        };
    }
}
