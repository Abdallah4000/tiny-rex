using System.Collections.Generic;
using NUnit.Framework;
using TinyRex.Buildings;
using TinyRex.Core;
using TinyRex.Dinos;
using TinyRex.Economy;
using TinyRex.Town;
using UnityEngine;

namespace TinyRex.Tests
{
    public class TownModelTests
    {
        private SaveData data;
        private Wallet wallet;
        private TownModel town;
        private FakeTimeSource clock;

        private static BuildingDefinition Def(string id, NeedType need, double unlock, int townLevel, double income, float cycle)
        {
            var d = ScriptableObject.CreateInstance<BuildingDefinition>();
            d.id = id;
            d.displayName = id;
            d.need = need;
            d.unlockCost = unlock;
            d.unlockTownLevel = townLevel;
            d.baseIncome = income;
            d.cycleSeconds = cycle;
            d.baseUpgradeCost = 10;
            d.managerCost = 100;
            d.managerLevel = 2;
            d.staffSlots = 2;
            d.pendingCapCycles = 5;
            d.stations = new List<StationSpot> { new StationSpot(0, 0, 0, 0), new StationSpot(1, 0, 0, 0, true) };
            return d;
        }

        [SetUp]
        public void SetUp()
        {
            var catalog = ScriptableObject.CreateInstance<BuildingCatalog>();
            catalog.buildings.Add(Def("nursery", NeedType.Sleep, 0, 1, 3, 2f));
            catalog.buildings.Add(Def("cafe", NeedType.Food, 1000, 1, 20, 4f));
            catalog.buildings.Add(Def("playground", NeedType.Fun, 0, 3, 40, 5f));
            var species = ScriptableObject.CreateInstance<DinoSpecies>();
            species.id = "rex";
            species.staffMultiplier = 1f;
            var dinoConfig = ScriptableObject.CreateInstance<DinoConfig>();
            dinoConfig.species.Add(species);
            dinoConfig.stageSeconds = new[] { 10f, 10f, 10f };
            data = new SaveData();
            clock = new FakeTimeSource();
            var bus = new EventBus();
            wallet = new Wallet(() => data, bus);
            town = new TownModel(catalog, ScriptableObject.CreateInstance<EconomyConfig>(), dinoConfig, () => data, wallet, bus, new TimeService(clock), 42);
        }

        [Test]
        public void NewGame_NurseryOpen_OthersLocked_StarterEgg()
        {
            Assert.IsTrue(town.Get("nursery").Unlocked);
            Assert.AreEqual(1, town.Get("nursery").Level);
            Assert.IsFalse(town.Get("cafe").Unlocked);
            Assert.IsFalse(town.Get("playground").Unlocked, "Needs town level 3 even though it is free.");
            Assert.AreEqual(1, wallet.Get(CurrencyType.Eggs).ToDouble(), 1e-9);
        }

        [Test]
        public void GiftEgg_Every48Hours_FromFirstLaunch()
        {
            long start = new System.DateTime(2026, 1, 1, 0, 0, 0, System.DateTimeKind.Utc).Ticks, hour = System.TimeSpan.TicksPerHour;
            data.createdUtcTicks = start;
            double eggs = wallet.Get(CurrencyType.Eggs).ToDouble();
            Assert.AreEqual(48 * 3600.0, town.Dinos.GiftEggSecondsLeft(start), 1e-6);
            Assert.IsFalse(town.Dinos.TryClaimGiftEgg(start + 47 * hour), "Not ready before 48 h.");
            Assert.IsTrue(town.Dinos.TryClaimGiftEgg(start + 48 * hour));
            Assert.AreEqual(eggs + 1, wallet.Get(CurrencyType.Eggs).ToDouble(), 1e-9);
            Assert.IsFalse(town.Dinos.TryClaimGiftEgg(start + 49 * hour), "The next one is 48 h after claiming.");
            Assert.AreEqual(47 * 3600.0, town.Dinos.GiftEggSecondsLeft(start + 49 * hour), 1e-6);
        }

