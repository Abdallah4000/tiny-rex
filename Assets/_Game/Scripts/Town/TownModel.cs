using System;
using System.Collections.Generic;
using TinyRex.Buildings;
using TinyRex.Core;
using TinyRex.Dinos;
using TinyRex.Economy;

namespace TinyRex.Town
{
    /// <summary>What a tutorial quest pays for (so the player can't spend the first coins on the wrong thing).</summary>
    public enum GiftKind { None, Upgrade, Unlock, Manager, Item }

    /// <summary>A free action for the current guided quest: upgrades up to a level, an unlock, or a manager.</summary>
    public struct TownGift
    {
        public GiftKind Kind;
        /// <summary>The building it is for; empty = any building (town-level quests).</summary>
        public string BuildingId;
        public int UntilLevel;
        /// <summary>For any-building upgrade gifts: free until all building levels add up to this.</summary>
        public int TotalLevelsGoal;

        public static TownGift None => default;
        public bool Covers(BuildingState b, GiftKind kind) => Kind == kind && b != null && (string.IsNullOrEmpty(BuildingId) || b.Id == BuildingId);
    }

    /// <summary>
    /// The town's game rules (plain C#, no Unity objects): building cycles and income, collecting, upgrades,
    /// unlocks, managers, staff, boost and offline earnings. Dino life lives in <see cref="Dinos"/>.
    /// Everything it changes is in SaveData, so saving needs no extra step.
    /// </summary>
    public sealed class TownModel
    {
        private readonly BuildingCatalog catalog;
        private readonly EconomyConfig economy;
        private readonly Func<SaveData> data;
        private readonly EventBus bus;
        private readonly TimeService time;
        private readonly List<BuildingState> buildings = new List<BuildingState>();
        private int lastTownLevel;

        public readonly Wallet Wallet;
        public readonly DinoLife Dinos;
        public EconomyConfig Economy => economy;

        public TownModel(BuildingCatalog catalog, EconomyConfig economy, DinoConfig dinoConfig, Func<SaveData> data,
            Wallet wallet, EventBus bus, TimeService time, int seed = 0)
        {
            this.catalog = catalog;
            this.economy = economy;
            this.data = data;
            this.bus = bus;
            this.time = time;
            Wallet = wallet;
            Rebuild();
            Dinos = new DinoLife(this, dinoConfig, data, wallet, bus, seed);
            lastTownLevel = TownLevel;
        }

        /// <summary>(Re)reads buildings from the save; call after a progress reset.</summary>
        public void Rebuild()
        {
            buildings.Clear();
            SaveData d = data();
            foreach (BuildingDefinition def in catalog.buildings)
            {
                if (def == null) continue;
                BuildingSave save = d.buildings.Find(b => b.id == def.id);
                if (save == null)
                {
                    bool free = def.unlockCost <= 0 && def.unlockTownLevel <= 1 && !def.comingSoon;
                    save = new BuildingSave { id = def.id, unlocked = free, level = free ? 1 : 0 };
                    d.buildings.Add(save);
                }
                save.staffDinoIds ??= new List<string>();
                buildings.Add(new BuildingState(def, save));
            }
        }

        public IReadOnlyList<BuildingState> Buildings => buildings;
        public BuildingState Get(string id) => buildings.Find(b => b.Id == id);

        // ---------- town level & boost ----------
        public int TotalLevels
        {
            get
            {
                int sum = 0;
                foreach (BuildingState b in buildings) sum += b.Level;
                return sum;
            }
        }

        public int TownLevel => 1 + TotalLevels / economy.LevelsPerTownLevel;
        public float TownLevelProgress => (TotalLevels % economy.LevelsPerTownLevel) / (float)economy.LevelsPerTownLevel;

        public double BoostSecondsLeft => Math.Max(0, (data().boostEndUtcTicks - time.NowTicks) / (double)TimeSpan.TicksPerSecond);
        public bool BoostActive => BoostSecondsLeft > 0;
        public double GlobalMultiplier => BoostActive ? economy.BoostMultiplier : 1.0;

