using System;
using UnityEngine;

namespace Plunkiva.Core.Idle
{
    /// <summary>
    /// Idle-game number: <c>mantissa × 10^exponent</c>, with the mantissa in [1, 10) (or 0, or negative in (-10, -1]).
    /// Covers values far beyond double's 1e308 limit with ~15 significant digits, which is plenty for an idle economy.
    /// Immutable value type, no allocations, serializable with JsonUtility (use it directly in save data).
    /// Display with <see cref="BigNumberFormat"/>: 999 · 1.23K · 4.8M · 7.5T · 1aa … zz.
    /// </summary>
    [Serializable]
    public struct BigNumber : IComparable<BigNumber>, IEquatable<BigNumber>
    {
        private const int PrecisionDigits = 17; // beyond this exponent gap the smaller value can't change the bigger one
        private const double Epsilon = 1e-300;  // smaller mantissas are floating-point noise → zero

        [SerializeField] private double mantissa;
        [SerializeField] private long exponent;

        public static readonly BigNumber Zero = default;
        public static readonly BigNumber One = new BigNumber(1, 0);

        public double Mantissa => mantissa;
        public long Exponent => exponent;
        public bool IsZero => mantissa == 0;
        public int Sign => Math.Sign(mantissa);

        public BigNumber(double mantissa, long exponent)
        {
            if (double.IsNaN(mantissa) || double.IsInfinity(mantissa))
                throw new ArgumentException("BigNumber mantissa must be a finite number.", nameof(mantissa));
            if (Math.Abs(mantissa) < Epsilon)
            {
                this.mantissa = 0;
                this.exponent = 0;
                return;
            }
            int shift = (int)Math.Floor(Math.Log10(Math.Abs(mantissa)));
            mantissa /= Math.Pow(10, shift);
            exponent += shift;
            double abs = Math.Abs(mantissa); // repair rounding at the edges of [1, 10)
            if (abs >= 10) { mantissa /= 10; exponent++; }
            else if (abs < 1) { mantissa *= 10; exponent--; }
            this.mantissa = mantissa;
            this.exponent = exponent;
        }

        public static BigNumber FromDouble(double value) => new BigNumber(value, 0);

        /// <summary>Builds 10^log10 (always positive). Useful for huge powers that would overflow a double.</summary>
        public static BigNumber FromLog10(double log10)
        {
            if (double.IsNaN(log10) || double.IsInfinity(log10)) throw new ArgumentException("log10 must be finite.", nameof(log10));
            double e = Math.Floor(log10);
            return new BigNumber(Math.Pow(10, log10 - e), (long)e);
        }

        /// <summary>The value as a double. ±Infinity above ~1e308, 0 below ~1e-308.</summary>
        public double ToDouble()
        {
            if (mantissa == 0) return 0;
            if (exponent > 308) return mantissa > 0 ? double.PositiveInfinity : double.NegativeInfinity;
            if (exponent < -308) return 0;
            return mantissa * Math.Pow(10, exponent);
        }

        /// <summary>log10 of the value (must be positive).</summary>
        public double Log10()
        {
            if (mantissa <= 0) throw new InvalidOperationException("Log10 needs a positive BigNumber.");
            return Math.Log10(mantissa) + exponent;
        }

        public BigNumber Abs() => mantissa < 0 ? -this : this;

        public static BigNumber Pow(BigNumber value, double power)
        {
            if (value.IsZero) return power == 0 ? One : Zero;
            bool negative = value.mantissa < 0;
            if (negative && Math.Abs(power % 1) > 0) throw new ArgumentException("A negative BigNumber can only be raised to an integer power.");
            BigNumber result = FromLog10(value.Abs().Log10() * power);
            return negative && Math.Abs(power % 2) == 1 ? -result : result;
        }

        public static BigNumber Pow(double baseValue, double power) => Pow(FromDouble(baseValue), power);
        public static BigNumber Max(BigNumber a, BigNumber b) => a >= b ? a : b;
        public static BigNumber Min(BigNumber a, BigNumber b) => a <= b ? a : b;

        /// <summary>True when a and b differ by at most relativeTolerance of the larger magnitude.</summary>
        public static bool Approximately(BigNumber a, BigNumber b, double relativeTolerance = 1e-9)
        {
            if (a.IsZero && b.IsZero) return true;
            return (a - b).Abs() <= Max(a.Abs(), b.Abs()) * relativeTolerance;
        }

        public static BigNumber operator +(BigNumber a, BigNumber b)
        {
            if (a.IsZero) return b;
            if (b.IsZero) return a;
            long diff = a.exponent - b.exponent;
            if (diff > PrecisionDigits) return a;
            if (diff < -PrecisionDigits) return b;
            return diff >= 0
                ? new BigNumber(a.mantissa + b.mantissa / Math.Pow(10, diff), a.exponent)
                : new BigNumber(b.mantissa + a.mantissa / Math.Pow(10, -diff), b.exponent);
        }

        public static BigNumber operator -(BigNumber a)
        {
            a.mantissa = -a.mantissa;
            return a;
        }

        public static BigNumber operator -(BigNumber a, BigNumber b) => a + -b;

        public static BigNumber operator *(BigNumber a, BigNumber b) =>
            a.IsZero || b.IsZero ? Zero : new BigNumber(a.mantissa * b.mantissa, a.exponent + b.exponent);

        public static BigNumber operator /(BigNumber a, BigNumber b)
        {
            if (b.IsZero) throw new DivideByZeroException("BigNumber division by zero.");
            return a.IsZero ? Zero : new BigNumber(a.mantissa / b.mantissa, a.exponent - b.exponent);
        }

        public static implicit operator BigNumber(double value) => FromDouble(value);
        public static implicit operator BigNumber(long value) => FromDouble(value);
        public static implicit operator BigNumber(int value) => FromDouble(value);

        public int CompareTo(BigNumber other)
        {
            int s1 = Sign, s2 = other.Sign;
            if (s1 != s2) return s1.CompareTo(s2);
            if (s1 == 0) return 0;
            if (exponent != other.exponent) return s1 > 0 ? exponent.CompareTo(other.exponent) : other.exponent.CompareTo(exponent);
            return mantissa.CompareTo(other.mantissa);
        }

        public static bool operator <(BigNumber a, BigNumber b) => a.CompareTo(b) < 0;
        public static bool operator >(BigNumber a, BigNumber b) => a.CompareTo(b) > 0;
        public static bool operator <=(BigNumber a, BigNumber b) => a.CompareTo(b) <= 0;
        public static bool operator >=(BigNumber a, BigNumber b) => a.CompareTo(b) >= 0;
        public static bool operator ==(BigNumber a, BigNumber b) => a.Equals(b);
        public static bool operator !=(BigNumber a, BigNumber b) => !a.Equals(b);

        public bool Equals(BigNumber other) => mantissa.Equals(other.mantissa) && exponent == other.exponent;
        public override bool Equals(object obj) => obj is BigNumber other && Equals(other);
        public override int GetHashCode() => mantissa.GetHashCode() * 397 ^ exponent.GetHashCode();
        public override string ToString() => BigNumberFormat.Format(this);
    }
}
