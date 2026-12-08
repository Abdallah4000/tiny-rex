using System;
using NUnit.Framework;
using TinyRex.Economy;
using UnityEngine;

namespace TinyRex.Tests
{
    public class BigNumberTests
    {
        [Serializable]
        private class Holder
        {
            public BigNumber value;
        }

        [Test]
        public void Constructor_Normalises()
        {
            var n = new BigNumber(12345, 0);
            Assert.AreEqual(1.2345, n.Mantissa, 1e-12);
            Assert.AreEqual(4, n.Exponent);

            var small = new BigNumber(0.05, 0);
            Assert.AreEqual(5, small.Mantissa, 1e-12);
            Assert.AreEqual(-2, small.Exponent);
        }

        [Test]
        public void Zero_IsNormalised()
        {
            Assert.IsTrue(new BigNumber(0, 50).IsZero);
            Assert.AreEqual(0, new BigNumber(0, 50).Exponent);
            Assert.AreEqual(BigNumber.Zero, new BigNumber(0, 50));
        }

        [Test]
        public void Constructor_RejectsNaNAndInfinity()
        {
            Assert.Throws<ArgumentException>(() => new BigNumber(double.NaN, 0));
            Assert.Throws<ArgumentException>(() => BigNumber.FromDouble(double.PositiveInfinity));
        }

        [Test]
        public void Add_SameAndDifferentMagnitudes()
        {
            Assert.AreEqual(1500, (BigNumber.FromDouble(1000) + 500).ToDouble(), 1e-9);
            Assert.AreEqual(1e6 + 1, (BigNumber.FromDouble(1) + 1e6).ToDouble(), 1e-6);
        }

        [Test]
        public void Add_NegligibleValueIsIgnored()
        {
            BigNumber big = BigNumber.FromLog10(50);
            Assert.AreEqual(big, big + 1);
            Assert.AreEqual(big, BigNumber.FromDouble(1) + big);
        }

        [Test]
        public void Subtract_ToZero()
        {
            BigNumber a = 123456.789;
            Assert.IsTrue((a - a).IsZero);
            Assert.AreEqual(-5, (BigNumber.FromDouble(5) - 10).ToDouble(), 1e-12);
        }

        [Test]
        public void MultiplyAndDivide_BeyondDoubleRange()
        {
            BigNumber a = BigNumber.FromLog10(400), b = BigNumber.FromLog10(300);
            Assert.AreEqual(700, (a * b).Log10(), 1e-9);
            Assert.AreEqual(100, (a / b).Log10(), 1e-9);
            Assert.AreEqual(double.PositiveInfinity, a.ToDouble());
        }

        [Test]
        public void Divide_ByZeroThrows()
        {
            Assert.Throws<DivideByZeroException>(() => { var _ = BigNumber.One / BigNumber.Zero; });
        }

        [Test]
        public void Compare_PositivesNegativesAndZero()
        {
            Assert.IsTrue(BigNumber.FromDouble(2e10) > 9e9);
            Assert.IsTrue(BigNumber.FromDouble(1.5) < 2);
            Assert.IsTrue(BigNumber.FromDouble(-2e10) < -9e9);
            Assert.IsTrue(BigNumber.FromDouble(-1) < BigNumber.Zero);
            Assert.IsTrue(BigNumber.Zero < 1e-5);
            Assert.IsTrue(BigNumber.FromDouble(3) >= 3);
            Assert.AreEqual(0, BigNumber.Zero.CompareTo(new BigNumber(0, 7)));
        }

        [Test]
        public void Pow_MatchesDouble()
        {
            Assert.IsTrue(BigNumber.Approximately(BigNumber.Pow(1.15, 100), Math.Pow(1.15, 100)));
            Assert.AreEqual(BigNumber.One, BigNumber.Pow(BigNumber.Zero, 0));
            Assert.AreEqual(-8, BigNumber.Pow(BigNumber.FromDouble(-2), 3).ToDouble(), 1e-9);
            Assert.AreEqual(2000 * Math.Log10(1.15), BigNumber.Pow(1.15, 2000).Log10(), 1e-6);
        }

        [TestCase(0, "0")]
        [TestCase(7, "7")]
        [TestCase(999, "999")]
        [TestCase(999.9, "999")]
        [TestCase(1000, "1K")]
        [TestCase(1234, "1.23K")]
        [TestCase(12345, "12.3K")]
        [TestCase(123456, "123K")]
        [TestCase(999999, "999K")]
        [TestCase(4.8e6, "4.8M")]
        [TestCase(3.1e9, "3.1B")]
        [TestCase(7.5e12, "7.5T")]
        [TestCase(1e15, "1aa")]
        [TestCase(2.5e18, "2.5ab")]
        [TestCase(-1500, "-1.5K")]
        public void Format_ShortSuffixes(double value, string expected)
        {
            Assert.AreEqual(expected, BigNumberFormat.Format(value));
        }

        [Test]
        public void Format_SmallValueDecimals()
        {
            Assert.AreEqual("4.5", BigNumberFormat.Format(4.5, 1));
            Assert.AreEqual("4", BigNumberFormat.Format(4.5));
        }

        [Test]
        public void Format_BeyondLetterSuffixesIsScientific()
        {
            BigNumber huge = BigNumber.FromLog10(5000.3);
            StringAssert.Contains("e5000", BigNumberFormat.Format(huge));
            Assert.AreEqual("zz", BigNumberFormat.Suffix(4 + 26 * 26));
            Assert.IsNull(BigNumberFormat.Suffix(5 + 26 * 26));
        }

        [Test]
        public void JsonUtility_RoundTrip()
        {
            var h = new Holder { value = BigNumber.FromLog10(512.25) };
            var back = JsonUtility.FromJson<Holder>(JsonUtility.ToJson(h));
            Assert.IsTrue(BigNumber.Approximately(h.value, back.value, 1e-12));
        }
    }
}
