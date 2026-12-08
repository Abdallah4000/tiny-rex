using TinyRex.Buildings;
using TinyRex.Core;
using TinyRex.Economy;
using TinyRex.Quests;
using TinyRex.Town;
using UnityEngine;

namespace TinyRex.UI
{
    /// <summary>
    /// The guided game with Pip (replaces the old hint card):
    /// 1. A new game opens with Pip's welcome.
    /// 2. Each quest starts with Pip's lines; the camera flies to the place and Pip walks there.
    /// 3. The quest tracker shows the goal and progress; "Go" brings the player back to the right place anytime.
    /// 4. A ring + arrow (town) or ring + hand (button) shows exactly what to tap next; off-screen targets get an
    ///    arrow on the screen edge.
    /// 5. When the goal is reached Pip cheers, the Claim button glows; claiming pays the reward and starts the next quest.
    /// Everything is saved (quest index, which intros were shown), so it continues where the player left off.
    /// </summary>
    public sealed class Tutorial
    {
        private const float FocusZoom = 12f;
        private readonly UIRoot root;
        private readonly GuideDialog dialog;
        private readonly QuestHud hud;
        private readonly Highlighter pointer;
        private bool cheeredForCurrent, finishedSaid;

        private TownView Town => root.Town;
        private SaveData Data => root.Town.SaveData;
        private QuestTracker Quests => root.Town.Quests;
        private string GuideName => Quests.Chain != null ? Quests.Chain.guideName : "Pip";

        public Tutorial(UIRoot root, GuideDialog dialog)
        {
            this.root = root;
            this.dialog = dialog;
            hud = new QuestHud(root, Go, Claim);
            pointer = new Highlighter(root);
        }

        public void Dispose() { }

        public void Tick(float dt)
        {
            if (Town.Model == null || Quests == null) return;
            if (dialog.Busy)
            {
                pointer.Hide();
                return;
            }
            bool canTalk = !root.BlocksWorld; // never interrupt another window (e.g. welcome back)

            if (!Data.welcomeSeen && Quests.Chain != null)
            {
                if (!canTalk) return;
                Data.welcomeSeen = true;
                Say(Quests.Chain.welcome);
                return;
            }

            QuestStep q = Quests.Current;
            if (q == null)
            {
                hud.ShowFinished();
                pointer.Hide();
                if (canTalk && !finishedSaid && Quests.Chain != null && Data.questIntroSeen < Quests.Index)
                {
                    finishedSaid = true;
                    Data.questIntroSeen = Quests.Index;
                    Say(Quests.Chain.finished);
                }
                return;
            }

            if (Data.questIntroSeen < Quests.Index)
            {
                if (!canTalk) return;
                Data.questIntroSeen = Quests.Index;
                cheeredForCurrent = false;
                Town.SaveNow();
                FlyTo(q);
                Say(q.intro);
                return;
            }

            bool complete = Quests.IsComplete;
            hud.Show(q, Quests.Progress(q), QuestTracker.Target(q), complete, dt);
            if (complete && !cheeredForCurrent && canTalk)
            {
                cheeredForCurrent = true;
                Town.Guide?.Celebrate();
                root.Sparkle(Town.Guide != null ? Town.Guide.HeadWorld : Vector3.zero, 30);
                Say(new[] { q.done });
                return;
            }
            Point(q, complete, dt);
        }

        private void Say(string[] lines)
        {
            if (lines == null || lines.Length == 0) return;
            dialog.Show(GuideName, lines, null);
        }

        private void FlyTo(QuestStep q)
        {
            BuildingState b = Quests.FocusBuilding(q) ?? Town.FindNursery();
            if (b == null) return;
            BuildingView v = Town.ViewOf(b.Id);
            if (v != null && Town.CameraController != null) Town.CameraController.FocusOn(v.Center, FocusZoom);
            Town.Guide?.GoTo(b);
        }

        private void Go()
        {
            QuestStep q = Quests.Current;
            if (q == null) return;
            root.CloseAll();
            FlyTo(q);
            string hint = q.intro != null && q.intro.Length > 0 ? q.intro[q.intro.Length - 1] : q.title;
            Say(new[] { hint });
        }

        private void Claim()
        {
            QuestStep q = Quests.Current;
            if (q == null || !Quests.Claim()) return;
            if (q.rewardCoins > 0) root.CoinBurst(Town.Guide != null ? Town.Guide.HeadWorld : Vector3.zero, q.rewardCoins);
            string gift = q.rewardEggs > 0 ? $"+{q.rewardEggs} egg{(q.rewardEggs > 1 ? "s" : "")}" : q.rewardGems > 0 ? $"+{q.rewardGems} gems" : $"+{BigNumberFormat.Format(q.rewardCoins)} coins";
            root.Toast("Quest complete! " + gift);
            root.Celebrate(Town.Guide != null ? Town.Guide.HeadWorld : Vector3.zero);
            Town.SaveNow();
        }

        /// <summary>Where the ring/hand goes for the current quest.</summary>
        private void Point(QuestStep q, bool complete, float dt)
        {
            if (complete)
            {
                if (root.BlocksWorld) pointer.Hide();
                else pointer.PointAtUi(hud.ClaimRect, dt);
                return;
            }
            BuildingState b = Quests.FocusBuilding(q);
            HudPanel hudPanel = root.Hud;
            switch (q.goal)
            {
                case QuestGoal.HatchDinos:
                case QuestGoal.OwnDinos:
                    if (root.HatchPanelOpen) pointer.PointAtUi(root.HatchActionButton, dt);
                    else if (!root.BlocksWorld) pointer.PointAtUi((RectTransform)hudPanel.HatchButton.transform, dt);
                    else pointer.Hide();
                    return;
                case QuestGoal.WorkerDinos:
                    if (!root.BlocksWorld) pointer.PointAtUi((RectTransform)hudPanel.JobsButton.transform, dt);
                    else pointer.Hide();
                    return;
                case QuestGoal.BuildingLevel:
                    if (b != null && root.BuildingPanel.IsOpen && root.BuildingPanel.Current == b) { pointer.PointAtUi((RectTransform)root.BuildingPanel.UpgradeButton.transform, dt); return; }
                    break;
                case QuestGoal.HireManager:
                    if (b != null && root.BuildingPanel.IsOpen && root.BuildingPanel.Current == b) { pointer.PointAtUi((RectTransform)root.BuildingPanel.HireButton.transform, dt); return; }
                    break;
                case QuestGoal.UnlockBuilding:
                    if (root.UnlockPanelOpen) { pointer.PointAtUi(root.UnlockBuildButton, dt); return; }
                    break;
            }
            if (b == null || root.BlocksWorld)
            {
                pointer.Hide();
                return;
            }
            BuildingView v = Town.ViewOf(b.Id);
            if (v != null) pointer.PointAtWorld(v.Center + Vector3.up * 1.2f, dt);
            else pointer.Hide();
        }
    }
}
