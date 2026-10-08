using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using static CozyQuest.Editor.Sculpt;
using Object = UnityEngine.Object;

namespace CozyQuest.Editor
{
    // The village's wild things: the 25 fish of the pond, 30 birds, 35 insects and 10 small animals. Each is a line
    // below (when and where it is about, its colours) and a model with a few frames, made by one of the body plans in
    // VillageBuilder.Creatures.cs, kept in the creature catalogue with an icon.
    public static partial class VillageBuilder
    {
        const string WildFolder = Root + "/Wildlife";
        public const string CreatureCatalogPath = WildFolder + "/Creature catalogue.asset";
        const string WildIconFolder = IconFolder + "/Wildlife";

        enum Plan { Bird, Butterfly, Moth, Bee, Dragonfly, Damselfly, Beetle, Hopper, Cicada, Strider, Mayfly, Snail, Caterpillar,
            Rabbit, Squirrel, Hedgehog, Frog, Turtle, Mouse, Fox, Bat, Lizard }
        [Flags] enum Look { None = 0, Crest = 1, Fork = 2, LongTail = 4, Cocked = 8, Owl = 16, Duck = 32, Mask = 64, Spots = 128, LongNeck = 256, LongLegs = 512,
            LongBeak = 1024, Eyespots = 2048, Tails = 4096, Bands = 8192, Stripes = 16384, Fuzzy = 32768, Tufts = 65536 }
        sealed class WildSpec
        {
            public string id, title;
            public CreatureGroup group;
            public CreatureMove move;
            public CreatureInstinct instinct;
            public Plan plan;
            public FishTime time = FishTime.Day;
            public Seasons seasons = Seasons.All;
            public float weight = 1f, size = .3f, speed = 1f;
            // Main, second, third and accent colours; what each means depends on the body plan.
            public Color a, b, c, d;
            public Look look;
        }
        static WildSpec Wild(string id, string title, CreatureGroup group, CreatureMove move, Plan plan, float size, string a, string b, string c, string d,
            Look look = Look.None, FishTime time = FishTime.Day, Seasons seasons = Seasons.All, float weight = 1f, float speed = 1f,
            CreatureInstinct instinct = CreatureInstinct.Ambient) => new WildSpec
        {
            id = id, title = title, group = group, move = move, plan = plan, size = size, a = Hex(a, .12f), b = Hex(b, .1f), c = Hex(c, .15f), d = Hex(d, .3f),
            look = look, time = time, seasons = seasons, weight = weight, speed = speed, instinct = instinct,
        };

