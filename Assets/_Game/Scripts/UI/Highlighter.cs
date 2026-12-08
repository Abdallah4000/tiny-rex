using UnityEngine;
using UnityEngine.UI;

namespace TinyRex.UI
{
    /// <summary>
    /// Shows the player exactly what to tap, mobile-game style:
    /// - a button: a glowing outline that fits the button's own shape (pill or card), tap ripples spreading out of
    ///   it, and a white glove that presses in rhythm with the ripples;
    /// - a place in the town: a glowing ring lying on the ground with ripples, and a chunky arrow bouncing above;
    /// - off-screen: a white bubble on the screen edge with the arrow pointing the way.
    /// </summary>
    public sealed class Highlighter
    {
        private const float Beat = 1.15f; // seconds per tap
        private readonly UIRoot root;
        private readonly Image frame, ripple, hand, arrow, ring, ringRipple, edge, edgeArrow;
        private readonly RoundedCorners frameRound, rippleRound;
        private float t;

        public Highlighter(UIRoot root)
        {
            this.root = root;
            UISkin skin = root.Skin;
            Color glow = skin.yellow;
            ring = Ui.Img(root.TopLayer, skin.focusRing, glow, "Ground Ring");
            ringRipple = Ui.Img(root.TopLayer, skin.focusRing, glow, "Ground Ripple");
            arrow = Ui.Img(root.TopLayer, skin.chevron, Color.white, "Arrow");
            arrow.rectTransform.pivot = new Vector2(0.5f, 0f);
            arrow.rectTransform.sizeDelta = new Vector2(120f, 120f);

            ripple = Ui.Img(root.TopLayer, skin.focusFrame, glow, "Ripple");
            ripple.type = Image.Type.Sliced;
            rippleRound = ripple.gameObject.AddComponent<RoundedCorners>();
            frame = Ui.Img(root.TopLayer, skin.focusFrame, glow, "Frame");
            frame.type = Image.Type.Sliced;
            frameRound = frame.gameObject.AddComponent<RoundedCorners>();
            hand = Ui.Img(root.TopLayer, skin.hand, Color.white, "Hand");
            hand.rectTransform.sizeDelta = new Vector2(150f, 150f);
            hand.rectTransform.pivot = new Vector2(0.4f, 0.92f); // fingertip
            hand.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 28f);

            edge = Ui.Img(root.TopLayer, skin.circle, Color.white, "Edge Bubble");
            edge.rectTransform.sizeDelta = new Vector2(124f, 124f);
            Ui.SoftShadow(edge.rectTransform, new Color(0f, 0f, 0f, 0.2f), 14f, 8f);
            edgeArrow = Ui.Img(edge.rectTransform, skin.chevron, Color.white, "Arrow");
            edgeArrow.rectTransform.Stretch(16f, 16f, 16f, 16f);
            Hide();
        }

        public void Hide()
        {
            foreach (Image i in new[] { frame, ripple, hand, arrow, ring, ringRipple, edge }) i.gameObject.SetActive(false);
        }

        private static float Phase(float t) => (t % Beat) / Beat;

