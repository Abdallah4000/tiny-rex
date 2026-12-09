using NUnit.Framework;
using TinyRex.Core;
using TinyRex.Economy;

namespace TinyRex.Tests
{
    public sealed class TownTravelTests
    {
        private static SaveData Played()
        {
            var d = new SaveData { coins = BigNumber.FromDouble(500), gems = BigNumber.FromDouble(40), eggs = BigNumber.FromDouble(2), questIndex = 7, welcomeSeen = true };
            d.buildings.Add(new BuildingSave { id = "nursery", level = 12, unlocked = true });
            d.dinos.Add(new DinoSave { id = "d1", species = "rex" });
            return d;
        }

        [Test]
        public void CannotTravel_ToClosedTown()
        {
            SaveData d = Played();
            Assert.IsFalse(TownTravel.Travel(d, 1));
            Assert.AreEqual(0, d.currentTown);
        }

        [Test]
        public void OpenNext_OpensOnlyTheFollowingTown_Once()
        {
            SaveData d = Played();
            Assert.IsTrue(TownTravel.OpenNext(d, 0, 10));
            Assert.AreEqual(2, d.townsOpen);
            Assert.IsFalse(TownTravel.OpenNext(d, 0, 10));
            Assert.IsFalse(TownTravel.OpenNext(d, 9, 10)); // no town after the last
        }

        [Test]
        public void Travel_StartsFreshTown_AndKeepsSharedCurrencies()
        {
            SaveData d = Played();
            TownTravel.OpenNext(d, 0, 10);
            Assert.IsTrue(TownTravel.Travel(d, 1));
            Assert.AreEqual(1, d.currentTown);
            Assert.IsTrue(d.coins.IsZero);
            Assert.AreEqual(0, d.buildings.Count);
            Assert.AreEqual(0, d.dinos.Count);
            Assert.AreEqual(0, d.questIndex);
            Assert.IsFalse(d.welcomeSeen);
            Assert.AreEqual(40.0, d.gems.ToDouble(), 1e-6); // shared
            Assert.AreEqual(2.0, d.eggs.ToDouble(), 1e-6);
        }

        [Test]
        public void TravelBack_RestoresTheTownExactly()
        {
            SaveData d = Played();
            TownTravel.OpenNext(d, 0, 10);
            TownTravel.Travel(d, 1);
            d.coins = BigNumber.FromDouble(77); // play a bit in town 2
            TownTravel.Travel(d, 0);
            Assert.AreEqual(500.0, d.coins.ToDouble(), 1e-6);
            Assert.AreEqual(12, d.buildings[0].level);
            Assert.AreEqual(1, d.dinos.Count);
            Assert.AreEqual(7, d.questIndex);
            TownTravel.Travel(d, 1);
            Assert.AreEqual(77.0, d.coins.ToDouble(), 1e-6);
            Assert.AreEqual(1, d.towns.Count); // only the town not being played is stored
        }
    }
}
