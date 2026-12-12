using System.Collections.Generic;
using TinyRex.Buildings;
using TinyRex.Dinos;
using TinyRex.Economy;
using UnityEngine;
using UnityEngine.UI;

namespace TinyRex.UI
{
    /// <summary>
    /// Bottom sheet for an open building: level, income and cycle, coin pile + Collect, Upgrade ×1 / ×10 / MAX with
    /// the next milestone, staff slots and the manager.
    /// </summary>
    public sealed class BuildingPanel : Panel
    {
        private static readonly int[] Amounts = { 1, 10, -1 }; // -1 = MAX
        private readonly Text title, info, income, pending, milestone, staffTitle, managerText;
        private readonly Image cycle, needIcon, picture;
        private readonly Button collect, upgrade, amount, hire, roomButton;

        public Button RoomButton => roomButton;
        private readonly List<Button> slots = new List<Button>();
        private BuildingState b;
        private int amountIndex;

        public Button UpgradeButton => upgrade;
        public Button HireButton => hire;
        public BuildingState Current => b;

        public BuildingPanel(UIRoot root) : base(root, "Building", true)
        {
            RectTransform body = MakeCard("", 1190f, true, out title);
            Image backdrop = Rt.GetComponent<Image>();
            if (backdrop != null) backdrop.color = new Color(skin.dim.r, skin.dim.g, skin.dim.b, 0.06f); // the building stays clearly visible
            roomButton = Ui.Btn(body, "Room", skin.star, skin.purple, () => { if (b != null) root.ShowRoom(b); }, 36);
            ((RectTransform)roomButton.transform).At(0.5f, 0f, new Vector2(0f, 4f), new Vector2(960f, 112f));
            // picture badge of the building, sitting on the card's top-left corner
            // round picture badge: the building fills the circle (masked), with a white ring around it
            Image ringBg = Ui.Img(card, skin.circle, Color.white, "Picture Badge");
            ringBg.rectTransform.At(0f, 1f, new Vector2(26f, 70f), new Vector2(190f, 190f));
            Ui.SoftShadow(ringBg.rectTransform, new Color(skin.ink.r, skin.ink.g, skin.ink.b, 0.18f), 16f, 8f);
            Image disc = Ui.Img(ringBg.rectTransform, skin.circle, new Color(0.86f, 0.93f, 1f), "Disc");
            disc.rectTransform.Stretch(8f, 8f, 8f, 8f);
            disc.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            picture = Ui.Img(disc.rectTransform, null, Color.white, "Picture");
            picture.preserveAspect = true;
            picture.rectTransform.Stretch(-34f, -34f, -22f, -34f); // zoomed in so the room fills the circle
            info = Row(body, 0f, 34, skin.soft, 56f);
            needIcon = Ui.Img(body, null, Color.white, "Need");
            needIcon.rectTransform.At(1f, 1f, new Vector2(0f, 0f), new Vector2(64f, 64f));

            income = Row(body, 64f, 40, skin.ink, 60f, TextAnchor.MiddleLeft, true);
            // progress to the next ×2 milestone (e.g. level 20 → 25): it slides forward when you upgrade
            cycle = Ui.Bar(body, new Color(0f, 0f, 0f, 0.08f), skin.purple);
            ((RectTransform)cycle.transform.parent).At(0.5f, 1f, new Vector2(0f, -126f), new Vector2(960f, 26f));
            barFrom = Ui.Label(body, "", 24, skin.soft, TextAnchor.MiddleLeft, true);
            barFrom.rectTransform.At(0f, 1f, new Vector2(0f, -154f), new Vector2(200f, 28f));
            barTo = Ui.Label(body, "", 24, skin.purple, TextAnchor.MiddleRight, true);
            barTo.rectTransform.At(1f, 1f, new Vector2(0f, -154f), new Vector2(300f, 28f));

            pending = Row(body, 192f, 42, skin.ink, 100f, TextAnchor.MiddleLeft, true);
            collect = Ui.Btn(body, "Collect", skin.coin, skin.yellow, Collect, 40);
            ((RectTransform)collect.transform).At(1f, 1f, new Vector2(0f, -192f), new Vector2(330f, 96f));

            amount = Ui.Btn(body, "x1", null, skin.blue, CycleAmount, 40);
            ((RectTransform)amount.transform).At(0f, 1f, new Vector2(0f, -310f), new Vector2(170f, 130f));
            upgrade = Ui.Btn(body, "Upgrade", skin.up, skin.green, Upgrade, 42);
            ((RectTransform)upgrade.transform).At(1f, 1f, new Vector2(0f, -310f), new Vector2(770f, 130f));
            milestone = Row(body, 450f, 32, skin.purple, 50f, TextAnchor.MiddleCenter, true);

            staffTitle = Row(body, 520f, 36, skin.ink, 56f, TextAnchor.MiddleLeft, true);
            for (int i = 0; i < 3; i++)
            {
                int index = i;
                Button s = Ui.Btn(body, "Hire", skin.dino, skin.grey, () => SlotClicked(index), 30);
                ((RectTransform)s.transform).At(0f, 1f, new Vector2(i * 320f, -585f), new Vector2(300f, 110f));
                slots.Add(s);
            }

            managerText = Row(body, 720f, 34, skin.ink, 120f);
            managerText.rectTransform.sizeDelta = new Vector2(-380f, 120f);
            managerText.rectTransform.anchoredPosition = new Vector2(-190f, -720f);
            hire = Ui.Btn(body, "Hire", skin.briefcase, skin.purple, Hire, 36);
            ((RectTransform)hire.transform).At(1f, 1f, new Vector2(0f, -725f), new Vector2(360f, 110f));
        }

