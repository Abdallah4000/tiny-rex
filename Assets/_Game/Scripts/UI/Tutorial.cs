using System.Collections.Generic;
using TinyRex.Buildings;
using TinyRex.Core;
using TinyRex.Dinos;
using TinyRex.Economy;
using TinyRex.Quests;
using TinyRex.Town;
using UnityEngine;

namespace TinyRex.UI
{
    /// <summary>
    /// The guided game with Pip:
    /// 1. A new game opens with Pip's welcome.
    /// 2. Each quest starts with Pip's lines; the camera flies to the place and Pip walks there.
    /// 3. The quest card shows the goal and progress. Tapping it (or "Go") makes Pip explain exactly what to do,
    ///    with live numbers (e.g. "12 more building levels, the cheapest upgrade is the Nursery").
    /// 4. A ring + arrow (town) or ring + hand (button) shows what to tap next; off-screen targets get an edge arrow.
    /// 5. Guided steps (the tutorial): Pip pays for the building step, and when the goal is reached the open window
    ///    closes, the reward window shows what was achieved and won, and Collect starts the next step. So the
    ///    player does one thing at a time and can't spend the first coins on the wrong thing.
    ///    Later quests: Pip cheers and the Claim button glows; Claim opens the same reward window.
    /// Everything is saved (quest index, which intros were shown), so it continues where the player left off.
    /// </summary>
    public sealed class Tutorial
    {
        private const float FocusZoom = 14f;
        /// <summary>Seconds after a guided goal is reached before the reward shows (lets the upgrade sparkle play).</summary>
        private const float GuidedDelay = 1.1f;
        /// <summary>Longer delay after hatching, so the egg can crack and the new dino is revealed first.</summary>
        private const float HatchDelay = 3.6f; // wobble 1.5 s + time to enjoy the reveal

        private readonly UIRoot root;
        private readonly GuideDialog dialog;
        private readonly QuestHud hud;
        private readonly Highlighter pointer;
        private bool rewardShown, finishedSaid;
        private float completeTimer;

        private TownView Town => root.Town;
        private TownModel Model => root.Town.Model;
        private SaveData Data => root.Town.SaveData;
        private QuestTracker Quests => root.Town.Quests;
        private string GuideName => Quests.Chain != null ? Quests.Chain.guideName : "Pip";

        public Tutorial(UIRoot root, GuideDialog dialog)
        {
            this.root = root;
            this.dialog = dialog;
            hud = new QuestHud(root, Help);
            pointer = new Highlighter(root);
        }

        public void Dispose() { }

        /// <summary>The quest bar (it also shows short news such as a bought item).</summary>
        public QuestHud QuestBar => hud;

        /// <summary>A guided tutorial step is running (the player is still learning: no ads or offers).</summary>
        public bool InTutorial => Quests != null && Quests.Current != null && Quests.Current.guided;
        private float mapHint;