        static List<WildSpec> WildSpecs()
        {
            const Seasons Sp = Seasons.Spring, Su = Seasons.Summer, Au = Seasons.Autumn, Wi = Seasons.Winter, Warm = Sp | Su | Au;
            const CreatureGroup B = CreatureGroup.Bird, I = CreatureGroup.Insect, A = CreatureGroup.Animal;
            const CreatureMove Song = CreatureMove.Songbird;
            return new List<WildSpec>
            {
                // Birds: back, belly, head, accent (beak/wing/cap depending on the look).
                Wild("sparrow", "House sparrow", B, Song, Plan.Bird, .3f, "8A6A4A", "D8CFBE", "8C8C8C", "3A3228", Look.Mask, weight: 3f),
                Wild("robin", "Robin", B, Song, Plan.Bird, .29f, "7A6A4A", "E0703A", "7A6A4A", "2E2620", weight: 2.5f),
                Wild("bluetit", "Blue tit", B, Song, Plan.Bird, .26f, "8AA05A", "F0D84A", "4A8AD8", "2E2A28", Look.Mask, weight: 2f),
                Wild("greattit", "Great tit", B, Song, Plan.Bird, .29f, "7A9A5A", "E8D040", "1E1E22", "2E2A28", weight: 2f),
                Wild("goldfinch", "Goldfinch", B, Song, Plan.Bird, .27f, "C8A070", "EEE0D0", "D83A2A", "F2C23A", Look.Mask, weight: 1.5f),
                Wild("chaffinch", "Chaffinch", B, Song, Plan.Bird, .3f, "8A6A5A", "D8907A", "7A8AA0", "F4F0E8", weight: 2f),
                Wild("blackbird", "Blackbird", B, Song, Plan.Bird, .4f, "2A2622", "34302C", "2A2622", "F0A020", weight: 2f),
                Wild("starling", "Starling", B, Song, Plan.Bird, .36f, "3A3A4A", "3E3A48", "3A3A4A", "E8C840", Look.Spots, weight: 2f),
                Wild("wren", "Wren", B, Song, Plan.Bird, .22f, "8A6A40", "B09A70", "8A6A40", "5A4430", Look.Cocked, weight: 1.5f),
                Wild("bluebird", "Bluebird", B, Song, Plan.Bird, .32f, "3A70C8", "D8703A", "3A70C8", "2A2A30", seasons: Warm),
                Wild("cardinal", "Cardinal", B, Song, Plan.Bird, .36f, "C8302A", "D8403A", "C8302A", "F07A3A", Look.Crest | Look.Mask, weight: .8f),
                Wild("magpie", "Magpie", B, Song, Plan.Bird, .6f, "1E1E26", "F4F4F0", "1E1E26", "2A3A5A", Look.LongTail, weight: 1.2f),
                Wild("crow", "Crow", B, Song, Plan.Bird, .6f, "1A1A1E", "22222A", "1A1A1E", "2A2A2E", weight: 1.5f, speed: 1.2f),
                Wild("jay", "Jay", B, Song, Plan.Bird, .48f, "C8A08A", "D8B8A0", "D8C8B8", "4A7AD8", Look.Crest, weight: .8f),
                Wild("woodpecker", "Woodpecker", B, Song, Plan.Bird, .38f, "1E1E22", "F0ECE0", "D8302A", "2A2A2E", Look.LongBeak, weight: .7f),
                Wild("pigeon", "Wood pigeon", B, Song, Plan.Bird, .48f, "8A8E98", "B8A8B0", "7A8290", "E8C8A0", weight: 2f),
                Wild("turtledove", "Turtle dove", B, Song, Plan.Bird, .4f, "B8906A", "D8B8A8", "9AA0AA", "3A3030", Look.Spots, seasons: Sp | Su, weight: .8f),
                Wild("bullfinch", "Bullfinch", B, Song, Plan.Bird, .3f, "8A8E98", "D8604A", "1E1E22", "1E1E22", seasons: Au | Wi | Sp, weight: 1f),
                Wild("nuthatch", "Nuthatch", B, Song, Plan.Bird, .28f, "7A8AA0", "E0A070", "7A8AA0", "2A2A2E", Look.Mask, weight: 1f),
                Wild("thrush", "Song thrush", B, Song, Plan.Bird, .36f, "8A6A40", "EEE0C0", "8A6A40", "3A3024", Look.Spots, weight: 1.5f),
                Wild("swallow", "Swallow", B, CreatureMove.Soar, Plan.Bird, .36f, "2A3A6A", "F0ECE0", "C8402A", "1E1E26", Look.Fork, seasons: Sp | Su, weight: 1.5f, speed: 2f),
                Wild("swift", "Swift", B, CreatureMove.Soar, Plan.Bird, .34f, "2E2A26", "3A3630", "2E2A26", "1E1C1A", Look.Fork, seasons: Su, weight: 1f, speed: 2.2f),
                Wild("kestrel", "Kestrel", B, CreatureMove.Soar, Plan.Bird, .5f, "C87A4A", "E8D0A8", "8A8E98", "3A3028", Look.Spots | Look.LongTail, weight: .6f, speed: .8f),
                Wild("hummingbird", "Hummingbird", B, CreatureMove.Hover, Plan.Bird, .18f, "4AA86A", "E8E8D8", "C8302A", "2A2A2E", Look.LongBeak, seasons: Su, weight: .5f),
                Wild("owl", "Tawny owl", B, Song, Plan.Bird, .48f, "8A5A34", "C8A070", "8A5A34", "2A2018", Look.Owl, FishTime.Night, weight: 1f),
                Wild("barnowl", "Barn owl", B, Song, Plan.Bird, .46f, "D8B060", "F8F4EE", "F4EEE4", "2A2018", Look.Owl, FishTime.Night, weight: .6f),
                Wild("mallard", "Mallard", B, CreatureMove.Paddle, Plan.Bird, .6f, "8A8680", "7A4A3A", "2A6A3A", "E8C040", Look.Duck, FishTime.Any, weight: 2f),
                Wild("swan", "Swan", B, CreatureMove.Paddle, Plan.Bird, 1f, "F8F6F0", "F4F2EC", "F8F6F0", "E07A2A", Look.Duck | Look.LongNeck, FishTime.Any, weight: .5f),
                Wild("heron", "Grey heron", B, CreatureMove.Wade, Plan.Bird, 1.1f, "8A8E98", "D8D8D8", "F0F0EE", "D8B040", Look.LongLegs | Look.LongNeck | Look.LongBeak | Look.Crest, weight: .6f),
                Wild("kingfisher", "Kingfisher", B, Song, Plan.Bird, .3f, "2A8AC8", "E0782A", "2A8AC8", "1E1E22", Look.LongBeak, weight: .6f),
                // Butterflies and moths: wing, second (tips, bands or hind wing), body, spot colour.
                Wild("cabbagewhite", "Cabbage white", I, CreatureMove.Flutter, Plan.Butterfly, .3f, "F6F2E6", "3A3A3A", "3A3A3A", "3A3A3A", Look.Spots, seasons: Warm, weight: 3f),
                Wild("brimstone", "Brimstone", I, CreatureMove.Flutter, Plan.Butterfly, .32f, "F2E050", "E8D040", "7A7040", "D8702A", seasons: Warm, weight: 2f),
                Wild("orangetip", "Orange tip", I, CreatureMove.Flutter, Plan.Butterfly, .28f, "F6F2E6", "F08A2A", "3A3A3A", "6A8A4A", seasons: Sp, weight: 2f),
                Wild("peacock", "Peacock butterfly", I, CreatureMove.Flutter, Plan.Butterfly, .34f, "A83A2A", "3A2A28", "2A2220", "4A70C8", Look.Eyespots, seasons: Warm, weight: 1.5f),
                Wild("redadmiral", "Red admiral", I, CreatureMove.Flutter, Plan.Butterfly, .34f, "2A2624", "D8402A", "2A2220", "F4F0E8", Look.Bands | Look.Spots, seasons: Su | Au, weight: 1.5f),
                Wild("paintedlady", "Painted lady", I, CreatureMove.Flutter, Plan.Butterfly, .33f, "E8904A", "2A2624", "4A3A30", "F4F0E8", Look.Spots, seasons: Su | Au, weight: 1.5f),
                Wild("swallowtail", "Swallowtail", I, CreatureMove.Flutter, Plan.Butterfly, .38f, "F2D860", "1E1E22", "2A2624", "3A70C8", Look.Tails | Look.Bands, seasons: Su, weight: .8f),
                Wild("monarch", "Monarch", I, CreatureMove.Flutter, Plan.Butterfly, .38f, "E8802A", "1E1E22", "1E1E22", "F4F0E8", Look.Bands | Look.Spots, seasons: Su | Au, weight: 1f),
                Wild("commonblue", "Common blue", I, CreatureMove.Flutter, Plan.Butterfly, .24f, "6A9AE8", "F4F0E8", "3A3A40", "3A3A40", seasons: Sp | Su, weight: 2f),
                Wild("smallcopper", "Small copper", I, CreatureMove.Flutter, Plan.Butterfly, .24f, "E8782A", "5A3A28", "4A3A30", "2A2220", Look.Spots, seasons: Warm, weight: 1.5f),
                Wild("comma", "Comma", I, CreatureMove.Flutter, Plan.Butterfly, .3f, "D8782A", "6A3A1E", "4A3A30", "3A2A1E", Look.Spots, seasons: Warm, weight: 1f),
                Wild("morpho", "Blue morpho", I, CreatureMove.Flutter, Plan.Butterfly, .44f, "3A8AF0", "1E2A4A", "2A2624", "8AD0FF", Look.Bands, seasons: Su, weight: .3f),
                Wild("lunamoth", "Luna moth", I, CreatureMove.Flutter, Plan.Moth, .4f, "B8E0A0", "D8C860", "F0F0E0", "C87A4A", Look.Tails | Look.Eyespots | Look.Fuzzy, FishTime.Night, Warm, .6f),
                Wild("tigermoth", "Tiger moth", I, CreatureMove.Flutter, Plan.Moth, .34f, "5A3A28", "E8502A", "F0E8D8", "1E1E22", Look.Spots | Look.Fuzzy, FishTime.Night, Su | Au, 1f),
                Wild("hawkmoth", "Hawk moth", I, CreatureMove.Hover, Plan.Moth, .34f, "8A7A6A", "D87A90", "7A6A5A", "3A3028", Look.Fuzzy, FishTime.Night, Su, .8f),
                // Bees, flies, dragonflies: body, stripe or second, wing, eye.
                Wild("honeybee", "Honeybee", I, CreatureMove.Hover, Plan.Bee, .14f, "C8902A", "2A2018", "E8F0F8", "1E1A18", Look.Stripes | Look.Fuzzy, seasons: Warm, weight: 3f),
                Wild("bumblebee", "Bumblebee", I, CreatureMove.Hover, Plan.Bee, .18f, "F2C23A", "1E1A18", "E0E8F0", "F8F4EE", Look.Stripes | Look.Fuzzy, seasons: Warm, weight: 2.5f),
                Wild("carpenterbee", "Carpenter bee", I, CreatureMove.Hover, Plan.Bee, .18f, "1E1E26", "1E1E26", "7A8AD8", "1E1A18", Look.Fuzzy, seasons: Su, weight: 1f),
                Wild("hoverfly", "Hoverfly", I, CreatureMove.Hover, Plan.Bee, .13f, "E8C040", "1E1A18", "F0F4F8", "8A3A20", Look.Stripes, seasons: Warm, weight: 2f),
                Wild("emperor", "Emperor dragonfly", I, CreatureMove.Dart, Plan.Dragonfly, .36f, "3A8AE0", "4AC05A", "E8F0F8", "3AA0D0", seasons: Su, weight: 1.5f),
                Wild("reddarter", "Red darter", I, CreatureMove.Dart, Plan.Dragonfly, .3f, "D8402A", "A8301E", "F0ECE8", "8A2A1E", seasons: Su | Au, weight: 1.5f),
                Wild("greenhawker", "Green hawker", I, CreatureMove.Dart, Plan.Dragonfly, .38f, "4AA84A", "2A3A2A", "E8F4E8", "6AC05A", Look.Stripes, seasons: Su, weight: 1f),
                Wild("demoiselle", "Banded demoiselle", I, CreatureMove.Dart, Plan.Damselfly, .3f, "2A6AC8", "1E2A5A", "D8E0F0", "1E2A5A", Look.Bands, seasons: Su, weight: 1f),
                Wild("azuredamsel", "Azure damselfly", I, CreatureMove.Dart, Plan.Damselfly, .26f, "4AB0F0", "1E1E26", "E8F0F8", "3A90D0", Look.Stripes, seasons: Sp | Su, weight: 1.5f),
                // Beetles and the rest.
                Wild("ladybird", "Ladybird", I, CreatureMove.Crawl, Plan.Beetle, .12f, "D82A1E", "1E1A18", "1E1A18", "1E1A18", Look.Spots, seasons: Warm, weight: 2.5f),
                Wild("stagbeetle", "Stag beetle", I, CreatureMove.Crawl, Plan.Beetle, .16f, "4A2A1E", "2A1A14", "5A3020", "2A1A14", Look.Crest, FishTime.Twilight, Su, .8f),
                Wild("rosechafer", "Rose chafer", I, CreatureMove.Hover, Plan.Beetle, .13f, "3AA85A", "2A6A3A", "5AC06A", "F0F0E8", Look.Fuzzy, seasons: Su, weight: 1f),
                Wild("firefly", "Firefly", I, CreatureMove.Glow, Plan.Beetle, .1f, "3A3028", "E8D060", "D8402A", "F8FF9A", Look.Bands, FishTime.Night, Su, 3f),
                Wild("grasshopper", "Grasshopper", I, CreatureMove.Hop, Plan.Hopper, .16f, "7AB04A", "5A8A3A", "C8D080", "3A5A2A", seasons: Su | Au, weight: 2f, speed: 1.2f),
                Wild("cricket", "Field cricket", I, CreatureMove.Hop, Plan.Hopper, .14f, "2A221E", "4A3A2A", "C8A060", "1E1A18", Look.None, FishTime.Twilight, Su | Au, 1.5f),
                Wild("cicada", "Cicada", I, CreatureMove.Flutter, Plan.Cicada, .16f, "4A6A3A", "2A3A26", "E0ECE0", "C8402A", seasons: Su, weight: 1f),
                Wild("strider", "Water strider", I, CreatureMove.Skate, Plan.Strider, .2f, "3A3028", "5A4A38", "3A3028", "1E1A18", seasons: Warm, weight: 2f),
                Wild("mayfly", "Mayfly", I, CreatureMove.Dart, Plan.Mayfly, .16f, "C8B890", "8A7A5A", "F0F0E8", "3A3028", Look.None, FishTime.Twilight, Sp, 1.2f),
                Wild("snail", "Garden snail", I, CreatureMove.Crawl, Plan.Snail, .16f, "B8905A", "7A5A3A", "A89A88", "5A4A3A", time: FishTime.Any, seasons: Warm, weight: 1.5f),
                Wild("caterpillar", "Caterpillar", I, CreatureMove.Crawl, Plan.Caterpillar, .16f, "7AB84A", "F2D860", "5A8A3A", "1E1E22", Look.Spots, seasons: Sp | Su, weight: 1.5f),
                // Small animals: fur, belly or second, accent, eye/nose.
                Wild("rabbit", "Rabbit", A, CreatureMove.Hop, Plan.Rabbit, .5f, "9A7A5A", "E8DCC8", "D89A9A", "2A2018", time: FishTime.Any, weight: 3f, speed: 1.4f, instinct: CreatureInstinct.Prey),
                Wild("squirrel", "Red squirrel", A, CreatureMove.Scurry, Plan.Squirrel, .42f, "C8642A", "F0E0C8", "D8743A", "1E1A18", weight: 2f, speed: 1.2f, instinct: CreatureInstinct.Prey),
                Wild("hedgehog", "Hedgehog", A, CreatureMove.Scurry, Plan.Hedgehog, .32f, "6A5040", "D8C0A0", "A08868", "1E1A18", time: FishTime.Night, seasons: Warm, weight: 1.5f, speed: .35f, instinct: CreatureInstinct.Forager),
                Wild("frog", "Frog", A, CreatureMove.Hop, Plan.Frog, .2f, "6AA84A", "E8E0A0", "3A6A2A", "1E1A18", Look.Spots, FishTime.Any, Warm, 2.5f, 1.2f, CreatureInstinct.Prey),
                Wild("toad", "Toad", A, CreatureMove.Hop, Plan.Frog, .22f, "8A7A4A", "D8C8A0", "6A5A34", "C8802A", Look.Fuzzy, FishTime.Twilight, Warm, 1f, .8f, CreatureInstinct.Prey),
                Wild("turtle", "Pond turtle", A, CreatureMove.Paddle, Plan.Turtle, .36f, "4A5A34", "6A7A44", "7A8A5A", "1E1A18", Look.Bands, FishTime.Day, Su, 1f, instinct: CreatureInstinct.Forager),
                Wild("mouse", "Field mouse", A, CreatureMove.Scurry, Plan.Mouse, .16f, "9A7A5A", "E8DCC8", "E0A8A0", "1E1A18", time: FishTime.Any, weight: 2f, speed: 1.3f, instinct: CreatureInstinct.Prey),
                Wild("fox", "Red fox", A, CreatureMove.Scurry, Plan.Fox, .85f, "D8702A", "F4EEE4", "2A2220", "1E1A18", time: FishTime.Twilight, weight: .7f, speed: .8f, instinct: CreatureInstinct.Predator),
                Wild("bat", "Bat", A, CreatureMove.Dart, Plan.Bat, .36f, "4A3A30", "6A5040", "3A2E26", "1E1A18", time: FishTime.Night, seasons: Warm, weight: 2f, speed: .9f),
                Wild("lizard", "Common lizard", A, CreatureMove.Scurry, Plan.Lizard, .26f, "7A7A4A", "C8B880", "4A5A2A", "1E1A18", Look.Stripes, seasons: Sp | Su, weight: 1.5f, speed: 1.5f),
            };
        }

