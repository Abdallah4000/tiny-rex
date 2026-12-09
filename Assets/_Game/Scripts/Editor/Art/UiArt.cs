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
            // Storybook parchment: warm paper that darkens towards its edge, with a thin ink rule inside the border.
            Color paper = new Color(1f, 0.968f, 0.9f), paperEdge = new Color(0.9f, 0.8f, 0.63f), inkLine = new Color(0.5f, 0.35f, 0.22f, 0.32f);
            float Grain(Vector2 q) { float v = Mathf.Sin(q.x * 12.9898f + q.y * 78.233f) * 43758.5453f; return v - Mathf.Floor(v); }
            skin.panel = Sprite("Panel", 128, 128, 48, c =>
            {
                Func<Vector2, float> card = p => Sdf.RoundRect(p, V(64, 64), V(63, 63), 48);
                c.Fill(card, p =>
                {
                    Color col = Color.Lerp(paperEdge, paper, Mathf.Clamp01(-card(p) / 16f)) * (0.985f + Grain(p) * 0.03f);
                    col.a = 1f;
                    return col;
                });
                c.Fill(p => Mathf.Abs(card(p) + 11f) - 1.1f, inkLine);
            });
            skin.paperPill = Sprite("PaperPill", 128, 64, 31, c =>
            {
                Func<Vector2, float> pill = p => Sdf.RoundRect(p, V(64, 32), V(63, 31), 31);
                c.Fill(pill, p => Color.Lerp(paperEdge, paper, Mathf.Clamp01(-pill(p) / 10f)));
                c.Fill(p => Mathf.Abs(pill(p) + 1.5f) - 1.5f, new Color(0.55f, 0.38f, 0.24f, 0.55f));
            });
            skin.paperTile = Sprite("PaperTile", 128, 128, 0, c => c.Fill(p => -1f, p =>
            {
                float fibre = Mathf.Sin(p.x * 0.9f + Grain(V(Mathf.Floor(p.y / 3f), 1f)) * 6f) * 0.5f + 0.5f;
                Color col = new Color(0.97f, 0.93f, 0.84f) * (0.97f + Grain(p) * 0.05f + fibre * 0.012f);
                col.a = 1f;
                return col;
            }));
            // "Museum label" pages: fossil sketches like an old dinosaur discovery book (brown lines, tinted faint at runtime)
            Color sketch = new Color(0.42f, 0.27f, 0.15f);
            skin.fossilTile = Sprite("FossilTile", 256, 256, 0, c =>
            {
                Skull(c, V(72, 196), 1f, sketch, 1.6f);
                Bone(c, V(188, 214), 70f, -20f, sketch, 1.6f);
                Ammonite(c, V(196, 112), 26f, sketch, 1.6f);
                Foot(c, V(52, 84), 1f, 15f, sketch, 1.6f);
                Foot(c, V(86, 44), 1f, 15f, sketch, 1.6f);
                Fern(c, V(140, 18), 74f, -6f, sketch, 1.3f);
                Spine(c, V(18, 132), 6, 8f, sketch, 1.4f);
                Claw(c, V(232, 32), 1f, sketch, 1.6f);
                Bone(c, V(112, 136), 44f, 60f, sketch, 1.6f);
            });
            skin.fossilSkeleton = Sprite("FossilSkeleton", 512, 256, 0, c =>
            {
                Skull(c, V(410, 168), 2.1f, sketch, 2.4f);
                Spine(c, V(70, 140), 18, -2f, sketch, 2.2f, 15f);
                for (int i = 0; i < 7; i++) // ribs hanging under the back
                {
                    Vector2 top = V(170 + i * 22, 138);
                    c.Fill(p => Mathf.Abs(Sdf.Arc(p, top + V(14, 0), 16 + i % 3 * 3, 180f, 290f, 0f)) - 2.2f, sketch);
                }
                Bone(c, V(150, 82), 72f, -70f, sketch, 2.2f);  // back leg
                Bone(c, V(178, 40), 56f, 60f, sketch, 2.2f);
                Bone(c, V(300, 92), 56f, -60f, sketch, 2.2f);  // little arm
                Foot(c, V(196, 22), 1.4f, 90f, sketch, 2.2f);
                Spine(c, V(8, 160), 5, -20f, sketch, 2f, 12f); // tail
            });
            skin.rowCard = Sprite("RowCard", 128, 128, 28, c =>
            {
                Func<Vector2, float> card = p => Sdf.RoundRect(p, V(64, 64), V(63, 63), 28);
                c.Fill(card, new Color(0.66f, 0.5f, 0.34f, 0.55f));                               // thin warm edge
                c.Fill(p => card(p) + 2.5f, p => Color.Lerp(new Color(1f, 0.965f, 0.9f), new Color(1f, 0.985f, 0.95f), Mathf.Clamp01(p.y / 128f)));
            });
            skin.titleBone = Sprite("TitleBone", 128, 48, 0, c =>
            {
                Func<Vector2, float> bone = p => Mathf.Min(Sdf.RoundRect(p, V(64, 24), V(40, 7), 3f),
                    Mathf.Min(Mathf.Min(Sdf.Circle(p, V(24, 16), 10), Sdf.Circle(p, V(24, 32), 10)), Mathf.Min(Sdf.Circle(p, V(104, 16), 10), Sdf.Circle(p, V(104, 32), 10))));
                c.Fill(p => bone(p) - 3f, new Color32(0x9C, 0x71, 0x48, 0xFF));
                c.Fill(bone, p => Color.Lerp(new Color32(0xEA, 0xD8, 0xB4, 0xFF), new Color32(0xFF, 0xF8, 0xE8, 0xFF), Mathf.Clamp01(p.y / 40f)));
            });
            skin.wood = Sprite("WoodBar", 128, 128, 40, c =>
            {
                Func<Vector2, float> bar = p => Sdf.RoundRect(p, V(64, 64), V(63, 63), 40);
                Color woodDark = new Color(0.47f, 0.3f, 0.19f), woodMid = new Color(0.66f, 0.45f, 0.28f), woodLight = new Color(0.78f, 0.57f, 0.37f);
                c.Fill(bar, woodDark);
                c.Fill(p => Sdf.RoundRect(p, V(64, 68), V(60, 57), 38), p =>
                {
                    float grain = Mathf.Sin(p.y * 0.55f + Mathf.Sin(p.x * 0.07f) * 2.2f) * 0.5f + 0.5f;
                    return Color.Lerp(woodMid, woodLight, grain * 0.5f + Mathf.Clamp01((p.y - 60f) / 70f) * 0.4f);
                });
                c.Fill(p => Mathf.Max(Sdf.RoundRect(p, V(64, 116), V(50, 4), 4), 0f), new Color(1f, 0.9f, 0.7f, 0.35f));
            });
            skin.dockIcons = DockIcons();
            skin.mapIcon = MapIcon();
            // Cozy Wood HUD: brass-rimmed round button (ink outline, brass gradient ring, cream face) and a dark inset slot
            skin.brassButton = Sprite("BrassButton", 128, 128, 0, c =>
            {
                c.Fill(p => Sdf.Circle(p, V(64, 64), 63), new Color32(0x4E, 0x34, 0x22, 0xFF));
                c.Fill(p => Sdf.Circle(p, V(64, 64), 59), p => Color.Lerp(new Color32(0xC9, 0x90, 0x2E, 0xFF), new Color32(0xFF, 0xE0, 0x8A, 0xFF), Mathf.Clamp01(p.y / 128f)));
                c.Fill(p => Sdf.Circle(p, V(64, 62), 47), new Color32(0x9A, 0x6A, 0x22, 0xFF));
                c.Fill(p => Sdf.Circle(p, V(64, 63), 45), p => Color.Lerp(new Color32(0xF3, 0xE3, 0xC4, 0xFF), new Color32(0xFF, 0xFB, 0xF0, 0xFF), Mathf.Clamp01(p.y / 110f)));
                c.Fill(p => Sdf.Ellipse(p, V(64, 92), V(28, 9)), new Color(1f, 1f, 1f, 0.45f));
            });
            skin.slot = Sprite("WoodSlot", 128, 64, 31, c =>
            {
                Func<Vector2, float> pill = p => Sdf.RoundRect(p, V(64, 32), V(63, 31), 31);
                c.Fill(pill, new Color32(0x3E, 0x24, 0x14, 0xFF));
                c.Fill(p => Sdf.RoundRect(p, V(64, 30), V(61, 28), 28), p => Color.Lerp(new Color32(0x5E, 0x3A, 0x20, 0xFF), new Color32(0x4A, 0x2C, 0x18, 0xFF), Mathf.Clamp01(p.y / 64f)));
            });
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

            // chunky gold coin: brown outline, thick lower edge, gradient face, embossed dino footprint, gloss + sparkle
            skin.coin = Sprite("IconCoin", 128, 128, 0, c =>
            {
                Color rim = new Color32(0x8A, 0x52, 0x12, 0xFF), edge = new Color32(0xE8, 0x8E, 0x1A, 0xFF);
                Color faceLow = new Color32(0xFF, 0xB5, 0x2A, 0xFF), faceHigh = new Color32(0xFF, 0xE5, 0x7E, 0xFF);
                c.Fill(p => Sdf.Circle(p, V(64, 62), 61), rim);                                                 // outline
                c.Fill(p => Sdf.Circle(p, V(64, 58), 56), edge);                                                // coin edge (thickness)
                c.Fill(p => Sdf.Circle(p, V(64, 67), 55), p => Color.Lerp(faceLow, faceHigh, Mathf.Clamp01((p.y - 20f) / 96f)));
                c.Fill(p => Mathf.Abs(Sdf.Circle(p, V(64, 67), 42)) - 3f, new Color32(0xE0, 0x8C, 0x1C, 0xFF)); // inner ring
                c.Fill(p => Mathf.Abs(Sdf.Circle(p, V(64, 65), 42)) - 1.5f, new Color(1f, 0.97f, 0.8f, 0.7f));
                Func<Vector2, float> foot = p => Mathf.Min(Sdf.Ellipse(p, V(64, 58), V(14, 12)),
                    Mathf.Min(Sdf.Ellipse(p, V(47, 79), V(6, 9)), Mathf.Min(Sdf.Ellipse(p, V(64, 85), V(6, 9)), Sdf.Ellipse(p, V(81, 79), V(6, 9)))));
                c.Fill(p => foot(p + V(0, 2.5f)), new Color(1f, 0.98f, 0.85f, 0.9f));                            // emboss light
                c.Fill(foot, new Color32(0xD9, 0x7E, 0x12, 0xFF));                                               // footprint
                c.Fill(p => Mathf.Max(Sdf.Ellipse(p, V(42, 96), V(16, 8)), -Sdf.Circle(p, V(64, 67), 55)), new Color(1f, 1f, 1f, 0.75f));
                c.Fill(p => Sdf.Star(p, V(100, 102), 13, 3.5f, 4), Color.white);                                // sparkle
            });
            // faceted blue gem: navy outline, light crown band and table, three-tone pavilion, gloss + sparkle
            skin.gem = Sprite("IconGem", 128, 128, 0, c =>
            {
                Vector2[] gem = { V(64, 8), V(122, 80), V(98, 112), V(30, 112), V(6, 80) };
                c.Fill(p => Sdf.Polygon(p, gem) - 5f, new Color32(0x1C, 0x3F, 0x86, 0xFF));                     // outline
                c.Fill(p => Sdf.Polygon(p, new[] { V(64, 8), V(64, 80), V(6, 80) }), new Color32(0x3E, 0x9C, 0xEC, 0xFF));    // pavilion left
                c.Fill(p => Sdf.Polygon(p, new[] { V(64, 8), V(122, 80), V(64, 80) }), new Color32(0x24, 0x72, 0xCC, 0xFF));  // pavilion right
                c.Fill(p => Sdf.Polygon(p, new[] { V(64, 8), V(88, 80), V(40, 80) }), new Color32(0x62, 0xBE, 0xF7, 0xFF));   // pavilion middle
                c.Fill(p => Sdf.Polygon(p, new[] { V(6, 80), V(122, 80), V(98, 112), V(30, 112) }), new Color32(0x86, 0xD8, 0xFF, 0xFF)); // crown
                c.Fill(p => Sdf.Polygon(p, new[] { V(38, 84), V(90, 84), V(80, 106), V(48, 106) }), new Color32(0xCF, 0xF4, 0xFF, 0xFF)); // table
                c.Fill(p => Sdf.Polygon(p, new[] { V(98, 112), V(122, 80), V(104, 80), V(86, 106) }), new Color32(0x5C, 0xB4, 0xF2, 0xFF)); // crown side shade
                c.Fill(p => Sdf.Segment(p, V(22, 76), V(54, 34), 3.5f), new Color(1f, 1f, 1f, 0.55f));           // gloss
                c.Fill(p => Sdf.Star(p, V(98, 104), 15, 4f, 4), Color.white);                                     // sparkle
                c.Fill(p => Sdf.Star(p, V(30, 60), 7, 2f, 4), new Color(1f, 1f, 1f, 0.85f));
            });
            // clothes hanger: hook on top, wide triangle shoulders (white, tinted at runtime)
            skin.hanger = Sprite("IconHanger", 128, 128, 0, c =>
                c.Fill(p => Mathf.Min(Mathf.Min(
                        Mathf.Min(Sdf.Arc(p, V(64, 98), 13, 0f, 200f, 6f), Sdf.Arc(p, V(64, 98), 13, 270f, 360f, 6f)), // hook
                        Sdf.Segment(p, V(64, 85), V(64, 74), 6f)),
                    Mathf.Min(Mathf.Min(Sdf.Segment(p, V(64, 74), V(10, 36), 7f), Sdf.Segment(p, V(64, 74), V(118, 36), 7f)),
                        Sdf.Segment(p, V(10, 36), V(118, 36), 7f))), Color.white));
            // No Ads: a yellow "AD" sign under a red no-entry ring (white halo so it reads on any button)
            skin.noAdsIcon = Sprite("IconNoAds", 128, 128, 0, c =>
            {
                Color red = new Color32(0xE5, 0x40, 0x46, 0xFF);
                Func<Vector2, float> sign = p => Sdf.RoundRect(p, V(64, 64), V(42, 30), 10);
                Func<Vector2, float> letters = p => Mathf.Min(
                    Mathf.Min(Sdf.Segment(p, V(34, 48), V(45, 80), 4.5f), Mathf.Min(Sdf.Segment(p, V(45, 80), V(56, 48), 4.5f), Sdf.Segment(p, V(39, 59), V(51, 59), 4f))),
                    Mathf.Min(Mathf.Abs(Sdf.RoundRect(p, V(77, 64), V(10, 16), 9)) - 4.5f, Sdf.Segment(p, V(67, 48), V(67, 80), 4.5f)));
                c.Fill(p => sign(p) - 4f, ink);
                c.Fill(sign, p => Color.Lerp(new Color32(0xFF, 0xC2, 0x3A, 0xFF), new Color32(0xFF, 0xE2, 0x7A, 0xFF), Mathf.Clamp01((p.y - 34f) / 60f)));
                c.Fill(letters, ink);
                Func<Vector2, float> ban = p => Mathf.Min(Mathf.Abs(Sdf.Circle(p, V(64, 64), 54)) - 7f,
                    Mathf.Max(Sdf.Segment(p, V(26, 102), V(102, 26), 7f), Sdf.Circle(p, V(64, 64), 54)));
                c.Fill(p => ban(p) - 4f, Color.white);
                c.Fill(ban, red);
                c.Fill(p => Mathf.Max(Mathf.Abs(Sdf.Circle(p, V(64, 64), 57)) - 1.5f, -(p.y - 70f)), new Color(1f, 1f, 1f, 0.5f)); // gloss on top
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
            // baby: a little green dino peeking out of the bottom half of a cracked egg
            skin.baby = Sprite("BabyIcon", 128, 128, 0, c =>
            {
                Color outline = new Color32(0x4E, 0x34, 0x22, 0xFF), green = new Color32(0x8C, 0xD1, 0x6A, 0xFF), egg = new Color32(0xFF, 0xF4, 0xDE, 0xFF);
                float Zig(Vector2 p) { float t = Mathf.Repeat(p.x / 13f, 2f); return 60f + (Mathf.Abs(t - 1f) * 2f - 1f) * 7f; }
                c.Fill(p => Sdf.Circle(p, V(62, 76), 35), outline);                                   // head outline
                c.Fill(p => Sdf.Circle(p, V(62, 76), 31), green);                                     // head
                c.Fill(p => Sdf.Circle(p, V(50, 104), 8), outline);                                   // little crest
                c.Fill(p => Sdf.Circle(p, V(50, 104), 5), new Color32(0xF6, 0xA2, 0x55, 0xFF));
                c.Fill(p => Sdf.Ellipse(p, V(74, 82), V(9, 10)), Color.white);                        // eye
                c.Fill(p => Sdf.Ellipse(p, V(76, 81), V(5, 6)), outline);
                c.Fill(p => Sdf.Circle(p, V(78, 84), 1.8f), Color.white);
                c.Fill(p => Sdf.Ellipse(p, V(84, 68), V(7, 4)), new Color32(0xFF, 0x9F, 0xA8, 0xFF)); // cheek
                c.Fill(p => Mathf.Max(Sdf.Ellipse(p, V(64, 46), V(46, 44)), p.y - Zig(p) - 4f), outline); // shell outline
                c.Fill(p => Mathf.Max(Sdf.Ellipse(p, V(64, 46), V(42, 40)), p.y - Zig(p)), egg);           // shell
                c.Fill(p => Sdf.Circle(p, V(46, 34), 6), new Color32(0x9A, 0x7F, 0xD6, 0xFF));                 // spots
                c.Fill(p => Sdf.Circle(p, V(80, 26), 5), new Color32(0x9A, 0x7F, 0xD6, 0xFF));
            });
            PipPuppet(skin, palette, ink);
            // Pip full body for the speech box: the real 3D model (built before the UI), friendly front 3/4 view
            skin.guideFull = DinoPortraits.OfObject(AssetDatabase.LoadAssetAtPath<GameObject>(DinoArt.GuidePath),
                "Assets/_Game/Art/UI/Dinos", "GuideFull", Quaternion.Euler(8f, 152f, 0f), 1.02f);
            OutfitPictures(skin);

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
            Color nestInk = new Color32(0x5A, 0x38, 0x1C, 0xFF), leaf = new Color32(0x7C, 0xC2, 0x5A, 0xFF), leafDark = new Color32(0x4E, 0x94, 0x3A, 0xFF);
            skin.nestBack = Sprite("NestBack", 256, 128, 0, c =>
            {
                // back rim of the bowl with twigs sticking up, and the deep shaded inside
                c.Fill(p => Sdf.Ellipse(p, V(128, 66), V(122, 50)) - 3f, nestInk);
                c.Fill(p => Sdf.Ellipse(p, V(128, 66), V(120, 48)), p => Color.Lerp(strawDark, straw, Mathf.Clamp01((p.y - 30f) / 70f)));
                for (int i = 0; i < 12; i++)
                {
                    float x = 30f + i * 17f;
                    Vector2 a = V(x, 92f + Mathf.Sin(i * 1.7f) * 4f), b = V(x + (i % 2 == 0 ? 22f : -18f), 104f + Mathf.Cos(i * 2.3f) * 6f);
                    c.Fill(p => Sdf.Segment(p, a, b, 2.4f), i % 3 == 0 ? strawLight : ArtKit.Shade(straw, -0.08f));
                }
                c.Fill(p => Sdf.Ellipse(p, V(128, 72), V(98, 32)), p => Color.Lerp(new Color32(0x4E, 0x30, 0x18, 0xFF), new Color32(0x86, 0x5A, 0x32, 0xFF), Mathf.Clamp01((p.y - 42f) / 60f))); // inside
                c.Fill(p => Sdf.Ellipse(p, V(128, 66), V(70, 14)), new Color(0.2f, 0.1f, 0.05f, 0.35f)); // soft shadow where the egg sits
            });
            skin.nestFront = Sprite("NestFront", 256, 128, 0, c =>
            {
                Func<Vector2, float> lip = p => Mathf.Max(Sdf.Ellipse(p, V(128, 60), V(122, 54)), p.y - 68f);
                c.Fill(p => lip(p) - 3f, nestInk);
                c.Fill(lip, p => Color.Lerp(ArtKit.Shade(strawDark, -0.12f), straw, Mathf.Clamp01(p.y / 68f)));
                // two rows of woven twigs, criss-crossing
                for (int row = 0; row < 2; row++)
                    for (int i = 0; i < 18; i++)
                    {
                        float x = 8f + i * 14f + row * 7f, yTop = row == 0 ? 64f : 40f, yBot = row == 0 ? 34f : 10f;
                        float curve = Mathf.Abs(x - 128f);
                        Vector2 a = V(x, yTop - curve * 0.1f), b = V(x + ((i + row) % 2 == 0 ? 20f : -16f), yBot + curve * 0.2f);
                        Color twig = (i + row) % 3 == 0 ? strawLight : (i + row) % 3 == 1 ? ArtKit.Shade(straw, 0.1f) : ArtKit.Shade(straw, -0.06f);
                        c.Fill(p => Mathf.Max(Sdf.Segment(p, a, b, 2.4f), lip(p)), twig);
                    }
                // stray twig ends poking out of the sides
                foreach (Vector4 s in new[] { new Vector4(10, 54, -14, 64), new Vector4(246, 54, 270, 66), new Vector4(30, 22, 8, 14), new Vector4(226, 22, 250, 12) })
                {
                    Vector2 a = V(s.x, s.y), b = V(s.z, s.w);
                    c.Fill(p => Sdf.Segment(p, a, b, 3.4f), nestInk);
                    c.Fill(p => Sdf.Segment(p, a, b, 2f), strawLight);
                }
                // rim highlight
                c.Fill(p => Mathf.Max(Mathf.Abs(Sdf.Ellipse(p, V(128, 64), V(118, 10))) - 3f, p.y - 72f), strawLight);
                // two leaves and a little feather tucked into the straw
                foreach (Vector3 l in new[] { new Vector3(48, 46, 30), new Vector3(204, 40, -35) })
                {
                    Vector2 lc = V(l.x, l.y);
                    float ang = l.z * Mathf.Deg2Rad;
                    c.Fill(p => Sdf.Ellipse(Sdf.Rotate(p, lc, ang), lc, V(15, 7)) - 2.5f, nestInk);
                    c.Fill(p => Sdf.Ellipse(Sdf.Rotate(p, lc, ang), lc, V(15, 7)), p => Color.Lerp(leafDark, leaf, Mathf.Clamp01((p.y - lc.y + 7f) / 14f)));
                }
                Vector2 fc = V(150, 26);
                c.Fill(p => Sdf.Ellipse(Sdf.Rotate(p, fc, 1.05f), fc, V(16, 5)) - 2f, nestInk);
                c.Fill(p => Sdf.Ellipse(Sdf.Rotate(p, fc, 1.05f), fc, V(16, 5)), new Color32(0xF6, 0xA2, 0xB8, 0xFF));
            });

            skin.particleMaterial = ArtKit.Glow;
            skin.worldText = WorldMaterial("WorldText", "TinyRexWorldText");
            skin.worldSprite = WorldMaterial("WorldSprite", "TinyRexWorldSprite");
            EditorUtility.SetDirty(skin);
            return skin;
        }

        /// <summary>
        /// Full-colour storybook icons for the dock (Shop, Dinos, Town, Boost, Hatch, Jobs): chunky shapes with a warm
        /// ink outline, a shaded side and a highlight, like illustrations from a picture book.
        /// </summary>
        // ---------- Pip as a drawn puppet (speech box): separate parts so the UI can animate him ----------
        private static void PipPuppet(UISkin skin, TinyRex.Town.Palette palette, Color _)
        {
            Color line = new Color32(0x4E, 0x34, 0x22, 0xFF);
            Color body = palette.guideBody, dark = ArtKit.Shade(body, -0.18f), light = ArtKit.Shade(body, 0.28f);
            Color belly = new Color32(0xFF, 0xF1, 0xD6, 0xFF), cheek = new Color32(0xFF, 0x9F, 0xA8, 0xFF);
            Color hat = palette.guideHat, hatDark = ArtKit.Shade(hat, -0.2f), band = palette.guideHatBand, scarf = palette.guideScarf;
            const float W = 5f; // outline width
            // one shape with a brown outline and a soft top-light gradient
            void Part(PixelCanvas c, Func<Vector2, float> sdf, Color fill, Color shade, float top)
            {
                c.Fill(p => sdf(p) - W, line);
                c.Fill(sdf, p => Color.Lerp(shade, fill, Mathf.Clamp01(p.y / top)));
            }

            skin.pipBody = Sprite("PipBody", 256, 256, 0, c =>
            {
                Part(c, p => Sdf.Ellipse(p, V(56, 70), V(50, 24)), body, dark, 90);                    // tail
                foreach (float x in new[] { 96f, 160f }) Part(c, p => Sdf.Ellipse(p, V(x, 24), V(30, 17)), dark, ArtKit.Shade(dark, -0.15f), 40); // feet
                Part(c, p => Sdf.Ellipse(p, V(128, 102), V(78, 88)), body, dark, 190);                 // tummy
                c.Fill(p => Sdf.Ellipse(p, V(128, 92), V(50, 60)), belly);                             // belly patch
                Part(c, p => Sdf.RoundRect(p, V(128, 160), V(70, 15), 14), scarf, ArtKit.Shade(scarf, -0.2f), 176); // scarf
                Part(c, p => Sdf.RoundRect(p, V(164, 126), V(14, 26), 8), scarf, ArtKit.Shade(scarf, -0.2f), 152);   // scarf tail
            });
            skin.pipHead = Sprite("PipHead", 256, 256, 0, c =>
            {
                Part(c, p => Sdf.Ellipse(p, V(128, 108), V(98, 84)), body, dark, 190);                 // head
                c.Fill(p => Sdf.Ellipse(p, V(128, 78), V(72, 44)), light);                            // snout
                foreach (float x in new[] { 56f, 200f }) c.Fill(p => Sdf.Ellipse(p, V(x, 90), V(17, 11)), cheek); // cheeks
                Part(c, p => Sdf.Ellipse(p, V(128, 172), V(122, 20)), hatDark, ArtKit.Shade(hatDark, -0.1f), 192); // brim
                Part(c, p => Mathf.Max(Sdf.Ellipse(p, V(128, 196), V(70, 54)), 174f - p.y), hat, hatDark, 250);    // dome
                c.Fill(p => Sdf.RoundRect(p, V(128, 184), V(70, 9), 4), band);                          // band
            });
            skin.pipArm = Sprite("PipArm", 96, 96, 0, c =>
            {
                Part(c, p => Sdf.Segment(p, V(24, 72), V(64, 34), 15f), body, dark, 90);              // the shoulder is at the top-left
                Part(c, p => Sdf.Circle(p, V(70, 28), 16f), light, body, 44);                         // hand
            });
            skin.pipEyesOpen = Sprite("PipEyesOpen", 256, 128, 0, c =>
            {
                foreach (float x in new[] { 84f, 172f })
                {
                    c.Fill(p => Sdf.Ellipse(p, V(x, 64), V(26, 30)), line);
                    c.Fill(p => Sdf.Ellipse(p, V(x, 64), V(22, 26)), Color.white);
                    c.Fill(p => Sdf.Ellipse(p, V(x + 5, 60), V(14, 17)), line);                       // pupils look a little to the side
                    c.Fill(p => Sdf.Circle(p, V(x + 10, 68), 6f), Color.white);                        // shine
                    c.Fill(p => Sdf.Circle(p, V(x, 52), 2.6f), new Color(1f, 1f, 1f, 0.85f));
                }
            });
            skin.pipEyesClosed = Sprite("PipEyesClosed", 256, 128, 0, c =>
            {
                foreach (float x in new[] { 84f, 172f })
                    c.Fill(p => Sdf.Arc(p, V(x, 56), 20, 20f, 160f, 4f), line);                       // happy closed eyes ^ ^
            });
            skin.pipMouthClosed = Sprite("PipMouthClosed", 128, 64, 0, c =>
                c.Fill(p => Sdf.Arc(p, V(64, 50), 30, 205f, 335f, 4.5f), line));                      // big smile
            skin.pipMouthOpen = Sprite("PipMouthOpen", 128, 64, 0, c =>
            {
                Func<Vector2, float> mouth = p => Mathf.Max(Sdf.Ellipse(p, V(64, 30), V(32, 26)), p.y - 42f); // open smile, flat top
                c.Fill(p => mouth(p) - 4.5f, line);
                c.Fill(mouth, new Color32(0x6B, 0x22, 0x22, 0xFF));
                c.Fill(p => Mathf.Max(Sdf.Ellipse(p, V(64, 14), V(18, 11)), mouth(p)), cheek);          // tongue
            });
        }

        // ---------- fossil sketches (thin brown lines; w = half line width) ----------
        private static float Line(float d, float w) => Mathf.Abs(d) - w;

        private static void Bone(PixelCanvas c, Vector2 ctr, float len, float deg, Color col, float w)
        {
            float a = deg * Mathf.Deg2Rad;
            Vector2 dir = V(Mathf.Cos(a), Mathf.Sin(a)), n = V(-dir.y, dir.x);
            Vector2 p0 = ctr - dir * (len * 0.5f - 6f), p1 = ctr + dir * (len * 0.5f - 6f);
            c.Fill(p => Mathf.Min(Sdf.Segment(p, p0 + n * 3f, p1 + n * 3f, w), Sdf.Segment(p, p0 - n * 3f, p1 - n * 3f, w)), col);
            foreach (float s in new[] { -1f, 1f })
            {
                Vector2 end = ctr + dir * s * (len * 0.5f - 2f);
                foreach (float k in new[] { -1f, 1f })
                {
                    Vector2 knob = end + n * k * 5f;
                    c.Fill(p => Line(Sdf.Circle(p, knob, 5f), w), col);
                }
            }
        }

        private static void Skull(PixelCanvas c, Vector2 o, float s, Color col, float w)
        {
            Vector2 P(float x, float y) => o + V(x, y) * s;
            Vector2[] head = { P(-40, 4), P(-30, 24), P(-6, 32), P(20, 30), P(40, 18), P(44, 6), P(40, -2), P(10, -2), P(-6, -10), P(-30, -12) };
            c.Fill(p => Line(Sdf.Polygon(p, head), w), col);
            c.Fill(p => Line(Sdf.Circle(p, P(-12, 14), 7f * s), w), col);                 // eye socket
            c.Fill(p => Line(Sdf.Ellipse(p, P(14, 14), V(8, 5) * s), w), col);           // window in the skull
            c.Fill(p => Mathf.Min(Sdf.Segment(p, P(-34, -6), P(-6, -22), w), Sdf.Segment(p, P(-6, -22), P(36, -6), w)), col); // jaw
            for (int i = 0; i < 6; i++) // teeth
            {
                Vector2 t0 = P(10 + i * 5, -2), t1 = P(12.5f + i * 5, -8), t2 = P(15 + i * 5, -2);
                c.Fill(p => Mathf.Min(Sdf.Segment(p, t0, t1, w * 0.8f), Sdf.Segment(p, t1, t2, w * 0.8f)), col);
            }
        }

        private static void Ammonite(PixelCanvas c, Vector2 o, float r, Color col, float w)
        {
            var pts = new System.Collections.Generic.List<Vector2>();
            for (int i = 0; i <= 80; i++)
            {
                float a = i * 0.24f, rr = r * Mathf.Exp(-0.11f * a);
                pts.Add(o + V(Mathf.Cos(a), Mathf.Sin(a)) * rr);
            }
            c.Fill(p =>
            {
                float d = float.MaxValue;
                for (int i = 1; i < pts.Count; i++) d = Mathf.Min(d, Sdf.Segment(p, pts[i - 1], pts[i], w));
                for (int i = 0; i < 14; i++) // ribs across the coil
                {
                    float a = i * 0.45f;
                    Vector2 u = V(Mathf.Cos(a), Mathf.Sin(a));
                    d = Mathf.Min(d, Sdf.Segment(p, o + u * r * Mathf.Exp(-0.11f * a), o + u * r * Mathf.Exp(-0.11f * (a + 6.28f)), w * 0.7f));
                }
                return d;
            }, col);
        }

        private static void Foot(PixelCanvas c, Vector2 o, float s, float deg, Color col, float w)
        {
            Quaternion q = Quaternion.Euler(0f, 0f, deg);
            Vector2 P(float x, float y) => o + (Vector2)(q * new Vector3(x, y, 0f)) * s;
            c.Fill(p => Line(Sdf.Ellipse(p, P(0, -6), V(7, 8) * s), w), col);
            c.Fill(p => Mathf.Min(Mathf.Min(Sdf.Segment(p, P(-3, 1), P(-12, 16), w), Sdf.Segment(p, P(0, 2), P(0, 20), w)), Sdf.Segment(p, P(3, 1), P(12, 16), w)), col);
        }

        private static void Fern(PixelCanvas c, Vector2 o, float len, float deg, Color col, float w)
        {
            Quaternion q = Quaternion.Euler(0f, 0f, deg);
            Vector2 P(float x, float y) => o + (Vector2)(q * new Vector3(x, y, 0f));
            c.Fill(p => Sdf.Segment(p, P(0, 0), P(0, len), w), col);
            for (int i = 1; i < 8; i++)
            {
                float y = len * i / 8f, l = 12f * (1f - i / 9f);
                Vector2 a = P(0, y), bl = P(-l * 1.2f, y + 8f), br = P(l * 1.2f, y + 8f);
                c.Fill(p => Mathf.Min(Sdf.Segment(p, a, bl, w), Sdf.Segment(p, a, br, w)), col);
            }
        }

        private static void Spine(PixelCanvas c, Vector2 o, int count, float deg, Color col, float w, float step = 13f)
        {
            float a = deg * Mathf.Deg2Rad;
            Vector2 dir = V(Mathf.Cos(a), Mathf.Sin(a)), n = V(-dir.y, dir.x);
            for (int i = 0; i < count; i++)
            {
                Vector2 ctr = o + dir * (i * step + 5f);
                float half = step * 0.38f;
                c.Fill(p => Line(Sdf.Circle(p, ctr, half), w), col);
                Vector2 tip = ctr + n * (half + 8f);
                c.Fill(p => Sdf.Segment(p, ctr + n * half, tip, w), col);
            }
        }

        private static void Claw(PixelCanvas c, Vector2 o, float s, Color col, float w)
        {
            Vector2[] pts = { o, o + V(14, 4) * s, o + V(18, 22) * s, o + V(8, 10) * s, o + V(-4, 8) * s };
            c.Fill(p => Line(Sdf.Polygon(p, pts), w), col);
        }

        private static Sprite[] DockIcons()
        {
            Color ink = new Color32(0x4E, 0x34, 0x22, 0xFF);
            void Shape(PixelCanvas c, Func<Vector2, float> sdf, Color fill, Color shade)
            {
                c.Fill(p => sdf(p) - 5f, ink);                                           // outline
                c.Fill(sdf, p => Color.Lerp(shade, fill, Mathf.Clamp01((p.y - 20f) / 70f))); // shaded body
            }
            var icons = new Sprite[6];
            icons[0] = Sprite("DockShop", 128, 128, 0, c =>
            {
                Shape(c, p => Sdf.Arc(p, V(64, 82), 20, 0f, 180f, 6f), new Color32(0xC9, 0x7A, 0x3E, 0xFF), new Color32(0x9C, 0x55, 0x28, 0xFF));
                Shape(c, p => Sdf.RoundRect(p, V(64, 50), V(42, 36), 10), new Color32(0xF6, 0xA2, 0x55, 0xFF), new Color32(0xD9, 0x75, 0x33, 0xFF));
                c.Fill(p => Sdf.RoundRect(p, V(64, 64), V(42, 5), 3), new Color32(0xFF, 0xD3, 0x8A, 0xFF));
                c.Fill(p => Sdf.Star(p, V(64, 44), 15, 7), new Color32(0xFF, 0xF0, 0xC8, 0xFF));
            });
            icons[1] = Sprite("DockDinos", 128, 128, 0, c =>
            {
                Func<Vector2, float> head = p => Mathf.Min(Sdf.Circle(p, V(58, 62), 38), Sdf.Ellipse(p, V(86, 50), V(30, 22)));
                Shape(c, head, new Color32(0x8C, 0xD1, 0x6A, 0xFF), new Color32(0x5E, 0xA8, 0x44, 0xFF));
                foreach (Vector2 s in new[] { V(30, 92), V(46, 104), V(64, 106) }) Shape(c, p => Sdf.Circle(p, s, 9), new Color32(0xF6, 0xA2, 0x55, 0xFF), new Color32(0xD9, 0x75, 0x33, 0xFF));
                c.Fill(p => Sdf.Ellipse(p, V(66, 68), V(10, 12)), Color.white);
                c.Fill(p => Sdf.Ellipse(p, V(69, 67), V(6, 8)), ink);
                c.Fill(p => Sdf.Ellipse(p, V(46, 46), V(9, 5)), new Color32(0xFF, 0x9B, 0xB0, 0xFF));
                c.Fill(p => Sdf.Arc(p, V(92, 48), 12, 200f, 330f, 2.5f), ink);
            });
            icons[2] = Sprite("DockTown", 128, 128, 0, c =>
            {
                Shape(c, p => Sdf.RoundRect(p, V(64, 46), V(36, 30), 6), new Color32(0xFF, 0xF1, 0xD6, 0xFF), new Color32(0xE8, 0xCB, 0x98, 0xFF));
                Shape(c, p => Sdf.Polygon(p, new[] { V(64, 116), V(118, 72), V(10, 72) }) - 3f, new Color32(0xE8, 0x75, 0x6A, 0xFF), new Color32(0xB8, 0x4F, 0x48, 0xFF));
                c.Fill(p => Sdf.RoundRect(p, V(64, 32), V(11, 16), 5), new Color32(0x5E, 0x95, 0xDD, 0xFF));
                c.Fill(p => Sdf.RoundRect(p, V(90, 52), V(9, 9), 2), new Color32(0x8E, 0xC9, 0xF2, 0xFF));
            });
            icons[3] = Sprite("DockBoost", 128, 128, 0, c =>
                Shape(c, p => Sdf.Polygon(p, new[] { V(76, 122), V(26, 58), V(58, 58), V(46, 6), V(104, 74), V(70, 74) }), new Color32(0xFF, 0xD9, 0x4F, 0xFF), new Color32(0xF2, 0x9C, 0x2E, 0xFF)));
            icons[4] = Sprite("DockHatch", 128, 128, 0, c =>
            {
                Shape(c, p => Sdf.Ellipse(p, V(64, 62), V(40, 52)), new Color32(0xFF, 0xF4, 0xDE, 0xFF), new Color32(0xE6, 0xC8, 0x92, 0xFF));
                foreach (Vector4 s in new[] { new Vector4(48, 78, 9, 0), new Vector4(80, 50, 7, 0), new Vector4(70, 92, 5, 0) })
                    c.Fill(p => Sdf.Circle(p, V(s.x, s.y), s.z), new Color32(0x9A, 0x7F, 0xD6, 0xFF));
                c.Fill(p => Mathf.Min(Sdf.Segment(p, V(40, 64), V(54, 56), 2.5f), Mathf.Min(Sdf.Segment(p, V(54, 56), V(64, 66), 2.5f), Sdf.Segment(p, V(64, 66), V(78, 58), 2.5f))), ink);
            });
            icons[5] = Sprite("DockJobs", 128, 128, 0, c =>
            {
                Shape(c, p => Sdf.Arc(p, V(64, 80), 18, 0f, 180f, 6f), new Color32(0x8A, 0x5A, 0x34, 0xFF), new Color32(0x6B, 0x42, 0x24, 0xFF));
                Shape(c, p => Sdf.RoundRect(p, V(64, 50), V(48, 34), 10), new Color32(0xB8, 0x7E, 0x4E, 0xFF), new Color32(0x8A, 0x5A, 0x34, 0xFF));
                c.Fill(p => Sdf.RoundRect(p, V(64, 56), V(48, 4), 2), new Color32(0x6B, 0x42, 0x24, 0xFF));
                c.Fill(p => Sdf.RoundRect(p, V(64, 56), V(11, 10), 3), new Color32(0xFF, 0xC9, 0x3D, 0xFF));
            });
            return icons;
        }

        /// <summary>Folded treasure map: three panels, a dashed path and a red pin (the Map button).</summary>
        private static Sprite MapIcon()
        {
            Color ink = new Color32(0x4E, 0x34, 0x22, 0xFF);
            return Sprite("DockMap", 128, 128, 0, c =>
            {
                Vector2[][] panels =
                {
                    new[] { V(10, 26), V(46, 14), V(46, 104), V(10, 114) },
                    new[] { V(46, 14), V(82, 26), V(82, 114), V(46, 104) },
                    new[] { V(82, 26), V(118, 14), V(118, 104), V(82, 114) },
                };
                Color[] fills = { new Color32(0xF6, 0xE3, 0xB8, 0xFF), new Color32(0xEA, 0xD0, 0x9C, 0xFF), new Color32(0xF6, 0xE3, 0xB8, 0xFF) };
                foreach (Vector2[] pts in panels) c.Fill(p => Sdf.Polygon(p, pts) - 4f, ink);
                for (int i = 0; i < 3; i++)
                {
                    Vector2[] pts = panels[i];
                    Color fill = fills[i];
                    c.Fill(p => Sdf.Polygon(p, pts), fill);
                }
                c.Fill(p => Sdf.Ellipse(p, V(30, 82), V(10, 8)), new Color32(0x8C, 0xD1, 0x6A, 0xFF)); // little island
                Vector2[] path = { V(28, 40), V(46, 56), V(62, 48), V(78, 66), V(94, 78) };
                for (int i = 1; i < path.Length; i++)
                {
                    Vector2 a = path[i - 1], b = path[i];
                    for (int k = 0; k < 2; k++)
                    {
                        Vector2 s = Vector2.Lerp(a, b, k * 0.5f + 0.1f), e = Vector2.Lerp(a, b, k * 0.5f + 0.35f);
                        c.Fill(p => Sdf.Segment(p, s, e, 2.6f), new Color32(0xB8, 0x54, 0x3F, 0xFF));
                    }
                }
                c.Fill(p => Sdf.Circle(p, V(96, 86), 13), ink);                                        // pin
                c.Fill(p => Sdf.Circle(p, V(96, 86), 10), new Color32(0xE8, 0x5A, 0x4A, 0xFF));
                c.Fill(p => Sdf.Circle(p, V(93, 89), 3.5f), new Color(1f, 1f, 1f, 0.8f));
            });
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
            // warm, calm tones (owner: "more warming, less bright"): cream cards, plum-brown ink, softer accents
            s.green = C("#5DBB7E");
            s.orange = C("#F2A262");
            s.blue = C("#5E95DD");
            s.purple = C("#9A7FD6");
            s.yellow = C("#F3BD4E");
            s.red = C("#E8756A");
            s.grey = C("#BDB2A8");
            s.ink = C("#4E3A2E");  // warm brown ink, like a storybook
            s.soft = C("#9C8670");
            s.card = C("#FFFDF8"); // near white: the parchment sprite brings the warm paper colour
            s.hudPill = new Color(1f, 0.98f, 0.94f, 0.96f);
            s.dim = new Color(0.22f, 0.15f, 0.12f, 0.4f);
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

        /// <summary>
        /// Shop pictures of the dino clothes and rides: each piece on its own species, rendered from the real 3D model
        /// dressed by the same code the game uses (so the picture shows exactly where it sits).
        /// </summary>
        private static void OutfitPictures(UISkin skin)
        {
            var config = AssetDatabase.LoadAssetAtPath<TinyRex.Dinos.DinoConfig>(GameDataBuilder.DinoConfigPath);
            if (config == null) return;
            GameObject ModelOf(string id)
            {
                foreach (var s in config.species)
                    if (s != null && s.id == id && s.variants.Count > 0 && s.variants[0] != null) return s.variants[0];
                return null;
            }
            const string folder = "Assets/_Game/Art/UI/Outfits";
            var pictures = new Sprite[TinyRex.Dinos.Wardrobe.All.Length];
            for (int i = 0; i < pictures.Length; i++)
            {
                TinyRex.Dinos.Outfit o = TinyRex.Dinos.Wardrobe.All[i];
                GameObject prefab = ModelOf(o.Species);
                if (prefab == null) continue;
                var dino = (GameObject)UnityEngine.Object.Instantiate(prefab);
                dino.hideFlags = HideFlags.HideAndDontSave;
                try
                {
                    TinyRex.Dinos.DinoOutfit.Dress(dino, o.Species, null, new[] { o });
                    bool ride = o.Slot == TinyRex.Dinos.WearSlot.Ride;
                    // rides from a little higher and more to the side, so the wheels show
                    var view = ride ? Quaternion.Euler(22f, 140f, 0f) : Quaternion.Euler(10f, 152f, 0f);
                    pictures[i] = DinoPortraits.OfObject(dino, folder, "Outfit_" + o.Id, view, ride ? 1.12f : 1.25f);
                }
                finally { UnityEngine.Object.DestroyImmediate(dino); }
            }
            skin.outfitPictures = pictures;
            skin.townStylePicture = config.species.Count > 0 && config.species[0] != null && config.species[0].portraits.Count > 0 ? config.species[0].portraits[0] : null;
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