        public void Tick(float dt)
        {
            if (Town.Model == null || Quests == null) return;
            hud.TickFlash(dt);
            if (hud.Celebrating)
            {
                pointer.Hide(); // the quest bar is celebrating and pays the reward by itself
                hud.TickCelebrate(dt);
                return;
            }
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

            // every place in this town is open: Pip tells the player about the next town and points at the Map
            if (Town.PendingTownNews != null)
            {
                if (canTalk)
                {
                    string here = Town.CurrentTown != null ? Town.CurrentTown.displayName : "this town";
                    TownDefinition next = Town.PendingTownNews;
                    string cost = BigNumberFormat.Format(Town.NextTownCost);
                    Say(new[]
                    {
                        $"You did it! Every place in {here} is open and the wild land is gone.",
                        $"A brand-new town is waiting: {next.displayName}! {next.tagline}",
                        $"Save up {cost} coins, then open it on the Map. You can always come back here.",
                    });
                    root.Notify($"{next.displayName} is waiting!", $"Open it on the Map for {cost} coins.", root.Skin.mapIcon != null ? root.Skin.mapIcon : root.Skin.star, next.color);
                    Town.TownNewsShown();
                    mapHint = 12f; // point at the Map button for a while
                }
                return;
            }
            if (mapHint > 0f && !root.BlocksWorld)
            {
                mapHint -= dt;
                pointer.PointAtUi((RectTransform)root.Hud.MapButton.transform, dt);
                return;
            }

            QuestStep q = Quests.Current;
            if (q == null)
            {
                hud.Hide(); // the tutorial is over: the player plays on freely (Goals keep long-term prizes)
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
                // Same place as the window that's already open (e.g. "level 3" → "level 10" in the Nursery):
                // just carry on there, no flight and no talk, so the player never has to go away and come back.
                bool samePlace = IsWorkingOn(q);
                if (!canTalk && !samePlace) return;
                Data.questIntroSeen = Quests.Index;
                rewardShown = false;
                completeTimer = 0f;
                closedAfterDone = false;
                Town.SaveNow();
                if (!samePlace && (q.guided || (q.intro != null && q.intro.Length > 0)))
                {
                    FlyTo(q); // tutorial steps: Pip takes the player there and explains; later quests start quietly
                    Say(q.intro);
                    return;
                }
            }

            bool complete = Quests.IsComplete;
            hud.Show(q, Quests.Progress(q), QuestTracker.Target(q), q.free && !complete, dt);

            if (complete)
            {
                // wait a moment (upgrade sparkle / hatch reveal), then the quest bar celebrates and pays out
                pointer.Hide();
                if (rewardShown) return;
                completeTimer += dt;
                // tutorial step done inside a window: close it after a moment so the player sees the result in the town
                bool hatchGoal = q.goal == QuestGoal.HatchDinos || q.goal == QuestGoal.OwnDinos;
                if (q.guided && !hatchGoal && !closedAfterDone && completeTimer > 0.6f)
                {
                    closedAfterDone = true;
                    if (root.BlocksWorld) root.CloseAll();
                    BuildingState done = TargetBuilding(q);
                    if (done != null) Town.FocusOn(done);
                }
                if (completeTimer < (q.goal == QuestGoal.HatchDinos || q.goal == QuestGoal.OwnDinos ? HatchDelay : GuidedDelay)) return;
                OpenReward();
                return;
            }
            // after the tutorial the hand only shows the way when the player asked (tapped the quest bar)
            if (!q.guided)
            {
                // the hand also helps as soon as the quest's own window is open (the next button to press)
                BuildingState qb = TargetBuilding(q), place = Quests.FocusBuilding(q);
                bool levelsOnly = q.goal == QuestGoal.TownLevel
                    || (q.goal == QuestGoal.UnlockBuilding && place != null && !place.Unlocked && Model.TownLevel < place.Def.unlockTownLevel);
                bool questWindow = (root.RoomPanel.IsOpen && (levelsOnly || root.RoomPanel.Current == qb))
                    || (root.BuildingPanel.IsOpen && (levelsOnly || root.BuildingPanel.Current == qb));
                if (helpPoint <= 0f && !questWindow) { pointer.Hide(); return; }
                helpPoint -= dt;
            }
            Point(q, false, dt);
        }

        /// <summary>Seconds the hand keeps showing the way after the quest bar was tapped (quests after the tutorial).</summary>
        private float helpPoint;
        private bool closedAfterDone;

        private void Say(string[] lines)
        {
            if (lines == null || lines.Length == 0) return;
            dialog.Show(GuideName, lines, null);
        }

        private void FlyTo(QuestStep q)
        {
            BuildingState b = TargetBuilding(q) ?? Town.FindNursery();
            if (b == null) return;
            BuildingView v = Town.ViewOf(b.Id);
            if (v != null && Town.CameraController != null) Town.CameraController.FocusOn(v.Center, FocusZoom);
            Town.Guide?.GoTo(b);
        }

        /// <summary>Quest card tapped or Go pressed: fly to the place and let Pip explain how to do it.</summary>
        private void Help()
        {
            QuestStep q = Quests.Current;
            if (q == null) return;
            if (Quests.IsComplete)
            {
                OpenReward();
                return;
            }
            root.CloseAll();
            root.MarkPageSeen("help"); // (the tour's last step: "tap the quest bar when you're stuck")
            if (q.goal != QuestGoal.OpenPage) FlyTo(q);
            Say(q.help != null && q.help.Length > 0 ? q.help : AutoHelp(q).ToArray());
            helpPoint = 40f; // then the hand leads the way for a while
        }

        private void OpenReward()
        {
            QuestStep q = Quests.Current;
            if (q == null || !Quests.IsComplete || hud.Celebrating) return;
            rewardShown = true; // the quest bar celebrates in place; nothing else is interrupted
            Town.Guide?.Celebrate();
            root.Sparkle(Town.Guide != null ? Town.Guide.HeadWorld : Vector3.zero, 30);
            hud.Celebrate(q, () => Claim(q));
        }

