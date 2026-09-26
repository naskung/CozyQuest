using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using static CozyQuest.Editor.Sculpt;
using Object = UnityEngine.Object;

namespace CozyQuest.Editor
{
    // Watering: the can in the hand and the water from it, the well that fills it, the seed stall on the market and
    // its window, and the crops wired into the meadow, the hotbar, the bag and the ground.
    public static partial class VillageBuilder
    {
        // ---- The watering can, authored in the held tool's space like the other tools: the fist closes on the back
        // handle at y 0.06, the can stands upright ahead of it, and the spout rises forward to the rose. Three pieces,
        // each in its own box, so the swing check measures the can and not the air round it.
        public static readonly Vector3 CanBodyAt = new Vector3(0, -.028f, .19f), CanBodyScale = new Vector3(.22f, .27f, .22f);
        public static readonly Vector3 CanHandleAt = new Vector3(0, .01f, .044f), CanHandleScale = new Vector3(.032f, .24f, .14f);
        static readonly Vector3 SpoutFrom = new Vector3(0, -.1f, .27f), SpoutTo = new Vector3(0, .075f, .45f);
        static float SpoutLength => (SpoutTo - SpoutFrom).magnitude;
        static Quaternion SpoutTurn => Quaternion.FromToRotation(Vector3.up, SpoutTo - SpoutFrom);
        // The spout's box runs from just inside the body to the face of the rose, which is where the water leaves.
        static Vector3 SpoutAt => SpoutFrom + (SpoutTo - SpoutFrom).normalized * (SpoutLength + .01f) * .5f;
        static Vector3 SpoutScale => new Vector3(.062f, SpoutLength + .03f, .062f);
        static Matrix4x4 UnitBox(Vector3 at, Quaternion turn, Vector3 scale) => Matrix4x4.TRS(at, turn, scale).inverse;

