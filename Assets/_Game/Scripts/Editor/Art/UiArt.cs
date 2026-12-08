using System;
using System.IO;
using System.Linq;
using Plunkiva.Core.EditorTools;
using TinyRex.UI;
using UnityEditor;
using UnityEngine;

namespace TinyRex.EditorTools
{
    /// <summary>
    /// Draws the UI sprites (rounded panels / buttons / pills and ~25 icons) with the kit's PixelCanvas + Sdf into
    /// Art/UI/*.png and fills the UISkin asset. A PNG is only (re)drawn if it is missing or still labelled as
    /// generated, so your own final art at the same path is never overwritten.
    /// </summary>
    public static class UiArt
    {
        private const string Folder = "Assets/_Game/Art/UI";
        public const string SkinPath = "Assets/_Game/Data/UI/UISkin.asset";
        private const float Scale = 2f; // design 128 → 256 px

        private static Vector2 V(float x, float y) => new Vector2(x, y);

        public static UISkin Build()
        {
            ArtKit.EnsureFolder(Folder);
            ArtKit.EnsureFolder("Assets/_Game/Data/UI");
            Color ink = new Color32(0x2F, 0x35, 0x50, 0xFF), gold = new Color32(0xFF, 0xC9, 0x3D, 0xFF), goldDark = new Color32(0xE0, 0x92, 0x1E, 0xFF);

            var skin = AssetDatabase.LoadAssetAtPath<UISkin>(SkinPath);
            if (skin == null)
            {
                skin = ScriptableObject.CreateInstance<UISkin>();
                AssetDatabase.CreateAsset(skin, SkinPath);
            }

            ApplySoftPremium(skin);
            // Borders equal the corner radius, so RoundedCorners can keep corners perfectly round at any size.
            skin.panel = Sprite("Panel", 128, 128, 48, c => c.Fill(p => Sdf.RoundRect(p, V(64, 64), V(63, 63), 48), Color.white));
            // Pill button: no outline, gentle top-to-bottom gradient (tinted by the button colour at runtime).
            // game-style pill button: a darker lip along the bottom (it looks pressable), a soft gradient face and a gloss
            // stripe on top; greyscale so the button colour tints it
            skin.button = Sprite("Button", 128, 128, 62, c =>
            {
                c.Fill(p => Sdf.RoundRect(p, V(64, 60), V(63, 59), 59), new Color(0.6f, 0.6f, 0.66f));                                // lip
                c.Fill(p => Sdf.RoundRect(p, V(64, 69), V(63, 58), 58), p => Color.Lerp(new Color(0.86f, 0.86f, 0.9f), Color.white, Mathf.Clamp01((p.y - 12f) / 110f))); // face
                c.Fill(p => Mathf.Max(Sdf.RoundRect(p, V(64, 104), V(50, 12), 12), -Sdf.RoundRect(p, V(64, 69), V(63, 58), 58) - 6f), new Color(1f, 1f, 1f, 0.45f)); // gloss
            });
            skin.pill = Sprite("Pill", 128, 64, 31, c => c.Fill(p => Sdf.RoundRect(p, V(64, 32), V(63, 31), 31), Color.white));
            skin.shadow = Sprite("Shadow", 128, 128, 56, c => c.FillSoft(p => Sdf.RoundRect(p, V(64, 64), V(36, 36), 30), Color.white, 44f));
            skin.circle = Sprite("Circle", 128, 128, 0, c => c.Fill(p => Sdf.Circle(p, V(64, 64), 62), Color.white));
            skin.softGlow = Sprite("SoftGlow", 128, 128, 0, c => c.FillSoft(p => Sdf.Circle(p, V(64, 64), 30), Color.white, 30f));

            skin.coin = Sprite("IconCoin", 128, 128, 0, c =>
            {
                c.Fill(p => Sdf.Circle(p, V(64, 60), 56), goldDark);
                c.Fill(p => Sdf.Circle(p, V(64, 66), 54), gold);
                c.Fill(p => Mathf.Abs(Sdf.Circle(p, V(64, 66), 38)) - 4f, goldDark);
                c.Fill(p => Sdf.RoundRect(p, V(64, 66), V(6, 22), 4), goldDark);
                c.Fill(p => Sdf.Ellipse(p, V(44, 92), V(12, 7)), new Color(1f, 1f, 1f, 0.7f));
            });
            skin.gem = Sprite("IconGem", 128, 128, 0, c =>
            {
                Vector2[] gem = { V(64, 8), V(118, 72), V(96, 104), V(32, 104), V(10, 72) };
                c.Fill(p => Sdf.Polygon(p, gem), new Color32(0x2E, 0x8F, 0xD6, 0xFF));
                c.Fill(p => Sdf.Polygon(p, new[] { V(64, 16), V(106, 72), V(64, 72) }), new Color32(0x7F, 0xD8, 0xFF, 0xFF));
                c.Fill(p => Sdf.Polygon(p, new[] { V(34, 98), V(94, 98), V(106, 74), V(22, 74) }), new Color32(0xA8, 0xF0, 0xFF, 0xFF));
            });
            skin.egg = Sprite("IconEgg", 128, 128, 0, c =>
            {
                c.Fill(p => Sdf.Ellipse(p, V(64, 60), V(44, 56)), new Color32(0xE8, 0xC9, 0x8F, 0xFF));
                c.Fill(p => Sdf.Ellipse(p, V(64, 64), V(42, 54)), new Color32(0xFF, 0xF1, 0xD6, 0xFF));
                c.Fill(p => Sdf.Circle(p, V(48, 78), 9), new Color32(0xFF, 0x9A, 0x5C, 0xFF));
                c.Fill(p => Sdf.Circle(p, V(80, 52), 7), new Color32(0xFF, 0x9A, 0x5C, 0xFF));
                c.Fill(p => Sdf.Circle(p, V(70, 92), 5), new Color32(0xFF, 0x9A, 0x5C, 0xFF));
                c.Fill(p => Sdf.Ellipse(p, V(46, 96), V(8, 12)), new Color(1f, 1f, 1f, 0.8f));
            });
            skin.star = Sprite("IconStar", 128, 128, 0, c =>
            {
                c.Fill(p => Sdf.Star(p, V(64, 62), 62, 30), goldDark);
                c.Fill(p => Sdf.Star(p, V(64, 66), 56, 27), gold);
            });
            skin.gear = Sprite("IconGear", 128, 128, 0, c =>
            {
                c.Fill(p => Mathf.Min(Sdf.Star(p, V(64, 64), 58, 46, 8), Sdf.Circle(p, V(64, 64), 46)), Color.white);
                c.Fill(p => Sdf.Circle(p, V(64, 64), 20), Color.white, true);
            });
            skin.bag = Sprite("IconBag", 128, 128, 0, c =>
            {
                c.Fill(p => Sdf.Arc(p, V(64, 84), 22, 0f, 180f, 6f), Color.white);
                c.Fill(p => Sdf.RoundRect(p, V(64, 52), V(46, 40), 14), Color.white);
            });
            skin.dino = Sprite("IconDino", 128, 128, 0, c =>
            {
                Func<Vector2, float> body = p => Mathf.Min(Mathf.Min(
                    Sdf.Ellipse(p, V(56, 44), V(36, 30)), Sdf.Circle(p, V(82, 80), 26)),
                    Mathf.Min(Sdf.Polygon(p, new[] { V(22, 40), V(2, 22), V(30, 60) }), Sdf.Ellipse(p, V(98, 70), V(18, 13))));
                c.Fill(body, Color.white);
                foreach (Vector2 s in new[] { V(52, 76), V(66, 98), V(36, 70) }) c.Fill(p => Sdf.Circle(p, s, 8), Color.white);
                c.Fill(p => Sdf.Circle(p, V(90, 86), 6), ink);
                c.Fill(p => Sdf.RoundRect(p, V(40, 12), V(8, 10), 4), Color.white);
                c.Fill(p => Sdf.RoundRect(p, V(70, 12), V(8, 10), 4), Color.white);
            });
            skin.bolt = Sprite("IconBolt", 128, 128, 0, c =>
                c.Fill(p => Sdf.Polygon(p, new[] { V(74, 124), V(26, 58), V(58, 58), V(48, 4), V(102, 74), V(68, 74) }), new Color32(0xFF, 0xE0, 0x4A, 0xFF)));
            skin.lockIcon = Sprite("IconLock", 128, 128, 0, c =>
            {
                c.Fill(p => Sdf.Arc(p, V(64, 74), 26, 0f, 180f, 8f), new Color32(0x9A, 0x9E, 0xAD, 0xFF));
                c.Fill(p => Sdf.RoundRect(p, V(64, 46), V(42, 34), 10), gold);
                c.Fill(p => Sdf.Circle(p, V(64, 50), 9), goldDark);
            });
            skin.up = Sprite("IconUp", 128, 128, 0, c =>
                c.Fill(p => Sdf.Polygon(p, new[] { V(64, 118), V(116, 62), V(84, 62), V(84, 10), V(44, 10), V(44, 62), V(12, 62) }), Color.white));
            skin.close = Sprite("IconClose", 128, 128, 0, c =>
                c.Fill(p => Mathf.Min(Sdf.Segment(p, V(30, 30), V(98, 98), 11), Sdf.Segment(p, V(30, 98), V(98, 30), 11)), Color.white));
            skin.plus = Sprite("IconPlus", 128, 128, 0, c =>
                c.Fill(p => Mathf.Min(Sdf.Segment(p, V(64, 22), V(64, 106), 13), Sdf.Segment(p, V(22, 64), V(106, 64), 13)), Color.white));
            skin.check = Sprite("IconCheck", 128, 128, 0, c =>
                c.Fill(p => Mathf.Min(Sdf.Segment(p, V(22, 66), V(52, 34), 12), Sdf.Segment(p, V(52, 34), V(106, 96), 12)), Color.white));
            skin.play = Sprite("IconPlay", 128, 128, 0, c => c.Fill(p => Sdf.Polygon(p, new[] { V(36, 16), V(112, 64), V(36, 112) }), Color.white));
            // pointing glove: index finger up, curled fingers, thumb, blue cuff; ink outline and a soft drop shadow
            skin.hand = Sprite("IconHand", 128, 128, 0, c =>
            {
                Func<Vector2, float> glove = p => Mathf.Min(Mathf.Min(
                        Sdf.RoundRect(p, V(52, 92), V(11, 28), 11),                       // index finger
                        Sdf.RoundRect(p, V(66, 54), V(30, 24), 16)),                       // palm + curled fingers
                    Mathf.Min(Sdf.RoundRect(p, V(34, 58), V(9, 16), 9),                    // thumb
                        Sdf.RoundRect(p, V(70, 70), V(24, 10), 10)));                      // knuckles
                Func<Vector2, float> cuff = p => Sdf.RoundRect(p, V(70, 24), V(26, 11), 8);
                c.FillSoft(p => Mathf.Min(glove(p - V(5, -5)), cuff(p - V(5, -5))), new Color(0f, 0f, 0f, 0.25f), 6f); // shadow
                c.Fill(p => Mathf.Min(glove(p), cuff(p)) - 5f, ink);                                                   // outline
                c.Fill(glove, Color.white);
                c.Fill(cuff, new Color32(0x5B, 0x8D, 0xEF, 0xFF));
                c.Fill(p => Sdf.Segment(p, V(58, 62), V(84, 62), 1.6f), new Color32(0xD6, 0xDA, 0xE6, 0xFF));          // finger crease
                c.Fill(p => Sdf.Ellipse(p, V(48, 106), V(4, 7)), new Color(1f, 1f, 1f, 0.9f));
            });
            // fog clouds: soft cumulus shapes, white on top shading to lilac-grey underneath (two variants)
            skin.clouds = new[]
            {
                Cloud("FogCloudA", new[] { V(70, 64), V(120, 84), V(176, 70), V(210, 56), V(40, 50), V(140, 52) }, new[] { 36f, 46f, 40f, 30f, 28f, 40f }),
                Cloud("FogCloudB", new[] { V(60, 58), V(104, 80), V(150, 90), V(196, 68), V(128, 54) }, new[] { 34f, 40f, 44f, 36f, 44f }),
            };
            skin.home = Sprite("IconHome", 128, 128, 0, c =>
            {
                c.Fill(p => Mathf.Min(Sdf.Polygon(p, new[] { V(64, 118), V(122, 66), V(6, 66) }) - 4f, Sdf.RoundRect(p, V(64, 40), V(40, 34), 6)), Color.white);
                c.Fill(p => Sdf.RoundRect(p, V(64, 26), V(12, 20), 5), Color.white, true); // door
                c.Fill(p => Sdf.RoundRect(p, V(96, 104), V(7, 14), 2), Color.white);      // chimney
            });
            // glowing outline for buttons (sliced; corners kept round by RoundedCorners)
            skin.focusFrame = Sprite("FocusFrame", 128, 128, 48, c =>
            {
                c.FillSoft(p => Mathf.Abs(Sdf.RoundRect(p, V(64, 64), V(50, 50), 36)) - 3f, Color.white, 9f);
                c.Fill(p => Mathf.Abs(Sdf.RoundRect(p, V(64, 64), V(50, 50), 36)) - 4f, Color.white);
            });
            skin.focusRing = Sprite("FocusRing", 128, 128, 0, c =>
            {
                c.FillSoft(p => Mathf.Abs(Sdf.Circle(p, V(64, 64), 50)) - 4f, Color.white, 10f);
                c.Fill(p => Mathf.Abs(Sdf.Circle(p, V(64, 64), 50)) - 5f, Color.white);
                c.Fill(p => Sdf.Circle(p, V(64, 64), 44), new Color(1f, 1f, 1f, 0.18f));
            });
            skin.chevron = Sprite("Chevron", 128, 128, 0, c =>
            {
                Vector2[] arrow = { V(64, 8), V(116, 64), V(86, 64), V(86, 120), V(42, 120), V(42, 64), V(12, 64) };
                Func<Vector2, float> shape = p => Sdf.Polygon(p, arrow) - 2f;
                c.FillSoft(p => shape(p - V(0, -6)), new Color(0f, 0f, 0f, 0.22f), 6f);
                c.Fill(p => shape(p) - 7f, Color.white);
                c.Fill(shape, p => Color.Lerp(new Color32(0xFF, 0x8A, 0x3D, 0xFF), new Color32(0xFF, 0xD0, 0x4D, 0xFF), Mathf.Clamp01(p.y / 120f)));
                c.Fill(p => Sdf.RoundRect(p, V(56, 100), V(6, 14), 5), new Color(1f, 1f, 1f, 0.55f));
            });
            skin.briefcase = Sprite("IconBriefcase", 128, 128, 0, c =>
            {
                c.Fill(p => Sdf.Arc(p, V(64, 86), 18, 0f, 180f, 6f), new Color32(0x6B, 0x4A, 0x33, 0xFF));
                c.Fill(p => Sdf.RoundRect(p, V(64, 52), V(52, 36), 12), new Color32(0xA8, 0x77, 0x4A, 0xFF));
                c.Fill(p => Sdf.RoundRect(p, V(64, 58), V(52, 4), 2), new Color32(0x6B, 0x4A, 0x33, 0xFF));
                c.Fill(p => Sdf.RoundRect(p, V(64, 58), V(10, 9), 3), gold);
            });

            skin.ring = Sprite("Ring", 128, 128, 0, c => c.Fill(p => Mathf.Abs(Sdf.Circle(p, V(64, 64), 56)) - 6f, Color.white));
            var palette = AssetDatabase.LoadAssetAtPath<TinyRex.Town.Palette>(TinyRexProjectSetup.PalettePath);
            Color body = palette.guideBody, light = ArtKit.Shade(body, 0.3f), hat = palette.guideHat, band = palette.guideHatBand;
            skin.guide = Sprite("GuidePortrait", 128, 128, 0, c =>
            {
                c.Fill(p => Sdf.Circle(p, V(64, 54), 47), ArtKit.Shade(body, -0.2f));                 // head shade
                c.Fill(p => Sdf.Circle(p, V(64, 57), 44), body);                                      // head
                c.Fill(p => Sdf.Ellipse(p, V(64, 36), V(34, 20)), light);                             // snout
                c.Fill(p => Sdf.Arc(p, V(64, 40), 14, 200f, 340f, 2.5f), ink);                      // smile
                foreach (float x in new[] { 30f, 98f }) c.Fill(p => Sdf.Ellipse(p, V(x, 42), V(9, 6)), palette.dinoCheek);
                foreach (float x in new[] { 46f, 82f })
                {
                    c.Fill(p => Sdf.Ellipse(p, V(x, 62), V(12, 14)), Color.white);
                    c.Fill(p => Sdf.Ellipse(p, V(x + 1, 61), V(7.5f, 9)), ink);
                    c.Fill(p => Sdf.Circle(p, V(x + 4, 66), 3f), Color.white);
                }
                c.Fill(p => Sdf.Ellipse(p, V(64, 92), V(60, 11)), ArtKit.Shade(hat, -0.15f));        // brim
                c.Fill(p => Mathf.Max(Sdf.Ellipse(p, V(64, 96), V(36, 28)), 94f - p.y), hat);        // dome
                c.Fill(p => Sdf.RoundRect(p, V(64, 98), V(36, 5), 3), band);                         // band
            });

            skin.needs = new[]
            {
                Sprite("NeedSleep", 128, 128, 0, c => { c.Fill(p => Sdf.Circle(p, V(64, 64), 50), Color.white); c.Fill(p => Sdf.Circle(p, V(88, 82), 42), Color.white, true); }),
                Sprite("NeedFood", 128, 128, 0, c =>
                {
                    c.Fill(p => Mathf.Max(Sdf.Ellipse(p, V(64, 70), V(52, 40)), 70f - p.y), Color.white);
                    c.Fill(p => Sdf.RoundRect(p, V(64, 58), V(54, 7), 6), Color.white);
                    c.Fill(p => Sdf.RoundRect(p, V(64, 34), V(50, 12), 10), Color.white);
                }),
                Sprite("NeedFun", 128, 128, 0, c =>
                {
                    c.Fill(p => Sdf.Circle(p, V(64, 64), 52), Color.white);
                    c.Fill(p => Mathf.Abs(Sdf.Circle(p, V(20, 64), 54)) - 6f, Color.white, true);
                }),
                Sprite("NeedLearning", 128, 128, 0, c =>
                {
                    c.Fill(p => Sdf.Polygon(p, new[] { V(10, 26), V(62, 18), V(62, 104), V(10, 112) }), Color.white);
                    c.Fill(p => Sdf.Polygon(p, new[] { V(66, 18), V(118, 26), V(118, 112), V(66, 104) }), Color.white);
                }),
                Sprite("NeedHealth", 128, 128, 0, c => c.Fill(p => Sdf.Heart(p, V(64, 60), 50), Color.white)),
                Sprite("NeedHygiene", 128, 128, 0, c =>
                    c.Fill(p => Mathf.Min(Sdf.Circle(p, V(64, 46), 36), Sdf.Polygon(p, new[] { V(64, 122), V(98, 58), V(30, 58) })), Color.white)),
            };
            // ---------- hatching show ----------
            skin.rays = Sprite("Rays", 128, 128, 0, c =>
            {
                for (int i = 0; i < 12; i++)
                {
                    float a = i * 30f * Mathf.Deg2Rad, w = 7.5f * Mathf.Deg2Rad;
                    Vector2 o = V(64, 64), p1 = o + V(Mathf.Cos(a - w), Mathf.Sin(a - w)) * 90f, p2 = o + V(Mathf.Cos(a + w), Mathf.Sin(a + w)) * 90f;
                    c.Fill(p => Mathf.Max(Sdf.Polygon(p, new[] { o, p1, p2 }), Sdf.Circle(p, o, 63)),
                        p => new Color(1f, 1f, 1f, 0.75f * Mathf.Clamp01(1f - (p - o).magnitude / 64f)));
                }
            });
            Color shell = new Color32(0xFF, 0xF1, 0xD6, 0xFF), shellEdge = new Color32(0xE8, 0xC9, 0x8F, 0xFF), spot = new Color32(0xFF, 0x9A, 0x5C, 0xFF);
            Func<float, float> zig = x => 62f + 9f * (Mathf.PingPong(x / 11f, 1f) * 2f - 1f);
            void Egg(PixelCanvas c, Func<Vector2, float> clip)
            {
                c.Fill(p => Mathf.Max(Sdf.Ellipse(p, V(64, 60), V(44, 56)), clip(p)), shellEdge);
                c.Fill(p => Mathf.Max(Sdf.Ellipse(p, V(64, 64), V(42, 54)), clip(p)), shell);
                c.Fill(p => Mathf.Max(Sdf.Circle(p, V(48, 78), 9), clip(p)), spot);
                c.Fill(p => Mathf.Max(Sdf.Circle(p, V(80, 52), 7), clip(p)), spot);
                c.Fill(p => Mathf.Max(Sdf.Circle(p, V(70, 92), 5), clip(p)), spot);
                c.Fill(p => Mathf.Max(Sdf.Ellipse(p, V(46, 96), V(8, 12)), clip(p)), new Color(1f, 1f, 1f, 0.8f));
            }
            skin.eggTop = Sprite("EggTop", 128, 128, 0, c => Egg(c, p => zig(p.x) - p.y));
            skin.eggBottom = Sprite("EggBottom", 128, 128, 0, c => Egg(c, p => p.y - zig(p.x)));
            skin.eggCracks = Sprite("EggCracks", 128, 128, 0, c =>
            {
                Color crack = new Color32(0x8A, 0x5A, 0x34, 0xFF);
                Vector2[] main = { V(62, 112), V(54, 96), V(68, 84), V(56, 70), V(66, 58) };
                for (int i = 0; i < main.Length - 1; i++) { Vector2 a = main[i], b = main[i + 1]; c.Fill(p => Sdf.Segment(p, a, b, 2.6f), crack); }
                c.Fill(p => Sdf.Segment(p, V(68, 84), V(84, 78), 2.2f), crack);
                c.Fill(p => Sdf.Segment(p, V(56, 70), V(42, 74), 2.2f), crack);
                c.Fill(p => Sdf.Segment(p, V(84, 78), V(92, 86), 1.8f), crack);
            });
            skin.confetti = Sprite("Confetti", 128, 128, 0, c => c.Fill(p => Sdf.RoundRect(p, V(64, 64), V(44, 24), 10), Color.white));
            // full-screen hatching scene: night-purple sky with a warm glow in the middle, and a woven straw nest
            skin.hatchBg = Sprite("HatchBackground", 64, 128, 0, c => c.Fill(p => -1f, p =>
            {
                Color top = new Color32(0x3B, 0x2E, 0x6E, 0xFF), bottom = new Color32(0x8C, 0x6B, 0xD8, 0xFF), warm = new Color32(0xFF, 0xD8, 0x9A, 0xFF);
                Color sky = Color.Lerp(bottom, top, Mathf.Clamp01(p.y / 128f));
                float glow = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(p.x * 2f, p.y), new Vector2(64f, 70f)) / 70f);
                return Color.Lerp(sky, warm, glow * glow * 0.55f);
            }));
            Color straw = new Color32(0xD9, 0xA4, 0x5F, 0xFF), strawDark = new Color32(0xA8, 0x74, 0x3C, 0xFF), strawLight = new Color32(0xF2, 0xC9, 0x84, 0xFF);
            skin.nestBack = Sprite("NestBack", 256, 128, 0, c =>
            {
                c.Fill(p => Sdf.Ellipse(p, V(128, 66), V(118, 46)), strawDark);
                c.Fill(p => Sdf.Ellipse(p, V(128, 74), V(96, 30)), new Color32(0x7A, 0x52, 0x2C, 0xFF)); // inside
            });
            skin.nestFront = Sprite("NestFront", 256, 128, 0, c =>
            {
                Func<Vector2, float> lip = p => Mathf.Max(Sdf.Ellipse(p, V(128, 60), V(122, 52)), p.y - 66f);
                c.Fill(lip, p => Color.Lerp(strawDark, straw, Mathf.Clamp01(p.y / 66f)));
                for (int i = 0; i < 16; i++) // woven straws
                {
                    float x = 14f + i * 15f;
                    Vector2 a = V(x, 64f - Mathf.Abs(x - 128f) * 0.12f), b = V(x + (i % 2 == 0 ? 18f : -14f), 14f + Mathf.Abs(x - 128f) * 0.25f);
                    c.Fill(p => Mathf.Max(Sdf.Segment(p, a, b, 2.2f), lip(p)), i % 3 == 0 ? strawLight : ArtKit.Shade(straw, 0.12f));
                }
                c.Fill(p => Mathf.Max(Mathf.Abs(Sdf.Ellipse(p, V(128, 64), V(118, 10))) - 3f, p.y - 70f), strawLight); // rim
            });