        /// <summary>True when the window for this quest's place is already open (building, room or hatching).</summary>
        private bool IsWorkingOn(QuestStep q)
        {
            BuildingState b = Quests.FocusBuilding(q);
            if (q.goal == QuestGoal.HatchDinos || q.goal == QuestGoal.OwnDinos) return root.HatchPanelOpen;
            if (b == null) return false;
            return (root.BuildingPanel.IsOpen && root.BuildingPanel.Current == b) || (root.RoomPanel.IsOpen && root.RoomPanel.Current == b);
        }

        private void Claim(QuestStep q)
        {
            if (!Quests.Claim()) return;
            if (q.rewardCoins > 0) root.CoinBurst(Town.Guide != null ? Town.Guide.HeadWorld : Vector3.zero, q.rewardCoins);
            root.Celebrate(Town.Guide != null ? Town.Guide.HeadWorld : Vector3.zero);
            Town.SaveNow();
        }

        // ---------- words ----------
        /// <summary>The line under "Quest complete!": what the player's action changed in the town.</summary>
        private string WhatHappened(QuestStep q)
        {
            BuildingState b = Quests.FocusBuilding(q);
            switch (q.goal)
            {
                case QuestGoal.HatchDinos:
                case QuestGoal.OwnDinos:
                    DinoState d = Town.LastHatched;
                    return d != null ? $"Meet {d.DisplayName}! {Model.Dinos.Count} dinos live in town now." : $"{Model.Dinos.Count} dinos live in town now.";
                case QuestGoal.CollectTimes:
                    return "Buildings keep earning while you play. Collect often!";
                case QuestGoal.BuildingLevel:
                case QuestGoal.UnlockBuilding:
                    return b != null ? $"{b.Def.displayName}: level {b.Level}, earns {BigNumberFormat.Format(Model.IncomePerSecond(b), 1)} coins a second." : "";
                case QuestGoal.HireManager:
                    return b != null ? $"The {b.Def.displayName} manager collects its coins, even while you're away." : "";
                case QuestGoal.TownLevel:
                    return $"Town level {Model.TownLevel}! New places can open now.";
                case QuestGoal.RoomItems:
                    return b != null ? $"{b.Def.displayName}: {b.OwnedItems} things, room bonus +{(Model.ItemsFactor(b) - 1) * 100:0}% income." : "";
                case QuestGoal.AdultDinos:
                    return "Grown-ups can work in buildings for extra income.";
                case QuestGoal.WorkerDinos:
                    return "Each worker makes their building earn more.";
                default:
                    return "";
            }
        }