        static Mesh WateringCanMesh(Matrix4x4 place, bool body, bool spout, bool handle, string name)
        {
            var s = new Sculpt();
            // Tinned steel with gold bands and rose, in the KayKit adventurers' colours like the other tools.
            Color paint = KitSteel, band = KitGold, dark = KitSteelDark, brass = KitGoldDark, hole = Hex("3E3A36", .1f);
            if (body)
            {
                s.place = place * Matrix4x4.Translate(new Vector3(0, 0, .19f));
                var p = new[]{ V(0,-.158f), V(.09f,-.158f), V(.1f,-.153f), V(.104f,-.142f), V(.104f,-.13f), V(.104f,-.06f), V(.106f,-.055f), V(.106f,-.025f), V(.104f,-.02f),
                    V(.104f,.055f), V(.098f,.072f), V(.08f,.084f), V(.056f,.09f), V(.056f,.1f), V(.047f,.103f), V(.043f,.094f), V(0,.09f) };
                Color[] rings = { brass, brass, brass, brass, paint, paint, band, band, paint, paint, dark, paint, paint, brass, brass, hole, hole };
                s.Lathe(p, 16, (t, a) => { Color c = rings[Mathf.RoundToInt(t * (p.Length - 1))]; return c == paint ? Shade(paint, 1f + .05f * Mathf.Sin(a * 2f)) : c; });
            }
            if (handle)
            {
                s.place = place;
                var loop = new[]{ new Vector3(0, .08f, .11f), new Vector3(0, .112f, .05f), new Vector3(0, .1f, 0), new Vector3(0, .06f, -.012f), new Vector3(0, 0f, -.014f),
                    new Vector3(0, -.06f, .004f), new Vector3(0, -.1f, .075f) };
                s.Tube(loop, t => .011f, 6, t => dark, false);
            }
            if (spout)
            {
                s.place = place * Matrix4x4.TRS(SpoutFrom, SpoutTurn, Vector3.one);
                float l = SpoutLength;
                var p = new[]{ V(.0135f,-.01f), V(.0125f,.05f), V(.011f,l*.7f), V(.0095f,l-.004f), V(.013f,l), V(.026f,l+.012f), V(.028f,l+.017f), V(.024f,l+.02f), V(0,l+.019f) };
                s.Lathe(p, 12, (t, a) =>
                {
                    int i = Mathf.RoundToInt(t * (p.Length - 1));
                    if (i < 4) return paint;
                    // The rose's face is pierced all over.
                    if (i >= 7) return (Mathf.RoundToInt(a * 12f / (Mathf.PI * 2f)) + i) % 2 == 0 ? hole : brass;
                    return brass;
                });
            }
            return s.Build(name);
        }
        // The three pieces in the hand, and the water that runs from the rose, which is kept outside the held tool.
        static void InstallWateringCan(VillagePlayer player, PlayerToolbelt belt)
        {
            belt.canBody = MeshObject("Can body", SaveMesh("Watering can body", WateringCanMesh(UnitBox(CanBodyAt, Quaternion.identity, CanBodyScale), true, false, false, "Watering can body")),
                CanBodyAt, CanBodyScale, CraftMat, belt.tool);
            belt.canHandle = MeshObject("Can handle", SaveMesh("Watering can handle", WateringCanMesh(UnitBox(CanHandleAt, Quaternion.identity, CanHandleScale), false, false, true, "Watering can handle")),
                CanHandleAt, CanHandleScale, CraftMat, belt.tool);
            belt.canSpout = MeshObject("Can spout", SaveMesh("Watering can spout", WateringCanMesh(UnitBox(SpoutAt, SpoutTurn, SpoutScale), false, true, false, "Watering can spout")),
                SpoutAt, SpoutScale, CraftMat, belt.tool);
            belt.canSpout.transform.localRotation = SpoutTurn;
            foreach (GameObject piece in new[]{ belt.canBody, belt.canHandle, belt.canSpout }) piece.SetActive(false);
            belt.water = WaterSpray(player);
        }
        static ParticleSystem WaterSpray(VillagePlayer player)
        {
            foreach (Transform stale in player.GetComponentsInChildren<Transform>(true))
                if (stale && stale.name == "Watering can water") Object.DestroyImmediate(stale.gameObject);
            var go = new GameObject("Watering can water"); go.transform.SetParent(player.transform, false);
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.loop = true; main.playOnAwake = false; main.duration = 1f; main.maxParticles = 240; main.simulationSpace = ParticleSystemSimulationSpace.World;
            // Drawn a little larger than real drops, so the water reads from the game camera.
            main.startLifetime = new ParticleSystem.MinMaxCurve(.45f, .65f); main.startSpeed = new ParticleSystem.MinMaxCurve(1.3f, 1.7f); main.gravityModifier = 1.1f;
            main.startSize = new ParticleSystem.MinMaxCurve(.032f, .05f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(.62f, .82f, .97f, .85f), new Color(.86f, .95f, 1f, .95f));
            var emission = system.emission; emission.rateOverTime = 170f;
            var shape = system.shape; shape.enabled = true; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 10f; shape.radius = .018f;
            // Drops that reach the soil are gone; nothing bounces.
            var collision = system.collision; collision.enabled = true; collision.type = ParticleSystemCollisionType.World; collision.mode = ParticleSystemCollisionMode.Collision3D;
            collision.lifetimeLoss = 1f; collision.bounce = 0f; collision.dampen = 1f; collision.quality = ParticleSystemCollisionQuality.Medium; collision.enableDynamicColliders = false;
            var fade = system.colorOverLifetime; fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[]{ new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[]{ new GradientAlphaKey(1, 0), new GradientAlphaKey(.85f, .75f), new GradientAlphaKey(0, 1) });
            fade.color = gradient;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch; renderer.velocityScale = .045f; renderer.lengthScale = 1.6f;
            renderer.sharedMaterial = ShaderMaterial("Water drop", "CozyQuest/Water drop");
            renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
            return system;
        }