        public void AddBoost(double seconds)
        {
            long now = time.NowTicks;
            long start = Math.Max(now, data().boostEndUtcTicks);
            long cap = now + (long)(economy.BoostMaxSeconds * TimeSpan.TicksPerSecond);
            data().boostEndUtcTicks = Math.Min(start + (long)(seconds * TimeSpan.TicksPerSecond), cap);
            bus?.Publish(new BoostChanged(BoostSecondsLeft));
        }

        // ---------- income ----------
        public double StaffFactor(BuildingState b)
        {
            double sum = 0;
            foreach (string id in b.Save.staffDinoIds)
            {
                DinoState dino = Dinos?.Find(id);
                sum += dino?.Species != null ? dino.Species.staffMultiplier : 1f;
            }
            return 1 + economy.StaffBonusPerWorker * sum;
        }

        public BigNumber IncomePerCycle(BuildingState b, bool withBoost = true)
        {
            if (!b.Unlocked || b.Level <= 0) return BigNumber.Zero;
            double mult = StaffFactor(b) * ItemsFactor(b) * economy.MilestoneMultiplier(b.Level) * (withBoost ? GlobalMultiplier : 1.0);
            return BigNumber.FromDouble(b.Def.baseIncome) * b.Level * mult;
        }

        public BigNumber IncomePerSecond(BuildingState b, bool withBoost = true) => IncomePerCycle(b, withBoost) / b.Def.cycleSeconds;

        public BigNumber TotalIncomePerSecond(bool managedOnly = false, bool withBoost = true)
        {
            BigNumber sum = BigNumber.Zero;
            foreach (BuildingState b in buildings)
                if (!managedOnly || b.HasManager) sum += IncomePerSecond(b, withBoost);
            return sum;
        }

        public BigNumber PendingCap(BuildingState b) => IncomePerCycle(b) * b.Def.pendingCapCycles;

        public void Tick(float dt)
        {
            foreach (BuildingState b in buildings)
            {
                if (!b.Unlocked || b.Level <= 0) continue;
                b.Save.cycle += dt / b.Def.cycleSeconds;
                int guard = 0;
                while (b.Save.cycle >= 1f && guard++ < 100)
                {
                    b.Save.cycle -= 1f;
                    Earn(b, IncomePerCycle(b));
                }
            }
            Dinos.Tick(dt);
        }

        /// <summary>Pays a building: straight into the wallet with a manager, otherwise onto its pile (capped).</summary>
        public void Earn(BuildingState b, BigNumber amount)
        {
            if (amount.IsZero) return;
            if (b.HasManager)
            {
                Wallet.Add(CurrencyType.Coins, amount);
                bus?.Publish(new BuildingIncome(b.Id, amount, true));
                return;
            }
            BigNumber cap = PendingCap(b);
            if (b.Save.pending >= cap) return;
            b.Save.pending = BigNumber.Min(b.Save.pending + amount, cap);
            bus?.Publish(new BuildingIncome(b.Id, amount, false));
        }

        /// <summary>Visit bonus when a dino finishes an activity in a building.</summary>
        public void VisitBonus(BuildingState b) => Earn(b, IncomePerCycle(b) * b.Def.visitBonusCycles);

        public BigNumber Collect(string id)
        {
            BuildingState b = Get(id);
            if (b == null || b.Save.pending.IsZero) return BigNumber.Zero;
            BigNumber amount = b.Save.pending;
            b.Save.pending = BigNumber.Zero;
            data().collects++;
            Wallet.Add(CurrencyType.Coins, amount);
            bus?.Publish(new CoinsCollected(id, amount));
            return amount;
        }

        // ---------- tutorial gift ----------
        /// <summary>Free action of the current guided quest (set by the quest tracker every frame).</summary>
        public TownGift Gift { get; set; }

        /// <summary>Levels this building can still go up for free (0 = none).</summary>
        public int FreeLevelsLeft(BuildingState b)
        {
            if (!Gift.Covers(b, GiftKind.Upgrade)) return 0;
            if (Gift.TotalLevelsGoal > 0) return Math.Max(0, Gift.TotalLevelsGoal - TotalLevels);
            return Math.Max(0, Gift.UntilLevel - b.Level);
        }
        public bool IsFreeUpgrade(BuildingState b, int count) => count <= FreeLevelsLeft(b);
        public bool IsFreeUnlock(BuildingState b) => Gift.Covers(b, GiftKind.Unlock);
        public bool IsFreeManager(BuildingState b) => Gift.Covers(b, GiftKind.Manager);

