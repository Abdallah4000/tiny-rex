using System;
using System.Collections.Generic;
using NUnit.Framework;
using TinyRex.Economy;

namespace TinyRex.Tests
{
    public class EconomyMathTests
    {
        private const double Growth = 1.15;

        [Test]
        public void UpgradeCost_FollowsGrowth()
        {
            Assert.AreEqual(10, EconomyMath.UpgradeCost(10, Growth, 0).ToDouble(), 1e-9);
            Assert.AreEqual(10 * Math.Pow(Growth, 10), EconomyMath.UpgradeCost(10, Growth, 10).ToDouble(), 1e-6);
        }

        [Test]
        public void UpgradeCost_RejectsGrowthBelowOne()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => EconomyMath.UpgradeCost(10, 0.9, 1));
        }

        [TestCase(0, 1)]
        [TestCase(3, 10)]
        [TestCase(40, 25)]
        public void BulkCost_EqualsSumOfSingleLevels(int level, int count)
        {
            BigNumber sum = BigNumber.Zero;
            for (int i = 0; i < count; i++) sum += EconomyMath.UpgradeCost(7, Growth, level + i);
            Assert.IsTrue(BigNumber.Approximately(sum, EconomyMath.BulkCost(7, Growth, level, count), 1e-9));
        }

        [Test]
        public void BulkCost_ZeroCountIsFree()
        {
            Assert.IsTrue(EconomyMath.BulkCost(7, Growth, 5, 0).IsZero);
        }

        [TestCase(0.0)]
        [TestCase(13.0)]
        [TestCase(13.3)]
        [TestCase(150.0)]
        [TestCase(1e6)]
        public void MaxAffordable_MatchesBruteForce(double budget)
        {
            const int level = 2, maxCount = 60;
            int brute = 0;
            BigNumber spent = BigNumber.Zero;
            while (brute < maxCount)
            {
                BigNumber next = spent + EconomyMath.UpgradeCost(10, Growth, level + brute);
                if (next > budget) break;
                spent = next;
                brute++;
            }
            Assert.AreEqual(brute, EconomyMath.MaxAffordable(10, Growth, level, budget, maxCount));
        }

        [Test]
        public void MaxAffordable_RespectsMaxCountAndFlatGrowth()
        {
            Assert.AreEqual(5, EconomyMath.MaxAffordable(1, Growth, 0, BigNumber.FromLog10(100), 5));
            Assert.AreEqual(4, EconomyMath.MaxAffordable(25, 1.0, 0, 100, 10));
        }

        [Test]
        public void Income_Formula()
        {
            // 2 × 10 × (1 + 0.1 × 3) × 2 × 1.5 = 78
            Assert.AreEqual(78, EconomyMath.Income(2, 10, 3, 0.1, 2, 1.5).ToDouble(), 1e-9);
            Assert.IsTrue(EconomyMath.Income(2, 0, 3, 0.1, 2, 1.5).IsZero);
        }

        [TestCase(1, 1.0)]
        [TestCase(24, 1.0)]
        [TestCase(25, 2.0)]
        [TestCase(50, 4.0)]
        [TestCase(99, 4.0)]
        [TestCase(100, 8.0)]
        public void MilestoneMultiplier_Stacks(int level, double expected)
        {
            var milestones = new List<LevelMilestone> { new LevelMilestone(25, 2), new LevelMilestone(50, 2), new LevelMilestone(100, 2) };
            Assert.AreEqual(expected, EconomyMath.MilestoneMultiplier(level, milestones), 1e-12);
        }
    }

    public class OfflineEarningsTests
    {
        [Test]
        public void WithinCap_CreditsAllTime()
        {
            OfflineResult r = OfflineEarnings.Calculate(10, 600, 7200);
            Assert.AreEqual(6000, r.Earned.ToDouble(), 1e-9);
            Assert.IsFalse(r.WasCapped);
        }

        [Test]
        public void BeyondCap_IsCapped()
        {
            OfflineResult r = OfflineEarnings.Calculate(10, 10 * 3600, 2 * 3600);
            Assert.AreEqual(72000, r.Earned.ToDouble(), 1e-9);
            Assert.AreEqual(7200, r.CreditedSeconds, 1e-9);
            Assert.IsTrue(r.WasCapped);
        }

        [Test]
        public void NegativeTimeOrNoIncome_EarnsNothing()
        {
            Assert.IsTrue(OfflineEarnings.Calculate(10, -500, 7200).Earned.IsZero);
            Assert.IsTrue(OfflineEarnings.Calculate(10, double.NaN, 7200).Earned.IsZero);
            Assert.IsTrue(OfflineEarnings.Calculate(BigNumber.Zero, 500, 7200).Earned.IsZero);
        }

        [Test]
        public void HugeIncome_DoesNotOverflow()
        {
            OfflineResult r = OfflineEarnings.Calculate(BigNumber.FromLog10(320), 3600, 7200);
            Assert.AreEqual(320 + Math.Log10(3600), r.Earned.Log10(), 1e-9);
        }
    }
}