        /// <summary>Point at a spot in the 3D town (the ring lies on the ground under it).</summary>
        public void PointAtWorld(Vector3 world, float dt)
        {
            t += dt;
            Vector2 top = root.ScreenOf(world + Vector3.up * 1.6f);
            Vector2 ground = root.ScreenOf(new Vector3(world.x, 0.35f, world.z));
            Rect r = root.CanvasRect.rect;
            const float margin = 120f;
            bool onScreen = ground.x > r.xMin + margin && ground.x < r.xMax - margin && ground.y > r.yMin + 260f && top.y < r.yMax - 300f;
            frame.gameObject.SetActive(false);
            ripple.gameObject.SetActive(false);
            hand.gameObject.SetActive(false);
            ring.gameObject.SetActive(false); // no ring on the town any more: just the bouncing arrow
            ringRipple.gameObject.SetActive(false);
            arrow.gameObject.SetActive(onScreen);
            edge.gameObject.SetActive(!onScreen);
            if (onScreen)
            {
                // ring on the ground (flattened like the iso floor), breathing; ripple spreading out every beat
                float breathe = 1f + Mathf.Sin(t * 4f) * 0.05f;
                ring.rectTransform.anchoredPosition = ground;
                ring.rectTransform.sizeDelta = new Vector2(360f, 190f) * breathe;
                float ph = Phase(t);
                ringRipple.rectTransform.anchoredPosition = ground;
                ringRipple.rectTransform.sizeDelta = new Vector2(360f, 190f) * (1f + ph * 0.7f);
                ringRipple.color = WithAlpha(ringRipple.color, 0.8f * (1f - ph));

                // arrow bounces with a little squash when it lands
                float bounce = Mathf.Abs(Mathf.Sin(t * 3.6f));
                float squash = 1f - (1f - bounce) * (1f - bounce) * 0.18f;
                // the arrow stands right on the ring (well below the coin bubble floating over the building)
                arrow.rectTransform.anchoredPosition = ground + Vector2.up * (70f + bounce * 46f);
                arrow.rectTransform.localScale = new Vector3(2f - squash, squash, 1f);
                arrow.transform.SetAsLastSibling();
                return;
            }
            Vector2 c = r.center, d = (ground - c).normalized;
            float halfW = r.width * 0.5f - margin, halfH = r.height * 0.5f - 300f;
            float k = Mathf.Min(halfW / Mathf.Max(0.001f, Mathf.Abs(d.x)), halfH / Mathf.Max(0.001f, Mathf.Abs(d.y)));
            edge.rectTransform.anchoredPosition = c + d * k - d * Mathf.Abs(Mathf.Sin(t * 4f)) * 18f;
            edgeArrow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg + 90f);
            float pop = 1f + Mathf.Sin(t * 5f) * 0.05f;
            edge.rectTransform.localScale = new Vector3(pop, pop, 1f);
        }

        /// <summary>Point at a UI element: outline fitted to its shape, ripples, and the tapping glove.</summary>
        public void PointAtUi(RectTransform target, float dt)
        {
            t += dt;
            if (target == null || !target.gameObject.activeInHierarchy)
            {
                Hide();
                return;
            }
            Vector2 p = root.CanvasRect.InverseTransformPoint(target.TransformPoint(target.rect.center));
            Vector2 size = target.rect.size * target.lossyScale.x / root.CanvasRect.lossyScale.x;
            arrow.gameObject.SetActive(false);
            ring.gameObject.SetActive(false);
            ringRipple.gameObject.SetActive(false);
            edge.gameObject.SetActive(false);
            frame.gameObject.SetActive(true);
            ripple.gameObject.SetActive(true);
            hand.gameObject.SetActive(true);

            // same corner shape as the element: pills get round ends, big cards a card radius
            float radius = size.y > 180f ? Ui.CardRadius + 14f : -1f;
            frameRound.Radius = radius;
            rippleRound.Radius = radius;

            float ph = Phase(t);
            float glow = 0.75f + Mathf.Sin(t * 6f) * 0.25f;
            frame.rectTransform.anchoredPosition = p;
            frame.rectTransform.sizeDelta = size + new Vector2(34f, 34f);
            frame.color = WithAlpha(frame.color, glow);

            // ripple starts when the glove presses (phase 0.45) and spreads for the rest of the beat
            float rp = Mathf.Repeat(ph - 0.45f, 1f);
            ripple.rectTransform.anchoredPosition = p;
            ripple.rectTransform.sizeDelta = size + new Vector2(34f, 34f) + Vector2.one * (rp * 90f);
            ripple.color = WithAlpha(ripple.color, 0.85f * (1f - rp));

            // glove: glides in, presses (smaller), lifts away
            float press = ph < 0.35f ? Mathf.SmoothStep(1f, 0f, ph / 0.35f)
                : ph < 0.55f ? 0f
                : Mathf.SmoothStep(0f, 1f, (ph - 0.55f) / 0.45f);
            Vector2 tip = p + new Vector2(size.x * 0.18f, -size.y * 0.12f);
            hand.rectTransform.anchoredPosition = tip + new Vector2(46f, -54f) * press;
            float s = ph >= 0.35f && ph < 0.55f ? 0.9f : 1f;
            hand.rectTransform.localScale = new Vector3(s, s, 1f);
            frame.transform.SetAsLastSibling();
            hand.transform.SetAsLastSibling();
        }

        private static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);
    }
}