            skin.particleMaterial = ArtKit.Glow;
            skin.worldText = WorldMaterial("WorldText", "TinyRexWorldText");
            skin.worldSprite = WorldMaterial("WorldSprite", "TinyRexWorldSprite");
            EditorUtility.SetDirty(skin);
            return skin;
        }

        /// <summary>A soft cloud sprite (256 × 128 design): puffs with a flat bottom, a soft fringe and a shaded underside.</summary>
        private static Sprite Cloud(string name, Vector2[] puffs, float[] radii)
        {
            Func<Vector2, float> shape = p =>
            {
                float d = 1e9f;
                for (int i = 0; i < puffs.Length; i++) d = Mathf.Min(d, Sdf.Circle(p, puffs[i], radii[i]));
                return Mathf.Max(d, 26f - p.y); // flat bottom
            };
            return Sprite(name, 256, 128, 0, c =>
            {
                c.FillSoft(shape, new Color(1f, 1f, 1f, 0.55f), 10f);
                c.Fill(p => shape(p) + 4f, p => Color.Lerp(new Color(0.84f, 0.85f, 0.96f), Color.white, Mathf.Clamp01((p.y - 26f) / 60f)));
            });
        }

        /// <summary>Material for text / pictures in the 3D town (textures are plugged in at runtime).</summary>
        private static Material WorldMaterial(string name, string shaderFile)
        {
            string path = $"Assets/_Game/Art/Materials/{name}.mat";
            var shader = AssetDatabase.LoadAssetAtPath<Shader>($"Assets/_Game/Art/Shaders/{shaderFile}.shader");
            if (shader == null) return null;
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                ArtKit.EnsureFolder("Assets/_Game/Art/Materials");
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = shader;
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>
        /// The chosen UI style "Soft Premium" (owner's pick, option B): calm pastel colours, white frosted cards,
        /// ink-blue text, and the game's own font Tiny Rex Rounded (Tools/FontGenerator/rexfont.js).
        /// Colours are set every run; tweak them here (or in the asset, then remove this call).
        /// </summary>
        private static void ApplySoftPremium(UISkin s)
        {
            Color C(string hex) => ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.magenta;
            s.green = C("#3CCB8F");
            s.orange = C("#FF9F6B");
            s.blue = C("#5B8DEF");
            s.purple = C("#9B7BF2");
            s.yellow = C("#FFC24D");
            s.red = C("#FF6B6B");
            s.grey = C("#B4BACB");
            s.ink = C("#2F3550");
            s.soft = C("#8A90A8");
            s.card = C("#FFFFFF");
            s.hudPill = new Color(1f, 1f, 1f, 0.94f);
            s.dim = new Color(0.18f, 0.21f, 0.31f, 0.38f);
            s.needColors = new[] { C("#8E9CF5"), C("#FF9F6B"), C("#FF8FAB"), C("#5B8DEF"), C("#FF6B6B"), C("#4FC3E0") };

            const string fonts = "Assets/_Game/Art/Fonts/";
            s.font = ImportFont(fonts + "TinyRexRounded-Regular.ttf");
            s.fontBold = ImportFont(fonts + "TinyRexRounded-Bold.ttf");
        }

        private static Font ImportFont(string path)
        {
            if (AssetImporter.GetAtPath(path) is TrueTypeFontImporter importer && importer.fontTextureCase != FontTextureCase.Dynamic)
            {
                importer.fontTextureCase = FontTextureCase.Dynamic;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Font>(path);
        }

        /// <summary>Draws a sprite PNG (unless you replaced it with your own art) and imports it as a UI sprite.</summary>
        private static Sprite Sprite(string name, int w, int h, int border, Action<PixelCanvas> draw)
        {
            string path = $"{Folder}/{name}.png";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            bool generated = existing == null || AssetDatabase.GetLabels(existing).Contains(ArtKit.GeneratedLabel);
            if (generated)
            {
                var canvas = new PixelCanvas(w, h, Scale);
                draw(canvas);
                File.WriteAllBytes(path, canvas.ToPng());
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (tex != null) AssetDatabase.SetLabels(tex, new[] { ArtKit.GeneratedLabel });
            }
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer != null)
            {
                float b = border * Scale;
                bool changed = importer.textureType != TextureImporterType.Sprite || importer.spriteBorder != new Vector4(b, b, b, b);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.spriteBorder = new Vector4(b, b, b, b);
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                if (changed || generated) importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
