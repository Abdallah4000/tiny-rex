using System;
using TinyRex.Buildings;
using TinyRex.Core;
using TinyRex.Dinos;
using TinyRex.Economy;
using TinyRex.Town;

namespace TinyRex.Quests
{
    /// <summary>Published when a quest reward is claimed and the next quest begins.</summary>
    public readonly struct QuestAdvanced
    {
        public readonly int Index;
        public QuestAdvanced(int index) => Index = index;
    }

    /// <summary>
    /// Quest progress (plain C#, tested). Progress is read from the town's state every time, so it can't get out of
    /// sync: e.g. "Nursery level 10" is simply the Nursery's level. Only "collect N times" uses a counter in the save.
    /// </summary>
    public sealed class QuestTracker
    {
        private readonly QuestChain chain;
        private readonly TownModel town;
        private readonly Func<SaveData> data;
        private readonly EventBus bus;

        public QuestTracker(QuestChain chain, TownModel town, Func<SaveData> data, EventBus bus)
        {
            this.chain = chain;
            this.town = town;
            this.data = data;
            this.bus = bus;
        }

        public QuestChain Chain => chain;
        public int Index => data().questIndex;
        public QuestStep Current => chain != null && Index < chain.steps.Count ? chain.steps[Index] : null;
        public bool AllDone => Current == null;
        public bool IsComplete => Current != null && Progress(Current) >= Target(Current);

        public static int Target(QuestStep q) => q.goal == QuestGoal.UnlockBuilding || q.goal == QuestGoal.HireManager ? 1 : Math.Max(1, q.target);

        public int Progress(QuestStep q)
        {
            BuildingState b = string.IsNullOrEmpty(q.buildingId) ? null : town.Get(q.buildingId);
            switch (q.goal)
            {
                case QuestGoal.HatchDinos: return data().nextDinoId - 1;
                case QuestGoal.CollectTimes: return data().collects;
                case QuestGoal.BuildingLevel: return b != null ? b.Level : 0;
                case QuestGoal.UnlockBuilding: return b != null && b.Unlocked ? 1 : 0;
                case QuestGoal.HireManager: return b != null && b.HasManager ? 1 : 0;
                case QuestGoal.TownLevel: return town.TownLevel;
                case QuestGoal.OwnDinos: return town.Dinos.Count;
                case QuestGoal.AdultDinos: return Count(d => d.IsAdult);
                case QuestGoal.WorkerDinos: return Count(d => d.HasJob);
                case QuestGoal.RoomItems: return b != null ? b.OwnedItems : 0;
                case QuestGoal.TotalItems:
                {
                    int n = 0;
                    foreach (BuildingState s in town.Buildings) if (s.Unlocked) n += s.OwnedItems;
                    return n;
                }
                case QuestGoal.Managers:
                {
                    int n = 0;
                    foreach (BuildingState s in town.Buildings) if (s.HasManager) n++;
                    return n;
                }
                case QuestGoal.TotalLevels: return town.TotalLevels;
                case QuestGoal.OpenPage: return data().pagesSeen.Contains(q.buildingId ?? "") ? 1 : 0;
                default: return 0;
            }
        }

        private int Count(Func<DinoState, bool> match)
        {
            int n = 0;
            foreach (DinoState d in town.Dinos.All) if (match(d)) n++;
            return n;
        }

        /// <summary>Gives the town the current quest's free action (or clears it). Call every frame.</summary>
        public void SyncGift()
        {
            QuestStep q = Current;
            if (q == null || !q.free || IsComplete)
            {
                town.Gift = TownGift.None;
                return;
            }
            // free hatching: Pip hands over an egg when you have none
            if ((q.goal == QuestGoal.HatchDinos || q.goal == QuestGoal.OwnDinos) && town.Wallet.Get(CurrencyType.Eggs) < 1)
                town.Wallet.Add(CurrencyType.Eggs, 1);
            // free town levels: any building's upgrades, until the levels add up to the target town level
            if (q.goal == QuestGoal.TownLevel)
            {
                town.Gift = new TownGift { Kind = GiftKind.Upgrade, BuildingId = "", TotalLevelsGoal = (q.target - 1) * town.Economy.LevelsPerTownLevel };
                return;
            }
            if (string.IsNullOrEmpty(q.buildingId))
            {
                town.Gift = TownGift.None;
                return;
            }
            GiftKind kind = q.goal == QuestGoal.BuildingLevel ? GiftKind.Upgrade
                : q.goal == QuestGoal.UnlockBuilding ? GiftKind.Unlock
                : q.goal == QuestGoal.HireManager ? GiftKind.Manager
                : q.goal == QuestGoal.RoomItems ? GiftKind.Item
                : GiftKind.None;
            town.Gift = new TownGift { Kind = kind, BuildingId = q.buildingId, UntilLevel = q.target };
        }

        /// <summary>The building the current quest is about (or null).</summary>
        public BuildingState FocusBuilding(QuestStep q) => q == null || string.IsNullOrEmpty(q.buildingId) ? null : town.Get(q.buildingId);

        // ---------- goals (always-on rewards) ----------
        public int GoalCount => chain != null ? chain.goals.Count : 0;
        public QuestStep Goal(int i) => chain.goals[i];
        public bool GoalClaimed(int i) => data().goalsClaimed != null && data().goalsClaimed.Contains(i);
        public bool GoalReady(int i) => !GoalClaimed(i) && Progress(chain.goals[i]) >= Target(chain.goals[i]);

        /// <summary>Number of goals ready to claim (the badge on the Goals button).</summary>
        public int GoalsReady
        {
            get
            {
                int n = 0;
                for (int i = 0; i < GoalCount; i++) if (GoalReady(i)) n++;
                return n;
            }
        }

        /// <summary>Pays a finished goal's reward. False if it isn't finished or was claimed already.</summary>
        public bool ClaimGoal(int i)
        {
            if (i < 0 || i >= GoalCount || !GoalReady(i)) return false;
            QuestStep g = chain.goals[i];
            if (g.rewardCoins > 0) town.Wallet.Add(CurrencyType.Coins, g.rewardCoins);
            if (g.rewardGems > 0) town.Wallet.Add(CurrencyType.Gems, g.rewardGems);
            if (g.rewardEggs > 0) town.Wallet.Add(CurrencyType.Eggs, g.rewardEggs);
            data().goalsClaimed ??= new System.Collections.Generic.List<int>();
            data().goalsClaimed.Add(i);
            return true;
        }

        /// <summary>Gives the reward and starts the next quest. False if the quest isn't complete.</summary>
        public bool Claim()
        {
            QuestStep q = Current;
            if (q == null || !IsComplete) return false;
            if (q.rewardCoins > 0) town.Wallet.Add(CurrencyType.Coins, q.rewardCoins);
            if (q.rewardGems > 0) town.Wallet.Add(CurrencyType.Gems, q.rewardGems);
            if (q.rewardEggs > 0) town.Wallet.Add(CurrencyType.Eggs, q.rewardEggs);
            data().questIndex++;
            bus?.Publish(new QuestAdvanced(data().questIndex));
            return true;
        }
    }
}
