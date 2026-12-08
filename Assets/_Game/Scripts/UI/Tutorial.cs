using TinyRex.Buildings;
using TinyRex.Core;
using TinyRex.Town;
using UnityEngine;
using UnityEngine.UI;

namespace TinyRex.UI
{
    /// <summary>
    /// First-session guide (about 3 minutes plus the first grown-up): hatch → collect → upgrade → open the café →
    /// give an adult a job. A hint card at the top plus a bouncing hand pointing at the thing to tap.
    /// Progress is saved (SaveData.tutorialStep), so it never repeats.
    /// </summary>
    public sealed class Tutorial
    {
        private static readonly string[] Hints =
        {
            "Welcome to Dino Town! Tap the egg button to hatch your first dino.",
            "Buildings earn coins. Tap the Nursery to collect them.",
            "Upgrade the Nursery to earn more coins.",
            "Dinos are hungry! Save up and open the Trike Café.",
            "Babies grow up when their needs are met. Give your first grown-up a job (Jobs button).",
        };

        private readonly UIRoot root;
        private readonly RectTransform card, hand;
        private readonly Text text;
        private float bob;

        private SaveData Data => root.Town.SaveData;
        private int Step => Data.tutorialStep;
        public bool Done => Step >= Hints.Length;

        public Tutorial(UIRoot root)
        {
            this.root = root;
            card = Ui.Card(root.TopLayer, new Color(1f, 1f, 1f, 0.96f), "Tutorial");
            card.At(0.5f, 1f, new Vector2(0f, -230f), new Vector2(960f, 170f));
            text = Ui.Label(card, "", 38, root.Skin.ink);
            text.rectTransform.Stretch(30f, 30f, 14f, 14f);
            hand = Ui.Img(root.TopLayer, root.Skin.hand, Color.white, "Hand").rectTransform;
            hand.sizeDelta = new Vector2(130f, 130f);
            hand.pivot = new Vector2(0.3f, 1f);

            root.Town.Bus.Subscribe<Town.CoinsCollected>(OnCollected);
            root.Town.Bus.Subscribe<BuildingUpgraded>(OnUpgraded);
            root.Town.Bus.Subscribe<BuildingUnlocked>(OnUnlocked);
            root.Town.Bus.Subscribe<StaffChanged>(OnStaff);
            root.Town.Bus.Subscribe<DinoHatched>(OnHatched);
        }

        public void Dispose()
        {
            EventBus bus = root.Town != null ? root.Town.Bus : null;
            if (bus == null) return;
            bus.Unsubscribe<Town.CoinsCollected>(OnCollected);
            bus.Unsubscribe<BuildingUpgraded>(OnUpgraded);
            bus.Unsubscribe<BuildingUnlocked>(OnUnlocked);
            bus.Unsubscribe<StaffChanged>(OnStaff);
            bus.Unsubscribe<DinoHatched>(OnHatched);
        }

        private void Advance(int from)
        {
            if (Step != from) return;
            Data.tutorialStep++;
            root.Town.SaveNow();
        }

        private void OnHatched(DinoHatched e) => Advance(0);
        private void OnCollected(Town.CoinsCollected e) => Advance(1);
        private void OnUpgraded(BuildingUpgraded e) => Advance(2);
        private void OnUnlocked(BuildingUnlocked e) { if (e.Id == "cafe") Advance(3); }
        private void OnStaff(StaffChanged e) => Advance(4);

        public void Tick(float dt)
        {
            if (Done || root.Town.Model == null)
            {
                card.gameObject.SetActive(false);
                hand.gameObject.SetActive(false);
                return;
            }
            // If something was already done another way (e.g. the café opened early), skip ahead.
            if (Step == 3 && root.Town.Model.Get("cafe") != null && root.Town.Model.Get("cafe").Unlocked) Advance(3);

            card.gameObject.SetActive(true);
            if (text.text != Hints[Step]) text.text = Hints[Step];
            bob += dt;
            Vector2? target = Target();
            hand.gameObject.SetActive(target.HasValue);
            if (!target.HasValue) return;
            hand.SetAsLastSibling();
            hand.anchoredPosition = target.Value + new Vector2(10f, -10f - Mathf.Abs(Mathf.Sin(bob * 4f)) * 30f);
        }

        private Vector2? Target()
        {
            HudPanel hud = root.Hud;
            if (root.BlocksWorld && !(Step == 2 && root.BuildingPanel.IsOpen)) return null; // a window is open
            switch (Step)
            {
                case 0: return CenterOf(hud.HatchButton.transform);
                case 1: return World("nursery");
                case 2:
                    return root.BuildingPanel.IsOpen ? CenterOf(root.BuildingPanel.UpgradeButton.transform) : World("nursery");
                case 3:
                    BuildingState cafe = root.Town.Model.Get("cafe");
                    return cafe != null && root.Town.Model.CanUnlock(cafe, out _) ? World("cafe") : (Vector2?)null;
                case 4:
                    foreach (var d in root.Town.Model.Dinos.All)
                        if (d.IsAdult) return CenterOf(hud.JobsButton.transform);
                    return null;
            }
            return null;
        }

        private Vector2? World(string id)
        {
            BuildingView v = root.Town.ViewOf(id);
            return v != null ? root.ScreenOf(v.Center + Vector3.up * 1.5f) : (Vector2?)null;
        }

        private Vector2 CenterOf(Transform t) => root.CanvasRect.InverseTransformPoint(t.position);
    }
}
