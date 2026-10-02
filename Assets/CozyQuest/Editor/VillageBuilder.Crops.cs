using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static CozyQuest.Editor.Sculpt;
using Object = UnityEngine.Object;

namespace CozyQuest.Editor
{
    // A hundred crops for the meadow plots, in eight kinds. Each is described by what is picked (its yield) and how the
    // plant grows (its habit), and its own colours; from those it gets three silhouettes for a tile of plants (sprout,
    // young, ripe), the produce that swells on them, one of it on its own for its icon and for lying on the ground, and
    // the icon. Everything is vertex-coloured, one mesh per part, kept inside the catalogue asset.
    public static partial class VillageBuilder
    {
        const string CropFolder = Root + "/Crops";
        public const string CatalogPath = CropFolder + "/Crop catalogue.asset", ItemIconsPath = CropFolder + "/Item icons.asset";
        const string CropIconFolder = IconFolder + "/Crops";
        const float Soil = -.06f;

        enum Yield { Legacy, Round, Long, Tuber, Bulb, Head, Bunch, Stalks, Floret, Sprouts, Knob, Fruit, Pepper, Berry, Husk, Gourd, LongGourd, Pod, Cob, Flower, Ear, Sprigs, Spike }
        enum Habit { Legacy, Broad, Frilly, Feathery, Strap, Quill, Vine, Bush, Tall, Herb, Grass }
        sealed class CropSpec
        {
            public string id, title, plural;
            public CropGroup group;
            public Yield yield;
            public Habit habit;
            public Color main, second, leaf;
            public float size = 1f, height = .3f, grow, days;
            public int harvest, variant, seed;
            public Seasons seasons;
            public CropSpec Takes(float seconds, int gives) { grow = seconds; harvest = gives; return this; }
        }