        // ---- The well fills the can; the market stall sells seeds.
        static void BuildWellAndStall(VillageHud hud)
        {
            Transform details = parent ? parent.Find("Village details") : null;
            if (!details) return;
            Transform well = details.Find("Village well");
            if (well)
            {
                if (!well.GetComponent<VillageWell>()) well.gameObject.AddComponent<VillageWell>();
                var reach = well.GetComponent<SphereCollider>();
                if (!reach) reach = well.gameObject.AddComponent<SphereCollider>();
                reach.isTrigger = true; reach.center = Vector3.up * .6f; reach.radius = .95f;
            }
            Transform stall = details.Find("Village market stall");
            if (!stall) return;
            var shop = stall.GetComponent<SeedStall>();
            if (!shop) shop = stall.gameObject.AddComponent<SeedStall>();
            shop.window = hud ? hud.GetComponent<SeedWindow>() : null;
            var counter = stall.GetComponent<BoxCollider>();
            if (!counter) counter = stall.gameObject.AddComponent<BoxCollider>();
            counter.isTrigger = true; counter.center = new Vector3(0, 1f, -.5f); counter.size = new Vector3(3.6f, 2f, 1.6f);
            // A rack of seed packets along the front of the counter, a colour for each kind, so it reads as the seed stall.
            Transform stale = stall.Find("Seed packets");
            if (stale) Object.DestroyImmediate(stale.gameObject);
            var s = new Sculpt(); var rng = new System.Random(61);
            Color[] kinds = { Hex("E9832B", .2f), Hex("8DBE55", .2f), Hex("6A3A78", .2f), Hex("D8392B", .2f), Hex("F2C23A", .2f), Hex("6EAE4A", .2f), Hex("D9B45A", .2f), Hex("8A6AC8", .2f) };
            Color paper = Hex("F4E8CC", .1f), rack = Hex("8E5F37", .12f);
            s.Block(new Vector3(0, .995f, -.82f), new Vector3(2.9f, .03f, .1f), rack);
            for (int i = 0; i < 16; i++)
            {
                float x = -1.35f + i * .18f;
                Quaternion lean = Quaternion.Euler(-18f + Range(rng, -4f, 4f), Range(rng, -6f, 6f), Range(rng, -3f, 3f));
                Vector3 at = new Vector3(x, 1.09f, -.8f);
                s.Block(at, new Vector3(.12f, .16f, .012f), lean, paper);
                s.Block(at + lean * new Vector3(0, -.035f, -.007f), new Vector3(.122f, .07f, .004f), lean, kinds[i % kinds.Length]);
                s.Blob(at + lean * new Vector3(0, .03f, -.008f), new Vector3(.025f, .025f, .004f), 6, 4, rng, d => kinds[(i + 3) % kinds.Length], .05f);
            }
            var packets = MeshObject("Seed packets", SaveMesh("Seed packets", s.Build("Seed packets")), Vector3.zero, Vector3.one, CraftMat, stall);
            NoShadow(packets);
        }

        // ---- The seed stall's window: a tab for each kind of crop, a card for each crop.
        static void BuildSeedWindow(VillageHud hud, VillagePlayer player)
        {
            if (!hud || !player) return;
            Replace(hud, "Seed stall panel");
            var window = hud.GetComponent<SeedWindow>();
            if (!window) window = hud.gameObject.AddComponent<SeedWindow>();
            const float width = 900f, height = 500f, left = 36f, gap = 8f;
            RectTransform panel = Panel("Seed stall panel", hud.transform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 16), new Vector2(width, height));
            Skin(panel, "Panel", 1.5f).raycastTarget = true;
            Ribbon(panel, Lang.English("ui.seed_stall"), out _);
            Label("Close hint", panel, Lang.English("ui.esc_close"), new Vector2(left, -40), new Vector2(200, 18), 12, FontStyle.Normal).color = InkMuted;
            RectTransform close = Panel("Close button", panel, Vector2.one, new Vector2(.5f, .5f), new Vector2(-40, -40), new Vector2(40, 40));
            Image face = close.GetComponent<Image>(); face.sprite = Ui("Round button"); face.type = Image.Type.Simple; face.color = Color.white; face.raycastTarget = true;
            Text cross = Centred(close, "×", 22, true, Ink); cross.rectTransform.offsetMin = new Vector2(0, 3);

