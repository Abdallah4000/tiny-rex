using System;
using System.Collections.Generic;
using NUnit.Framework;
using TinyRex.Core;
using TinyRex.Economy;
using UnityEngine;
using UnityEngine.TestTools;

namespace TinyRex.Tests
{
    internal sealed class FakeTimeSource : ITimeSource
    {
        public DateTime UtcNow { get; set; } = new DateTime(2026, 12, 8, 12, 0, 0, DateTimeKind.Utc);
    }

    internal sealed class MemorySaveStorage : ISaveStorage
    {
        public string Json;
        public readonly Dictionary<string, string> Backups = new Dictionary<string, string>();

        public bool TryRead(out string json)
        {
            json = Json;
            return !string.IsNullOrEmpty(json);
        }

        public void Write(string json) => Json = json;
        public void WriteBackup(string json, string tag) => Backups[tag] = json;
        public void Delete() => Json = null;
    }

    public class TimeServiceTests
    {
        [Test]
        public void SecondsSince_MeasuresForward()
        {
            var clock = new FakeTimeSource();
            var time = new TimeService(clock);
            long then = clock.UtcNow.Ticks;
            clock.UtcNow = clock.UtcNow.AddMinutes(90);
            Assert.AreEqual(5400, time.SecondsSince(then, out bool back), 1e-6);
            Assert.IsFalse(back);
        }

        [Test]
        public void SecondsSince_ClockMovedBackGivesZero()
        {
            var clock = new FakeTimeSource();
            var time = new TimeService(clock);
            long then = clock.UtcNow.Ticks;
            clock.UtcNow = clock.UtcNow.AddHours(-3);
            Assert.AreEqual(0, time.SecondsSince(then, out bool back));
            Assert.IsTrue(back);
        }

        [Test]
        public void SecondsSince_NoStoredTimeGivesZero()
        {
            Assert.AreEqual(0, new TimeService(new FakeTimeSource()).SecondsSince(0, out _));
        }
    }

    public class EventBusTests
    {
        private struct Ping
        {
            public int Value;
        }

        [Test]
        public void PublishSubscribeUnsubscribe()
        {
            var bus = new EventBus();
            int sum = 0;
            Action<Ping> a = p => sum += p.Value;
            Action<Ping> b = p => sum += p.Value * 10;
            bus.Subscribe(a);
            bus.Subscribe(b);
            bus.Publish(new Ping { Value = 1 });
            Assert.AreEqual(11, sum);

            bus.Unsubscribe(a);
            bus.Publish(new Ping { Value = 1 });
            Assert.AreEqual(21, sum);

            bus.Unsubscribe(b);
            Assert.AreEqual(0, bus.HandlerCount<Ping>());
            Assert.DoesNotThrow(() => bus.Publish(new Ping { Value = 1 }));
        }
    }

    public class WalletTests
    {
        [Test]
        public void AddSpendAndEvents()
        {
            var data = new SaveData();
            var bus = new EventBus();
            var wallet = new Wallet(() => data, bus);
            CurrencyChanged last = default;
            bus.Subscribe<CurrencyChanged>(e => last = e);

            wallet.Add(CurrencyType.Coins, 500);
            Assert.AreEqual(500, wallet.Get(CurrencyType.Coins).ToDouble(), 1e-9);
            Assert.AreEqual(500, data.lifetimeCoins.ToDouble(), 1e-9);
            Assert.AreEqual(500, last.Delta.ToDouble(), 1e-9);

            Assert.IsFalse(wallet.TrySpend(CurrencyType.Coins, 501));
            Assert.IsTrue(wallet.TrySpend(CurrencyType.Coins, 200));
            Assert.AreEqual(300, wallet.Get(CurrencyType.Coins).ToDouble(), 1e-9);
            Assert.AreEqual(-200, last.Delta.ToDouble(), 1e-9);
            Assert.AreEqual(500, data.lifetimeCoins.ToDouble(), 1e-9, "Spending never lowers lifetime coins.");

            wallet.Add(CurrencyType.Gems, 3);
            Assert.AreEqual(3, data.gems.ToDouble(), 1e-9);
            Assert.Throws<ArgumentOutOfRangeException>(() => wallet.Add(CurrencyType.Coins, -1));
        }
    }

