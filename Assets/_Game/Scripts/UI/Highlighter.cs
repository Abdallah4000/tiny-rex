using UnityEngine;
using UnityEngine.UI;

namespace TinyRex.UI
{
    /// <summary>
    /// Shows the player exactly what to tap, mobile-game style:
    /// - a button: a soft warm glow behind it, its icon hopping, and a white glove that presses in rhythm;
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
            ReleaseTarget();
        }

        // ---- soft glow behind the pointed button, and its icon bouncing ----
        private Image softGlow;
        private RectTransform glowTarget, bounceIcon;
        private Vector2 bounceIconPos;

        /// <summary>Puts the glow right behind the target (same parent) and finds the icon to bounce.</summary>
        private void HoldTarget(RectTransform target)
        {
            if (glowTarget == target && softGlow != null) return;
            ReleaseTarget();
            glowTarget = target;
            Ui.ScrollIntoView(target); // a new target inside a list: the list opens right at it
            if (softGlow == null) // (it goes away with a destroyed parent: make a new one)
            {
                softGlow = Ui.Img(root.TopLayer, root.Skin.softGlow != null ? root.Skin.softGlow : root.Skin.circle, new Color(1f, 0.86f, 0.42f, 0f), "Pointer Glow");
                softGlow.gameObject.AddComponent<LayoutElement>().ignoreLayout = true; // never moves the buttons of a list
            }
            softGlow.type = Image.Type.Simple;
            softGlow.preserveAspect = false;
            softGlow.transform.SetParent(target.parent != null ? target.parent : root.TopLayer, false);
            softGlow.transform.SetSiblingIndex(Mathf.Max(0, target.GetSiblingIndex()));
            softGlow.rectTransform.anchorMin = softGlow.rectTransform.anchorMax = softGlow.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            softGlow.gameObject.SetActive(true);
            Transform icon = target.Find("Icon");
            bounceIcon = icon as RectTransform;
            if (bounceIcon != null) bounceIconPos = bounceIcon.anchoredPosition;
        }

        private void ReleaseTarget()
        {
            if (bounceIcon != null)
            {
                bounceIcon.anchoredPosition = bounceIconPos;
                bounceIcon.localScale = Vector3.one;
            }
            bounceIcon = null;
            glowTarget = null;
            if (softGlow != null)
            {
                softGlow.transform.SetParent(root.TopLayer, false);
                softGlow.gameObject.SetActive(false);
            }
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
            ReleaseTarget();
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

        /// <summary>Point at a UI element: a soft warm glow behind it, its icon bouncing, and the tapping glove.</summary>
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
            frame.gameObject.SetActive(false);
            ripple.gameObject.SetActive(false);
            HoldTarget(target);
            // the player scrolled the target out of sight: no hand floating outside the list
            bool visible = Ui.VisibleInScroll(target);
            hand.gameObject.SetActive(visible);
            if (softGlow != null) softGlow.enabled = visible;
            if (!visible) return;
            p = root.CanvasRect.InverseTransformPoint(target.TransformPoint(target.rect.center)); // after scrolling

            float ph = Phase(t);
            // glow: breathes, and swells a little each time the glove presses
            float rp = Mathf.Repeat(ph - 0.45f, 1f), swell = (1f - rp) * (1f - rp);
            float breathe = 0.6f + Mathf.Sin(t * 4f) * 0.15f + swell * 0.25f;
            softGlow.transform.position = target.TransformPoint(target.rect.center);
            float grow = Mathf.Max(70f, Mathf.Min(target.rect.width, target.rect.height) * 0.55f) * (1f + swell * 0.12f);
            softGlow.rectTransform.sizeDelta = target.rect.size + new Vector2(grow, grow);
            softGlow.color = WithAlpha(softGlow.color, breathe);

            // the icon hops up and lands with a little squash, in time with the glove
            if (bounceIcon != null)
            {
                float hop = Mathf.Sin(Mathf.Clamp01(ph / 0.4f) * Mathf.PI);
                float land = ph > 0.4f && ph < 0.55f ? Mathf.Sin((ph - 0.4f) / 0.15f * Mathf.PI) : 0f;
                bounceIcon.anchoredPosition = bounceIconPos + Vector2.up * (hop * Mathf.Min(26f, target.rect.height * 0.14f));
                bounceIcon.localScale = new Vector3(1f + land * 0.1f + hop * 0.06f, 1f - land * 0.1f + hop * 0.06f, 1f);
            }
            _ = frameRound; _ = rippleRound;

            // glove: glides in, presses (smaller), lifts away
            float press = ph < 0.35f ? Mathf.SmoothStep(1f, 0f, ph / 0.35f)
                : ph < 0.55f ? 0f
                : Mathf.SmoothStep(0f, 1f, (ph - 0.55f) / 0.45f);
            Vector2 tip = p + new Vector2(size.x * 0.18f, -size.y * 0.12f);
            hand.rectTransform.anchoredPosition = tip + new Vector2(46f, -54f) * press;
            float s = ph >= 0.35f && ph < 0.55f ? 0.9f : 1f;
            hand.rectTransform.localScale = new Vector3(s, s, 1f);
            hand.transform.SetAsLastSibling();
        }

        private static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);
    }
}