            int groups = SeedWindow.GroupKeys.Length;
            const float tabGap = 5f;
            float tabWidth = (width - left * 2f - tabGap * (groups - 1)) / groups;
            var tabs = new RectTransform[groups];
            for (int i = 0; i < groups; i++)
            {
                RectTransform tab = Panel("Tab " + SeedWindow.GroupKeys[i], panel, new Vector2(0, 1), new Vector2(0, 1), new Vector2(left + i * (tabWidth + tabGap), -66), new Vector2(tabWidth, 36));
                Skin(tab, "Card", 2.4f).raycastTarget = true;
                Text title = Centred(tab, Lang.English(SeedWindow.GroupKeys[i]), 11, true, Ink);
                title.resizeTextForBestFit = true; title.resizeTextMinSize = 8; title.resizeTextMaxSize = 11;
                tabs[i] = tab;
            }
            const int columns = 8, rows = 2;
            float cardWidth = (width - left * 2f - gap * (columns - 1)) / columns, cardHeight = 150f;
            var cards = new RectTransform[columns * rows];
            for (int i = 0; i < cards.Length; i++)
            {
                RectTransform card = Panel("Seed " + (i + 1), panel, new Vector2(0, 1), new Vector2(0, 1),
                    new Vector2(left + i % columns * (cardWidth + gap), -116 - i / columns * (cardHeight + 10f)), new Vector2(cardWidth, cardHeight));
                Skin(card, "Card", 2.2f).raycastTarget = true;
                Picture("Icon", card, new Vector2(.5f, 1), new Vector2(0, -50), new Vector2(72, 72));
                Text title = Label("Title", card, "", new Vector2(5, -96), new Vector2(cardWidth - 10, 36), 12, FontStyle.Bold);
                title.alignment = TextAnchor.UpperCenter; title.color = Ink; title.horizontalOverflow = HorizontalWrapMode.Wrap;
                title.resizeTextForBestFit = true; title.resizeTextMinSize = 9; title.resizeTextMaxSize = 12;
                Text carried = Label("Carried", card, "", Vector2.zero, new Vector2(44, 16), 11, FontStyle.Bold);
                carried.rectTransform.anchorMin = carried.rectTransform.anchorMax = carried.rectTransform.pivot = Vector2.one;
                carried.rectTransform.anchoredPosition = new Vector2(-7, -6); carried.alignment = TextAnchor.UpperRight; carried.color = InkMuted;
                // Four dots along the bottom: spring, summer, autumn, winter, lit for the seasons the crop grows well in.
                for (int s = 0; s < 4; s++)
                {
                    Image dot = Picture("Season " + s, card, new Vector2(.5f, 0), new Vector2(-21f + s * 14f, 12f), new Vector2(10, 10));
                    dot.sprite = RoundSprite; dot.preserveAspect = true; dot.color = SeedWindow.SeasonColors[s];
                }
                cards[i] = card;
            }
            Text detail = Label("Detail", panel, "", new Vector2(left, -448), new Vector2(width - left * 2f, 40), 13, FontStyle.Normal);
            detail.color = InkMuted; detail.horizontalOverflow = HorizontalWrapMode.Wrap;

            window.panel = panel; window.player = player; window.tabs = tabs; window.cards = cards; window.closeButton = close; window.detail = detail;
            window.catalog = AssetDatabase.LoadAssetAtPath<CropCatalog>(CatalogPath);
            window.icons = AssetDatabase.LoadAssetAtPath<ItemIcons>(ItemIconsPath);
            window.tabSprite = Ui("Card"); window.tabActive = Ui("Card worn"); window.cardSprite = Ui("Card"); window.cardHover = Ui("Card worn");
            panel.gameObject.SetActive(false);
            EditorUtility.SetDirty(window);
        }

        // ---- Everything the crops touch: the meadow plots water and take any crop, and every picture and model of a crop
        // is found through the catalogue.
        static void InstallCrops(VillagePlayer player, VillageHud hud)
        {
            CropCatalog catalog = BuildCropCatalog();
            ItemIcons icons = BuildItemIcons();
            var belt = player ? player.GetComponent<PlayerToolbelt>() : null;
            MeadowFarming field = belt && belt.field ? belt.field : parent ? parent.GetComponentInChildren<MeadowFarming>(true) : null;
            if (field)
            {
                field.crops = catalog;
                field.well = parent ? parent.Find("Village details/Village well") : null;
                foreach (FarmPlot plot in field.plots)
                {
                    if (!plot) continue;
                    plot.catalog = catalog; plot.needsWater = true;
                    plot.soil = plot.transform.Find("Furrowed soil")?.GetComponent<Renderer>();
                    EditorUtility.SetDirty(plot);
                }
                EditorUtility.SetDirty(field);
            }
            if (hud) { hud.icons = icons; EditorUtility.SetDirty(hud); }
            foreach (var inventory in Object.FindObjectsByType<InventoryWindow>(FindObjectsInactive.Include)) { inventory.icons = icons; EditorUtility.SetDirty(inventory); }
            var seeds = hud ? hud.GetComponent<SeedWindow>() : null;
            if (seeds) { seeds.catalog = catalog; seeds.icons = icons; EditorUtility.SetDirty(seeds); }
            // The kitchen garden's beds find their crops' names through the catalogue too.
            Transform garden = parent ? parent.Find("Kitchen garden") : null;
            if (garden) foreach (FarmPlot bed in garden.GetComponentsInChildren<FarmPlot>(true)) { bed.catalog = catalog; EditorUtility.SetDirty(bed); }
            var ground = Object.FindAnyObjectByType<GroundItems>(FindObjectsInactive.Include);
            if (ground) { ground.crops = catalog; EditorUtility.SetDirty(ground); }
            BuildWellAndStall(hud);
        }
    }
}
