using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CozyQuest.Editor
{
    // The HUD's look: parchment cards, a stitched leather hotbar, recessed slot sockets with a gold ring for the one
    // in hand, all drawn here as nine-sliced sprites, set in Nunito. Also the wardrobe window.
    public static partial class VillageBuilder
    {
        const string UiFolder = Root + "/Textures/UI";
        static readonly Color Ink = new Color32(0x4A, 0x31, 0x20, 0xFF), InkMuted = new Color32(0x8A, 0x6A, 0x4A, 0xFF), Cream = new Color32(0xFF, 0xF0, 0xCE, 0xFF);

        static Sprite Ui(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(UiFolder + "/" + name + ".png");
        static Font UiFont(bool heavy) => AssetDatabase.LoadAssetAtPath<Font>(Root + "/Imported/Fonts/Nunito-" + (heavy ? "ExtraBold" : "Bold") + ".ttf");
        static Image Skin(Component target, string sprite, float multiplier)
        {
            var image = target.GetComponent<Image>();
            Sprite drawn = Ui(sprite);
            if (!drawn) return image;
            image.sprite = drawn; image.type = Image.Type.Sliced; image.pixelsPerUnitMultiplier = multiplier; image.color = Color.white;
            return image;
        }

        [MenuItem("CozyQuest/Redraw HUD sprites")]
        public static void BakeUiSprites()
        {
            Directory.CreateDirectory(UiFolder);
            Color C(string hex) => ColorHex(hex);
            // Parchment with a stitched border and a soft shadow baked into its margin.
            Draw("Panel", 128, 128, new Vector4(42, 42, 42, 42), p =>
            {
                float d = RoundBox(p, 128, 128, 12f, 26f), shadow = RoundBox(p - new Vector2(0, -3f), 128, 128, 12f, 26f);
                if (d > 0f) return new Color(.16f, .1f, .05f, .32f * Mathf.Pow(Mathf.Clamp01(1f - shadow / 10f), 2f));
                Color c = Color.Lerp(C("EAD4A6"), C("F8EDD1"), (p.y - 12f) / 104f);
                c = Color.Lerp(c, C("D8BE8C"), Mathf.Clamp01(1f - (-d - 5f) / 14f) * .45f);
                if (Mathf.Abs(d + 12.5f) < 1.1f && Dash(p, 6f)) c = Color.Lerp(c, C("A57C4E"), .85f);
                if (d > -2.2f) c = C("7A5535");
                else if (d > -3.4f) c = Color.Lerp(c, C("FBF3DC"), .6f);
                return c;
            });
            // A recessed socket: shadowed under its top rim, catching light along the bottom.
            Draw("Socket", 96, 96, new Vector4(30, 30, 30, 30), p => Socket(p, C("E9D6AA"), C("D6BE8D"), C("A47D4C"), C("A47D4C"), 3f, 0f));
            Draw("Socket gold", 96, 96, new Vector4(30, 30, 30, 30), p => Socket(p, C("FFF6DA"), C("FBE4AA"), C("C98A2B"), C("F4C653"), 4.5f, .55f));
            Draw("Socket target", 96, 96, new Vector4(30, 30, 30, 30), p => Socket(p, C("EEF4DC"), C("DCE8C2"), C("5E9A5A"), C("86BF7C"), 4.5f, .3f));
            Draw("Socket locked", 96, 96, new Vector4(30, 30, 30, 30), p =>
            {
                Color c = Socket(p, C("CFC2A3"), C("C2B391"), C("A8977A"), C("A8977A"), 3f, 0f);
                float d = RoundBox(p, 96, 96, 3f, 18f);
                if (d < -4f && Mathf.Repeat(p.x - p.y, 11f) < 2.2f) c = Color.Lerp(c, C("B3A383"), .7f);
                return c;
            });
            Draw("Padlock", 64, 64, Vector4.zero, p =>
            {
                float ring = Mathf.Abs(Vector2.Distance(p, new Vector2(32, 38)) - 11f) - 3.2f;
                float body = RoundBox(p - new Vector2(0, -8f), 64, 64, 16f, 5f);
                float hole = Vector2.Distance(p, new Vector2(32, 27)) - 3.4f;
                if (body < 0f)
                {
                    if (hole < 0f || (Mathf.Abs(p.x - 32f) < 1.6f && p.y > 19f && p.y < 27f)) return C("4E3A28");
                    return body > -2.2f ? C("5E4630") : Color.Lerp(C("8E6E4A"), C("A8865C"), (p.y - 12f) / 28f);
                }
                if (ring < 0f && p.y > 34f) return C("6B5238");
                return Color.clear;
            });
            // Leather with a stitched seam, for the hotbar.
            Draw("Leather", 128, 64, new Vector4(30, 30, 30, 30), p =>
            {
                float d = RoundBox(p, 128, 64, 5f, 22f), shadow = RoundBox(p - new Vector2(0, -2f), 128, 64, 5f, 22f);
                if (d > 0f) return new Color(.1f, .06f, .03f, .35f * Mathf.Pow(Mathf.Clamp01(1f - shadow / 5f), 2f));
                Color c = Color.Lerp(C("6A4228"), C("8E5E3A"), (p.y - 5f) / 54f);
                if (p.y > 32f) c = Color.Lerp(c, C("A8744A"), Mathf.Clamp01(1f - (-d - 2.5f) / 3f) * .6f);
                if (Mathf.Abs(d + 8f) < 1.1f && Dash(p, 6f)) c = C("E2BA80");
                if (d > -2f) c = C("43291A");
                return c;
            });
            Draw("Badge", 32, 32, Vector4.zero, p =>
            {
                float d = Vector2.Distance(p, new Vector2(16, 16)) - 13f;
                if (d > 0f) return Color.clear;
                return d > -2f ? C("F1D7A0") : Color.Lerp(C("5A3822"), C("7A4E30"), p.y / 32f);
            });
            // A title ribbon with notched tails.
            Draw("Ribbon", 256, 64, new Vector4(54, 0, 54, 0), p =>
            {
                float notch = 14f * (1f - Mathf.Abs(p.y - 32f) / 22f);
                if (p.y < 10f || p.y > 54f || p.x < 4f + notch || p.x > 252f - notch) return Color.clear;
                Color c = Color.Lerp(C("9E4630"), C("C4623F"), (p.y - 10f) / 44f);
                if (p.y > 49f && p.y < 51.5f) c = C("DA8261");
                if (p.y < 13f) c = C("7E3524");
                if ((Mathf.Abs(p.y - 17f) < .9f || Mathf.Abs(p.y - 47f) < .9f) && Mathf.Repeat(p.x, 8f) < 4.5f && p.x > 30f && p.x < 226f) c = Color.Lerp(c, C("F1D7A0"), .75f);
                if (p.x < 30f || p.x > 226f) c *= .82f;
                c.a = 1f; return c;
            });
            Draw("Card", 96, 112, new Vector4(26, 26, 26, 26), p =>
            {
                float d = RoundBox(p, 96, 112, 2f, 14f);
                if (d > 0f) return Color.clear;
                Color c = Color.Lerp(C("F0DFB8"), C("FCF4DF"), p.y / 112f);
                if (d > -2.2f) c = C("CFAF7C");
                return c;
            });
            Draw("Card worn", 96, 112, new Vector4(26, 26, 26, 26), p =>
            {
                float d = RoundBox(p, 96, 112, 2f, 14f);
                if (d > 0f) return Color.clear;
                Color c = Color.Lerp(C("FCE9BC"), C("FFF8E4"), p.y / 112f);
                c = Color.Lerp(c, C("FFD97A"), Mathf.Clamp01(1f - (-d - 3f) / 9f) * .55f);
                if (d > -3.4f) c = Color.Lerp(C("C98A2B"), C("F4C653"), p.y / 112f);
                return c;
            });
            // A carved wooden frame with an open middle, for the wardrobe portrait.
            Draw("Frame", 128, 128, new Vector4(34, 34, 34, 34), p =>
            {
                float outer = RoundBox(p, 128, 128, 1.5f, 16f), inner = RoundBox(p, 128, 128, 14f, 6f);
                if (outer > 0f || inner < 0f) return Color.clear;
                Color c = Color.Lerp(C("7A5232"), C("9A6A42"), .5f + .5f * Mathf.Sin((p.x + p.y * .3f) * .35f));
                if (inner < 2f) c = C("5A3A22");
                else if (outer > -2.5f) c = C("4E321E");
                else if (outer > -4.5f) c = Color.Lerp(c, C("C49868"), .6f);
                return c;
            });
            Draw("Tick", 32, 32, Vector4.zero, p =>
            {
                float d = Vector2.Distance(p, new Vector2(16, 16)) - 13f;
                if (d > 0f) return Color.clear;
                float check = Mathf.Min(Segment(p, new Vector2(9, 16.5f), new Vector2(14, 11)), Segment(p, new Vector2(14, 11), new Vector2(23.5f, 21)));
                if (check < 2.1f) return C("FFFBEF");
                return d > -2f ? C("F5EFD8") : Color.Lerp(C("4E8A3E"), C("6BAA58"), p.y / 32f);
            });
            // A key cap: a pale top face over a darker lip, for the settings and help windows.
            Color KeyCap(Vector2 p, Color face, Color lip, Color rim)
            {
                float d = RoundBox(p, 64, 56, 2f, 11f);
                if (d > 0f) return Color.clear;
                if (d > -2f) return rim;
                float top = RoundBox(p - new Vector2(0, 3f), 64, 56, 5f, 8f);
                return top < 0f ? Color.Lerp(face, Color.Lerp(face, Color.white, .35f), (p.y - 10f) / 40f) : lip;
            }
            Draw("Key", 64, 56, new Vector4(16, 18, 16, 14), p => KeyCap(p, C("F7EDD6"), C("CDB288"), C("8C6A44")));
            Draw("Key waiting", 64, 56, new Vector4(16, 18, 16, 14), p => KeyCap(p, C("FFF1C4"), C("E0AE4C"), C("B97C22")));
            // Round parchment buttons for the corner of the HUD, and the icons that sit on them.
            Draw("Round button", 64, 64, Vector4.zero, p =>
            {
                float r = Vector2.Distance(p, new Vector2(32, 33.5f)), shadow = Vector2.Distance(p, new Vector2(32, 30.5f));
                if (r > 27f) return new Color(.16f, .1f, .05f, .3f * Mathf.Clamp01(1f - (shadow - 27f) / 4f));
                if (r > 25f) return C("7A5535");
                Color c = Color.Lerp(C("EAD4A6"), C("FAF0D6"), (p.y - 8f) / 50f);
                if (Mathf.Abs(r - 21.5f) < .8f && Mathf.Repeat(Mathf.Atan2(p.y - 33.5f, p.x - 32f) * 8f, 2f) < 1.1f) c = Color.Lerp(c, C("A57C4E"), .8f);
                return c;
            });
            // The tidy-rows switch: parchment when off, gold when on, with a little block of tilled rows on it.
            Draw("Round button on", 64, 64, Vector4.zero, p =>
            {
                float r = Vector2.Distance(p, new Vector2(32, 33.5f)), shadow = Vector2.Distance(p, new Vector2(32, 30.5f));
                if (r > 27f) return new Color(.16f, .1f, .05f, .3f * Mathf.Clamp01(1f - (shadow - 27f) / 4f));
                if (r > 24.5f) return Color.Lerp(C("C98A2B"), C("F4C653"), p.y / 64f);
                return Color.Lerp(C("FBE4AA"), C("FFF6DA"), (p.y - 8f) / 50f);
            });
            Draw("Rows", 64, 64, Vector4.zero, p =>
            {
                for (int i = 0; i < 3; i++) for (int j = 0; j < 2; j++)
                {
                    Vector2 cell = new Vector2(14f + i * 12f + 6f, 20f + j * 13f + 6f);
                    if (Mathf.Abs(p.x - cell.x) < 5.2f && Mathf.Abs(p.y - cell.y) < 5.6f)
                        return Mathf.Repeat(p.x - cell.x + 5.2f, 3.5f) < 1.6f ? C("84603F") : C("5E3D24");
                }
                return Color.clear;
            });
            // One picture per farming pattern: its plots as a little block, with a marker for the wanderer below it
            // pointing the way the rows run.
            foreach (Vector2Int size in PlayerToolbelt.Patterns)
            {
                float cell = Mathf.Min(40f / size.x, 40f / size.y, 13f), gap = cell * .18f;
                float width = size.x * cell, depth = size.y * cell, left = 32f - width * .5f, bottom = 17f;
                Draw("Pattern " + size.x + "x" + size.y, 64, 64, Vector4.zero, p =>
                {
                    Vector2 marker = p - new Vector2(32f, 7f);
                    if (marker.y > -4f && marker.y < 5f && Mathf.Abs(marker.x) < (5f - marker.y) * .75f) return C("4E8A3E");
                    float x = p.x - left, y = p.y - bottom;
                    if (x < 0f || y < 0f || x > width || y > depth) return Color.clear;
                    float u = Mathf.Repeat(x, cell), v = Mathf.Repeat(y, cell);
                    if (u > cell - gap || v > cell - gap) return Color.clear;
                    return Mathf.Repeat(u, cell * .34f) < cell * .15f ? C("84603F") : C("5E3D24");
                });
            }
            Draw("Gear", 64, 64, Vector4.zero, p =>
            {
                Vector2 q = p - new Vector2(32, 32);
                float r = q.magnitude, a = Mathf.Atan2(q.y, q.x);
                float tooth = Mathf.Repeat(a / (Mathf.PI * 2f) * 8f, 1f);
                float outer = Mathf.Abs(tooth - .5f) < .22f ? 27f : 21f;
                if (r > outer || r < 8.5f) return Color.clear;
                Color c = Color.Lerp(C("5C3D24"), C("8A6440"), Mathf.Clamp01((q.y - q.x) / 50f + .5f));
                return r < 11f ? C("4A3120") : c;
            });
            Draw("Info", 64, 64, Vector4.zero, p =>
            {
                bool dot = Vector2.Distance(p, new Vector2(32, 47)) < 5.5f;
                bool stem = p.x > 27.5f && p.x < 36.5f && p.y > 14f && p.y < 38f;
                bool foot = p.x > 23f && p.x < 41f && p.y > 12f && p.y < 17f;
                bool cap = p.x > 24f && p.x < 36.5f && p.y > 34f && p.y < 38f;
                return dot || stem || foot || cap ? C("5C3D24") : Color.clear;
            });
            // A sunken groove for a volume slider, the warm fill that rises along it, and the knob.
            Draw("Slider track", 96, 20, new Vector4(10, 0, 10, 0), p =>
            {
                float d = RoundBox(p, 96, 20, 1f, 9f);
                if (d > 0f) return Color.clear;
                if (d > -1.6f) return C("A47D4C");
                return Color.Lerp(C("CDB384"), C("DDC79C"), p.y / 20f);
            });
            Draw("Slider fill", 96, 20, new Vector4(10, 0, 10, 0), p =>
            {
                float d = RoundBox(p, 96, 20, 1f, 9f);
                if (d > 0f) return Color.clear;
                if (d > -1.6f) return C("B97C22");
                return Color.Lerp(C("D39A33"), C("F2C75A"), p.y / 20f);
            });
            Draw("Slider knob", 40, 40, Vector4.zero, p =>
            {
                float r = Vector2.Distance(p, new Vector2(20, 21)), shadow = Vector2.Distance(p, new Vector2(20, 18.5f));
                if (r > 15f) return new Color(.16f, .1f, .05f, .35f * Mathf.Clamp01(1f - (shadow - 15f) / 4f));
                if (r > 13f) return C("8C6A44");
                return Color.Lerp(C("EBD9AF"), C("FFF8E6"), (p.y - 6f) / 30f);
            });
        }
        static Color Socket(Vector2 p, Color top, Color bottom, Color rimLow, Color rimHigh, float rim, float glow)
        {
            float d = RoundBox(p, 96, 96, 3f, 18f);
            if (d > 0f) return Color.clear;
            Color c = Color.Lerp(bottom, top, p.y / 96f);
            if (glow > 0f) c = Color.Lerp(c, ColorHex("FFD97A"), Mathf.Clamp01(1f - (-d - rim) / 10f) * glow);
            if (p.y > 48f) c = Color.Lerp(c, Color.Lerp(bottom, rimLow, .35f), Mathf.Clamp01(1f - (-d - rim) / 7f) * .6f);
            else c = Color.Lerp(c, ColorHex("FBF1D6"), Mathf.Clamp01(1f - (-d - rim) / 3.5f) * .6f);
            if (d > -rim) c = Color.Lerp(rimLow, rimHigh, p.y / 96f);
            return c;
        }
        // Signed distance to a rounded rectangle inset `margin` from the texture's edge; negative inside.
        static float RoundBox(Vector2 p, float width, float height, float margin, float radius)
        {
            Vector2 half = new Vector2(width * .5f - margin, height * .5f - margin);
            Vector2 q = new Vector2(Mathf.Abs(p.x - width * .5f), Mathf.Abs(p.y - height * .5f)) - half + new Vector2(radius, radius);
            return new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;
        }
        static float Segment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t);
        }
        static bool Dash(Vector2 p, float period) => Mathf.Repeat(p.x + p.y, period * 2f) < period;
        // Each pixel is the average of nine samples, which gives every drawn edge a clean antialiased line.
        static void Draw(string name, int width, int height, Vector4 border, Func<Vector2, Color> pixel)
        {
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++) for (int x = 0; x < width; x++)
            {
                Color sum = Color.clear;
                for (int j = 0; j < 3; j++) for (int i = 0; i < 3; i++)
                {
                    Color c = pixel(new Vector2(x + (i + .5f) / 3f, y + (j + .5f) / 3f));
                    sum += new Color(c.r * c.a, c.g * c.a, c.b * c.a, c.a);
                }
                sum /= 9f;
                pixels[y * width + x] = sum.a > .001f ? new Color(sum.r / sum.a, sum.g / sum.a, sum.b / sum.a, sum.a) : Color.clear;
            }
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.SetPixels(pixels); texture.Apply();
            string path = UiFolder + "/" + name + ".png";
            File.WriteAllBytes(path, texture.EncodeToPNG()); Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = border; importer.alphaIsTransparency = true; importer.mipmapEnabled = false; importer.spritePixelsPerUnit = 100;
            importer.filterMode = FilterMode.Bilinear; importer.textureCompression = TextureImporterCompression.Uncompressed; importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
        }

        // A number key in a small leather disc at a slot's top-left corner.
        static void KeyBadge(Transform slot, string key)
        {
            var badge = new GameObject("Key", typeof(RectTransform), typeof(Image)); badge.transform.SetParent(slot, false);
            var rect = (RectTransform)badge.transform; rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = new Vector2(5, -5); rect.sizeDelta = new Vector2(19, 19);
            var image = badge.GetComponent<Image>(); image.sprite = Ui("Badge"); image.raycastTarget = false;
            var digit = Label("Digit", badge.transform, key, Vector2.zero, Vector2.zero, 11, FontStyle.Bold);
            Stretch(digit.rectTransform, 0f); digit.alignment = TextAnchor.MiddleCenter; digit.color = Cream;
        }
        static void Stretch(RectTransform rect, float inset)
        {
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.pivot = new Vector2(.5f, .5f);
            rect.offsetMin = new Vector2(inset, inset); rect.offsetMax = new Vector2(-inset, -inset);
        }
        static RectTransform Ribbon(Transform panel, string title, out Text text)
        {
            RectTransform ribbon = Panel("Title ribbon", panel, new Vector2(.5f, 1), new Vector2(.5f, .5f), new Vector2(0, -8), new Vector2(252, 50));
            Skin(ribbon, "Ribbon", 1.3f);
            text = Label("Title", ribbon, title, Vector2.zero, Vector2.zero, 18, FontStyle.Bold);
            Stretch(text.rectTransform, 0f); text.rectTransform.offsetMin = new Vector2(0, 3); text.alignment = TextAnchor.MiddleCenter; text.color = Cream;
            var shadow = text.gameObject.AddComponent<Shadow>(); shadow.effectColor = new Color(.35f, .12f, .06f, .8f); shadow.effectDistance = new Vector2(0, -1.5f);
            return ribbon;
        }
        static Image Picture(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image)); go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform; rect.anchorMin = rect.anchorMax = anchor; rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = position; rect.sizeDelta = size;
            var image = go.GetComponent<Image>(); image.preserveAspect = true; image.raycastTarget = false;
            return image;
        }

        // ---- The wardrobe window: garment slots on the left, the wanderer in the middle, choices on the right.
        static void BuildCharacterWindow(VillageHud hud, VillagePlayer player)
        {
            if (!hud || !player) return;
            var stale = new List<GameObject>();
            foreach (Transform child in hud.transform) if (child.name == "Wardrobe panel") stale.Add(child.gameObject);
            foreach (Transform child in player.transform) if (child.name == "Wardrobe portrait camera") stale.Add(child.gameObject);
            foreach (GameObject go in stale) Object.DestroyImmediate(go);
            var window = hud.GetComponent<CharacterWindow>();
            if (!window) window = hud.gameObject.AddComponent<CharacterWindow>();
            const float width = 836f, height = 508f, left = 36f;
            RectTransform panel = Panel("Wardrobe panel", hud.transform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 16), new Vector2(width, height));
            Skin(panel, "Panel", 1.5f).raycastTarget = true;
            Ribbon(panel, Lang.English("ui.wardrobe"), out _);
            var close = Label("Close hint", panel, Lang.English("ui.wardrobe_close"), new Vector2(left, -40), new Vector2(200, 18), 12, FontStyle.Normal); close.color = InkMuted;
            var bagLine = Label("Bag", panel, "", new Vector2(width - left - 320, -40), new Vector2(320, 18), 12, FontStyle.Normal);
            bagLine.alignment = TextAnchor.UpperRight; bagLine.color = InkMuted;

            string[] names = { "ui.row_hat", "ui.row_face", "ui.row_shirt", "ui.row_trousers", "ui.row_shoes", "ui.row_gloves", "ui.row_bag" };
            var rows = new RectTransform[CharacterWindow.Slots.Length];
            for (int i = 0; i < rows.Length; i++)
            {
                RectTransform row = Panel("Garment " + CharacterWindow.Slots[i], panel, new Vector2(0, 1), new Vector2(0, 1), new Vector2(left, -64 - i * 56), new Vector2(236, 50));
                Skin(row, "Card", 2.2f).raycastTarget = true;
                RectTransform socket = Panel("Socket", row, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(5, 0), new Vector2(42, 42));
                Skin(socket, "Socket", 2.6f);
                Picture("Icon", row, new Vector2(0, .5f), new Vector2(26, 0), new Vector2(36, 36));
                Picture("Second icon", row, new Vector2(0, .5f), new Vector2(40, -11), new Vector2(22, 22));
                var garment = Label("Garment", row, Lang.English(names[i]), new Vector2(56, -8), new Vector2(172, 14), 10, FontStyle.Bold); garment.color = InkMuted;
                var worn = Label("Worn", row, "", new Vector2(56, -22), new Vector2(174, 20), 13, FontStyle.Bold); worn.color = Ink;
                worn.horizontalOverflow = HorizontalWrapMode.Wrap; worn.resizeTextForBestFit = true; worn.resizeTextMinSize = 9; worn.resizeTextMaxSize = 13;
                rows[i] = row;
            }

            // The portrait sits under a carved frame whose middle is open.
            var portraitGo = new GameObject("Portrait", typeof(RectTransform), typeof(RawImage)); portraitGo.transform.SetParent(panel, false);
            var portraitRect = (RectTransform)portraitGo.transform; portraitRect.anchorMin = portraitRect.anchorMax = portraitRect.pivot = new Vector2(0, 1);
            portraitRect.anchoredPosition = new Vector2(292, -68); portraitRect.sizeDelta = new Vector2(254, 378);
            var portrait = portraitGo.GetComponent<RawImage>(); portrait.color = Color.white; portrait.raycastTarget = true;
            RectTransform frame = Panel("Portrait frame", panel, new Vector2(0, 1), new Vector2(0, 1), new Vector2(284, -60), new Vector2(270, 394));
            Skin(frame, "Frame", 1.6f);
            var turn = Label("Turn hint", frame, Lang.English("ui.drag_to_turn"), Vector2.zero, new Vector2(200, 16), 11, FontStyle.Normal);
            turn.rectTransform.anchorMin = turn.rectTransform.anchorMax = turn.rectTransform.pivot = new Vector2(.5f, 1);
            turn.rectTransform.anchoredPosition = new Vector2(0, -16); turn.alignment = TextAnchor.MiddleCenter; turn.color = InkMuted;

            var choicesTitle = Label("Choices title", panel, "HATS", new Vector2(572, -64), new Vector2(228, 18), 13, FontStyle.Bold); choicesTitle.color = Ink;
            // Twelve choices, three across and four down: up to eight hats or shirts and "nothing".
            var cards = new RectTransform[12];
            for (int i = 0; i < cards.Length; i++)
            {
                RectTransform card = Panel("Choice " + (i + 1), panel, new Vector2(0, 1), new Vector2(0, 1), new Vector2(572 + i % 3 * 78, -88 - i / 3 * 92), new Vector2(74, 88));
                Skin(card, "Card", 2.2f).raycastTarget = true;
                Picture("Icon", card, new Vector2(.5f, 1), new Vector2(0, -30), new Vector2(50, 50));
                var none = Label("None", card, "—", Vector2.zero, new Vector2(50, 30), 24, FontStyle.Bold);
                none.rectTransform.anchorMin = none.rectTransform.anchorMax = none.rectTransform.pivot = new Vector2(.5f, 1);
                none.rectTransform.anchoredPosition = new Vector2(0, -16); none.alignment = TextAnchor.MiddleCenter; none.color = InkMuted;
                var title = Label("Title", card, "", new Vector2(4, -58), new Vector2(66, 16), 10, FontStyle.Bold);
                title.alignment = TextAnchor.UpperCenter; title.color = Ink; title.resizeTextForBestFit = true; title.resizeTextMinSize = 7; title.resizeTextMaxSize = 10;
                var info = Label("Info", card, "", new Vector2(4, -73), new Vector2(66, 12), 8, FontStyle.Normal);
                info.alignment = TextAnchor.UpperCenter; info.color = InkMuted; info.resizeTextForBestFit = true; info.resizeTextMinSize = 6; info.resizeTextMaxSize = 8;
                Picture("Worn", card, new Vector2(1, 1), new Vector2(-10, -10), new Vector2(18, 18)).sprite = Ui("Tick");
                cards[i] = card;
            }
            var detail = Label("Detail", panel, "", new Vector2(left, -464), new Vector2(width - left * 2, 22), 13, FontStyle.Normal); detail.color = InkMuted;

            // The portrait camera sees only the wanderer's layer, lit by a warm lamp while the window is open.
            var cameraGo = new GameObject("Wardrobe portrait camera", typeof(Camera)); cameraGo.transform.SetParent(player.transform, false);
            var camera = cameraGo.GetComponent<Camera>();
            camera.enabled = false; camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = ColorHex("DCD2B2");
            camera.cullingMask = 1 << CharacterWindow.PortraitLayer; camera.fieldOfView = 22f; camera.nearClipPlane = .1f; camera.farClipPlane = 30f;
            camera.allowHDR = false; camera.depth = -10f;
            var data = cameraGo.AddComponent<UniversalAdditionalCameraData>(); data.renderPostProcessing = false; data.renderShadows = true;
            var lampGo = new GameObject("Wardrobe portrait light", typeof(Light)); lampGo.transform.SetParent(cameraGo.transform, false);
            var lamp = lampGo.GetComponent<Light>(); lamp.type = LightType.Point; lamp.range = 8f; lamp.intensity = 1.3f; lamp.color = ColorHex("FFF1DA");
            lamp.shadows = LightShadows.None; lamp.cullingMask = 1 << CharacterWindow.PortraitLayer; lamp.enabled = false;

            window.panel = panel; window.player = player; window.wardrobe = player.GetComponent<Wardrobe>(); window.inventory = hud.GetComponent<InventoryWindow>();
            window.portrait = portrait; window.portraitCamera = camera; window.portraitLight = lamp;
            window.garmentSlots = rows; window.choices = cards; window.choicesTitle = choicesTitle; window.detail = detail; window.bagLine = bagLine;
            window.slotSprite = Ui("Card"); window.slotSelected = Ui("Card worn"); window.cardSprite = Ui("Card"); window.cardWorn = Ui("Card worn");
            panel.gameObject.SetActive(false);
            EditorUtility.SetDirty(window);
        }
    }
}
