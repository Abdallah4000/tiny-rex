using System;
using System.Collections.Generic;

namespace TinyRex.Economy
{
    /// <summary>
    /// Pure economy formulas (no Unity state), covered by EditMode tests.
    /// cost(level)  = baseCost × growth^level
    /// income       = baseIncome × level × (1 + staffBonus × staff) × milestoneMultiplier × globalMultiplier
    /// </summary>
    public static class EconomyMath
    {
        /// <summary>Price of the next single level when the building is at <paramref name="level"/>.</summary>
        public static BigNumber UpgradeCost(BigNumber baseCost, double growth, int level)
        {
            ValidateGrowth(growth);
            return baseCost * BigNumber.Pow(growth, Math.Max(0, level));
        }

        /// <summary>Total price of buying <paramref name="count"/> levels starting at <paramref name="level"/> (geometric sum).</summary>
        public static BigNumber BulkCost(BigNumber baseCost, double growth, int level, int count)
        {
            ValidateGrowth(growth);
            if (count <= 0) return BigNumber.Zero;
            BigNumber first = UpgradeCost(baseCost, growth, level);
            if (IsFlat(growth)) return first * count;
            return first * (BigNumber.Pow(growth, count) - BigNumber.One) / (growth - 1);
        }

        /// <summary>How many levels (0…maxCount) the budget can buy right now, starting at <paramref name="level"/>.</summary>
        public static int MaxAffordable(BigNumber baseCost, double growth, int level, BigNumber budget, int maxCount)
        {
            ValidateGrowth(growth);
            if (maxCount <= 0 || budget.Sign <= 0) return 0;
            BigNumber first = UpgradeCost(baseCost, growth, level);
            if (first.Sign <= 0) return maxCount;
            if (first > budget) return 0;

            double estimate;
            if (IsFlat(growth)) estimate = (budget / first).Log10() > 9 ? maxCount : Math.Floor((budget / first).ToDouble());
            else
            {
                // first × (g^k − 1) / (g − 1) ≤ budget  ⇔  k ≤ log_g(budget × (g − 1) / first + 1)
                BigNumber inner = budget * (growth - 1) / first + BigNumber.One;
                estimate = Math.Floor(inner.Log10() / Math.Log10(growth) + 1e-9);
            }
            int k = (int)Math.Max(0, Math.Min(maxCount, estimate));
            // Correct for floating-point error in both directions.
            while (k > 0 && BulkCost(baseCost, growth, level, k) > budget) k--;
            while (k < maxCount && BulkCost(baseCost, growth, level, k + 1) <= budget) k++;
            return k;
        }

        /// <summary>Income of one activity / cycle.</summary>
        public static BigNumber Income(BigNumber baseIncome, int level, int staffCount, double staffBonusPerWorker,
            double milestoneMultiplier, double globalMultiplier)
        {
            if (level <= 0) return BigNumber.Zero;
            double staffFactor = 1 + staffBonusPerWorker * Math.Max(0, staffCount);
            return baseIncome * level * (staffFactor * milestoneMultiplier * globalMultiplier);
        }

        /// <summary>Product of every milestone multiplier whose level has been reached.</summary>
        public static double MilestoneMultiplier(int level, IReadOnlyList<LevelMilestone> milestones)
        {
            double m = 1;
            if (milestones == null) return m;
            for (int i = 0; i < milestones.Count; i++)
                if (level >= milestones[i].Level) m *= milestones[i].Multiplier;
            return m;
        }

        private static bool IsFlat(double growth) => Math.Abs(growth - 1) < 1e-12;

        private static void ValidateGrowth(double growth)
        {
            if (double.IsNaN(growth) || growth < 1) throw new ArgumentOutOfRangeException(nameof(growth), "Cost growth must be ≥ 1.");
        }
    }
}