        /// <summary>Step-by-step help with live numbers, for any goal.</summary>
        private List<string> AutoHelp(QuestStep q)
        {
            var lines = new List<string>();
            BuildingState b = Quests.FocusBuilding(q);
            string name = b != null ? b.Def.displayName : "building";
            int target = QuestTracker.Target(q), now = Quests.Progress(q);
            switch (q.goal)
            {
                case QuestGoal.OpenPage:
                    if (q.buildingId == "help") lines.Add("Just like that! Tap the quest bar any time you need me, and I'll show you the way.");
                    else lines.Add("Tap the button my hand shows you, have a look around, then close the page with the X at the top.");
                    break;
                case QuestGoal.HatchDinos:
                case QuestGoal.OwnDinos:
                    if (Model.Wallet.Get(CurrencyType.Eggs) >= 1) lines.Add("You have an egg! When I'm done talking, tap the big egg button at the bottom, then press Hatch.");
                    else lines.Add($"You need an egg first. Tap the egg button: you can buy one for {BigNumberFormat.Format(Model.Dinos.EggCoinPrice)} coins, or get a free one in the Shop.");
                    if (q.goal == QuestGoal.OwnDinos) lines.Add($"Dinos in town: {now} of {target}.");
                    break;
                case QuestGoal.CollectTimes:
                    lines.Add("When a coin bubble floats over a building, tap the building (or the bubble) to collect it.");
                    break;
                case QuestGoal.BuildingLevel:
                    if (b != null && !b.Unlocked) { lines.Add($"First open the {name}: tap its building site and press Build."); break; }
                    lines.Add($"Tap the {name}, press the green Building button at the top of its window, then Upgrade. It's level {now}; we need level {target}.");
                    lines.Add(b != null && Model.FreeLevelsLeft(b) > 0
                        ? "These upgrades are free, I'm paying!"
                        : "Tip: the blue x1 button switches to x10 or MAX to buy many levels at once.");
                    break;
                case QuestGoal.UnlockBuilding:
                    if (b == null) break;
                    if (Model.TownLevel < b.Def.unlockTownLevel)
                    {
                        lines.Add($"The {name} needs town level {b.Def.unlockTownLevel}. The town is level {Model.TownLevel}.");
                        lines.Add(TownLevelHow(b.Def.unlockTownLevel));
                    }
                    else if (Model.IsFreeUnlock(b) || b.Def.unlockCost <= 0) lines.Add($"Tap the {name} building site (with the sign) and press Build. It's free!");
                    else lines.Add($"Tap the {name} building site and press Build. It costs {BigNumberFormat.Format(b.Def.unlockCost)} coins; collect and upgrade to earn them faster.");
                    break;
                case QuestGoal.HireManager:
                    if (b == null) break;
                    if (b.Level < b.Def.managerLevel) lines.Add($"A manager needs the {name} at level {b.Def.managerLevel}. It's level {b.Level}: upgrade it first.");
                    else lines.Add($"Tap the {name}, press Building, then the purple Hire button.{(Model.IsFreeManager(b) ? " It's free!" : "")}");
                    break;
                case QuestGoal.RoomItems:
                    lines.Add($"Tap the {name}: its room window opens with everything you can buy.");
                    lines.Add($"Buy new things or upgrade them to cosy and deluxe. The room has {now} of {target} things.");
                    break;
                case QuestGoal.TownLevel:
                    lines.Add($"The town is level {Model.TownLevel}; we need level {target}.");
                    lines.Add(TownLevelHow(target));
                    break;
                case QuestGoal.AdultDinos:
                    lines.Add("Babies grow up when their sleep, food and fun are high. They walk to the Nursery, Café and Playground by themselves.");
                    lines.Add("Open the Dinos list to see who's growing and what they need. It takes a few minutes.");
                    break;
                case QuestGoal.WorkerDinos:
                    int adults = 0;
                    foreach (DinoState d in Model.Dinos.All) if (d.IsAdult) adults++;
                    lines.Add(adults > 0 ? "Tap the Jobs button at the bottom, pick a grown-up, then choose a building." : "Only grown-ups can work. Let a baby grow up first, then tap Jobs.");
                    break;
            }
            if (lines.Count == 0) lines.Add(q.title);
            return lines;
        }

        private string TownLevelHow(int targetLevel)
        {
            int per = Town.Economy.LevelsPerTownLevel;
            int need = Mathf.Max(0, (targetLevel - 1) * per - Model.TotalLevels);
            BuildingState cheap = CheapestUpgrade();
            string where = cheap != null ? $" The cheapest upgrade right now is the {cheap.Def.displayName}." : "";
            return $"Every {per} building levels (all buildings added up) give +1 town level. {need} more level{(need == 1 ? "" : "s")} to go!{where}";
        }

        private BuildingState CheapestUpgrade()
        {
            BuildingState best = null;
            BigNumber bestCost = BigNumber.Zero;
            foreach (BuildingState b in Model.Buildings)
            {
                if (!b.Unlocked || Model.LevelsLeft(b) <= 0) continue;
                BigNumber c = Model.UpgradeCost(b, 1);
                if (best == null || c < bestCost)
                {
                    best = b;
                    bestCost = c;
                }
            }
            return best;
        }

        /// <summary>The building to show for a quest: its own, or for town-level quests the cheapest upgrade.</summary>
        private BuildingState TargetBuilding(QuestStep q)
        {
            BuildingState b = Quests.FocusBuilding(q);
            if (q.goal == QuestGoal.TownLevel) return CheapestUpgrade();
            if (q.goal == QuestGoal.UnlockBuilding && b != null && Model.TownLevel < b.Def.unlockTownLevel) return CheapestUpgrade();
            if (q.goal == QuestGoal.HireManager && b != null && b.Level < b.Def.managerLevel) return b;
            return b;
        }

        // ---------- pointing ----------
        /// <summary>Where the ring/hand goes for the current quest.</summary>
        private void Point(QuestStep q, bool complete, float dt)
        {
            if (complete)
            {
                pointer.Hide(); // the quest bar celebrates by itself
                return;
            }
            BuildingState b = TargetBuilding(q);
            // Pip walks over to the place the hand is showing (and waits by its door)
            if (b != null && q.goal != QuestGoal.OpenPage) Town.Guide?.Follow(b);
            // building upgrades / manager: tap the room → its window → "Building" button → upgrade window
            // "Open X" while X still needs a higher town level is really "upgrade any building" (TargetBuilding picks one)
            BuildingState questPlace = Quests.FocusBuilding(q);
            bool waitsForLevel = q.goal == QuestGoal.UnlockBuilding && questPlace != null && !questPlace.Unlocked
                                 && Model.TownLevel < questPlace.Def.unlockTownLevel;
            bool buildingGoal = q.goal == QuestGoal.BuildingLevel || q.goal == QuestGoal.TownLevel || q.goal == QuestGoal.HireManager || waitsForLevel;
            bool anyBuilding = q.goal == QuestGoal.TownLevel || waitsForLevel; // any building's upgrades raise the town level
            if (buildingGoal && root.RoomPanel.IsOpen)
            {
                bool right = anyBuilding || (b != null && root.RoomPanel.Current == b);
                if (right) pointer.PointAtUi(root.RoomPanel.UpgradeBuildingButton, dt);
                else if (root.RoomPanel.CloseButton != null) pointer.PointAtUi(root.RoomPanel.CloseButton, dt); // wrong room: close it
                return;
            }
            if (buildingGoal && root.BuildingPanel.IsOpen && !anyBuilding && b != null && root.BuildingPanel.Current != b)
            {
                if (root.BuildingPanel.CloseButton != null) pointer.PointAtUi(root.BuildingPanel.CloseButton, dt);
                return;
            }
            HudPanel hudPanel = root.Hud;
            bool panelOnB = root.BuildingPanel.IsOpen && (anyBuilding || (b != null && root.BuildingPanel.Current == b));
            switch (q.goal)
            {
                case QuestGoal.OpenPage:
                {
                    // the tour: the hand shows the button that opens the page, then the page's close button
                    string key = q.buildingId ?? "";
                    if (key == "help")
                    {
                        if (!root.BlocksWorld) pointer.PointAtUi(hud.CardRect, dt);
                        else pointer.Hide();
                        return;
                    }
                    Panel open = root.OpenPage(key);
                    if (open != null && open.CloseButton != null) { pointer.PointAtUi(open.CloseButton, dt); return; }
                    RectTransform button = root.PageButton(key);
                    if (button != null && !root.BlocksWorld) pointer.PointAtUi(button, dt);
                    else pointer.Hide();
                    return;
                }
                case QuestGoal.HatchDinos:
                case QuestGoal.OwnDinos:
                    if (root.HatchPanelOpen) pointer.PointAtUi(root.HatchActionButton, dt);
                    else if (!root.BlocksWorld) pointer.PointAtUi((RectTransform)hudPanel.HatchButton.transform, dt);
                    else pointer.Hide();
                    return;
                case QuestGoal.WorkerDinos:
                    bool anyAdult = false;
                    foreach (Dinos.DinoState d in Model.Dinos.All) if (d.IsAdult) anyAdult = true;
                    if (anyAdult && !root.BlocksWorld) pointer.PointAtUi((RectTransform)hudPanel.JobsButton.transform, dt);
                    else pointer.Hide(); // nothing to tap until a baby has grown up (it happens by itself)
                    return;
                case QuestGoal.CollectTimes:
                    if (b != null && b.Pending.IsZero && !root.BlocksWorld) { pointer.Hide(); return; } // wait for coins
                    // the hand taps the coin pile itself; while the pile isn't showing yet it waits (no jumping to the ground)
                    if (!root.BlocksWorld)
                    {
                        RectTransform coin = b != null ? root.CoinBubble(b.Id) : null;
                        if (coin != null) pointer.PointAtUi(coin, dt);
                        else pointer.Hide();
                        return;
                    }
                    break;
                case QuestGoal.BuildingLevel:
                case QuestGoal.TownLevel:
                    if (panelOnB) { pointer.PointAtUi((RectTransform)root.BuildingPanel.UpgradeButton.transform, dt); return; }
                    break;
                case QuestGoal.HireManager:
                    if (panelOnB)
                    {
                        RectTransform target = root.BuildingPanel.HireButton.gameObject.activeInHierarchy
                            ? (RectTransform)root.BuildingPanel.HireButton.transform
                            : (RectTransform)root.BuildingPanel.UpgradeButton.transform;
                        pointer.PointAtUi(target, dt);
                        return;
                    }
                    break;
                case QuestGoal.RoomItems:
                    if (b != null && root.RoomPanel.IsOpen && root.RoomPanel.Current == b && root.RoomPanel.FirstBuyButton != null)
                    {
                        pointer.PointAtUi(root.RoomPanel.FirstBuyButton, dt);
                        return;
                    }
                    if (panelOnB) { pointer.PointAtUi((RectTransform)root.BuildingPanel.RoomButton.transform, dt); return; }
                    break; // otherwise: tap the room itself (it opens the room window)
                case QuestGoal.UnlockBuilding:
                    if (panelOnB) { pointer.PointAtUi((RectTransform)root.BuildingPanel.UpgradeButton.transform, dt); return; }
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
