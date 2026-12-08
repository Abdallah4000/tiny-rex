using UnityEngine;

namespace TinyRex.UI
{
    /// <summary>
    /// Look of the whole UI: sprites, icons, colours, font, sounds. Asset: Data/UI/UISkin.asset (sprites are generated
    /// into Art/UI by "Tiny Rex → Update Project"; replace any PNG there with final art at the same path).
    /// </summary>
    [CreateAssetMenu(fileName = "UISkin", menuName = "Tiny Rex/UI Skin")]
    public sealed class UISkin : ScriptableObject
    {
        [Header("Fonts (empty = Unity's built-in font)")]
        [Tooltip("Body text (Tiny Rex Rounded Regular).")]
        public Font font;
        [Tooltip("Titles, buttons and numbers (Tiny Rex Rounded Bold).")]
        public Font fontBold;

        [Header("Shapes (9-sliced)")]
        public Sprite panel;
        public Sprite button;
        public Sprite pill;
        public Sprite circle;
        public Sprite softGlow;
        [Tooltip("Soft blurred rounded shape used as the drop shadow under cards and buttons.")]
        public Sprite shadow;

        [Header("Icons")]
        public Sprite coin;
        public Sprite gem;
        public Sprite egg;
        public Sprite star;
        public Sprite gear;
        public Sprite bag;
        public Sprite dino;
        public Sprite bolt;
        public Sprite lockIcon;
        public Sprite up;
        public Sprite close;
        public Sprite plus;
        public Sprite check;
        public Sprite hand;
        public Sprite briefcase;
        public Sprite play;
        [Tooltip("Pip the guide's portrait (dialogue box and quest tracker).")]
        public Sprite guide;
        [Tooltip("Outline ring for highlights and portraits.")]
        public Sprite ring;
        [Tooltip("Need icons in NeedType order: Sleep, Food, Fun, Learning, Health, Hygiene.")]
        public Sprite[] needs = new Sprite[6];

        [Tooltip("House icon (building badges, town list).")]
        public Sprite home;
        [Tooltip("Soft cloud sprites for the fog over places you can't reach yet.")]
        public Sprite[] clouds = new Sprite[0];

        [Header("Tutorial pointer")]
        [Tooltip("Glowing rounded outline fitted around a button (sliced).")]
        public Sprite focusFrame;
        [Tooltip("Glowing ring laid on the ground under a building.")]
        public Sprite focusRing;
        [Tooltip("Chunky bouncing arrow (points down) with a white border.")]
        public Sprite chevron;

        [Header("Hatching show")]
        [Tooltip("Light rays that spin behind a new dino.")]
        public Sprite rays;
        [Tooltip("Crack lines drawn over the egg while it wobbles.")]
        public Sprite eggCracks;
        [Tooltip("Top and bottom halves of the egg shell (they fly apart).")]
        public Sprite eggTop;
        public Sprite eggBottom;
        [Tooltip("Small confetti piece (tinted at runtime).")]
        public Sprite confetti;
        [Tooltip("Full-screen hatching background, and the straw nest (back half behind the egg, front lip over it).")]
        public Sprite hatchBg;
        public Sprite nestBack;
        public Sprite nestFront;

        [Header("Colours")]
        public Color green = new Color32(0x3F, 0xC4, 0x6A, 0xFF);
        public Color orange = new Color32(0xFF, 0x8A, 0x3D, 0xFF);
        public Color blue = new Color32(0x3C, 0x8F, 0xE0, 0xFF);
        public Color purple = new Color32(0x8A, 0x5C, 0xF0, 0xFF);
        public Color yellow = new Color32(0xF6, 0xB9, 0x3B, 0xFF);
        public Color red = new Color32(0xF0, 0x6A, 0x6A, 0xFF);
        public Color grey = new Color32(0xB8, 0xB3, 0xC6, 0xFF);
        public Color ink = new Color32(0x3B, 0x34, 0x48, 0xFF);
        public Color soft = new Color32(0x8A, 0x82, 0x99, 0xFF);
        public Color card = new Color32(0xFF, 0xFA, 0xF2, 0xFF);
        public Color hudPill = new Color32(0x2E, 0x2A, 0x3D, 0xE6);
        public Color dim = new Color(0.12f, 0.1f, 0.18f, 0.55f);
        [Tooltip("Need icon colours in NeedType order.")]
        public Color[] needColors =
        {
            new Color32(0x8A, 0x9B, 0xF0, 0xFF), new Color32(0xFF, 0x9F, 0x5A, 0xFF), new Color32(0xFF, 0x8F, 0xA3, 0xFF),
            new Color32(0x3C, 0x8F, 0xE0, 0xFF), new Color32(0xF0, 0x6A, 0x6A, 0xFF), new Color32(0x4F, 0xC3, 0xE0, 0xFF),
        };

        [Header("Sounds (optional)")]
        public AudioClip click;
        public AudioClip coinSound;
        public AudioClip upgrade;
        public AudioClip hatch;
        public AudioClip unlock;
        public AudioClip error;

        [Header("Effects")]
        [Tooltip("Particle material for sparkles and confetti.")]
        public Material particleMaterial;
        [Tooltip("Material for text in the 3D town (TinyRex/WorldText); the font texture is set at runtime.")]
        public Material worldText;
        [Tooltip("Material for pictures in the 3D town (TinyRex/WorldSprite), e.g. on locked plots' billboards.")]
        public Material worldSprite;

        [Header("Links")]
        [Tooltip("Privacy policy page opened from Settings.")]
        public string privacyUrl = "";

        private Font cachedFont;

        public Font Font
        {
            get
            {
                if (font != null) return font;
                if (cachedFont == null) cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return cachedFont;
            }
        }

        /// <summary>Bold font, or the regular one if no bold is set.</summary>
        public Font FontBold => fontBold != null ? fontBold : Font;

        /// <summary>True when a real bold font is set (then Unity's fake bold isn't needed).</summary>
        public bool HasBoldFont => fontBold != null;
    }
}