        [Test]
        public void Tick_PilesCoins_CappedWithoutManager_CollectPays()
        {
            town.Tick(2f);
            Assert.AreEqual(3, town.Get("nursery").Pending.ToDouble(), 1e-6);
            town.Tick(100f); // way past the 5-cycle cap
            Assert.AreEqual(15, town.Get("nursery").Pending.ToDouble(), 1e-6);
            Assert.AreEqual(15, town.Collect("nursery").ToDouble(), 1e-6);
            Assert.AreEqual(15, wallet.Get(CurrencyType.Coins).ToDouble(), 1e-6);
            Assert.IsTrue(town.Get("nursery").Pending.IsZero);
        }

        [Test]
        public void Upgrade_SpendsCoins_AndRaisesIncome()
        {
            Assert.IsFalse(town.TryUpgrade("nursery", 1), "No coins yet.");
            wallet.Add(CurrencyType.Coins, 10);
            Assert.IsTrue(town.TryUpgrade("nursery", 1));
            Assert.AreEqual(2, town.Get("nursery").Level);
            Assert.IsTrue(wallet.Get(CurrencyType.Coins).IsZero);
            Assert.AreEqual(6, town.IncomePerCycle(town.Get("nursery")).ToDouble(), 1e-9);
        }

        [Test]
        public void Unlock_NeedsCoins_AndTownLevel()
        {
            Assert.IsFalse(town.TryUnlock("cafe"));
            wallet.Add(CurrencyType.Coins, 1000);
            Assert.IsTrue(town.TryUnlock("cafe"));
            Assert.IsTrue(town.Get("cafe").Unlocked);
            Assert.IsFalse(town.CanUnlock(town.Get("playground"), out string reason));
            StringAssert.Contains("town level", reason);
            wallet.Add(CurrencyType.Coins, 1e6);
            town.TryUpgrade("nursery", 20); // 21 + 1 levels → town level 3
            Assert.IsTrue(town.TryUnlock("playground"));
        }

        [Test]
        public void Manager_PaysStraightIntoTheWallet()
        {
            wallet.Add(CurrencyType.Coins, 1000);
            town.TryUpgrade("nursery", 1);
            Assert.IsTrue(town.TryHireManager("nursery"));
            BigNumber before = wallet.Get(CurrencyType.Coins);
            town.Tick(2f);
            Assert.IsTrue(town.Get("nursery").Pending.IsZero);
            Assert.Greater((wallet.Get(CurrencyType.Coins) - before).ToDouble(), 0);
        }

        [Test]
        public void Offline_CountsOnlyManagedBuildings()
        {
            Assert.IsTrue(town.CalculateOffline(3600, 7200).Earned.IsZero);
            wallet.Add(CurrencyType.Coins, 1000);
            town.TryUpgrade("nursery", 1);
            town.TryHireManager("nursery");
            Assert.AreEqual(6.0 / 2.0 * 3600, town.CalculateOffline(3600, 7200).Earned.ToDouble(), 1e-6);
        }

        [Test]
        public void Boost_DoublesIncome_UntilItRunsOut()
        {
            BigNumber normal = town.IncomePerCycle(town.Get("nursery"));
            town.AddBoost(60);
            Assert.AreEqual(normal.ToDouble() * 2, town.IncomePerCycle(town.Get("nursery")).ToDouble(), 1e-9);
            clock.UtcNow = clock.UtcNow.AddSeconds(61);
            Assert.IsFalse(town.BoostActive);
        }

        [Test]
        public void Hatch_GrowUp_AndWork()
        {
            DinoState d = town.Dinos.Hatch();
            Assert.IsNotNull(d);
            Assert.IsTrue(wallet.Get(CurrencyType.Eggs).IsZero);
            Assert.IsNull(town.Dinos.Hatch(), "No eggs left.");
            Assert.IsFalse(town.AssignStaff(d, "nursery"), "Babies can't work.");

            for (int i = 0; i < 40 && !d.IsAdult; i++)
            {
                d.Save.needs[(int)NeedType.Sleep] = 100f; // well cared for
                town.Dinos.Tick(1f);
            }
            Assert.IsTrue(d.IsAdult);

            double before = town.StaffFactor(town.Get("nursery"));
            Assert.IsTrue(town.AssignStaff(d, "nursery"));
            Assert.AreEqual(before + 0.1, town.StaffFactor(town.Get("nursery")), 1e-9);
            town.Unassign(d);
            Assert.AreEqual(0, town.Get("nursery").StaffCount);
        }

