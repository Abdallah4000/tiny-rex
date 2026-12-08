using System;
using TinyRex.Core;

namespace TinyRex.Economy
{
    public enum CurrencyType
    {
        Coins = 0,
        Gems = 1,
        Eggs = 2,
    }

    /// <summary>Published on the EventBus whenever a balance changes.</summary>
    public readonly struct CurrencyChanged
    {
        public readonly CurrencyType Type;
        public readonly BigNumber Balance;
        public readonly BigNumber Delta;

        public CurrencyChanged(CurrencyType type, BigNumber balance, BigNumber delta)
        {
            Type = type;
            Balance = balance;
            Delta = delta;
        }
    }

    /// <summary>
    /// Coins, gems and eggs. Balances live in the save data (so saving needs no extra step) and every change is
    /// published as <see cref="CurrencyChanged"/> for the HUD.
    /// </summary>
    public sealed class Wallet
    {
        private readonly Func<SaveData> data;
        private readonly EventBus bus;

        /// <param name="data">Returns the current save data (it can be replaced by a reset, so it's read on every call).</param>
        /// <param name="bus">Optional event bus for change notifications.</param>
        public Wallet(Func<SaveData> data, EventBus bus)
        {
            this.data = data ?? throw new ArgumentNullException(nameof(data));
            this.bus = bus;
        }

        public BigNumber Get(CurrencyType type)
        {
            SaveData d = data();
            switch (type)
            {
                case CurrencyType.Coins: return d.coins;
                case CurrencyType.Gems: return d.gems;
                case CurrencyType.Eggs: return d.eggs;
                default: throw new ArgumentOutOfRangeException(nameof(type), type, null);
            }
        }

        public bool CanAfford(CurrencyType type, BigNumber cost) => Get(type) >= cost;

        public void Add(CurrencyType type, BigNumber amount)
        {
            if (amount.Sign < 0) throw new ArgumentOutOfRangeException(nameof(amount), "Use TrySpend to remove currency.");
            if (amount.IsZero) return;
            Set(type, Get(type) + amount);
            if (type == CurrencyType.Coins) data().lifetimeCoins += amount;
            bus?.Publish(new CurrencyChanged(type, Get(type), amount));
        }

        public bool TrySpend(CurrencyType type, BigNumber cost)
        {
            if (cost.Sign < 0) throw new ArgumentOutOfRangeException(nameof(cost), "Cost cannot be negative.");
            if (!CanAfford(type, cost)) return false;
            BigNumber left = Get(type) - cost;
            Set(type, left.Sign < 0 ? BigNumber.Zero : left); // guard against floating-point dust
            bus?.Publish(new CurrencyChanged(type, Get(type), -cost));
            return true;
        }

        private void Set(CurrencyType type, BigNumber value)
        {
            SaveData d = data();
            switch (type)
            {
                case CurrencyType.Coins: d.coins = value; break;
                case CurrencyType.Gems: d.gems = value; break;
                case CurrencyType.Eggs: d.eggs = value; break;
                default: throw new ArgumentOutOfRangeException(nameof(type), type, null);
            }
        }
    }
}