        public void Show(BuildingState state)
        {
            b = state;
            Open();
            // the whole building stays in view above the window (+40: the round picture badge on the card's corner)
            root.Town.FrameRoom(state, root.ScreenAbovePanel(1190f + 24f + 40f));
            barShown = root.Town.Model.MilestoneProgress(state); // starts where it is, then slides on upgrades
            Ui.SetFill(cycle, barShown);
        }

        private readonly Text barFrom, barTo;
        private float barShown, barTarget;

        /// <summary>The milestone bar slides to its new value after an upgrade (and wraps when a milestone is passed).</summary>
        protected override void Animate(float dt)
        {
            if (b == null) return;
            if (barTarget < barShown - 0.001f) barShown = 0f; // passed a milestone: the bar starts again from the left
            barShown = Mathf.MoveTowards(barShown, barTarget, dt * 1.6f);
            Ui.SetFill(cycle, barShown);
        }

        protected override void Refresh()
        {
            if (b == null) return;
            var model = root.Town.Model;
            SetText(title, $"{b.Def.displayName}   Lv {b.Level}");
            int affordable = 0;
            for (int i = 0; i < b.Def.items.Count; i++)
            {
                BigNumber c = model.ItemCost(b, i);
                if (c.ToDouble() >= 0 && model.Wallet.CanAfford(CurrencyType.Coins, c)) affordable++;
            }
            roomButton.gameObject.SetActive(b.Def.items.Count > 0);
            Ui.SetText(roomButton, affordable > 0
                ? $"Room  ·  {b.OwnedItems}/{b.Def.items.Count} things  ·  {affordable} to buy!"
                : $"Room  ·  {b.OwnedItems}/{b.Def.items.Count} things  ·  +{(model.ItemsFactor(b) - 1) * 100:0}% income");
            picture.sprite = b.Def.picture != null ? b.Def.picture : skin.needs[(int)b.Def.need];
            picture.color = b.Def.picture != null ? Color.white : skin.needColors[(int)b.Def.need];
            SetText(info, $"{b.Def.description}  Refills: {DinoText.NeedNames[(int)b.Def.need]}");
            needIcon.sprite = skin.needs[(int)b.Def.need];
            needIcon.color = skin.needColors[(int)b.Def.need];
            SetText(income, $"+{BigNumberFormat.Format(model.IncomePerCycle(b))} every {b.Def.cycleSeconds:0.#}s   ({BigNumberFormat.Format(model.IncomePerSecond(b), 1)}/s)");
            int nextMs = model.NextMilestone(b);
            barTarget = model.MilestoneProgress(b);
            SetText(barFrom, nextMs > 0 ? $"Lv {model.PreviousMilestone(b)}" : "");
            SetText(barTo, nextMs > 0 ? $"Lv {nextMs}  ×2" : "All ×2 reached");

            if (b.HasManager)
            {
                SetText(pending, "Your manager collects the coins.");
                collect.gameObject.SetActive(false);
            }
            else
            {
                bool full = b.Pending >= model.PendingCap(b);
                SetText(pending, $"Ready: {BigNumberFormat.Format(b.Pending)}" + (full ? "  (full!)" : ""));
                collect.gameObject.SetActive(true);
                collect.interactable = !b.Pending.IsZero;
            }

            int left = model.LevelsLeft(b);
            int count = Amounts[amountIndex] < 0 ? Mathf.Max(1, model.MaxAffordable(b)) : Mathf.Min(Amounts[amountIndex], Mathf.Max(1, left));
            int freeLeft = model.FreeLevelsLeft(b);
            if (freeLeft > 0) count = Mathf.Min(count, freeLeft);
            Ui.SetText(amount, Amounts[amountIndex] < 0 ? "MAX" : "x" + Amounts[amountIndex]);
            if (left <= 0)
            {
                Ui.SetText(upgrade, "Max level");
                upgrade.interactable = false;
            }
            else
            {
                Ui.SetPrice(upgrade, $"Upgrade +{count} ", model.UpgradeCost(b, count), model.Wallet.Get(CurrencyType.Coins), skin.green);
            }
            SetText(milestone, nextMs > 0 ? $"{nextMs - b.Level} more level{(nextMs - b.Level == 1 ? "" : "s")} to income ×2" : "All milestones reached");

            SetText(staffTitle, $"Staff {b.StaffCount}/{b.Def.staffSlots}   (+{(model.StaffFactor(b) - 1) * 100:0}% income)");
            for (int i = 0; i < slots.Count; i++)
            {
                bool exists = i < b.Def.staffSlots;
                slots[i].gameObject.SetActive(exists);
                if (!exists) continue;
                bool filled = i < b.StaffCount;
                DinoState d = filled ? model.Dinos.Find(b.Save.staffDinoIds[i]) : null;
                Ui.SetText(slots[i], filled ? (d != null ? d.DisplayName : "Worker") : "Hire");
                ((Image)slots[i].targetGraphic).color = filled ? skin.blue : skin.grey;
            }

            if (b.HasManager)
            {
                SetText(managerText, "Manager hired: collects automatically, also while you're away.");
                hire.gameObject.SetActive(false);
            }
            else if (b.Level < b.Def.managerLevel)
            {
                SetText(managerText, $"A manager can be hired at level {b.Def.managerLevel}.");
                hire.gameObject.SetActive(false);
            }
            else
            {
                SetText(managerText, "Hire a manager to collect automatically (also offline).");
                hire.gameObject.SetActive(true);
                Ui.SetPrice(hire, "Hire", model.ManagerCost(b), model.Wallet.Get(CurrencyType.Coins), skin.purple);
            }
        }