        [Test]
        public void Neglected_Babies_DoNotGrow()
        {
            DinoState d = town.Dinos.Hatch();
            for (int i = 0; i < d.Save.needs.Length; i++) d.Save.needs[i] = 0f;
            town.Dinos.Tick(30f);
            Assert.AreEqual(0, d.Save.stage);
        }

        [Test]
        public void Quests_TrackProgress_PayRewards_AndAdvance()
        {
            var chain = ScriptableObject.CreateInstance<TinyRex.Quests.QuestChain>();
            chain.steps.Add(new TinyRex.Quests.QuestStep { title = "Hatch", goal = TinyRex.Quests.QuestGoal.HatchDinos, target = 1, rewardGems = 5 });
            chain.steps.Add(new TinyRex.Quests.QuestStep { title = "Level", goal = TinyRex.Quests.QuestGoal.BuildingLevel, buildingId = "nursery", target = 2, rewardCoins = 50 });
            var quests = new TinyRex.Quests.QuestTracker(chain, town, () => data, null);

            Assert.IsFalse(quests.IsComplete);
            Assert.IsFalse(quests.Claim(), "Can't claim before the goal is reached.");
            town.Dinos.Hatch();
            Assert.IsTrue(quests.IsComplete);
            Assert.IsTrue(quests.Claim());
            Assert.AreEqual(5, wallet.Get(CurrencyType.Gems).ToDouble(), 1e-9);
            Assert.AreEqual("Level", quests.Current.title);
            Assert.AreEqual(1, quests.Progress(quests.Current));

            wallet.Add(CurrencyType.Coins, 10);
            town.TryUpgrade("nursery", 1);
            Assert.IsTrue(quests.Claim());
            Assert.IsTrue(quests.AllDone);
        }

        [Test]
        public void FreeQuestSteps_CostNothing_OnlyForTheirBuilding_AndOnlyUpToTheTarget()
        {
            var chain = ScriptableObject.CreateInstance<TinyRex.Quests.QuestChain>();
            chain.steps.Add(new TinyRex.Quests.QuestStep { goal = TinyRex.Quests.QuestGoal.BuildingLevel, buildingId = "nursery", target = 3, free = true });
            chain.steps.Add(new TinyRex.Quests.QuestStep { goal = TinyRex.Quests.QuestGoal.HireManager, buildingId = "nursery", free = true });
            chain.steps.Add(new TinyRex.Quests.QuestStep { goal = TinyRex.Quests.QuestGoal.UnlockBuilding, buildingId = "cafe", free = true });
            var quests = new TinyRex.Quests.QuestTracker(chain, town, () => data, null);

            quests.SyncGift();
            Assert.IsTrue(town.UpgradeCost(town.Get("nursery"), 1).IsZero);
            Assert.AreEqual(2, town.MaxAffordable(town.Get("nursery")), "Free levels stop at the quest's target.");
            Assert.IsFalse(town.TryUpgrade("cafe", 1), "Other buildings are not free.");
            Assert.IsTrue(town.TryUpgrade("nursery", 2));
            Assert.AreEqual(3, town.Get("nursery").Level);
            Assert.IsTrue(wallet.Get(CurrencyType.Coins).IsZero, "Nothing was spent (and nothing given).");
            quests.SyncGift();
            Assert.IsFalse(town.UpgradeCost(town.Get("nursery"), 1).IsZero, "Goal reached: upgrades cost coins again.");

            Assert.IsTrue(quests.Claim());
            quests.SyncGift();
            Assert.IsTrue(town.TryHireManager("nursery"));
            Assert.IsTrue(quests.Claim());
            quests.SyncGift();
            Assert.IsTrue(town.TryUnlock("cafe"));
            Assert.IsTrue(town.Get("cafe").Unlocked);
            Assert.IsTrue(wallet.Get(CurrencyType.Coins).IsZero);
        }