        // ---- The hundred. Colours: what is picked, a second colour on it (its base, stem, stripes or flowers), and its leaves.
        static List<CropSpec> CropSpecs()
        {
            var list = new List<CropSpec>();
            CropGroup group = CropGroup.Roots;
            CropSpec C(string id, string title, string plural, Yield yield, Habit habit, string main, string second, string leaf, float size = 1f, float height = .3f, int variant = 0)
            {
                var c = new CropSpec { id = id, title = title, plural = plural, group = group, yield = yield, habit = habit, size = size, height = height, variant = variant,
                    main = Hex(main, .35f), second = Hex(second, .3f), leaf = Hex(leaf, .25f) };
                uint hash = 2166136261; foreach (char ch in id) hash = (hash ^ ch) * 16777619; c.seed = (int)(hash & 0x7fffffff);
                list.Add(c); return c;
            }
            C("turnip", "Golden turnip", "golden turnips", Yield.Legacy, Habit.Legacy, "E3972F", "F2E6C6", "5C9E3F").Takes(20f, 4);
            C("carrot", "Carrot", "carrots", Yield.Long, Habit.Feathery, "E9832B", "F4A259", "4F8F36", 1f, .3f);
            C("radish", "Radish", "radishes", Yield.Round, Habit.Broad, "D8344A", "F4EEE4", "5DA043", .6f, .2f, 1);
            C("beet", "Beet", "beets", Yield.Legacy, Habit.Legacy, "8A2B55", "6E1B43", "3F7A45");
            C("parsnip", "Parsnip", "parsnips", Yield.Long, Habit.Broad, "EFE3C2", "D9C79E", "6FA046", 1.12f, .34f);
            C("potato", "Potato", "potatoes", Yield.Tuber, Habit.Bush, "C2A27A", "8E6A48", "4E8A3C", 1f, .34f);
            C("sweetpotato", "Sweet potato", "sweet potatoes", Yield.Tuber, Habit.Vine, "B8475A", "8E3446", "5E9444", 1f, .2f, 2);
            C("onion", "Onion", "onions", Yield.Bulb, Habit.Quill, "C98A3F", "E7C07A", "5E9C4A", 1f, .34f);
            C("redonion", "Red onion", "red onions", Yield.Bulb, Habit.Quill, "8E2F5B", "C06A92", "5A9848", 1f, .34f);
            C("garlic", "Garlic", "garlic bulbs", Yield.Bulb, Habit.Strap, "F1EBDD", "C9B9A6", "7AA35A", .78f, .32f, 1);
            C("shallot", "Shallot", "shallots", Yield.Bulb, Habit.Quill, "B8683C", "D99A6A", "6AA050", .66f, .28f, 2);
            C("ginger", "Ginger", "ginger roots", Yield.Tuber, Habit.Strap, "D9B77F", "B68F57", "5C9A48", 1f, .4f, 1);
            C("celeriac", "Celeriac", "celeriacs", Yield.Round, Habit.Broad, "D9D2A6", "B9B083", "5E9A48", 1.2f, .3f, 2);
            C("swede", "Swede", "swedes", Yield.Round, Habit.Broad, "9B6A9A", "E8C872", "6E9A7A", 1.15f, .3f);
            C("daikon", "Daikon", "daikons", Yield.Long, Habit.Frilly, "F5F2EA", "C9E0B0", "5FA046", 1.35f, .32f, 1);

            group = CropGroup.Leafy;
            C("lettuce", "Butter lettuce", "butter lettuces", Yield.Head, Habit.Broad, "B7D56B", "DDEBA6", "8DBE55", 1f, .18f);
            C("redlettuce", "Red leaf lettuce", "red leaf lettuces", Yield.Bunch, Habit.Frilly, "9C3E4C", "8FB04F", "7FA848", 1f, .18f, 1);
            C("romaine", "Romaine", "romaines", Yield.Head, Habit.Broad, "7DB44E", "D5E8A0", "6BA544", 1f, .24f, 1);
            C("spinach", "Spinach", "spinach bunches", Yield.Bunch, Habit.Broad, "3F7A38", "5E9A48", "3F7A38", .9f, .18f);
            C("chard", "Rainbow chard", "bunches of chard", Yield.Stalks, Habit.Broad, "D9463A", "3E7A3A", "4B8A3E", 1f, .3f, 1);
            C("kale", "Kale", "kale bunches", Yield.Bunch, Habit.Frilly, "4D7A6A", "6F9A86", "4D7A6A", 1.1f, .3f, 1);
            C("arugula", "Rocket", "rocket bunches", Yield.Bunch, Habit.Frilly, "5C9A3E", "7DB453", "5C9A3E", .75f, .16f, 2);
            C("endive", "Endive", "endives", Yield.Head, Habit.Frilly, "C9DB7E", "EEF1C2", "88B04E", 1f, .18f, 2);
            C("radicchio", "Radicchio", "radicchios", Yield.Head, Habit.Broad, "8E2340", "F1E6E6", "5E8A3E", .9f, .18f);
            C("bokchoy", "Pak choi", "pak chois", Yield.Stalks, Habit.Broad, "F0F2E4", "4E8E3E", "4E8E3E", 1f, .24f, 2);
            C("celery", "Celery", "celery heads", Yield.Stalks, Habit.Broad, "9CC66A", "6FA846", "6FA846", 1f, .36f, 3);
            C("leek", "Leek", "leeks", Yield.Stalks, Habit.Strap, "EEF0DC", "6E9A5A", "5C8A5A", 1f, .42f, 4);
            C("fennel", "Fennel", "fennel bulbs", Yield.Bulb, Habit.Feathery, "EEF0D8", "CFE0A2", "7FB24E", 1.25f, .42f, 3);

            group = CropGroup.Brassicas;
            C("cabbage", "Cabbage", "cabbages", Yield.Legacy, Habit.Legacy, "B2D077", "D3E59B", "7DAE69");
            C("redcabbage", "Red cabbage", "red cabbages", Yield.Head, Habit.Broad, "6A3A78", "9C6AA8", "6C5A86", 1.05f, .22f);
            C("savoy", "Savoy cabbage", "savoy cabbages", Yield.Head, Habit.Frilly, "5E8E4A", "9CC070", "5A8A4A", 1.05f, .22f, 2);
            C("broccoli", "Broccoli", "broccoli heads", Yield.Floret, Habit.Broad, "3E6E3E", "5E8E4E", "5E8A6A", 1f, .34f);
            C("cauliflower", "Cauliflower", "cauliflowers", Yield.Floret, Habit.Broad, "F2ECD6", "D9D0B0", "6E9A5A", 1f, .32f);
            C("romanesco", "Romanesco", "romanescos", Yield.Floret, Habit.Broad, "A8C85A", "C9DE7E", "5E8E5E", 1f, .32f, 1);
            C("purplecauli", "Purple cauliflower", "purple cauliflowers", Yield.Floret, Habit.Broad, "7A3E8A", "9A5EA8", "5E8A5E", 1f, .32f);
            C("brussels", "Brussels sprouts", "stalks of sprouts", Yield.Sprouts, Habit.Tall, "7EAE4E", "A9CC70", "5E8E4E", 1f, .5f);
            C("kohlrabi", "Kohlrabi", "kohlrabis", Yield.Knob, Habit.Broad, "B9D98A", "D9EAB0", "6E9E5A", 1f, .24f);
            C("purplekohlrabi", "Purple kohlrabi", "purple kohlrabis", Yield.Knob, Habit.Broad, "7A4A8A", "9E6EAE", "5E8A5A", 1f, .24f);
            C("collards", "Collard greens", "collard bunches", Yield.Bunch, Habit.Broad, "4E7E5A", "6E9E7A", "4E7E5A", 1.2f, .3f);
            C("mustard", "Mustard greens", "mustard bunches", Yield.Bunch, Habit.Frilly, "8A9E3A", "A9BE5A", "7E9A3E", 1.05f, .26f, 1);

            group = CropGroup.Fruiting;
            C("tomato", "Tomato", "tomatoes", Yield.Fruit, Habit.Bush, "D8392B", "3E7A2E", "4E8A3A", 1f, .55f);
            C("cherrytomato", "Cherry tomato", "cherry tomatoes", Yield.Berry, Habit.Bush, "E0412E", "3E7A2E", "4E8A3A", 1f, .55f);
            C("goldtomato", "Golden tomato", "golden tomatoes", Yield.Fruit, Habit.Bush, "F2B233", "3E7A2E", "4E8A3A", 1f, .55f);
            C("bellpepper", "Bell pepper", "bell peppers", Yield.Pepper, Habit.Bush, "D93A2A", "3E7A2E", "4A8A3A", 1f, .42f);
            C("yellowpepper", "Yellow pepper", "yellow peppers", Yield.Pepper, Habit.Bush, "F2C233", "3E7A2E", "4A8A3A", 1f, .42f);
            C("chili", "Chili pepper", "chili peppers", Yield.Pepper, Habit.Bush, "C8261E", "3E7A2E", "4A8A3A", 1f, .38f, 2);
            C("eggplant", "Aubergine", "aubergines", Yield.Pepper, Habit.Bush, "4A2A5A", "5E7E3E", "5A7E5A", 1f, .46f, 1);
            C("strawberry", "Strawberry", "strawberries", Yield.Berry, Habit.Broad, "D9303A", "F2E6A0", "4E8A3A", 1f, .14f, 1);
            C("tomatillo", "Tomatillo", "tomatillos", Yield.Husk, Habit.Bush, "9EC65A", "D9D8A0", "5A8A3E", 1f, .5f);
            C("okra", "Okra", "okra pods", Yield.Pod, Habit.Bush, "6EA84A", "8EC06A", "5A8A3E", 1f, .55f, 7);
            C("corn", "Sweet corn", "ears of sweet corn", Yield.Cob, Habit.Tall, "F2D24A", "9CC06A", "5E9A48", 1f, .95f);
            C("paintedcorn", "Painted corn", "ears of painted corn", Yield.Cob, Habit.Tall, "B8483A", "D9C98A", "7E9A5A", 1f, .95f, 1);
            C("sunflower", "Sunflower", "sunflower heads", Yield.Flower, Habit.Tall, "F2B82E", "5A3A1E", "5E9A3E", 1f, .95f);
            C("blueberry", "Blueberry", "blueberries", Yield.Berry, Habit.Bush, "4A5A9A", "6A7AB8", "4E7E4A", 1f, .45f, 2);
            C("raspberry", "Raspberry", "raspberries", Yield.Berry, Habit.Bush, "C8304A", "E06A7A", "4E8A3E", 1f, .5f, 3);

            group = CropGroup.Gourds;
            C("pumpkin", "Pumpkin", "pumpkins", Yield.Gourd, Habit.Vine, "E8872E", "6E7A3E", "5E9A48", 1f, .2f);
            C("butternut", "Butternut squash", "butternut squashes", Yield.LongGourd, Habit.Vine, "E6B877", "C99A5A", "5E9A48", 1f, .2f, 2);
            C("zucchini", "Courgette", "courgettes", Yield.LongGourd, Habit.Vine, "3E6E3A", "6E9E5A", "5E9A48", 1f, .2f);
            C("cucumber", "Cucumber", "cucumbers", Yield.LongGourd, Habit.Vine, "4E8A3E", "9EC66A", "5E9A48", .85f, .2f, 1);
            C("watermelon", "Watermelon", "watermelons", Yield.Gourd, Habit.Vine, "3E7A3A", "9ECA6E", "5E9A48", 1.1f, .2f, 1);
            C("cantaloupe", "Cantaloupe", "cantaloupes", Yield.Gourd, Habit.Vine, "D9B77A", "A8875A", "5E9A48", .85f, .2f, 2);
            C("honeydew", "Honeydew", "honeydews", Yield.Gourd, Habit.Vine, "D9E6A8", "C2D290", "5E9A48", .85f, .2f, 3);
            C("acornsquash", "Acorn squash", "acorn squashes", Yield.Gourd, Habit.Vine, "2E4A34", "E8872E", "5E9A48", .8f, .2f, 4);
            C("spaghetti", "Spaghetti squash", "spaghetti squashes", Yield.LongGourd, Habit.Vine, "F2D26A", "E0BC52", "5E9A48", 1f, .2f, 3);
            C("bottlegourd", "Bottle gourd", "bottle gourds", Yield.LongGourd, Habit.Vine, "A8C87A", "C9DE9E", "5E9A48", 1f, .2f, 4);
            C("pattypan", "Pattypan squash", "pattypan squashes", Yield.Gourd, Habit.Vine, "F2E6A0", "E0CC70", "5E9A48", .85f, .2f, 5);
            C("ghostpumpkin", "Ghost pumpkin", "ghost pumpkins", Yield.Gourd, Habit.Vine, "EDE8DA", "7E8A5E", "5E9A48", 1f, .2f);

            group = CropGroup.Legumes;
            C("peas", "Garden peas", "pea pods", Yield.Pod, Habit.Bush, "6EAE4A", "F4F2EA", "6EA85A", 1f, .5f, 0);
            C("snowpeas", "Snow peas", "snow pea pods", Yield.Pod, Habit.Bush, "8CC05A", "F4F2EA", "6EA85A", 1f, .5f, 1);
            C("greenbeans", "Green beans", "green beans", Yield.Pod, Habit.Bush, "5E9E3A", "F4F2EA", "5A9444", 1f, .42f, 2);
            C("waxbeans", "Wax beans", "wax beans", Yield.Pod, Habit.Bush, "E8D25A", "F4F2EA", "5A9444", 1f, .42f, 2);
            C("purplebeans", "Purple beans", "purple beans", Yield.Pod, Habit.Bush, "6A3A7A", "C9A8D8", "5A8A4A", 1f, .42f, 2);
            C("broadbeans", "Broad beans", "broad bean pods", Yield.Pod, Habit.Bush, "7EAA4E", "F2F0EA", "6E9A6A", 1f, .55f, 3);
            C("runnerbeans", "Runner beans", "runner beans", Yield.Pod, Habit.Bush, "5E9A3A", "D9432E", "5A9444", 1f, .72f, 2);
            C("chickpeas", "Chickpeas", "chickpea pods", Yield.Pod, Habit.Bush, "A8B86A", "D8C8E8", "6E9A5A", 1f, .36f, 4);
            C("lentils", "Lentils", "lentil pods", Yield.Pod, Habit.Bush, "B8B87A", "D8D0EA", "7EA05A", 1f, .32f, 1);
            C("edamame", "Edamame", "edamame pods", Yield.Pod, Habit.Bush, "8EAE5A", "C9A8D8", "5E9444", 1f, .42f, 6);
            C("peanuts", "Peanuts", "peanuts", Yield.Pod, Habit.Bush, "D9B98A", "F2D24A", "5E9A48", 1f, .26f, 5);
            C("blackeyedpeas", "Black-eyed peas", "black-eyed pea pods", Yield.Pod, Habit.Bush, "C9C28A", "E8E0F0", "5E9444", 1f, .42f, 2);

            group = CropGroup.Grains;
            C("wheat", "Wheat", "wheat sheaves", Yield.Ear, Habit.Grass, "D9B45A", "B8923E", "8EAE5A", 1f, .68f, 0);
            C("barley", "Barley", "barley sheaves", Yield.Ear, Habit.Grass, "E2C77A", "CDAE5E", "8EB060", 1f, .64f, 1);
            C("oats", "Oats", "oat sheaves", Yield.Ear, Habit.Grass, "DCCB8A", "C2AE6E", "8EAE6A", 1f, .7f, 2);
            C("rye", "Rye", "rye sheaves", Yield.Ear, Habit.Grass, "B9A77A", "9E8A5E", "7E9E7A", 1f, .82f, 3);
            C("rice", "Rice", "rice sheaves", Yield.Ear, Habit.Grass, "D8C27A", "BCA25A", "7EAE5A", 1f, .6f, 4);
            C("millet", "Millet", "millet heads", Yield.Ear, Habit.Grass, "C9A04A", "A8843A", "8AAE5A", 1f, .64f, 5);
            C("sorghum", "Sorghum", "sorghum heads", Yield.Ear, Habit.Tall, "A8452E", "8A3424", "6E9A4E", 1f, .9f, 6);
            C("buckwheat", "Buckwheat", "buckwheat bunches", Yield.Ear, Habit.Herb, "F2EEE0", "5A3A2A", "6E9E4E", 1f, .45f, 7);
            C("quinoa", "Quinoa", "quinoa heads", Yield.Ear, Habit.Bush, "C8465A", "E07A8A", "6E9A4E", 1f, .62f, 8);
            C("flax", "Flax", "flax bundles", Yield.Ear, Habit.Grass, "7A9AD8", "C9B87A", "7EA86A", 1f, .55f, 9);

            group = CropGroup.Herbs;
            C("basil", "Basil", "basil bunches", Yield.Sprigs, Habit.Herb, "5EA83E", "F2F0E8", "5EA83E", 1f, .26f);
            C("mint", "Mint", "mint bunches", Yield.Sprigs, Habit.Herb, "5E9E4E", "C9A8D8", "5E9E4E", 1f, .26f);
            C("parsley", "Parsley", "parsley bunches", Yield.Sprigs, Habit.Frilly, "3E7A34", "5E9A48", "3E7A34", .9f, .2f, 2);
            C("coriander", "Coriander", "coriander bunches", Yield.Sprigs, Habit.Feathery, "6EAE4A", "F2EEEA", "6EAE4A", 1f, .28f);
            C("dill", "Dill", "dill bunches", Yield.Sprigs, Habit.Feathery, "7EAE5A", "E8D24A", "7EAE5A", 1f, .46f);
            C("chives", "Chives", "chive bunches", Yield.Sprigs, Habit.Quill, "5E9A48", "B87AB8", "5E9A48", 1f, .3f);
            C("rosemary", "Rosemary", "rosemary sprigs", Yield.Sprigs, Habit.Herb, "5E7E5A", "8EA8D8", "5E7E5A", 1f, .34f, 1);
            C("thyme", "Thyme", "thyme bunches", Yield.Sprigs, Habit.Herb, "7E9A6A", "D9A8C8", "7E9A6A", .8f, .16f, 1);
            C("sage", "Sage", "sage bunches", Yield.Sprigs, Habit.Herb, "8EA08A", "9A7AC8", "8EA08A", 1f, .26f);
            C("oregano", "Oregano", "oregano bunches", Yield.Sprigs, Habit.Herb, "6E9A4E", "E0B8D8", "6E9A4E", .9f, .2f);
            C("lavender", "Lavender", "lavender bunches", Yield.Spike, Habit.Herb, "8A6AC8", "6E54A8", "8E9E86", 1f, .36f, 1);

            // How many days each kind takes to ripen in wet soil, how many a plot gives, and when it grows well; a little
            // different for each crop. Every season, winter too, has crops of its own.
            var seasons = new Dictionary<string, string>
            {
                {"turnip","SpAuWi"}, {"carrot","SpSuAu"}, {"parsnip","AuWi"}, {"potato","SpSu"}, {"sweetpotato","Su"}, {"onion","SpSu"}, {"redonion","SpSu"},
                {"garlic","AuWi"}, {"ginger","Su"}, {"celeriac","Au"}, {"swede","AuWi"}, {"daikon","AuWi"},
                {"spinach","SpAuWi"}, {"kale","AuWi"}, {"chard","SpSuAu"}, {"celery","SuAu"}, {"leek","AuWi"}, {"fennel","SuAu"},
                {"cabbage","SpAuWi"}, {"savoy","AuWi"}, {"brussels","AuWi"}, {"collards","AuWi"},
                {"strawberry","SpSu"}, {"raspberry","SuAu"}, {"pumpkin","Au"}, {"ghostpumpkin","Au"}, {"zucchini","Su"}, {"cucumber","Su"},
                {"watermelon","Su"}, {"cantaloupe","Su"}, {"honeydew","Su"}, {"peas","Sp"}, {"snowpeas","SpAu"}, {"broadbeans","SpAu"},
                {"peanuts","Su"}, {"edamame","Su"}, {"wheat","SpAuWi"}, {"barley","SpAu"}, {"oats","SpAu"}, {"rye","AuWi"}, {"rice","Su"},
                {"millet","Su"}, {"sorghum","Su"}, {"buckwheat","SuAu"}, {"quinoa","SpSu"}, {"flax","SpSu"}, {"mint","SpSuAu"},
                {"parsley","SpAu"}, {"coriander","SpAu"}, {"dill","Su"}, {"chives","SpSuAu"}, {"rosemary","SpSuAuWi"}, {"thyme","SpSuAuWi"},
                {"sage","SpSuAu"}, {"oregano","Su"}, {"lavender","Su"},
            };
            string[] byGroup = { "SpAu", "SpAu", "SpAu", "Su", "SuAu", "SpSu", "SuAu", "SpSu" };
            int n = 0;
            foreach (CropSpec c in list)
            {
                n++;
                int k = n % 4;
                c.seasons = Parse(seasons.TryGetValue(c.id, out string when) ? when : byGroup[(int)c.group]);
                if (c.id == "turnip") { c.days = 1.5f; continue; }
                switch (c.group)
                {
                    case CropGroup.Roots: c.Takes(0f, c.size < .8f ? 6 : c.size > 1.1f ? 3 : 4); c.days = 2f + .5f * k; break;
                    case CropGroup.Leafy: c.Takes(0f, 4); c.days = 1.5f + .5f * (k % 3); break;
                    case CropGroup.Brassicas: c.Takes(0f, 3); c.days = 3f + .5f * (k % 3); break;
                    case CropGroup.Fruiting: c.Takes(0f, c.yield == Yield.Berry ? 8 : c.yield == Yield.Cob || c.yield == Yield.Flower ? 3 : 6); c.days = 3f + .5f * k; break;
                    case CropGroup.Gourds: c.Takes(0f, 2); c.days = 4f + .5f * k; break;
                    case CropGroup.Legumes: c.Takes(0f, 8); c.days = 3f + .5f * (k % 3); break;
                    case CropGroup.Grains: c.Takes(0f, 10); c.days = 3f + .5f * (k % 3); break;
                    default: c.Takes(0f, 5); c.days = 1.5f + .5f * (k % 3); break;
                }
            }
            return list;
        }
        static Seasons Parse(string when)
        {
            Seasons found = Seasons.None;
            if (when.Contains("Sp")) found |= Seasons.Spring;
            if (when.Contains("Su")) found |= Seasons.Summer;
            if (when.Contains("Au")) found |= Seasons.Autumn;
            if (when.Contains("Wi")) found |= Seasons.Winter;
            return found;
        }
        /// <summary>Quick crops show three stages; roots four; anything that flowers before it fruits, five.</summary>
        static int StageCount(CropSpec c) => c.yield switch
        {
            Yield.Legacy or Yield.Head or Yield.Bunch or Yield.Stalks => 3,
            Yield.Round or Yield.Long or Yield.Tuber or Yield.Bulb or Yield.Knob or Yield.Floret or Yield.Sprouts or Yield.Sprigs or Yield.Spike => 4,
            _ => 5,
        };