        // ---------- upgrades ----------
        public int LevelsLeft(BuildingState b) => Math.Max(0, economy.MaxBuildingLevel - b.Level);

        public BigNumber UpgradeCost(BuildingState b, int count) => IsFreeUpgrade(b, Math.Max(1, count))
            ? BigNumber.Zero
            : EconomyMath.BulkCost(b.Def.baseUpgradeCost, economy.CostGrowth, Math.Max(0, b.Level - 1), Math.Max(1, count));

        public int MaxAffordable(BuildingState b)
        {
            int free = Math.Min(FreeLevelsLeft(b), LevelsLeft(b));
            if (free > 0) return free;
            return EconomyMath.MaxAffordable(b.Def.baseUpgradeCost, economy.CostGrowth, Math.Max(0, b.Level - 1), Wallet.Get(CurrencyType.Coins), LevelsLeft(b));
        }

        /// <summary>Coins to buy this building's manager (0 while a quest pays for it).</summary>
        public BigNumber ManagerCost(BuildingState b) => IsFreeManager(b) ? BigNumber.Zero : BigNumber.FromDouble(b.Def.managerCost);

        /// <summary>Coins to open this building (0 while a quest pays for it).</summary>
        public BigNumber UnlockCost(BuildingState b) => IsFreeUnlock(b) ? BigNumber.Zero : BigNumber.FromDouble(b.Def.unlockCost);

        /// <summary>Next milestone level above the current one, or 0 if none.</summary>
        public int NextMilestone(BuildingState b)
        {
            foreach (LevelMilestone m in economy.Milestones)
                if (m.Level > b.Level) return m.Level;
            return 0;
        }

        /// <summary>How many ×2 milestones the building has passed (its room decorations grow with this).</summary>
        public int MilestonesReached(BuildingState b)
        {
            int n = 0;
            foreach (LevelMilestone m in economy.Milestones) if (m.Level <= b.Level) n++;
            return n;
        }

        /// <summary>Last milestone level at or below the current one (1 when none yet): the start of the progress bar.</summary>
        public int PreviousMilestone(BuildingState b)
        {
            int prev = 1;
            foreach (LevelMilestone m in economy.Milestones)
                if (m.Level <= b.Level) prev = m.Level;
            return prev;
        }

        /// <summary>0–1 progress from the previous milestone to the next one (1 when all are reached).</summary>
        public float MilestoneProgress(BuildingState b)
        {
            int next = NextMilestone(b);
            if (next <= 0) return 1f;
            int prev = PreviousMilestone(b);
            return next > prev ? (b.Level - prev) / (float)(next - prev) : 1f;
        }

        public bool TryUpgrade(string id, int count)
        {
            BuildingState b = Get(id);
            if (b == null || !b.Unlocked) return false;
            count = Math.Min(count, LevelsLeft(b));
            if (count <= 0) return false;
            BigNumber cost = UpgradeCost(b, count);
            if (!cost.IsZero && !Wallet.TrySpend(CurrencyType.Coins, cost)) return false;
            int old = b.Level;
            b.Save.level += count;
            bool milestone = false;
            foreach (LevelMilestone m in economy.Milestones)
                if (m.Level > old && m.Level <= b.Level) milestone = true;
            bus?.Publish(new BuildingUpgraded(id, count, milestone));
            Changed(id);
            return true;
        }

        // ---------- room items ----------
        /// <summary>Income multiplier from the room's items: 1 + Σ level × incomePerLevel.</summary>
        public double ItemsFactor(BuildingState b)
        {
            double sum = 0;
            for (int i = 0; i < b.Def.items.Count; i++) sum += b.ItemLevel(i) * b.Def.items[i].incomePerLevel;
            return 1 + sum;
        }

        /// <summary>Price of the next level of item i (0 while a tutorial quest pays for it; -1 at max level).</summary>
        public BigNumber ItemCost(BuildingState b, int i)
        {
            int level = b.ItemLevel(i);
            if (level >= RoomItem.MaxLevel) return BigNumber.FromDouble(-1);
            if (level == 0 && Gift.Covers(b, GiftKind.Item)) return BigNumber.Zero;
            return BigNumber.FromDouble(b.Def.items[i].CostFor(level));
        }

