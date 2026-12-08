using UnityEngine;
using UnityEngine.UI;

namespace TinyRex.UI
{
    /// <summary>
    /// Shows the player exactly what to tap: a pulsing ring and a bouncing arrow on a place in the town, or a ring
    /// and a hand on a button. If the place is off-screen, an arrow on the screen edge points the way.
    /// </summary>
    public sealed class Highlighter
    {
        private readonly UIRoot root;
        private readonly Image ring, arrow, hand, edge;
        private float t;

        public Highlighter(UIRoot root)
        {
            this.root = root;
            UISkin skin = root.Skin;
            ring = Ui.Img(root.TopLayer, skin.ring, skin.yellow, "Focus Ring");
            arrow = Ui.Img(root.TopLayer, skin.up, skin.yellow, "Focus Arrow");
            arrow.rectTransform.sizeDelta = new Vector2(110f, 110f);
            arrow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 180f);
            arrow.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(0f, -6f);
            hand = Ui.Img(root.TopLayer, skin.hand, Color.white, "Focus Hand");
            hand.rectTransform.sizeDelta = new Vector2(130f, 130f);
            hand.rectTransform.pivot = new Vector2(0.3f, 1f);
            edge = Ui.Img(root.TopLayer, skin.up, skin.orange, "Edge Arrow");
            edge.rectTransform.sizeDelta = new Vector2(120f, 120f);
            edge.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(0f, -6f);
            Hide();
        }

        public void Hide()
        {
            ring.gameObject.SetActive(false);
            arrow.gameObject.SetActive(false);
            hand.gameObject.SetActive(false);
            edge.gameObject.SetActive(false);
        }

        /// <summary>Point at a spot in the 3D town.</summary>
        public void PointAtWorld(Vector3 world, float dt)
        {
            t += dt;
            Vector2 p = root.ScreenOf(world);
            Rect r = root.CanvasRect.rect;
            float margin = 120f;
            bool onScreen = p.x > r.xMin + margin && p.x < r.xMax - margin && p.y > r.yMin + 260f && p.y < r.yMax - 300f;
            hand.gameObject.SetActive(false);
            ring.gameObject.SetActive(onScreen);
            arrow.gameObject.SetActive(onScreen);
            edge.gameObject.SetActive(!onScreen);
            if (onScreen)
            {
                float pulse = 1f + Mathf.Sin(t * 5f) * 0.08f;
                ring.rectTransform.anchoredPosition = p;
                ring.rectTransform.sizeDelta = new Vector2(430f, 240f) * pulse;
                arrow.rectTransform.anchoredPosition = p + Vector2.up * (230f + Mathf.Abs(Mathf.Sin(t * 4f)) * 40f);
                return;
            }
            Vector2 c = r.center, d = (p - c).normalized;
            float halfW = r.width * 0.5f - margin, halfH = r.height * 0.5f - 300f;
            float k = Mathf.Min(halfW / Mathf.Max(0.001f, Mathf.Abs(d.x)), halfH / Mathf.Max(0.001f, Mathf.Abs(d.y)));
            edge.rectTransform.anchoredPosition = c + d * k - d * Mathf.Abs(Mathf.Sin(t * 4f)) * 24f;
            edge.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90f);
        }

        /// <summary>Point at a UI element (button).</summary>
        public void PointAtUi(RectTransform target, float dt)
        {
            t += dt;
            if (target == null || !target.gameObject.activeInHierarchy)
            {
                Hide();
                return;
            }
            Vector2 p = root.CanvasRect.InverseTransformPoint(target.TransformPoint(target.rect.center));
            arrow.gameObject.SetActive(false);
            edge.gameObject.SetActive(false);
            ring.gameObject.SetActive(true);
            hand.gameObject.SetActive(true);
            float pulse = 1f + Mathf.Sin(t * 5f) * 0.08f;
            Vector2 size = target.rect.size * target.lossyScale.x / root.CanvasRect.lossyScale.x;
            ring.rectTransform.anchoredPosition = p;
            ring.rectTransform.sizeDelta = (size + new Vector2(60f, 60f)) * pulse;
            hand.rectTransform.anchoredPosition = p + new Vector2(size.x * 0.15f, -size.y * 0.1f - Mathf.Abs(Mathf.Sin(t * 4f)) * 30f);
            hand.transform.SetAsLastSibling();
        }
    }
}