        // ---- The catalogue asset, and the icons for every item.
        [MenuItem("CozyQuest/Rebuild crop catalogue")]
        public static void RebuildCropsMenu() { LoadPalette(); BuildCropCatalog(); BuildItemIcons(); AssetDatabase.SaveAssets(); }
        static CropCatalog BuildCropCatalog()
        {
            if (!palette.ContainsKey(CraftMat)) CraftMaterials();
            Directory.CreateDirectory(CropFolder); Directory.CreateDirectory(CropIconFolder);
            var catalog = AssetDatabase.LoadAssetAtPath<CropCatalog>(CatalogPath);
            if (!catalog) { catalog = ScriptableObject.CreateInstance<CropCatalog>(); AssetDatabase.CreateAsset(catalog, CatalogPath); }
            // Meshes are refilled in place, by name, so anything already pointing at one keeps pointing at it.
            var kept = new Dictionary<string, Mesh>();
            foreach (Object sub in AssetDatabase.LoadAllAssetRepresentationsAtPath(CatalogPath)) if (sub is Mesh mesh) kept[mesh.name] = mesh;
            var used = new HashSet<string>();
            Mesh Keep(string name, Mesh mesh)
            {
                mesh.name = name; used.Add(name);
                if (kept.TryGetValue(name, out Mesh saved)) { Refill(saved, mesh); Object.DestroyImmediate(mesh); mesh = saved; EditorUtility.SetDirty(saved); }
                else { AssetDatabase.AddObjectToAsset(mesh, catalog); kept[name] = mesh; }
                mesh.colors32 = mesh.colors32; // four bytes a colour instead of sixteen
                // Stored quantised: a hundred crops' worth of meshes stays a reasonable size on disk.
                MeshUtility.SetMeshCompression(mesh, ModelImporterMeshCompression.Medium);
                return mesh;
            }
            var crops = new List<CropType>();
            foreach (CropSpec c in CropSpecs())
            {
                var crop = new CropType { id = c.id, title = c.title, plural = c.plural, group = c.group, growDays = c.days, harvest = c.harvest, seasons = c.seasons };
                if (c.yield == Yield.Legacy) Legacy(c, crop);
                else
                {
                    int count = StageCount(c);
                    crop.stages = new Mesh[count];
                    for (int stage = 0; stage < count; stage++)
                    {
                        // Stage 0 is the sprout; the rest grow towards the ripe plant, the one before it in flower.
                        float g = stage == 0 ? 0f : Mathf.Lerp(.42f, 1f, (stage - 1f) / Mathf.Max(1, count - 2));
                        bool flowering = count == 5 && stage == count - 2;
                        crop.stages[stage] = Keep(c.id + " plants " + (stage + 1), TileOf(c, (s, plant, rng) => Foliage(s, c, g, flowering, rng, plant)));
                    }
                    crop.produce = Keep(c.id + " produce", TileOf(c, (s, plant, rng) => ProduceOn(s, c, plant, rng)));
                    var one = new Sculpt(); Single(one, c);
                    crop.single = Keep(c.id + " single", one.Build(c.id + " single"));
                }
                crops.Add(crop);
            }
            foreach (var pair in kept) if (!used.Contains(pair.Key)) Object.DestroyImmediate(pair.Value, true);
            catalog.crops = crops.ToArray();
            BakeCropIcons(catalog);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            return catalog;
        }
        // The turnip, the beet and the cabbage were modelled first; they keep their own meshes and icons.
        static void Legacy(CropSpec c, CropType crop)
        {
            if (c.id == "turnip")
            {
                crop.stages = new Mesh[3];
                for (int i = 0; i < 3; i++) crop.stages[i] = AssetDatabase.LoadAssetAtPath<Mesh>(Root + "/Meshes/Meadow crop leaves " + (i + 1) + ".asset");
                crop.produce = AssetDatabase.LoadAssetAtPath<Mesh>(Root + "/Meshes/Meadow turnips.asset");
                crop.icon = AssetDatabase.LoadAssetAtPath<Sprite>(IconFolder + "/Turnip.png");
                return;
            }
            Crop old = c.id == "beet" ? Crop.Beet : Crop.Cabbage;
            crop.stages = new Mesh[3];
            for (int stage = 0; stage < 3; stage++)
            {
                int at = stage;
                crop.stages[stage] = SaveMesh("Meadow " + c.id + " leaves " + (stage + 1), TileOf(c, (s, plant, rng) =>
                {
                    var part = new Sculpt(); AddCropLeaves(part, old, at, plant + 1);
                    Mesh built = part.Build("part"); AppendMesh(s, built); Object.DestroyImmediate(built);
                }));
            }
            Mesh root = CropRoot(old);
            crop.produce = SaveMesh("Meadow " + c.plural, TileOf(c, (s, plant, rng) => AppendMesh(s, root)));
            Object.DestroyImmediate(root);
            crop.icon = AssetDatabase.LoadAssetAtPath<Sprite>(IconFolder + "/" + (old == Crop.Beet ? "Beet" : "Cabbage") + ".png");
        }
        // Four plants to a tile, as the turnips are; a vine or a gourd has the tile to itself.
        static Mesh TileOf(CropSpec c, Action<Sculpt, int, System.Random> plant)
        {
            var s = new Sculpt();
            bool alone = c.habit == Habit.Vine;
            int count = alone ? 1 : 4;
            for (int n = 0; n < count; n++)
            {
                Vector3 at = alone ? Vector3.zero : new Vector3(n < 2 ? -.28f : .28f, 0, n % 2 == 0 ? -.28f : .28f);
                float scale = alone ? 1f : .92f + .05f * n;
                var part = new Sculpt();
                plant(part, n, new System.Random(c.seed + n * 101));
                Mesh built = part.Build("part");
                s.place = Matrix4x4.TRS(at, Quaternion.Euler(0, n * 83f + c.seed % 40, 0), Vector3.one * scale);
                AppendMesh(s, built); Object.DestroyImmediate(built);
            }
            return s.Build(c.id);
        }
        static void BakeCropIcons(CropCatalog catalog)
        {
            Vector3 look = new Vector3(.6f * Mathf.Cos(25f * Mathf.Deg2Rad), -Mathf.Sin(25f * Mathf.Deg2Rad), .8f * Mathf.Cos(25f * Mathf.Deg2Rad));
            Quaternion view = Quaternion.LookRotation(look, Vector3.up);
            var camera = new GameObject("Icon camera") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<Camera>();
            camera.orthographic = true; camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.clear;
            camera.allowHDR = false; camera.allowMSAA = false; camera.nearClipPlane = .01f; camera.farClipPlane = 20f;
            var data = camera.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); data.renderPostProcessing = false; data.renderShadows = false;
            camera.transform.rotation = view;
            foreach (CropType crop in catalog.crops)
            {
                if (!crop.single) continue;
                var model = new GameObject(crop.id + " icon model") { hideFlags = HideFlags.HideAndDontSave }.transform;
                model.SetPositionAndRotation(IconStudio, view * Quaternion.AngleAxis(-18f, Vector3.forward) * Quaternion.AngleAxis(-22f, Vector3.right));
                var go = MeshObject("Produce", crop.single, Vector3.zero, Vector3.one, CraftMat, model);
                go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                Frame(camera, model);
                string path = CropIconFolder + "/" + crop.id + ".png";
                SaveIcon(camera, path, 128);
                crop.icon = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                Object.DestroyImmediate(model.gameObject);
            }
            Object.DestroyImmediate(camera.gameObject);
        }
        /// <summary>Every item's picture in one place, for the hotbar, the bag and the seed stall.</summary>
        static ItemIcons BuildItemIcons()
        {
            var icons = AssetDatabase.LoadAssetAtPath<ItemIcons>(ItemIconsPath);
            if (!icons) { Directory.CreateDirectory(CropFolder); icons = ScriptableObject.CreateInstance<ItemIcons>(); AssetDatabase.CreateAsset(icons, ItemIconsPath); }
            if (!AssetDatabase.LoadAssetAtPath<Sprite>(IconFolder + "/WateringCan.png") || !AssetDatabase.LoadAssetAtPath<Sprite>(IconFolder + "/FertiliserRich.png")) BakeIcons();
            BakeGoodsIcons(false);
            var names = new List<string>(IconNames);
            var sprites = names.ConvertAll(name => AssetDatabase.LoadAssetAtPath<Sprite>(IconFolder + "/" + name + ".png"));
            AddGoodsIcons(names, sprites);
            AddWeaponIcons(names, sprites);
            icons.names = names.ToArray();
            icons.sprites = sprites.ToArray();
            icons.crops = AssetDatabase.LoadAssetAtPath<CropCatalog>(CatalogPath);
            icons.fish = AssetDatabase.LoadAssetAtPath<FishCatalog>(FishCatalogPath);
            EditorUtility.SetDirty(icons);
            return icons;
        }