        // ---- The catalogue: every kind with its frames and its icon; the fish come from the fish catalogue.
        [MenuItem("CozyQuest/Rebuild creature catalogue")]
        public static void RebuildCreaturesMenu() { LoadPalette(); BuildCreatureCatalog(BuildFishCatalog()); AssetDatabase.SaveAssets(); }
        static CreatureCatalog BuildCreatureCatalog(FishCatalog fish)
        {
            if (!palette.ContainsKey(CraftMat)) CraftMaterials();
            Directory.CreateDirectory(WildFolder); Directory.CreateDirectory(WildIconFolder);
            var catalog = AssetDatabase.LoadAssetAtPath<CreatureCatalog>(CreatureCatalogPath);
            if (!catalog) { catalog = ScriptableObject.CreateInstance<CreatureCatalog>(); AssetDatabase.CreateAsset(catalog, CreatureCatalogPath); }
            var kept = new Dictionary<string, Mesh>();
            foreach (Object sub in AssetDatabase.LoadAllAssetRepresentationsAtPath(CreatureCatalogPath)) if (sub is Mesh mesh) kept[mesh.name] = mesh;
            var used = new HashSet<string>();
            Mesh Keep(string name, Mesh mesh)
            {
                mesh.name = name; used.Add(name);
                if (kept.TryGetValue(name, out Mesh saved)) { Refill(saved, mesh); Object.DestroyImmediate(mesh); mesh = saved; EditorUtility.SetDirty(saved); }
                else { AssetDatabase.AddObjectToAsset(mesh, catalog); kept[name] = mesh; }
                mesh.colors32 = mesh.colors32;
                return mesh;
            }
            var creatures = new List<CreatureType>();
            // The pond's fish swim as themselves, a little smaller than they are caught, to fit the water.
            if (fish)
                foreach (FishType f in fish.fish)
                    creatures.Add(new CreatureType { id = f.id, title = f.title, group = CreatureGroup.Fish, move = CreatureMove.Swim,
                        time = f.time, seasons = f.seasons, weight = f.weight, scale = .8f, speed = .6f + .15f * f.difficulty, frames = new[]{ f.mesh }, icon = f.icon });
            var shots = new List<(Mesh, string, Quaternion)>();
            foreach (WildSpec w in WildSpecs())
            {
                Mesh[] frames = CreatureFrames(w);
                for (int i = 0; i < frames.Length; i++) frames[i] = Keep(w.id + " " + i, frames[i]);
                // Drawn larger than life, as the village camera is far off: insects most of all.
                float scale = w.group == CreatureGroup.Insect ? 1.8f : w.group == CreatureGroup.Bird ? 1.3f : 1.2f;
                creatures.Add(new CreatureType { id = w.id, title = w.title, group = w.group, move = w.move, instinct = w.instinct, time = w.time, seasons = w.seasons, weight = w.weight,
                    scale = scale, speed = w.speed, frames = frames });
                Quaternion pose = w.group == CreatureGroup.Insect && (w.plan == Plan.Butterfly || w.plan == Plan.Moth)
                    ? Quaternion.AngleAxis(-55f, Vector3.right) * Quaternion.AngleAxis(20f, Vector3.up)
                    : Quaternion.AngleAxis(-12f, Vector3.right) * Quaternion.AngleAxis(110f, Vector3.up);
                // Butterflies are pictured with their wings spread, birds on the wing only if they never land.
                Mesh picture = frames.Length > 2 && (w.plan == Plan.Butterfly || w.plan == Plan.Moth || w.plan == Plan.Dragonfly || w.plan == Plan.Damselfly || w.plan == Plan.Bat) ? frames[2] : frames[0];
                shots.Add((picture, WildIconFolder + "/" + w.id + ".png", pose));
            }
            // A soft round glow for the fireflies: a quad with its corners in its uv.
            var glowMesh = new Mesh { name = "Firefly glow" };
            glowMesh.vertices = new[]{ new Vector3(-.5f, -.5f, 0), new Vector3(.5f, -.5f, 0), new Vector3(.5f, .5f, 0), new Vector3(-.5f, .5f, 0) };
            glowMesh.uv = new[]{ new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            Color g = new Color(.85f, 1f, .45f, 1f);
            glowMesh.colors = new[]{ g, g, g, g };
            glowMesh.triangles = new[]{ 0, 2, 1, 0, 3, 2 };
            glowMesh.RecalculateBounds();
            catalog.glow = Keep("Firefly glow", glowMesh);
            foreach (var pair in kept) if (!used.Contains(pair.Key)) Object.DestroyImmediate(pair.Value, true);
            BakeMeshIcons(shots, 128);
            foreach (CreatureType c in creatures)
                if (c.group != CreatureGroup.Fish) c.icon = AssetDatabase.LoadAssetAtPath<Sprite>(WildIconFolder + "/" + c.id + ".png");
            catalog.creatures = creatures.ToArray();
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            return catalog;
        }

        // ---- Into the scene: the wildlife keeper, with the trees to perch in, the lamps for moths, and the pond's splash.
        static void InstallWildlife(VillagePlayer player)
        {
            if (!parent || !player) return;
            CreatureCatalog catalog = BuildCreatureCatalog(AssetDatabase.LoadAssetAtPath<FishCatalog>(FishCatalogPath));
            ItemIcons icons = AssetDatabase.LoadAssetAtPath<ItemIcons>(ItemIconsPath);
            if (icons) { icons.creatures = catalog; EditorUtility.SetDirty(icons); }
            Transform node = parent.Find("Wildlife") ?? Group("Wildlife");
            var wild = node.GetComponent<Wildlife>() ?? node.gameObject.AddComponent<Wildlife>();
            wild.catalog = catalog; wild.player = player;
            wild.material = palette[CraftMat];
            wild.glowMaterial = ShaderMaterial("Firefly glow", "CozyQuest/Glow mote");
            var belt = player.GetComponent<PlayerToolbelt>();
            wild.field = belt ? belt.field : null;
            var trees = new List<Transform>();
            foreach (ChoppableTree tree in parent.GetComponentsInChildren<ChoppableTree>(true)) if (tree.crown) trees.Add(tree.crown);
            wild.trees = trees.ToArray();
            var lamps = new List<Transform>();
            foreach (Light light in parent.GetComponentsInChildren<Light>(true)) if (light.type == LightType.Point) lamps.Add(light.transform);
            wild.lamps = lamps.ToArray();
            wild.splash = parent.Find("Fishing gear/Fishing splash")?.GetComponent<ParticleSystem>();
            EditorUtility.SetDirty(wild);
        }
    }
}