        [Test]
        public void RoomItems_Buy_Upgrade_AddIncome_AndOpenStations()
        {
            BuildingState n = town.Get("nursery");
            n.Def.items = new List<RoomItem>
            {
                new RoomItem { id = "bed1", startsOwned = true, buyCost = 10, upgradeCost = 20, deluxeCost = 40, incomePerLevel = 0.1f, station = 0 },
                new RoomItem { id = "bed2", buyCost = 10, upgradeCost = 20, deluxeCost = 40, incomePerLevel = 0.1f, station = 1 },
            };
            BigNumber before = town.IncomePerCycle(n);
            Assert.AreEqual(1, n.ItemLevel(0), "Owned from the start.");
            Assert.AreEqual(0, n.ItemLevel(1));
            Assert.IsTrue(n.StationOpen(0));
            Assert.IsFalse(n.StationOpen(1), "The second bed isn't bought yet.");
            Assert.IsFalse(town.TryBuyItem("nursery", 1), "No coins.");

            wallet.Add(CurrencyType.Coins, 70);
            Assert.IsTrue(town.TryBuyItem("nursery", 1));
            Assert.IsTrue(n.StationOpen(1));
            Assert.IsTrue(town.TryBuyItem("nursery", 1)); // cosy
            Assert.IsTrue(town.TryBuyItem("nursery", 1)); // deluxe
            Assert.AreEqual(3, n.ItemLevel(1));
            Assert.IsFalse(town.TryBuyItem("nursery", 1), "Already deluxe.");
            Assert.IsTrue(wallet.Get(CurrencyType.Coins).IsZero);
            Assert.AreEqual(before.ToDouble() * 1.4 / 1.1, town.IncomePerCycle(n).ToDouble(), 1e-6, "+10% per level (1 + 3 levels).");
        }

        [Test]
        public void Goals_Progress_ClaimOnce_PayReward()
        {
            var chain = ScriptableObject.CreateInstance<TinyRex.Quests.QuestChain>();
            chain.goals.Add(new TinyRex.Quests.QuestStep { goal = TinyRex.Quests.QuestGoal.TotalLevels, target = 3, rewardGems = 7 });
            var quests = new TinyRex.Quests.QuestTracker(chain, town, () => data, null);
            Assert.IsFalse(quests.GoalReady(0), "Only 1 level so far.");
            Assert.IsFalse(quests.ClaimGoal(0));
            wallet.Add(CurrencyType.Coins, 1e6);
            town.TryUpgrade("nursery", 2);
            Assert.AreEqual(1, quests.GoalsReady);
            Assert.IsTrue(quests.ClaimGoal(0));
            Assert.AreEqual(7, wallet.Get(CurrencyType.Gems).ToDouble(), 1e-9);
            Assert.IsFalse(quests.ClaimGoal(0), "Claimed only once.");
            Assert.AreEqual(0, quests.GoalsReady);
        }

        [Test]
        public void EggPrice_RisesWithEachPurchase()
        {
            BigNumber first = town.Dinos.EggCoinPrice;
            wallet.Add(CurrencyType.Coins, 1e6);
            Assert.IsTrue(town.Dinos.TryBuyEggWithCoins());
            Assert.Greater(town.Dinos.EggCoinPrice.ToDouble(), first.ToDouble());
            Assert.AreEqual(2, wallet.Get(CurrencyType.Eggs).ToDouble(), 1e-9);
        }
    }

    public class TownPathsTests
    {
        private static readonly float[] Lines = { -5.5f, 5.5f };

        [Test]
        public void SameRoad_GoesStraight()
        {
            var r = new List<Vector3>();
            TownPaths.RoadRoute(new Vector3(-11, 0, -5.5f), new Vector3(11, 0, -5.5f), Lines, r);
            Assert.AreEqual(1, r.Count);
        }

        [Test]
        public void CrossingRoads_TurnAtTheCorner()
        {
            var r = new List<Vector3>();
            TownPaths.RoadRoute(new Vector3(-11, 0, -5.5f), new Vector3(5.5f, 0, -11), Lines, r);
            Assert.AreEqual(new Vector3(5.5f, 0, -5.5f), r[0]);
            Assert.AreEqual(new Vector3(5.5f, 0, -11), r[1]);
        }

        [Test]
        public void ParallelRoads_CrossOnAVerticalRoad()
        {
            var r = new List<Vector3>();
            TownPaths.RoadRoute(new Vector3(11, 0, -5.5f), new Vector3(0, 0, 5.5f), Lines, r);
            Assert.AreEqual(3, r.Count);
            Assert.AreEqual(5.5f, r[0].x, 1e-5);
            Assert.AreEqual(5.5f, r[1].x, 1e-5);
            Assert.AreEqual(5.5f, r[1].z, 1e-5);
        }
    }
}