        // ---- Plants. One plant at the origin; local y -0.06 is the soil line.
        static Color Tint(Color c, float amount)
        {
            Color t = amount >= 0f ? Color.Lerp(c, Color.white, amount) : Color.Lerp(c, Color.black, -amount);
            t.a = c.a; return t;
        }
        static Vector3 Around(float angle) => new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
        static Func<float, float, Color> LeafPaint(Color leaf, float petiole, Color? stalk = null)
        {
            Color stem = stalk ?? Tint(leaf, .35f), vein = Tint(leaf, .3f), rim = Tint(leaf, -.18f), tip = Tint(leaf, -.26f);
            return (t, e) => t < petiole ? stem : e < .14f ? Color.Lerp(vein, leaf, (t - petiole) * .6f) : Color.Lerp(Color.Lerp(leaf, rim, e * e), tip, Mathf.Pow(t, 3f) * .6f);
        }
        // A small leaf in ten points: a folded diamond, both sides, for the many little leaves on bushes and herbs.
        static void Leaflet(Sculpt s, Vector3 at, Vector3 along, Vector3 face, float length, float width, Color color)
        {
            along.Normalize(); Vector3 side = Vector3.Cross(face, along).normalized; face = Vector3.Cross(along, side).normalized;
            Color edge = Tint(color, -.15f), rib = Tint(color, .2f);
            Vector3 left = at + along * length * .45f + side * width, right = at + along * length * .45f - side * width;
            Vector3 mid = at + along * length * .45f + face * width * .35f, tip = at + along * length;
            for (int back = 0; back < 2; back++)
            {
                int a = s.Point(at, rib), l = s.Point(left, edge), m = s.Point(mid, rib), r = s.Point(right, edge), t = s.Point(tip, edge);
                if (back == 0) { s.Triangle(a, m, l); s.Triangle(a, r, m); s.Triangle(l, m, t); s.Triangle(m, r, t); }
                else { s.Triangle(a, l, m); s.Triangle(a, m, r); s.Triangle(l, t, m); s.Triangle(m, t, r); }
            }
        }
        static void Sprout(Sculpt s, CropSpec c, System.Random rng)
        {
            var paint = LeafPaint(c.leaf, 0f);
            var foot = new Vector3(0, Soil, 0);
            if (c.habit == Habit.Grass || c.habit == Habit.Strap || c.habit == Habit.Quill || c.habit == Habit.Tall)
            {
                // Grasses and onions come up as a few fine blades.
                for (int i = 0; i < 3; i++)
                {
                    Vector3 dir = Around(i * 2.1f + Range(rng, -.3f, .3f));
                    var spine = Curve(foot, foot + Vector3.up * .06f + dir * .004f, foot + Vector3.up * .105f + dir * .03f, 5);
                    if (c.habit == Habit.Quill) s.Tube(spine, t => .004f * (1f - .6f * t), 5, t => paint(t, 0f), false);
                    else s.Leaf(spine, dir, t => .0075f * (1f - t * .7f), .1f, paint);
                }
                return;
            }
            // Two round seed leaves on a short stalk, and the first true leaf showing.
            var head = new Vector3(0, Soil + .055f, 0);
            s.Tube(new[]{ foot, (foot + head) * .5f + Vector3.right * .004f, head }, t => .0055f, 5, t => Tint(c.leaf, .35f), false);
            for (int i = 0; i < 2; i++)
            {
                Vector3 dir = Around(i * Mathf.PI + Range(rng, -.3f, .3f));
                s.Leaf(Curve(head, head + dir * .03f + Vector3.up * .025f, head + dir * .09f + Vector3.up * .02f, 5), Vector3.up, t => .032f * Arch(t, .6f), .3f, paint);
            }
            s.Leaf(Curve(head, head + Vector3.up * .04f, head + new Vector3(.015f, .075f, .02f), 5), Vector3.forward, t => .016f * Mathf.Sin(Mathf.PI * t), .2f, paint);
        }
        // g is how grown the plant is, from about 0.4 (young) to 1 (ripe); 0 is the sprout.
        static void Foliage(Sculpt s, CropSpec c, float g, bool flowering, System.Random rng, int plant)
        {
            if (g <= 0f) { Sprout(s, c, rng); return; }
            float t = Mathf.InverseLerp(.42f, 1f, g), h = c.height * g;
            int More(int few, int many) => Mathf.RoundToInt(Mathf.Lerp(few, many, t));
            switch (c.habit)
            {
                case Habit.Broad: Rosette(s, rng, c, More(4, 7), h, Mathf.Lerp(.84f, .7f, t), Mathf.Lerp(.42f, .6f, t), .15f, c.yield == Yield.Stalks ? .4f : .28f, 0f); break;
                case Habit.Frilly: Rosette(s, rng, c, More(5, 8), h, .64f, .56f, .16f, .2f, .32f); break;
                case Habit.Feathery: Fronds(s, rng, c, More(4, 7), h); break;
                case Habit.Strap: Blades(s, rng, c, More(4, 7), h, .016f, .6f); break;
                case Habit.Quill: Quills(s, rng, c, More(4, 7), h); break;
                case Habit.Vine: Vine(s, rng, c, More(2, 3), Mathf.Lerp(.6f, 1f, t)); break;
                case Habit.Bush: Bush(s, c, h, More(4, 7), plant); break;
                case Habit.Tall: Stalk(s, rng, c, h, More(4, 7)); break;
                case Habit.Herb: Mound(s, c, h, t, plant); break;
                case Habit.Grass: Clump(s, rng, c, h, t, plant); break;
            }
            if (flowering) Flowers(s, c, h, plant, rng);
        }
        // The flowering stage: blossoms where the crop will come, or a tassel or a closed bud at the top of a stalk.
        static void Flowers(Sculpt s, CropSpec c, float h, int plant, System.Random rng)
        {
            Color petal = c.yield switch
            {
                Yield.Pod => c.second, Yield.Berry => Hex("F6F2EA", .2f), Yield.Gourd or Yield.LongGourd => Hex("F2B82E", .3f),
                _ => c.id == "eggplant" ? Hex("B9A0D8", .2f) : Hex("F2D86A", .25f),
            };
            Color heart = Hex("E8B830", .3f);
            void Blossom(Vector3 at, Vector3 up, float size)
            {
                Vector3 side = Vector3.Cross(up, Mathf.Abs(up.y) < .9f ? Vector3.up : Vector3.right).normalized;
                for (int i = 0; i < 5; i++) Leaflet(s, at, Quaternion.AngleAxis(i * 72f, up) * side + up * .35f, up, size, size * .5f, petal);
                s.Blob(at + up * size * .12f, Vector3.one * size * .22f, 5, 3, rng, d => heart, .1f);
            }
            switch (c.habit)
            {
                case Habit.Bush:
                    foreach (var (at, dir) in Branches(c, h, 5, plant)) Blossom(at + dir * (.1f + h * .16f) + Vector3.up * .06f, (Vector3.up + dir * .4f).normalized, .03f + h * .03f);
                    break;
                case Habit.Broad:
                    for (int i = 0; i < 4; i++) Blossom(Around(i * 1.6f + .4f) * .09f + new Vector3(0, Soil + .09f, 0), Vector3.up, .028f);
                    break;
                case Habit.Vine:
                    for (int i = 0; i < 3; i++) Blossom(Around(i * 2.1f + .8f) * .22f + new Vector3(0, Soil + .06f, 0), (Vector3.up + Around(i * 2.1f + .8f) * .3f).normalized, .07f);
                    break;
                case Habit.Tall:
                    var top = new Vector3(.01f, Soil + h, .005f);
                    if (c.yield == Yield.Flower) s.Blob(top + Vector3.up * .03f, new Vector3(.045f, .035f, .045f), 8, 5, rng, d => Hex("6E9A44", .2f), .1f);
                    else for (int i = 0; i < 6; i++)
                        s.Tube(new[]{ top, top + Around(i * 1.05f) * .03f + Vector3.up * .08f, top + Around(i * 1.05f) * .08f + Vector3.up * .11f }, u => .003f, 3, u => Hex("C9A86A", .2f), false);
                    break;
                case Habit.Grass:
                    foreach (Vector3 tip in GrainTips(c, c.height, plant)) s.Blob(new Vector3(tip.x, Soil + (tip.y - Soil) * .95f, tip.z) + Vector3.up * .02f, new Vector3(.008f, .03f, .008f), 5, 3, rng, d => Tint(c.leaf, .2f), .1f);
                    break;
                case Habit.Herb:
                    foreach (var (_, tip) in HerbStems(c, c.height, 7, plant)) s.Blob(Vector3.Lerp(new Vector3(0, Soil, 0), tip, .95f), Vector3.one * .008f, 5, 3, rng, d => Tint(c.second, .3f), .1f);
                    break;
            }
        }
        // Leaves round the foot, rising and arching out. Frill waves the edge, for kale and endive.
        static void Rosette(Sculpt s, System.Random rng, CropSpec c, int count, float length, float rise, float reach, float width, float petiole, float frill)
        {
            var paint = LeafPaint(c.leaf, petiole, c.yield == Yield.Stalks ? c.main : (Color?)null);
            float spin = Range(rng, 0, 6.3f);
            for (int i = 0; i < count; i++)
            {
                float a = spin + i * Mathf.PI * 2f / count + Range(rng, -.25f, .25f), l = length * Range(rng, .82f, 1.1f), wave = Range(rng, 0f, 6f);
                Vector3 dir = Around(a), foot = new Vector3(0, Soil + .01f, 0) + dir * .012f;
                float up = rise * Range(rng, .9f, 1.1f), outward = reach * Range(rng, .85f, 1.15f);
                var arc = Curve(foot, foot + Vector3.up * (l * up * .78f) + dir * (l * .1f), foot + Vector3.up * (l * up) + dir * (l * outward), 7);
                s.Leaf(arc, (Vector3.up - dir * .4f).normalized,
                    t => t < petiole ? .006f : .006f + l * width * Arch((t - petiole) / (1f - petiole), .8f) * (1f + frill * Mathf.Sin((t - petiole) * 31f + wave)), .32f, paint);
            }
        }
        // Lacy fronds: carrot tops, fennel, dill, coriander.
        static void Fronds(Sculpt s, System.Random rng, CropSpec c, int count, float length)
        {
            var paint = LeafPaint(c.leaf, .28f);
            float spin = Range(rng, 0, 6.3f);
            for (int i = 0; i < count; i++)
            {
                float a = spin + i * Mathf.PI * 2f / count + Range(rng, -.3f, .3f), l = length * Range(rng, .82f, 1.1f);
                Vector3 dir = Around(a), foot = new Vector3(0, Soil + .005f, 0);
                var arc = Curve(foot, foot + Vector3.up * (l * .62f) + dir * (l * .06f), foot + Vector3.up * (l * .92f) + dir * (l * .42f), 8);
                s.Leaf(arc, (Vector3.up - dir * .3f).normalized, t => t < .28f ? .004f : l * .15f * Arch((t - .28f) / .72f, .6f) * (.3f + .7f * Mathf.Abs(Mathf.Sin(t * 34f))), .15f, paint);
            }
        }
        // Long, narrow leaves that arch over: garlic, leeks, ginger, and the blades under a grain.
        static void Blades(Sculpt s, System.Random rng, CropSpec c, int count, float length, float width, float droop)
        {
            var paint = LeafPaint(c.leaf, 0f);
            float spin = Range(rng, 0, 6.3f);
            for (int i = 0; i < count; i++)
            {
                float a = spin + i * Mathf.PI * 2f / count + Range(rng, -.3f, .3f), l = length * Range(rng, .8f, 1.1f), bend = droop * Range(rng, .6f, 1.3f);
                Vector3 dir = Around(a), foot = new Vector3(0, Soil, 0) + dir * .006f;
                var arc = Curve(foot, foot + Vector3.up * (l * .66f) + dir * (l * .08f), foot + Vector3.up * (l * (1f - bend * .38f)) + dir * (l * (.18f + bend * .42f)), 7);
                s.Leaf(arc, dir, t => width * (1f - .75f * t) + .002f, .25f, paint);
            }
        }
        // Hollow upright leaves: onions and chives.
        static void Quills(Sculpt s, System.Random rng, CropSpec c, int count, float length)
        {
            Color low = Tint(c.leaf, .25f);
            float spin = Range(rng, 0, 6.3f);
            for (int i = 0; i < count; i++)
            {
                float a = spin + i * Mathf.PI * 2f / count, l = length * Range(rng, .78f, 1.1f);
                Vector3 dir = Around(a), foot = new Vector3(0, Soil, 0) + dir * .005f;
                var spine = Curve(foot, foot + Vector3.up * (l * .6f) + dir * (l * .03f), foot + Vector3.up * l + dir * (l * .2f * Range(rng, .5f, 1.3f)), 6);
                s.Tube(spine, t => .0085f * (1f - .7f * t), 5, t => Color.Lerp(low, c.leaf, t), false);
            }
        }
        // Runners along the ground with broad leaves standing on their stalks: pumpkins, melons, cucumbers.
        static void Vine(Sculpt s, System.Random rng, CropSpec c, int runners, float reach)
        {
            var paint = LeafPaint(c.leaf, 0f); Color stem = Tint(c.leaf, .22f);
            float spin = Range(rng, 0, 6.3f), leafSize = .19f + c.size * .03f;
            void BigLeaf(Vector3 at, Vector3 dir, float size)
            {
                Vector3 top = at + Vector3.up * size * .8f + dir * size * .15f;
                s.Tube(new[]{ at, (at + top) * .5f + dir * .01f, top }, t => .005f, 4, t => stem, false);
                s.Leaf(Curve(top, top + dir * size * .5f + Vector3.up * size * .12f, top + dir * size + Vector3.down * size * .05f, 5), (Vector3.up - dir * .2f).normalized,
                    t => size * .5f * Arch(t * .9f + .1f, .5f) * (1f + .12f * Mathf.Sin(t * 22f)), .3f, paint);
            }
            for (int i = 0; i < 3; i++) BigLeaf(new Vector3(0, Soil, 0), Around(spin + i * 2.1f + .5f), leafSize * .9f);
            for (int r = 0; r < runners; r++)
            {
                float a = spin + r * Mathf.PI * 2f / runners;
                var spine = new Vector3[6];
                for (int k = 0; k < spine.Length; k++)
                {
                    float d = k / (float)(spine.Length - 1) * .5f * reach;
                    spine[k] = Around(a + Mathf.Sin(k * 1.3f + r) * .25f) * d + new Vector3(0, Soil + .012f, 0);
                }
                s.Tube(spine, t => .009f * (1f - .5f * t), 5, t => stem, false);
                for (int k = 1; k < spine.Length; k += 1)
                    BigLeaf(spine[k], Around(a + (k % 2 == 0 ? 1.2f : -1.2f)), leafSize * Mathf.Lerp(1f, .7f, k / 5f));
            }
        }
        // Where a bush carries its fruit or pods, the same for its leaves and for the produce hung on it.
        static List<(Vector3 at, Vector3 dir)> Branches(CropSpec c, float h, int count, int plant)
        {
            var rng = new System.Random(c.seed * 3 + plant * 17);
            var list = new List<(Vector3, Vector3)>();
            for (int k = 0; k < count; k++)
            {
                float t = .28f + .66f * k / Mathf.Max(1, count - 1);
                Vector3 dir = Around(k * 2.4f + Range(rng, -.3f, .3f));
                list.Add((new Vector3(0, Soil + h * t, 0) + dir * (.02f + .01f * k), dir));
            }
            return list;
        }
        static void Bush(Sculpt s, CropSpec c, float h, int count, int plant)
        {
            Color stem = Tint(c.leaf, .15f), leaf = c.leaf;
            var foot = new Vector3(0, Soil, 0); var top = new Vector3(0, Soil + h, 0);
            s.Tube(new[]{ foot, Vector3.Lerp(foot, top, .5f) + new Vector3(.01f, 0, 0), top }, t => .015f * (1f - .5f * t), 5, t => stem, false);
            float size = .075f + h * .13f;
            foreach (var (at, dir) in Branches(c, h, count, plant))
            {
                Vector3 tip = at + dir * (.1f + h * .16f) + Vector3.up * .04f;
                s.Tube(new[]{ at, (at + tip) * .5f + Vector3.up * .015f, tip }, t => .007f, 4, t => stem, false);
                for (int j = -1; j <= 1; j++)
                {
                    Vector3 way = Quaternion.AngleAxis(j * 42f, Vector3.up) * dir + Vector3.up * .15f;
                    Leaflet(s, tip, way, Vector3.up, size * (j == 0 ? 1.15f : .9f), size * .42f, Color.Lerp(leaf, Tint(leaf, .12f), (j + 1) * .5f));
                }
                Leaflet(s, (at + tip) * .5f, Quaternion.AngleAxis(70f, Vector3.up) * dir + Vector3.up * .3f, Vector3.up, size * .85f, size * .38f, leaf);
                Leaflet(s, (at + tip) * .5f, Quaternion.AngleAxis(-70f, Vector3.up) * dir + Vector3.up * .3f, Vector3.up, size * .75f, size * .34f, Tint(leaf, -.06f));
            }
            if (h > .5f) Leaflet(s, top, Vector3.up + Around(c.seed) * .3f, Around(c.seed + 1.5f), size, size * .4f, Tint(leaf, .1f));
        }
        // A tall stem with leaves up it: corn and sorghum with long straps, sunflowers and sprouts with broad ones.
        static void Stalk(Sculpt s, System.Random rng, CropSpec c, float h, int count)
        {
            Color stem = Tint(c.leaf, .12f); var paint = LeafPaint(c.leaf, 0f);
            var foot = new Vector3(0, Soil, 0); var top = new Vector3(.01f, Soil + h, .005f);
            bool broad = c.yield == Yield.Flower || c.yield == Yield.Sprouts;
            s.Tube(new[]{ foot, Vector3.Lerp(foot, top, .5f) + new Vector3(-.006f, 0, .004f), top }, t => (broad ? .024f : .021f) * (1f - .45f * t), 6, t => stem, true);
            float spin = Range(rng, 0, 6.3f);
            for (int k = 0; k < count; k++)
            {
                float t = .15f + .75f * k / Mathf.Max(1, count - 1), l = (broad ? .22f : .44f) * Mathf.Lerp(1f, .7f, t) * (h / .9f + .2f);
                Vector3 at = Vector3.Lerp(foot, top, t), dir = Around(spin + k * (broad ? 2.4f : Mathf.PI) + Range(rng, -.2f, .2f));
                if (broad)
                    s.Leaf(Curve(at, at + dir * l * .4f + Vector3.up * l * .3f, at + dir * l + Vector3.up * l * .05f, 6), (Vector3.up - dir * .3f).normalized,
                        u => l * .38f * Arch(u * .9f + .1f, .6f), .3f, paint);
                else
                    s.Leaf(Curve(at, at + dir * l * .3f + Vector3.up * l * .5f, at + dir * l * .85f + Vector3.up * l * .15f, 7), (dir + Vector3.up * .3f).normalized,
                        u => .04f * (1f - .7f * u) + .005f, .25f, paint);
            }
            if (c.yield == Yield.Sprouts)
                for (int i = 0; i < 5; i++)
                {
                    Vector3 dir = Around(spin + i * 1.26f);
                    s.Leaf(Curve(top, top + dir * .05f + Vector3.up * .06f, top + dir * .13f + Vector3.up * .05f, 5), (Vector3.up - dir * .3f).normalized, u => .045f * Arch(u, .6f), .35f, paint);
                }
        }
        // Where an herb's stems end, shared by its leaves and the flowers that are picked.
        static List<(Vector3 foot, Vector3 tip)> HerbStems(CropSpec c, float h, int count, int plant)
        {
            var rng = new System.Random(c.seed * 5 + plant * 29);
            var list = new List<(Vector3, Vector3)>();
            for (int i = 0; i < count; i++)
            {
                Vector3 dir = Around(i * 2.4f + Range(rng, -.3f, .3f));
                float lean = Range(rng, .15f, .55f);
                Vector3 foot = new Vector3(0, Soil, 0) + dir * .01f;
                list.Add((foot, foot + Vector3.up * h * Range(rng, .78f, 1.05f) + dir * h * lean * .55f));
            }
            return list;
        }
        static void Mound(Sculpt s, CropSpec c, float h, float grown, int plant)
        {
            bool ripe = grown >= .99f;
            Color stem = Tint(c.leaf, -.1f);
            bool needles = c.variant == 1;
            float size = .034f + h * .15f;
            var stems = HerbStems(c, h, 7, plant);
            for (int i = 0; i < Mathf.RoundToInt(Mathf.Lerp(5, stems.Count, grown)); i++)
            {
                var (foot, tip) = stems[i];
                if (!ripe) tip = Vector3.Lerp(foot, tip, Mathf.Lerp(.75f, 1f, grown));
                Vector3 dir = Vector3.ProjectOnPlane(tip - foot, Vector3.up).normalized;
                if (dir.sqrMagnitude < .1f) dir = Vector3.forward;
                var spine = Curve(foot, foot + Vector3.up * (tip.y - foot.y) * .55f + dir * .01f, tip, 5);
                s.Tube(spine, t => .0045f, 4, t => stem, false);
                Vector3 side = Vector3.Cross(Vector3.up, dir);
                for (int k = 1; k <= 3; k++)
                    foreach (float sign in new[]{ -1f, 1f })
                    {
                        Vector3 at = Vector3.Lerp(foot, tip, .3f + .23f * k);
                        float scale = Mathf.Lerp(1f, .65f, k / 3f);
                        Leaflet(s, at, side * sign + Vector3.up * .45f + dir * .2f, Vector3.up, size * scale, needles ? size * .08f : size * .38f * scale, Color.Lerp(c.leaf, Tint(c.leaf, .1f), k / 3f));
                    }
            }
        }
        // Where a grain's stems end, shared by the stems and the ears on them.
        static List<Vector3> GrainTips(CropSpec c, float h, int plant)
        {
            var rng = new System.Random(c.seed * 7 + plant * 13);
            var tips = new List<Vector3>();
            for (int i = 0; i < 6; i++)
            {
                float a = i * 2.4f + Range(rng, -.4f, .4f), r = Range(rng, .02f, .08f);
                tips.Add(Around(a) * r + new Vector3(0, Soil + h * Range(rng, .86f, 1f), 0));
            }
            return tips;
        }
        static void Clump(Sculpt s, System.Random rng, CropSpec c, float h, float grown, int plant)
        {
            bool ripe = grown >= .99f;
            Blades(s, rng, c, ripe ? 6 : 4, h * .6f, .017f, .9f);
            Color stem = ripe ? Color.Lerp(c.leaf, c.main, .45f) : Tint(c.leaf, .1f);
            foreach (Vector3 tip in GrainTips(c, c.height, plant))
            {
                Vector3 end = new Vector3(tip.x, Soil + (tip.y - Soil) * (h / c.height), tip.z);
                Vector3 foot = new Vector3(tip.x * .2f, Soil, tip.z * .2f);
                s.Tube(new[]{ foot, Vector3.Lerp(foot, end, .5f), end }, t => .0042f, 4, t => stem, false);
            }
        }