    public class SaveTests
    {
        private static SaveService NewService(MemorySaveStorage storage, FakeTimeSource clock, SaveMigrator migrator = null) =>
            new SaveService(storage, migrator ?? SaveMigrator.Default, new TimeService(clock), new EventBus());

        [Test]
        public void NewGame_ThenSaveAndReload()
        {
            var storage = new MemorySaveStorage();
            var clock = new FakeTimeSource();
            var first = NewService(storage, clock);
            Assert.IsFalse(first.LoadOrCreate());
            first.Data.coins = BigNumber.FromLog10(42.5);
            first.Data.buildings.Add(new BuildingSave { id = "nursery", level = 7, unlocked = true });
            Assert.IsTrue(first.Save());

            var second = NewService(storage, clock);
            Assert.IsTrue(second.LoadOrCreate());
            Assert.IsTrue(BigNumber.Approximately(first.Data.coins, second.Data.coins, 1e-12));
            Assert.AreEqual(7, second.Data.buildings[0].level);
            Assert.AreEqual(SaveData.CurrentVersion, second.Data.version);
        }

        [Test]
        public void LastSeen_NeverMovesBackwards()
        {
            var storage = new MemorySaveStorage();
            var clock = new FakeTimeSource();
            var service = NewService(storage, clock);
            service.LoadOrCreate();
            clock.UtcNow = clock.UtcNow.AddHours(5);
            service.Save();
            long latest = service.Data.lastSeenUtcTicks;
            clock.UtcNow = clock.UtcNow.AddHours(-10);
            service.Save();
            Assert.AreEqual(latest, service.Data.lastSeenUtcTicks);
        }

        [Test]
        public void CorruptSave_IsBackedUpAndReplaced()
        {
            var storage = new MemorySaveStorage { Json = "{ this is not json" };
            var service = NewService(storage, new FakeTimeSource());
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("Save could not be loaded"));
            Assert.IsFalse(service.LoadOrCreate());
            Assert.IsNotNull(service.Data);
            Assert.AreEqual("{ this is not json", storage.Backups["corrupt"]);
        }

        [Test]
        public void ResetAll_StartsFresh()
        {
            var storage = new MemorySaveStorage();
            var service = NewService(storage, new FakeTimeSource());
            service.LoadOrCreate();
            service.Data.gems = 99;
            service.Save();
            service.ResetAll();
            Assert.IsTrue(service.Data.gems.IsZero);
            Assert.IsTrue(NewService(storage, new FakeTimeSource()).LoadOrCreate());
        }

        [Test]
        public void Migrator_RunsStepsInOrder()
        {
            var steps = new Dictionary<int, Func<string, string>>
            {
                { 1, json => json.Replace("\"gold\"", "\"coinsOld\"").Replace("\"version\":1", "\"version\":2") },
                { 2, json => json.Replace("\"version\":2", "\"version\":3") + " " },
            };
            var migrator = new SaveMigrator(3, steps);
            string result = migrator.Migrate("{\"version\":1,\"gold\":5}", out int from);
            Assert.AreEqual(1, from);
            StringAssert.Contains("\"coinsOld\":5", result);
            Assert.AreEqual(3, SaveMigrator.ReadVersion(result));
        }

        [Test]
        public void Migrator_MissingStepThrows()
        {
            var migrator = new SaveMigrator(3, new Dictionary<int, Func<string, string>>());
            Assert.Throws<InvalidOperationException>(() => migrator.Migrate("{\"version\":1}", out _));
        }

        [Test]
        public void Migrator_CurrentVersionPassesThrough()
        {
            string json = "{\"version\":1,\"coins\":{\"mantissa\":1.5,\"exponent\":3}}";
            Assert.AreEqual(json, SaveMigrator.Default.Migrate(json, out int from));
            Assert.AreEqual(1, from);
        }
    }
}