        public bool CanBuyItem(BuildingState b, int i, out string reason)
        {
            reason = null;
            if (b == null || !b.Unlocked) reason = "Open the building first";
            else if (i < 0 || i >= b.Def.items.Count) reason = "Unknown item";
            else if (b.ItemLevel(i) >= RoomItem.MaxLevel) reason = "Already deluxe";
            else if (!Wallet.CanAfford(CurrencyType.Coins, ItemCost(b, i))) reason = "Not enough coins";
            return reason == null;
        }

        /// <summary>Buys (level 0 → 1) or upgrades (→ 2 → 3) item i of a building.</summary>
        public bool TryBuyItem(string id, int i)
        {
            BuildingState b = Get(id);
            if (!CanBuyItem(b, i, out _)) return false;
            BigNumber cost = ItemCost(b, i);
            if (!cost.IsZero && !Wallet.TrySpend(CurrencyType.Coins, cost)) return false;
            b.EnsureItems();
            b.Save.items[i]++;
            bus?.Publish(new RoomItemChanged(id, i, b.Save.items[i]));
            Changed(id);
            return true;
        }

        // ---------- unlocks & managers ----------
        public bool CanUnlock(BuildingState b, out string reason)
        {
            reason = null;
            if (b.Unlocked) { reason = "Already open"; return false; }
            if (b.Def.comingSoon) { reason = "Coming soon"; return false; }
            if (TownLevel < b.Def.unlockTownLevel) { reason = $"Needs town level {b.Def.unlockTownLevel}"; return false; }
            if (!Wallet.CanAfford(CurrencyType.Coins, UnlockCost(b))) { reason = "Not enough coins"; return false; }
            return true;
        }

        public bool TryUnlock(string id)
        {
            BuildingState b = Get(id);
            if (b == null || !CanUnlock(b, out _)) return false;
            BigNumber cost = UnlockCost(b);
            if (!cost.IsZero && !Wallet.TrySpend(CurrencyType.Coins, cost)) return false;
            b.Save.unlocked = true;
            b.Save.level = Math.Max(1, b.Save.level);
            bus?.Publish(new BuildingUnlocked(id));
            Changed(id);
            return true;
        }

        public bool TryHireManager(string id)
        {
            BuildingState b = Get(id);
            if (b == null || !b.ManagerAvailable) return false;
            BigNumber cost = ManagerCost(b);
            if (!cost.IsZero && !Wallet.TrySpend(CurrencyType.Coins, cost)) return false;
            b.Save.hasManager = true;
            Collect(id);
            Changed(id);
            return true;
        }

        // ---------- staff ----------
        public bool AssignStaff(DinoState dino, string buildingId)
        {
            BuildingState b = Get(buildingId);
            if (dino == null || !dino.IsAdult || b == null || !b.Unlocked || b.StaffFull) return false;
            if (dino.Job == buildingId) return true;
            Unassign(dino);
            dino.Save.job = buildingId;
            b.Save.staffDinoIds.Add(dino.Id);
            bus?.Publish(new StaffChanged(dino.Id));
            Changed(buildingId);
            return true;
        }

        public void Unassign(DinoState dino)
        {
            if (dino == null || !dino.HasJob) return;
            BuildingState old = Get(dino.Job);
            dino.Save.job = string.Empty;
            if (old != null)
            {
                old.Save.staffDinoIds.Remove(dino.Id);
                Changed(old.Id);
            }
            bus?.Publish(new StaffChanged(dino.Id));
        }

        // ---------- offline ----------
        /// <summary>Offline income: only buildings with a manager earn while the player is away (no boost).</summary>
        public OfflineResult CalculateOffline(double awaySeconds, double capSeconds) =>
            OfflineEarnings.Calculate(TotalIncomePerSecond(true, false), awaySeconds, capSeconds);

        private void Changed(string id)
        {
            bus?.Publish(new BuildingChanged(id));
            int level = TownLevel;
            if (level > lastTownLevel)
            {
                lastTownLevel = level;
                bus?.Publish(new TownLevelUp(level));
            }
        }
    }
}
