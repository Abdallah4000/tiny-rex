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
        [Tooltip("Pip full body (rendered from the 3D model), shown standing on the speech box.")]
        public Sprite guideFull;
        [Tooltip("Pip as a drawn puppet for the speech box: body, head (with hat), arm, eyes open/closed, mouth closed/open.")]
        public Sprite pipBody, pipHead, pipArm, pipEyesOpen, pipEyesClosed, pipMouthClosed, pipMouthOpen;
        [Tooltip("Outline ring for highlights and portraits.")]
        public Sprite ring;
        [Tooltip("Need icons in NeedType order: Sleep, Food, Fun, Learning, Health, Hygiene.")]
        public Sprite[] needs = new Sprite[6];

        [Tooltip("Baby dino peeking out of a cracked egg (population: babies).")]
        public Sprite baby;
        [Tooltip("House icon (building badges, town list).")]
        public Sprite home;

        [Header("Storybook style")]
        [Tooltip("Parchment pill with an ink outline (top bar, hints).")]
        public Sprite paperPill;
        [Tooltip("Tileable paper grain for full-screen pages.")]
        public Sprite paperTile;
        [Tooltip("Tileable fossil sketches (bones, skull, ammonite, footprints) laid faintly over full-screen pages.")]
        public Sprite fossilTile;
        [Tooltip("Big faint dinosaur skeleton drawn at the bottom of full-screen pages.")]
        public Sprite fossilSkeleton;
        [Tooltip("Flat list-row card: cream with one thin brown edge (no double border).")]
        public Sprite rowCard;
        [Tooltip("Small cream bone on each side of a page title.")]
        public Sprite titleBone;
        [Tooltip("Wooden bar (bottom dock).")]
        public Sprite wood;
        [Tooltip("Full-colour dock icons: Shop, Dinos, Town, Boost, Hatch, Jobs.")]
        public Sprite[] dockIcons = new Sprite[6];
        [Tooltip("Folded map (the Map button: travel between towns).")]
        public Sprite mapIcon;
        [Tooltip("\"AD\" sign with a red strike (No Ads button and shop card).")]
        public Sprite noAdsIcon;
        [Tooltip("Clothes hanger (the dino card's wardrobe title).")]
        public Sprite hanger;
        [Tooltip("A dino wearing each Wardrobe outfit, in Wardrobe.All order (shop clothes cards, dino card).")]
        public Sprite[] outfitPictures = new Sprite[0];
        [Tooltip("A dino in its town's own outfit (the \"Town style\" card).")]
        public Sprite townStylePicture;
        [Tooltip("Round brass-rimmed button with a cream face (Cozy Wood HUD).")]
        public Sprite brassButton;
        [Tooltip("Dark inset slot on the wooden top bar (numbers sit in it).")]
        public Sprite slot;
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