        private void Collect()
        {
            if (b != null) root.Town.CollectAt(b);
        }

        private void CycleAmount()
        {
            amountIndex = (amountIndex + 1) % Amounts.Length;
            Refresh();
        }

        private void Upgrade()
        {
            if (b == null) return;
            var model = root.Town.Model;
            int count = Amounts[amountIndex] < 0 ? model.MaxAffordable(b) : Amounts[amountIndex];
            count = Mathf.Min(Mathf.Max(1, count), model.LevelsLeft(b));
            int free = model.FreeLevelsLeft(b);
            if (free > 0) count = Mathf.Min(count, free); // x10 during a free quest stops at the quest's level
            if (!model.TryUpgrade(b.Id, count)) root.Error("Not enough coins");
            Refresh(); // the milestone bar slides to the new level (Animate)
        }

        private void Hire()
        {
            if (b == null) return;
            if (root.Town.Model.TryHireManager(b.Id))
            {
                root.Announce("Manager hired!", $"{b.Def.displayName} now collects its coins by itself, even while you're away.", skin.briefcase, skin.purple);
                root.Celebrate(root.Town.ViewOf(b.Id).Center);
                root.Town.SaveNow();
            }
            else root.Error("Not enough coins");
            Refresh();
        }

        private void SlotClicked(int index)
        {
            if (b == null) return;
            var model = root.Town.Model;
            if (index < b.StaffCount)
            {
                DinoState d = model.Dinos.Find(b.Save.staffDinoIds[index]);
                model.Unassign(d);
                root.Toast($"{(d != null ? d.DisplayName : "Worker")} is off duty");
            }
            else root.ShowDinos(true, b);
            Refresh();
        }
    }
}
