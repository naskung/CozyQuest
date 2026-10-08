using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CozyQuest.Editor
{
    // The map: a camera straight down over the village, the round minimap in the bottom-right corner, and the whole
    // village large when {Map} is pressed, with its places named.
    public static partial class VillageBuilder
    {
        static void InstallMap(VillagePlayer player, VillageHud hud)
        {
            if (!parent || !player || !hud) return;
            BakeMapSprites();
            // The camera: high enough to clear the tallest tree, low enough that the haze does not reach the ground.
            Transform stale = parent.Find("Map camera");
            if (stale) Object.DestroyImmediate(stale.gameObject);
            var go = new GameObject("Map camera"); go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(new Vector3(0f, 30f, 0f), Quaternion.Euler(90f, 0f, 0f));
            var camera = go.AddComponent<Camera>();
            camera.orthographic = true; camera.orthographicSize = WorldMap.Half; camera.nearClipPlane = .3f; camera.farClipPlane = 60f;
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = ColorHex("6E8A4A");
            camera.allowHDR = false; camera.allowMSAA = false; camera.depth = -10f; camera.cullingMask = ~(1 << 5);
            camera.enabled = false;
            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = false; data.renderShadows = false; data.requiresDepthTexture = false; data.requiresColorTexture = false;

            Replace(hud, "Minimap"); Replace(hud, "Map panel");
            var map = hud.GetComponent<WorldMap>() ?? hud.gameObject.AddComponent<WorldMap>();
            map.mapCamera = camera; map.player = player;
            // Sunbeams and drifting particles would streak across a map seen from above.
            var hide = new List<Renderer>();
            foreach (Renderer renderer in parent.GetComponentsInChildren<Renderer>(true))
                if (renderer.name == "Sunbeams" || renderer is ParticleSystemRenderer) hide.Add(renderer);
            map.hideFromMap = hide.ToArray();

            // The minimap: a disc of the map inside a wooden ring, the wanderer's arrow, home's flag, and N at the top.
            // Bottom left unless the player chose right (the map moves it at run time).
            RectTransform mini = Panel("Minimap", hud.transform, Vector2.zero, Vector2.zero, new Vector2(14, 14), new Vector2(160, 160));
            Image hit = mini.GetComponent<Image>(); hit.sprite = Ui("Map disc"); hit.type = Image.Type.Simple; hit.color = new Color(1, 1, 1, 0); hit.raycastTarget = true;
            RectTransform disc = Panel("Disc", mini, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, Vector2.zero);
            Stretch(disc, 7f);
            Image discImage = disc.GetComponent<Image>(); discImage.sprite = Ui("Map disc"); discImage.type = Image.Type.Simple; discImage.color = Color.white;
            disc.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            RawImage View(string name, Transform under)
            {
                var viewGo = new GameObject(name, typeof(RectTransform), typeof(RawImage)); viewGo.transform.SetParent(under, false);
                Stretch((RectTransform)viewGo.transform, 0f);
                var image = viewGo.GetComponent<RawImage>(); image.color = Color.white; image.raycastTarget = false;
                return image;
            }
            RawImage miniView = View("View", disc);
            Image Marker(string name, Transform under, string sprite, float size)
            {
                Image image = Picture(name, under, new Vector2(.5f, .5f), Vector2.zero, new Vector2(size, size));
                image.sprite = Ui(sprite);
                return image;
            }
            Image miniHome = Marker("Home", disc, "Map flag", 22);
            Image miniArrow = Marker("Arrow", disc, "Map arrow", 22);
            Image ring = Picture("Ring", mini, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero);
            Stretch(ring.rectTransform, 0f); ring.sprite = Ui("Map ring"); ring.preserveAspect = true;
            Image north = Picture("North", mini, new Vector2(.5f, 1f), new Vector2(0, -2), new Vector2(24, 24)); north.sprite = Ui("Badge");
            Text n = Centred(north.transform, "N", 12, true, Cream); n.gameObject.AddComponent<KeepFont>();

            // The whole village, when the map is open.
            const float size = 540f;
            RectTransform panel = Panel("Map panel", hud.transform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 10), new Vector2(size + 64f, size + 104f));
            Skin(panel, "Panel", 1.5f).raycastTarget = true;
            Ribbon(panel, Lang.English("ui.map"), out _);
            Label("Close hint", panel, Lang.English("ui.map_close"), new Vector2(32, -40), new Vector2(260, 18), 12, FontStyle.Normal).color = InkMuted;
            RectTransform holder = Panel("Map", panel, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 30), new Vector2(size, size));
            holder.GetComponent<Image>().color = new Color(0, 0, 0, 0);
            RawImage fullView = View("View", holder);
            Image frame = Picture("Frame", holder, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero);
            Stretch(frame.rectTransform, -8f); frame.sprite = Ui("Frame"); frame.type = Image.Type.Sliced; frame.pixelsPerUnitMultiplier = 1.4f; frame.preserveAspect = false;
            // A pin and its name for each place.
            var places = new List<Transform>(); var keys = new List<string>();
            void Add(Transform place, string key) { if (place) { places.Add(place); keys.Add(key); } }
            string[] landmarkKeys = { "place.cottage", "place.garden", "place.mine" };
            for (int i = 0; i < hud.landmarks.Length && i < landmarkKeys.Length; i++) Add(hud.landmarks[i], landmarkKeys[i]);
            Add(parent.Find("Village details/Village well"), "place.well");
            Add(parent.Find("Village details/Village market stall"), "place.market");
            Transform pond = parent.Find("Village pond");
            if (pond)
            {
                Transform anchor = pond.Find("Map anchor") ?? Node("Map anchor", Vector3.zero, pond);
                anchor.position = new Vector3(PondCentre.x, pond.position.y, PondCentre.y);
                Add(anchor, "place.pond");
            }
            Color[] tints = { ColorHex("C4623F"), ColorHex("6BAA58"), ColorHex("8A8F96"), ColorHex("4E8FB8"), ColorHex("E3A33A"), ColorHex("3E86A8") };
            var pins = new RectTransform[places.Count];
            for (int i = 0; i < places.Count; i++)
            {
                Image pin = Marker("Pin " + keys[i], fullView.transform, "Map pin", 18);
                pin.color = tints[i % tints.Length];
                Text label = Label("Label", pin.transform, "", Vector2.zero, new Vector2(150, 20), 13, FontStyle.Bold);
                label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(.5f, 0f); label.rectTransform.pivot = new Vector2(.5f, 1f);
                label.rectTransform.anchoredPosition = new Vector2(0, -2); label.alignment = TextAnchor.UpperCenter; label.color = Ink; Halo(label);
                pins[i] = pin.rectTransform;
            }
            Image fullHome = Marker("Home", fullView.transform, "Map flag", 30);
            Text homeLabel = Label("Label", fullHome.transform, "", Vector2.zero, new Vector2(120, 20), 13, FontStyle.Bold);
            homeLabel.rectTransform.anchorMin = homeLabel.rectTransform.anchorMax = new Vector2(.5f, 0f); homeLabel.rectTransform.pivot = new Vector2(.5f, 1f);
            homeLabel.rectTransform.anchoredPosition = new Vector2(0, -2); homeLabel.alignment = TextAnchor.UpperCenter; homeLabel.color = Ink; Halo(homeLabel);
            homeLabel.text = Lang.English("ui.map_home");
            Image fullArrow = Marker("Arrow", fullView.transform, "Map arrow", 30);
            Image compass = Picture("North", holder, new Vector2(1, 1), new Vector2(-22, -22), new Vector2(30, 30)); compass.sprite = Ui("Badge");
            Text cn = Centred(compass.transform, "N", 14, true, Cream); cn.gameObject.AddComponent<KeepFont>();
            panel.gameObject.SetActive(false);

            map.mini = mini; map.miniImage = miniView; map.miniArrow = miniArrow.rectTransform; map.miniHome = miniHome.rectTransform;
            map.panel = panel; map.fullImage = fullView; map.fullArrow = fullArrow.rectTransform; map.fullHome = fullHome.rectTransform;
            LandsMapParts(map);
            map.pins = pins; map.places = places.ToArray(); map.placeKeys = keys.ToArray();
            EditorUtility.SetDirty(map);
            // A click on the minimap opens the map; it must not also build.
            var build = player.GetComponent<BuildTool>();
            if (build)
            {
                var ignore = new List<RectTransform>(build.ignoreAreas);
                ignore.RemoveAll(area => !area || area.name == "Minimap");
                ignore.Add(mini);
                build.ignoreAreas = ignore.ToArray();
                EditorUtility.SetDirty(build);
            }
            InstallFonts(hud); LocalizeBaked(hud);
        }

        // The map's own pieces: a disc to clip it round, a wooden ring, the wanderer's arrow, a pin and home's flag.
        static void BakeMapSprites()
        {
            Color C(string hex) => ColorHex(hex);
            Vector2 middle = new Vector2(128, 128);
            Draw("Map disc", 256, 256, Vector4.zero, p => Vector2.Distance(p, middle) < 127f ? Color.white : Color.clear);
            Draw("Map ring", 256, 256, Vector4.zero, p =>
            {
                float r = Vector2.Distance(p, middle);
                if (r > 127.5f || r < 116f) return Color.clear;
                if (r > 125.5f || r < 117.5f) return C("4E321E");
                float grain = .5f + .5f * Mathf.Sin(Mathf.Atan2(p.y - 128f, p.x - 128f) * 40f + r * .6f);
                Color c = Color.Lerp(C("7A5232"), C("9A6A42"), grain);
                if (Mathf.Abs(r - 119.5f) < .9f) c = C("E2BA80");
                if (r > 123.5f) c = Color.Lerp(c, C("C49868"), .5f);
                return c;
            });
            // An arrowhead pointing up (north when unturned), red with a dark rim and a pale heart.
            Draw("Map arrow", 64, 64, Vector4.zero, p =>
            {
                Vector2 tip = new Vector2(32, 60), left = new Vector2(8, 6), right = new Vector2(56, 6), notch = new Vector2(32, 20);
                float Side(Vector2 a, Vector2 b) => ((b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x)) / Vector2.Distance(a, b);
                float inside = Mathf.Min(Mathf.Min(-Side(tip, right), -Side(right, notch)), Mathf.Min(-Side(notch, left), -Side(left, tip)));
                if (inside < 0f) return Color.clear;
                if (inside < 3f) return C("4A1E12");
                return Vector2.Distance(p, new Vector2(32, 34)) < 5f ? C("FFE9C4") : Color.Lerp(C("C8412A"), C("E8664A"), p.y / 64f);
            });
            Draw("Map pin", 32, 32, Vector4.zero, p =>
            {
                float d = Vector2.Distance(p, new Vector2(16, 16));
                if (d > 14f) return Color.clear;
                if (d > 11.5f) return C("3A2616");
                return Color.Lerp(Color.white, C("E6E6E6"), (16f - p.y) / 16f + .2f);
            });
            // Home: a pennant on a pole, planted in a little mound.
            Draw("Map flag", 48, 48, Vector4.zero, p =>
            {
                if (Vector2.Distance(p, new Vector2(18, 6)) < 7f && p.y < 9f) return C("6A4A2E");
                if (p.x > 15.5f && p.x < 19.5f && p.y > 4f && p.y < 44f) return p.x < 16.5f || p.x > 18.5f ? C("2E1E12") : C("8A6440");
                float t = (p.x - 19f) / 24f;
                if (t > 0f && t < 1f && p.y < 43f - t * 7f && p.y > 25f + t * 7f)
                    return p.y > 42f - t * 7f || p.y < 26f + t * 7f || t > .95f ? C("7E2A1A") : Color.Lerp(C("D8492E"), C("F0A04A"), t * .6f);
                return Color.clear;
            });
        }
    }
}