        // ---- What is picked, placed on the plant.
        static void ProduceOn(Sculpt s, CropSpec c, int plant, System.Random rng)
        {
            // Seen from the game camera a real-sized tomato is a speck, so what is picked is drawn larger on the plant, as
            // the turnip's root is.
            float boost = c.yield switch
            {
                Yield.Fruit or Yield.Pepper or Yield.Berry or Yield.Husk or Yield.Pod => 1.55f,
                Yield.Ear or Yield.Sprigs or Yield.Spike or Yield.Sprouts => 1.4f,
                Yield.Long or Yield.Tuber or Yield.Gourd or Yield.LongGourd => 1.3f,
                Yield.Cob or Yield.Flower or Yield.Bulb => 1.2f,
                _ => 1.1f,
            };
            Matrix4x4 at(Vector3 p, Quaternion q) => Matrix4x4.TRS(p, q, Vector3.one * boost);
            switch (c.yield)
            {
                case Yield.Pod: case Yield.Fruit: case Yield.Pepper: case Yield.Berry: case Yield.Husk:
                    if (c.variant == 5 && c.yield == Yield.Pod)
                    {
                        // Peanuts ripen under the soil: a few dug up at the foot.
                        for (int i = 0; i < 3; i++) Item(s, c, at(Around(i * 2.1f) * .05f + new Vector3(0, Soil + .008f, 0), Quaternion.Euler(0, i * 60f, 80f)), rng);
                        return;
                    }
                    if (c.habit == Habit.Broad)
                    {
                        // Strawberries hang at the edge of the leaves, down on the soil.
                        for (int i = 0; i < 4; i++) Item(s, c, at(Around(i * 1.6f + .4f) * .1f + new Vector3(0, Soil + .035f, 0), Quaternion.Euler(Range(rng, -20f, 20f), 0, Range(rng, -20f, 20f))), rng);
                        return;
                    }
                    int hung = 0;
                    foreach (var (branch, dir) in Branches(c, c.height, 7, plant))
                    {
                        if (hung++ % 2 == 1 && c.yield != Yield.Pod) continue;
                        Vector3 p = branch + dir * (.05f + c.height * .05f);
                        Quaternion turn = Quaternion.AngleAxis(Range(rng, -15f, 15f), dir) * Quaternion.LookRotation(dir);
                        Item(s, c, at(p, turn), rng);
                    }
                    return;
                case Yield.Cob:
                    Vector3 stalk = new Vector3(.01f * .5f, Soil + c.height * .5f, 0);
                    Item(s, c, at(stalk + Around(c.seed) * .015f, Quaternion.AngleAxis(-28f, Vector3.Cross(Vector3.up, Around(c.seed))) * Quaternion.identity), rng);
                    return;
                case Yield.Flower:
                    Vector3 top = new Vector3(.01f, Soil + c.height, .005f);
                    Vector3 face = Around(c.seed + plant * 1.7f);
                    Item(s, c, at(top + face * .02f + Vector3.down * .02f, Quaternion.LookRotation(face + Vector3.down * .35f)), rng);
                    return;
                case Yield.Ear:
                    if (c.habit == Habit.Grass) foreach (Vector3 tip in GrainTips(c, c.height, plant)) Item(s, c, at(tip, Quaternion.Euler(Range(rng, -10f, 10f), Range(rng, 0, 360f), 0)), rng);
                    else if (c.habit == Habit.Herb) foreach (var (_, tip) in HerbStems(c, c.height, 7, plant)) Item(s, c, at(tip, Quaternion.identity), rng);
                    else if (c.habit == Habit.Bush) foreach (var (branch, dir) in Branches(c, c.height, 7, plant)) Item(s, c, at(branch + dir * .08f + Vector3.up * .05f, Quaternion.identity), rng);
                    else Item(s, c, at(new Vector3(.01f, Soil + c.height, .005f), Quaternion.identity), rng);
                    return;
                case Yield.Sprigs: case Yield.Spike:
                    if (c.habit == Habit.Herb) foreach (var (_, tip) in HerbStems(c, c.height, 7, plant)) Item(s, c, at(tip, Quaternion.identity), rng);
                    else for (int i = 0; i < 5; i++) Item(s, c, at(Around(i * 2.4f) * .05f + new Vector3(0, Soil + c.height * Range(rng, .75f, 1f), 0), Quaternion.identity), rng);
                    return;
                case Yield.Sprouts:
                    for (int k = 0; k < 9; k++)
                    {
                        float y = Soil + .08f + (c.height - .12f) * k / 9f;
                        Item(s, c, at(Around(k * 2.4f) * .026f + new Vector3(.01f * (y - Soil) / c.height, y, .005f * (y - Soil) / c.height), Quaternion.LookRotation(Around(k * 2.4f))), rng);
                    }
                    return;
                case Yield.Tuber:
                    for (int i = 0; i < 3; i++) Item(s, c, at(Around(i * 2.1f + .3f) * .06f + new Vector3(0, Soil + .006f, 0), Quaternion.Euler(0, i * 70f, 0)), rng);
                    return;
                case Yield.Gourd: case Yield.LongGourd:
                    Item(s, c, at(new Vector3(.16f, Soil + .01f, -.1f), Quaternion.Euler(0, 30f, 0)), rng);
                    if (c.size < 1.05f) Item(s, c, at(new Vector3(-.2f, Soil + .01f, .16f), Quaternion.Euler(0, -70f, 0)), rng);
                    return;
                case Yield.Bulb:
                    Item(s, c, at(new Vector3(0, Soil - .015f, 0), Quaternion.identity), rng);
                    return;
                default:
                    Item(s, c, at(new Vector3(0, Soil, 0), Quaternion.identity), rng);
                    return;
            }
        }
        // One of it alone, for its icon and for lying on the ground: roots keep a tuft of leaf, herbs and grains are tied in a bunch.
        static void Single(Sculpt s, CropSpec c)
        {
            var rng = new System.Random(c.seed);
            switch (c.yield)
            {
                case Yield.Round: case Yield.Long: case Yield.Bulb: case Yield.Knob:
                    Item(s, c, Matrix4x4.identity, rng);
                    Tuft(s, c, rng);
                    return;
                case Yield.Ear: case Yield.Sprigs: case Yield.Spike:
                    // A small bunch, tied round the stems.
                    // Each herb keeps its own leaf: broad for basil and sage, needles for rosemary and thyme, fine for dill
                    // and coriander, and chives are only their hollow stems.
                    bool tubes = c.habit == Habit.Quill, needles = c.habit == Habit.Herb && c.variant == 1;
                    float leafLength = c.habit == Habit.Herb && !needles ? .045f * c.size : .03f;
                    float leafWidth = needles ? .004f : c.habit == Habit.Herb ? .017f * c.size : c.habit == Habit.Feathery ? .005f : .012f;
                    Color stem = c.yield == Yield.Ear ? Color.Lerp(c.leaf, c.main, .6f) : tubes ? c.main : Tint(c.leaf, -.1f);
                    for (int i = 0; i < 7; i++)
                    {
                        Vector3 lean = Around(i * 2.4f) * (.012f + .006f * (i % 3));
                        Vector3 foot = lean * .4f, tip = new Vector3(0, .2f + .03f * (i % 2), 0) + lean * 3f;
                        s.place = Matrix4x4.identity;
                        s.Tube(new[]{ foot, Vector3.Lerp(foot, tip, .5f), tip }, t => tubes ? .0045f : .003f, tubes ? 5 : 4, t => stem, false);
                        if (c.yield == Yield.Sprigs && !tubes)
                            for (int k = 1; k <= 3; k++) foreach (float sign in new[]{ -1f, 1f })
                            {
                                Vector3 at = Vector3.Lerp(foot, tip, .25f + .22f * k), side = Vector3.Cross(Vector3.up, lean.normalized) * sign;
                                Leaflet(s, at, side + Vector3.up * .5f, Vector3.up, leafLength * Mathf.Lerp(1f, .7f, k / 3f), leafWidth, c.main);
                            }
                        Item(s, c, Matrix4x4.Translate(tip), rng);
                    }
                    s.place = Matrix4x4.identity;
                    s.Lathe(new[]{ new Vector2(.02f, .05f), new Vector2(.024f, .055f), new Vector2(.024f, .07f), new Vector2(.02f, .075f) }, 10, (t, a) => Hex("B08A5A", .1f));
                    return;
                case Yield.Head: case Yield.Floret: case Yield.Bunch: case Yield.Stalks: case Yield.Tuber: case Yield.Sprouts:
                    if (c.yield == Yield.Tuber && c.variant == 0)
                        for (int i = 0; i < 2; i++) Item(s, c, Matrix4x4.TRS(new Vector3(i * .07f - .035f, 0, i * .03f), Quaternion.Euler(0, i * 50f, i * 10f), Vector3.one * (1f - .15f * i)), rng);
                    else if (c.yield == Yield.Sprouts)
                        for (int i = 0; i < 3; i++) Item(s, c, Matrix4x4.TRS(Around(i * 2.1f) * .025f + Vector3.up * .02f, Quaternion.LookRotation(Around(i * 2.1f + 1f)), Vector3.one * 1.3f), rng);
                    else Item(s, c, Matrix4x4.identity, rng);
                    return;
                case Yield.Cob:
                    Item(s, c, Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0, 0, -60f), Vector3.one), rng);
                    return;
                case Yield.Flower:
                    Item(s, c, Matrix4x4.TRS(Vector3.zero, Quaternion.LookRotation(new Vector3(.3f, .5f, -1f)), Vector3.one), rng);
                    return;
                case Yield.Pod:
                    // Two or three pods together, one split to show what is inside.
                    for (int i = 0; i < 3; i++) Item(s, c, Matrix4x4.TRS(new Vector3(i * .018f - .018f, 0, i * .01f), Quaternion.Euler(0, i * 25f - 25f, 90f - i * 12f), Vector3.one), rng);
                    return;
                case Yield.Berry:
                    if (c.variant == 0) Item(s, c, Matrix4x4.identity, rng);
                    else for (int i = 0; i < 3; i++) Item(s, c, Matrix4x4.TRS(new Vector3(i * .03f - .03f, 0, (i % 2) * .02f), Quaternion.Euler(0, i * 50f, 0), Vector3.one * 1.2f), rng);
                    return;
                default:
                    Item(s, c, Matrix4x4.identity, rng);
                    return;
            }
        }
        // A few short leaves where a root was cut from its top.
        static void Tuft(Sculpt s, CropSpec c, System.Random rng)
        {
            s.place = Matrix4x4.identity;
            float top = c.yield == Yield.Long ? .026f * c.size : c.yield == Yield.Bulb ? .16f * (c.variant == 2 ? 1.3f : 1f) * c.size : c.yield == Yield.Knob ? .12f * c.size : .09f * c.size;
            var foot = new Vector3(0, top, 0);
            var paint = LeafPaint(c.leaf, .3f);
            for (int i = 0; i < 4; i++)
            {
                Vector3 dir = Around(i * 1.7f + Range(rng, -.2f, .2f));
                if (c.yield == Yield.Bulb && c.habit == Habit.Quill)
                    s.Tube(Curve(foot, foot + Vector3.up * .05f, foot + Vector3.up * .1f + dir * .04f, 4), t => .006f * (1f - .6f * t), 5, t => Tint(c.leaf, .1f), false);
                else if (c.habit == Habit.Feathery)
                    s.Leaf(Curve(foot, foot + Vector3.up * .06f + dir * .01f, foot + Vector3.up * .11f + dir * .05f, 6), (Vector3.up - dir * .3f).normalized,
                        t => t < .3f ? .003f : .02f * Arch((t - .3f) / .7f, .6f) * (.25f + .75f * Mathf.Abs(Mathf.Sin(t * 30f))), .1f, paint);
                else
                    s.Leaf(Curve(foot, foot + Vector3.up * .05f + dir * .01f, foot + Vector3.up * .09f + dir * .05f, 5), (Vector3.up - dir * .4f).normalized,
                        t => t < .3f ? .003f : .003f + .022f * Arch((t - .3f) / .7f, .7f), .3f, paint);
            }
        }

        // ---- The produce itself, built at `place`: roots, heads and gourds sit with their soil line at the origin; fruit
        // and pods hang from it; ears, flowers and herb tips sit on it.
        static void Item(Sculpt s, CropSpec c, Matrix4x4 place, System.Random rng)
        {
            s.place = place;
            float z = c.size;
            Color main = c.main, second = c.second, leafy = c.leaf;
            switch (c.yield)
            {
                case Yield.Round:
                {
                    var p = new[]{ V(0,-.25f), V(.004f,-.22f), V(.009f,-.18f), V(.02f,-.14f), V(.036f,-.1f), V(.06f,-.065f), V(.081f,-.035f), V(.093f,-.005f),
                        V(.094f,.02f), V(.085f,.045f), V(.064f,.068f), V(.036f,.085f), V(.014f,.093f), V(0,.096f) };
                    if (c.variant == 1) p = new[]{ V(0,-.2f), V(.004f,-.16f), V(.012f,-.12f), V(.04f,-.09f), V(.07f,-.06f), V(.088f,-.025f), V(.092f,.01f), V(.085f,.045f), V(.06f,.075f), V(.03f,.09f), V(0,.094f) };
                    for (int i = 0; i < p.Length; i++) p[i] *= z;
                    float topY = p[p.Length - 1].y;
                    s.Lathe(p, 12, (t, a) =>
                    {
                        float h = Mathf.InverseLerp(-.07f * z, topY, p[Mathf.RoundToInt(t * (p.Length - 1))].y);
                        return Shade(Color.Lerp(second, main, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.35f, .8f, h))), 1f + .045f * Mathf.Sin(a * 7f));
                    }, c.variant == 2 ? .14f : .035f, c.seed);
                    if (c.variant == 2) for (int i = 0; i < 6; i++)
                    {
                        Vector3 dir = Around(i * 1.05f);
                        s.Tube(new[]{ dir * .05f * z + Vector3.down * .04f * z, dir * .08f * z + Vector3.down * .09f * z, dir * .07f * z + Vector3.down * .14f * z }, t => .005f * (1f - t), 4, t => second, false);
                    }
                    s.Lathe(new[]{ V(.02f * z, topY - .01f), V(.012f * z, topY + .012f), V(0, topY + .016f) }, 8, (t, a) => Tint(leafy, .2f));
                    return;
                }
                case Yield.Long:
                {
                    float L = .24f * z, R = .032f * z;
                    var p = new[]{ V(0,-L), V(R*.08f,-L*.95f), V(R*.3f,-L*.76f), V(R*.56f,-L*.5f), V(R*.8f,-L*.25f), V(R*.97f,-.02f*z), V(R,.006f*z), V(R*.8f,.018f*z), V(R*.4f,.024f*z), V(0,.026f*z) };
                    s.Lathe(p, 10, (t, a) => t > .7f && c.variant == 1 ? Color.Lerp(main, second, (t - .7f) / .3f) : Shade(main, 1f + .07f * Mathf.Sin(t * 60f)), .04f, c.seed);
                    return;
                }
                case Yield.Tuber:
                {
                    if (c.variant == 1)
                    {
                        // Ginger: a knobbly hand of joints.
                        Vector3 prev = Vector3.zero;
                        for (int i = 0; i < 4; i++)
                        {
                            Vector3 next = prev + new Vector3(.03f, i % 2 == 0 ? .008f : -.004f, (i % 2 == 0 ? 1 : -1) * .012f) * z;
                            s.Blob(next, new Vector3(.024f, .018f, .02f) * z, 8, 5, rng, d => Color.Lerp(main, second, .5f + .5f * d.y), .15f);
                            prev = next;
                        }
                        return;
                    }
                    Vector3 r = c.variant == 2 ? new Vector3(.075f, .032f, .034f) : new Vector3(.05f, .036f, .042f);
                    s.Blob(Vector3.zero, r * z, 10, 7, rng, d => Color.Lerp(main, second, Mathf.PerlinNoise(d.x * 3f + 5f, d.z * 3f + d.y * 2f) * .6f), .12f);
                    return;
                }
                case Yield.Bulb:
                {
                    float r = .07f * z, tall = c.variant == 2 ? 1.3f : c.variant == 3 ? .75f : 1f;
                    if (c.variant == 3) r *= 1.2f;
                    var p = new[]{ V(0,-.004f), V(r*.35f,0), V(r*.8f,.02f*tall), V(r,.055f*tall), V(r*.95f,.085f*tall), V(r*.6f,.115f*tall), V(r*.22f,.135f*tall), V(r*.14f,.16f*tall), V(0,.165f*tall) };
                    for (int i = 0; i < p.Length; i++) p[i].y *= z;
                    s.Lathe(p, 12, (t, a) => t > .75f ? second : Shade(main, 1f + .06f * Mathf.Sin(a * (c.variant == 1 ? 5f : 12f))), c.variant == 1 ? .1f : .03f, c.seed);
                    if (c.variant == 3)
                        for (int i = 0; i < 4; i++)
                            s.Tube(new[]{ new Vector3(0, .12f * tall * z, 0), Around(i * 1.6f) * .015f + Vector3.up * .17f * z, Around(i * 1.6f) * .03f + Vector3.up * .22f * z }, t => .009f, 5, t => second, false);
                    for (int i = 0; i < 5; i++)
                        s.Tube(new[]{ Vector3.zero, Around(i * 1.3f) * .015f + Vector3.down * .01f, Around(i * 1.3f) * .03f + Vector3.down * .015f }, t => .0018f, 3, t => Hex("E8DDBE"), false);
                    return;
                }
                case Yield.Head:
                {
                    Color heart = second, body = main, rim = Tint(main, -.15f);
                    Vector3 r = c.variant == 1 ? new Vector3(.055f, .12f, .055f) : new Vector3(.095f, .085f, .095f);
                    var centre = new Vector3(0, r.y * .95f, 0) * z;
                    s.Blob(centre, r * z, 12, 8, rng, d => Color.Lerp(body, heart, Mathf.Clamp01(d.y)), .05f);
                    int wraps = c.variant == 1 ? 6 : 5;
                    for (int i = 0; i < wraps; i++)
                    {
                        Vector3 dir = Around(i * Mathf.PI * 2f / wraps + .3f);
                        var spine = c.variant == 1
                            ? Curve(centre + dir * .04f * z + Vector3.down * .1f * z, centre + dir * .075f * z, centre + dir * .045f * z + Vector3.up * .13f * z, 7)
                            : Curve(centre + dir * .09f * z + Vector3.down * .06f * z, centre + dir * .13f * z + Vector3.up * .06f * z, centre + dir * .03f * z + Vector3.up * .1f * z, 7);
                        float frill = c.variant == 2 || c.habit == Habit.Frilly ? .3f : .05f;
                        s.Leaf(spine, (dir + Vector3.up * .5f).normalized, t => (c.variant == 1 ? .05f : .08f) * z * Arch(t * .92f + .04f, .55f) * (1f + frill * Mathf.Sin(t * 37f)), -.4f,
                            (t, e) => e < .16f ? Tint(heart, .1f) : Color.Lerp(body, rim, e));
                    }
                    return;
                }
                case Yield.Bunch:
                {
                    int count = 7;
                    for (int i = 0; i < count; i++)
                    {
                        Vector3 dir = Around(i * 2.4f + .2f); float l = (.16f + .03f * (i % 3)) * z;
                        var spine = Curve(dir * .006f, dir * .02f + Vector3.up * l * .5f, dir * l * .35f + Vector3.up * l, 7);
                        float frill = c.variant == 1 ? .35f : c.variant == 2 ? .6f : .04f;
                        float width = c.variant == 2 ? .04f : .06f;
                        s.Leaf(spine, (dir + Vector3.up * .2f).normalized, t => t < .2f ? .004f : width * z * Arch((t - .2f) / .8f, .7f) * (1f + frill * Mathf.Sin(t * (c.variant == 2 ? 18f : 34f))), .3f,
                            (t, e) => t < .2f ? Tint(second, .2f) : e < .12f ? Tint(main, .25f) : Color.Lerp(main, Tint(main, -.15f), e * e));
                    }
                    return;
                }
                case Yield.Stalks:
                {
                    if (c.variant == 4)
                    {
                        // A leek: one tall white shank, greening towards a fan of flat leaves.
                        s.Lathe(new[]{ V(0,-.03f), V(.018f,-.028f), V(.022f,0), V(.021f,.12f), V(.019f,.18f), V(0,.19f) }, 10, (t, a) => Color.Lerp(main, second, Mathf.SmoothStep(0, 1, (t - .5f) * 2f)));
                        for (int i = 0; i < 4; i++)
                        {
                            Vector3 dir = Around(i * Mathf.PI * .5f + .3f) * (i % 2 == 0 ? 1f : -1f);
                            s.Leaf(Curve(Vector3.up * .17f, Vector3.up * .26f + dir * .01f, Vector3.up * .32f + dir * .08f, 6), dir, t => .016f * (1f - .6f * t) + .002f, .3f, (t, e) => Color.Lerp(second, Tint(second, -.1f), t));
                        }
                        return;
                    }
                    int count = c.variant == 3 ? 7 : 6;
                    Color[] rainbow = { Hex("D9463A", .35f), Hex("F2C23A", .35f), Hex("F28A3A", .35f), Hex("E8E0C8", .35f), Hex("C23A6A", .35f) };
                    for (int i = 0; i < count; i++)
                    {
                        Vector3 dir = Around(i * 2.4f); float l = (.22f + .03f * (i % 3)) * z;
                        Color stalk = c.variant == 1 ? rainbow[i % rainbow.Length] : main;
                        var spine = Curve(dir * .008f, dir * .02f + Vector3.up * l * .5f, dir * l * .3f + Vector3.up * l, 7);
                        if (c.variant == 2)
                            s.Leaf(spine, dir, t => t < .5f ? .014f + .01f * t : .05f * Arch((t - .5f) * 2f, .6f) + .01f, .5f, (t, e) => t < .5f ? stalk : e < .15f ? Tint(second, .3f) : second);
                        else if (c.variant == 3)
                        {
                            s.Tube(spine, t => .008f * (1f - .3f * t), 5, t => Color.Lerp(Tint(main, .2f), main, t), false);
                            Leaflet(s, spine[6], dir + Vector3.up, Vector3.up, .05f, .018f, second);
                        }
                        else
                        {
                            s.Tube(new[]{ spine[0], spine[2], spine[3] }, t => .006f, 5, t => stalk, false);
                            s.Leaf(new[]{ spine[3], spine[4], spine[5], spine[6] }, (Vector3.up - dir * .3f).normalized, t => .045f * Arch(t * .85f + .15f, .6f) * (1f + .1f * Mathf.Sin(t * 30f)), .3f,
                                (t, e) => e < .14f ? Tint(stalk, .1f) : Color.Lerp(second, Tint(second, -.2f), e * e));
                        }
                    }
                    return;
                }
                case Yield.Floret:
                {
                    s.Lathe(new[]{ V(0,0), V(.03f,0), V(.026f,.05f), V(.034f,.085f), V(0,.09f) }, 8, (t, a) => Tint(leafy, .35f));
                    var head = new Vector3(0, .1f * z, 0);
                    for (int i = 0; i < 16; i++)
                    {
                        float polar = Mathf.Acos(1f - (i + .5f) / 16f), around = i * 2.4f;
                        Vector3 d = new Vector3(Mathf.Sin(polar) * Mathf.Cos(around), Mathf.Cos(polar), Mathf.Sin(polar) * Mathf.Sin(around));
                        Vector3 p = head + Vector3.Scale(d, new Vector3(.07f, .045f, .07f)) * z;
                        Color tone = Shade(main, .92f + .12f * (i % 3) / 2f);
                        if (c.variant == 1)
                        {
                            s.place = place * Matrix4x4.TRS(p, Quaternion.FromToRotation(Vector3.up, d), Vector3.one * z);
                            s.Lathe(new[]{ V(0,-.005f), V(.02f,0), V(.012f,.018f), V(0,.034f) }, 6, (t, a) => Color.Lerp(tone, second, t));
                            s.place = place;
                        }
                        else s.Blob(p, Vector3.one * .03f * z, 7, 5, rng, dd => Color.Lerp(Shade(tone, .85f), tone, dd.y * .5f + .5f), .18f);
                    }
                    return;
                }
                case Yield.Sprouts:
                    s.Blob(new Vector3(0, 0, .016f), new Vector3(.017f, .017f, .017f) * z, 8, 6, rng, d => Color.Lerp(main, second, Mathf.Abs(Mathf.Sin(d.x * 6f + d.y * 4f))), .06f);
                    return;
                case Yield.Knob:
                {
                    var centre = new Vector3(0, .058f, 0) * z;
                    s.Blob(centre, new Vector3(.068f, .062f, .068f) * z, 12, 8, rng, d => Color.Lerp(main, second, Mathf.Clamp01(d.y * .5f + .3f)), .03f);
                    for (int i = 0; i < 5; i++)
                    {
                        Vector3 dir = Around(i * 1.26f), at = centre + (dir * .06f + Vector3.up * (.01f + .012f * (i % 2))) * z;
                        s.Tube(new[]{ at, at + dir * .02f + Vector3.up * .03f, at + dir * .025f + Vector3.up * .07f }, t => .005f, 4, t => main, false);
                    }
                    s.Tube(new[]{ Vector3.zero, Vector3.down * .03f, Vector3.down * .05f + Vector3.right * .004f }, t => .004f * (1f - t), 4, t => second, false);
                    return;
                }
                case Yield.Fruit:
                {
                    float r = .045f * z;
                    s.Blob(new Vector3(0, -r * .95f, 0), new Vector3(r, r * .82f, r), 12, 8, rng, d => Shade(main, 1f - .06f * Mathf.Abs(Mathf.Sin(Mathf.Atan2(d.z, d.x) * 3f))), .03f);
                    Calyx(s, Vector3.down * r * .15f, r * .8f, second);
                    return;
                }
                case Yield.Pepper:
                {
                    if (c.variant == 2)
                    {
                        s.Tube(Curve(Vector3.zero, new Vector3(0, -.05f, .01f), new Vector3(.01f, -.1f, .03f), 6), t => .011f * (1f - .8f * t * t), 6, t => main);
                        Calyx(s, Vector3.zero, .012f, second);
                        return;
                    }
                    var p = c.variant == 1
                        ? new[]{ V(0,-.17f), V(.02f,-.165f), V(.042f,-.14f), V(.046f,-.1f), V(.036f,-.05f), V(.024f,-.02f), V(.02f,0), V(0,.004f) }
                        : new[]{ V(0,-.085f), V(.022f,-.086f), V(.044f,-.07f), V(.05f,-.04f), V(.049f,-.01f), V(.036f,.004f), V(.012f,.006f), V(0,.004f) };
                    s.Lathe(p, 10, (t, a) => Shade(main, 1f + .08f * Mathf.Sin(a * 4f)), c.variant == 1 ? .02f : .1f, c.seed);
                    if (c.variant == 1) s.Lathe(new[]{ V(.026f,-.035f), V(.028f,-.02f), V(.022f,0), V(0,.01f) }, 8, (t, a) => second);
                    s.Tube(new[]{ Vector3.zero, new Vector3(0, .012f, .003f), new Vector3(.003f, .022f, .01f) }, t => .005f, 4, t => second, false);
                    return;
                }
                case Yield.Berry:
                {
                    if (c.variant == 1)
                    {
                        // A strawberry: a rounded cone freckled with seeds, under a green star.
                        var berry = new[]{ V(0,-.05f), V(.005f,-.047f), V(.011f,-.041f), V(.017f,-.033f), V(.022f,-.024f), V(.026f,-.015f), V(.027f,-.007f), V(.024f,0), V(.016f,.003f), V(0,.004f) };
                        s.Lathe(berry, 14, (t, a) =>
                        {
                            int ring = Mathf.RoundToInt(t * (berry.Length - 1)), side = Mathf.RoundToInt(a * 14f / (Mathf.PI * 2f));
                            return ring > 0 && ring < 8 && (ring + side * 2) % 5 == 0 ? Color.Lerp(main, second, .7f) : Shade(main, 1f + .06f * Mathf.Sin(a * 3f));
                        }, .03f, c.seed);
                        Calyx(s, Vector3.up * .002f, .022f, Hex("4E8A3A", .2f));
                        return;
                    }
                    if (c.variant == 0)
                    {
                        // A truss of cherry tomatoes along a green stalk.
                        var truss = Curve(Vector3.zero, new Vector3(.03f, -.01f, 0), new Vector3(.07f, -.03f, 0), 5);
                        s.Tube(truss, t => .0025f, 4, t => second, false);
                        for (int i = 0; i < 5; i++) s.Blob(truss[i] + new Vector3(0, -.02f, (i % 2) * .012f - .006f), Vector3.one * .017f * z, 8, 6, rng, d => Shade(main, 1f + .1f * d.y), .03f);
                        return;
                    }
                    int count = c.variant == 2 ? 6 : 1;
                    for (int i = 0; i < count; i++)
                    {
                        Vector3 at = count == 1 ? new Vector3(0, -.02f, 0) : Around(i * 1.1f) * .016f + new Vector3(0, -.015f - .01f * (i % 2), 0);
                        float r = c.variant == 2 ? .011f : .019f;
                        s.Blob(at, Vector3.one * r * z, 8, 6, rng, d => c.variant == 3 ? Color.Lerp(main, second, Mathf.Abs(Mathf.Sin(d.x * 9f) * Mathf.Sin(d.y * 9f))) : Shade(main, 1f + .12f * d.y), c.variant == 3 ? .22f : .04f);
                    }
                    return;
                }
                case Yield.Husk:
                    s.Blob(new Vector3(0, -.035f, 0), Vector3.one * .03f * z, 10, 7, rng, d => main, .03f);
                    s.Lathe(new[]{ V(0,.002f), V(.012f,0), V(.03f,-.012f), V(.038f,-.035f), V(.034f,-.058f), V(.024f,-.07f) }, 10, (t, a) => Shade(second, 1f + .1f * Mathf.Sin(a * 5f)), .12f, c.seed);
                    return;
                case Yield.Gourd:
                {
                    if (c.variant == 1 || c.variant == 2 || c.variant == 3)
                    {
                        Vector3 r = c.variant == 1 ? new Vector3(.16f, .1f, .105f) : new Vector3(.1f, .092f, .1f);
                        s.Blob(new Vector3(0, r.y * .95f, 0) * z, r * z, 16, 10, rng, d =>
                        {
                            if (c.variant == 1) return Mathf.Sin(Mathf.Atan2(d.y, d.z) * 8f + d.x * 2f) > .2f ? main : second;
                            if (c.variant == 2) return Mathf.Abs(Mathf.Sin(d.x * 18f) * Mathf.Sin(d.z * 18f + d.y * 12f)) > .6f ? Tint(main, .25f) : second;
                            return Shade(main, 1f + .05f * d.y);
                        }, .03f);
                        s.place = place * Matrix4x4.Translate(new Vector3(0, r.y * 1.85f * z, 0));
                        s.Tube(new[]{ Vector3.zero, new Vector3(.005f, .015f, 0), new Vector3(.015f, .025f, 0) }, t => .006f, 4, t => Hex("7E8A4E", .1f), false);
                        return;
                    }
                    // Pumpkins, acorn squash and pattypans: ribbed round a stalk.
                    float radius = .12f * z, height = c.variant == 5 ? .06f * z : c.variant == 4 ? .13f * z : .15f * z;
                    int ribs = c.variant == 5 ? 12 : c.variant == 4 ? 8 : 10;
                    float depth = c.variant == 4 ? .16f : c.variant == 5 ? .12f : .08f;
                    Vector2[] p = c.variant == 4
                        ? new[]{ V(0,0), V(.25f,.02f), V(.62f,.12f), V(.9f,.35f), V(1f,.6f), V(.86f,.86f), V(.5f,1f), V(0,.96f) }
                        : new[]{ V(0,.04f), V(.4f,0), V(.8f,.08f), V(1f,.35f), V(1f,.6f), V(.82f,.9f), V(.45f,1f), V(0,.94f) };
                    Ribbed(s, p, radius, height, ribs, depth, (t, rib) => c.variant == 4 && t < .25f ? second : Shade(main, .88f + .12f * rib));
                    s.Tube(new[]{ new Vector3(0, height * .9f, 0), new Vector3(.006f, height + .025f, 0), new Vector3(.02f, height + .04f, .005f) }, t => .012f * (1f - .3f * t), 6, t => second);
                    return;
                }
                case Yield.LongGourd:
                {
                    // Lying along x, resting on its side.
                    Vector2[] p;
                    float r = .036f * z, length = .26f * z;
                    switch (c.variant)
                    {
                        case 1: length = .2f * z; r = .03f * z; p = new[]{ V(0,0), V(.6f,.02f), V(.95f,.12f), V(1f,.5f), V(.95f,.88f), V(.6f,.98f), V(0,1f) }; break;
                        case 2: r = .05f * z; p = new[]{ V(0,0), V(.7f,.02f), V(1f,.15f), V(.96f,.35f), V(.55f,.55f), V(.5f,.8f), V(.45f,.97f), V(0,1f) }; break;
                        case 3: length = .2f * z; r = .058f * z; p = new[]{ V(0,0), V(.55f,.03f), V(.9f,.2f), V(1f,.5f), V(.9f,.8f), V(.55f,.97f), V(0,1f) }; break;
                        case 4: r = .06f * z; p = new[]{ V(0,0), V(.7f,.03f), V(1f,.2f), V(.92f,.42f), V(.4f,.6f), V(.34f,.8f), V(.3f,.97f), V(0,1f) }; break;
                        default: p = new[]{ V(0,0), V(.7f,.01f), V(.96f,.08f), V(1f,.5f), V(.96f,.92f), V(.7f,.99f), V(0,1f) }; break;
                    }
                    var profile = new Vector2[p.Length];
                    for (int i = 0; i < p.Length; i++) profile[i] = new Vector2(p[i].x * r, p[i].y * length);
                    float lift = c.variant == 2 || c.variant == 4 ? r : r * .9f;
                    s.place = place * Matrix4x4.TRS(new Vector3(-length * .5f, lift, 0), Quaternion.Euler(0, 0, -90f), Vector3.one);
                    s.Lathe(profile, 12, (t, a) =>
                    {
                        if (t > .9f) return Hex("9A8A5A", .2f);
                        if (c.variant == 0) return (Mathf.RoundToInt(a * 5f) + Mathf.RoundToInt(t * 20f)) % 5 == 0 ? second : main;
                        if (c.variant == 1) return Mathf.Sin(a * 6f) > .5f ? second : main;
                        return Shade(main, 1f + .05f * Mathf.Sin(a * 3f));
                    }, c.variant == 1 ? .06f : .02f, c.seed);
                    s.Tube(new[]{ new Vector3(0, length, 0), new Vector3(.004f, length + .02f, 0), new Vector3(.012f, length + .03f, 0) }, t => .008f, 5, t => Hex("7E8A4E", .1f), false);
                    return;
                }
                case Yield.Pod:
                {
                    // Pods hang from the origin along -y.
                    switch (c.variant)
                    {
                        case 1: // snow pea: flat
                            s.Leaf(Curve(Vector3.zero, new Vector3(.01f, -.04f, 0), new Vector3(0, -.085f, .01f), 6), Vector3.forward, t => .012f * Arch(t * .9f + .1f, .5f), .1f, (t, e) => Shade(main, 1f - .1f * e));
                            break;
                        case 2: // long beans
                            s.Tube(Curve(Vector3.zero, new Vector3(.01f, -.07f, 0), new Vector3(-.005f, -.14f * z, .015f), 8), t => .0055f * (1f - .5f * t * t), 5, t => main);
                            break;
                        case 3: // broad bean: thick, lumpy
                            s.Tube(Curve(Vector3.zero, new Vector3(.01f, -.06f, 0), new Vector3(0, -.12f, .012f), 9), t => .012f * (1f + .15f * Mathf.Sin(t * 26f)) * (1f - .4f * t * t), 7, t => main);
                            break;
                        case 4: // chickpea: a small puffed pod
                            s.Blob(new Vector3(0, -.016f, 0), new Vector3(.012f, .018f, .011f), 7, 5, rng, d => main, .08f);
                            break;
                        case 5: // peanut: a waisted, netted shell
                            s.Blob(new Vector3(0, -.014f, 0), new Vector3(.011f, .015f, .011f), 8, 6, rng, d => Mathf.Abs(Mathf.Sin(d.x * 20f + d.y * 20f)) > .8f ? Tint(main, -.15f) : main, .1f);
                            s.Blob(new Vector3(0, -.038f, 0), new Vector3(.012f, .016f, .012f), 8, 6, rng, d => Mathf.Abs(Mathf.Sin(d.x * 20f + d.y * 20f)) > .8f ? Tint(main, -.15f) : main, .1f);
                            break;
                        case 6: // edamame: short, fuzzy, three beans
                            s.Tube(Curve(Vector3.zero, new Vector3(.006f, -.03f, 0), new Vector3(0, -.06f, .008f), 8), t => .008f * (1f + .2f * Mathf.Sin(t * 19f)), 6, t => Color.Lerp(main, Tint(main, .2f), t));
                            break;
                        case 7: // okra: five-sided, pointed, standing up
                            s.Lathe(new[]{ V(0,0), V(.012f,.004f), V(.014f,.03f), V(.01f,.07f), V(0,.1f) }, 5, (t, a) => Shade(main, 1f + .08f * Mathf.Cos(a * 5f)));
                            break;
                        default: // garden peas: plump pods over round peas
                            s.Tube(Curve(Vector3.zero, new Vector3(.012f, -.045f, 0), new Vector3(0, -.09f, .012f), 9), t => .009f * (1f + .18f * Mathf.Abs(Mathf.Sin(t * 16f))) * (1f - .5f * t * t), 6, t => main);
                            break;
                    }
                    return;
                }
                case Yield.Cob:
                {
                    // Kernels in rows up the cob, and the husk drawn back from them.
                    var p = new[]{ V(0,0), V(.02f,.005f), V(.026f,.03f), V(.027f,.08f), V(.024f,.13f), V(.016f,.16f), V(0,.168f) };
                    Color[] painted = { Hex("B8483A", .4f), Hex("E8C84A", .4f), Hex("5A3A7A", .4f), Hex("E8E0C8", .4f), Hex("C8743A", .4f) };
                    s.Lathe(p, 12, (t, a) =>
                    {
                        int row = Mathf.RoundToInt(t * 20f), col = Mathf.RoundToInt(a * 12f / (Mathf.PI * 2f));
                        if (c.variant == 1) return painted[(row * 7 + col * 3 + c.seed) % painted.Length];
                        return (row + col) % 2 == 0 ? main : Tint(main, -.08f);
                    }, .03f, c.seed);
                    for (int i = 0; i < 3; i++)
                    {
                        Vector3 dir = Around(i * 2.1f);
                        s.Leaf(Curve(Vector3.zero, dir * .03f + Vector3.up * .06f, dir * .05f + Vector3.up * .15f, 6), dir, t => .02f * Arch(t * .8f + .2f, .5f), .4f, (t, e) => Color.Lerp(second, Tint(second, -.15f), e));
                    }
                    for (int i = 0; i < 3; i++)
                        s.Tube(new[]{ new Vector3(0, .165f, 0), new Vector3(.01f * i - .01f, .19f, .005f), new Vector3(.02f * i - .02f, .2f, .015f) }, t => .0015f, 3, t => Hex("A8743A", .2f), false);
                    return;
                }
                case Yield.Flower:
                {
                    // Facing along +z: a seed disc in a spiral, a ring of petals and a green back. Built about y, then turned.
                    s.place = place * Matrix4x4.Rotate(Quaternion.Euler(90f, 0, 0));
                    float r = .07f * z;
                    s.Lathe(new[]{ V(0,-.02f), V(r*.9f,-.015f), V(r,0), V(r*.95f,.012f), V(r*.5f,.02f), V(0,.022f) }, 16, (t, a) =>
                        t < .4f ? Hex("5E8A3E", .2f) : Mathf.Sin(a * 13f + t * 30f) > .3f ? second : Tint(second, .15f));
                    for (int i = 0; i < 18; i++)
                    {
                        float a = i * Mathf.PI * 2f / 18f;
                        Vector3 dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                        Leaflet(s, dir * r * .92f + Vector3.up * .008f, dir + Vector3.up * .08f, Vector3.up, r * .75f, r * .16f, i % 2 == 0 ? main : Tint(main, .1f));
                    }
                    return;
                }
                case Yield.Ear:
                {
                    switch (c.variant)
                    {
                        case 2: // oats: small spikelets dangling from fine branches
                            for (int i = 0; i < 5; i++)
                            {
                                Vector3 dir = Around(i * 2.4f), end = dir * .025f + Vector3.up * (.01f + .012f * i);
                                s.Tube(new[]{ Vector3.up * (.012f * i), end + Vector3.up * .01f, end }, t => .0012f, 3, t => second, false);
                                s.Blob(end + Vector3.down * .008f, new Vector3(.004f, .01f, .004f), 5, 4, rng, d => main, .05f);
                            }
                            return;
                        case 4: // rice: a drooping panicle of grains
                        {
                            var arc = Curve(Vector3.zero, new Vector3(.02f, .04f, 0), new Vector3(.05f, .01f, 0), 6);
                            s.Tube(arc, t => .0015f, 3, t => second, false);
                            for (int i = 1; i < 6; i++) s.Blob(arc[i] + Vector3.down * .004f, new Vector3(.004f, .007f, .004f), 5, 4, rng, d => main, .05f);
                            return;
                        }
                        case 5: // millet: a thick bottle brush
                            s.Lathe(new[]{ V(0,0), V(.008f,.004f), V(.012f,.02f), V(.013f,.05f), V(.009f,.075f), V(0,.08f) }, 7, (t, a) => Shade(main, 1f + .12f * Mathf.Sin(a * 5f + t * 30f)), .15f, c.seed);
                            return;
                        case 6: // sorghum: a dense round head
                            s.Blob(new Vector3(0, .035f, 0), new Vector3(.028f, .042f, .028f), 8, 6, rng, d => Color.Lerp(main, second, Mathf.Abs(Mathf.Sin(d.x * 9f + d.y * 7f))), .22f);
                            return;
                        case 7: // buckwheat: little clusters of white flowers and dark seeds
                        case 8: // quinoa: bushy pink seed heads
                            for (int i = 0; i < 5; i++)
                                s.Blob(Around(i * 1.3f) * .012f + Vector3.up * (.008f + .008f * i), Vector3.one * (c.variant == 8 ? .014f : .01f), 6, 4, rng, d => i % 2 == 0 ? main : second, .25f);
                            return;
                        case 9: // flax: a round boll and a small blue flower
                            s.Blob(new Vector3(0, .008f, 0), Vector3.one * .007f, 6, 4, rng, d => second, .05f);
                            for (int i = 0; i < 5; i++) Leaflet(s, new Vector3(.012f, .02f, 0), Around(i * 1.26f) + Vector3.up * .3f, Vector3.up, .014f, .006f, main);
                            return;
                        default:
                        {
                            // Wheat, barley and rye: a knotted spike, with whiskers on barley and rye.
                            float length = c.variant == 3 ? .075f : .06f;
                            var p = new Vector2[9];
                            for (int i = 0; i < p.Length; i++) p[i] = new Vector2(i == 0 || i == p.Length - 1 ? 0f : (.007f + (i % 2) * .003f) * Arch(i / (float)(p.Length - 1), .3f), length * i / (p.Length - 1));
                            s.Lathe(p, 6, (t, a) => (Mathf.RoundToInt(t * 8f) % 2 == 0) ? main : second, .1f, c.seed);
                            if (c.variant == 1 || c.variant == 3)
                                for (int i = 0; i < 4; i++)
                                {
                                    Vector3 dir = Around(i * 1.57f + .4f);
                                    s.Tube(new[]{ Vector3.up * length * (.3f + .15f * i), Vector3.up * (length * (.6f + .15f * i)) + dir * .01f, Vector3.up * (length * 1.3f + .02f * i) + dir * .018f }, t => .0009f, 3, t => main, false);
                                }
                            return;
                        }
                    }
                }
                case Yield.Sprigs:
                    // Flower tips: small clusters in the flower's colour.
                    for (int i = 0; i < 3; i++) s.Blob(Around(i * 2.1f) * .006f + Vector3.up * (.004f + .006f * i), Vector3.one * .0065f, 6, 4, rng, d => Shade(second, 1f + .1f * d.y), .2f);
                    return;
                case Yield.Spike:
                    s.Lathe(new[]{ V(0,0), V(.0055f,.006f), V(.0068f,.02f), V(.006f,.04f), V(.0035f,.055f), V(0,.06f) }, 6, (t, a) => Shade(main, 1f + .15f * Mathf.Sin(t * 40f + a * 3f)), .12f, c.seed);
                    s.Tube(new[]{ Vector3.down * .03f, Vector3.down * .015f, Vector3.zero }, t => .0018f, 3, t => Tint(c.leaf, -.1f), false);
                    return;
            }
        }
        // A green star over the top of a fruit.
        static void Calyx(Sculpt s, Vector3 at, float size, Color color)
        {
            for (int i = 0; i < 5; i++) Leaflet(s, at, Around(i * 1.26f) + Vector3.down * .25f, Vector3.up, size, size * .22f, color);
            s.Tube(new[]{ at, at + new Vector3(0, .01f, 0), at + new Vector3(.004f, .018f, 0) }, t => .003f, 4, t => color, false);
        }
        // A surface of revolution with ribs round it: pumpkins, acorn squash, pattypans. profile is in units of radius
        // (x) and height (y), bottom to top.
        static void Ribbed(Sculpt s, Vector2[] profile, float radius, float height, int ribs, float depth, Func<float, float, Color> paint)
        {
            const int sides = 32;
            var ids = new int[profile.Length, sides];
            for (int r = 0; r < profile.Length; r++)
            {
                float along = r / (float)(profile.Length - 1);
                if (profile[r].x < 1e-5f)
                {
                    int pole = s.Point(new Vector3(0, profile[r].y * height, 0), paint(along, 1f));
                    for (int k = 0; k < sides; k++) ids[r, k] = pole;
                    continue;
                }
                for (int k = 0; k < sides; k++)
                {
                    float angle = k * Mathf.PI * 2f / sides, rib = Mathf.Abs(Mathf.Cos(angle * ribs * .5f));
                    float rr = profile[r].x * radius * (1f - depth * (1f - Mathf.Sqrt(rib)));
                    ids[r, k] = s.Point(new Vector3(Mathf.Cos(angle) * rr, profile[r].y * height, Mathf.Sin(angle) * rr), paint(along, rib));
                }
            }
            for (int r = 0; r < profile.Length - 1; r++)
                for (int k = 0; k < sides; k++)
                {
                    int n = (k + 1) % sides;
                    if (ids[r, k] == ids[r, n]) s.Triangle(ids[r, k], ids[r + 1, k], ids[r + 1, n]);
                    else if (ids[r + 1, k] == ids[r + 1, n]) s.Triangle(ids[r, k], ids[r + 1, k], ids[r, n]);
                    else s.Quad(ids[r, k], ids[r + 1, k], ids[r + 1, n], ids[r, n]);
                }
        }
    }
}
