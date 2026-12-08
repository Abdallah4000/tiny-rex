using System;

namespace TinyRex.Economy
{
    /// <summary>Result of an offline-earnings calculation, shown on the welcome-back popup.</summary>
    public readonly struct OfflineResult
    {
        public readonly double AwaySeconds;
        public readonly double CreditedSeconds;
        public readonly BigNumber Earned;

        public OfflineResult(double awaySeconds, double creditedSeconds, BigNumber earned)
        {
            AwaySeconds = awaySeconds;
            CreditedSeconds = creditedSeconds;
            Earned = earned;
        }

        /// <summary>True when the player was away longer than the cap.</summary>
        public bool WasCapped => AwaySeconds > CreditedSeconds;
    }

    /// <summary>Pure offline-income maths. Time measurement and clock-cheat protection live in TimeService.</summary>
    public static class OfflineEarnings
    {
        /// <param name="incomePerSecond">Automated income per second (only buildings that run without the player).</param>
        /// <param name="awaySeconds">Seconds since the last save; negative or NaN counts as 0.</param>
        /// <param name="capSeconds">Most seconds that can be credited (e.g. 2 h = 7200).</param>
        public static OfflineResult Calculate(BigNumber incomePerSecond, double awaySeconds, double capSeconds)
        {
            double away = double.IsNaN(awaySeconds) || awaySeconds < 0 ? 0 : awaySeconds;
            double cap = double.IsNaN(capSeconds) || capSeconds < 0 ? 0 : capSeconds;
            double credited = Math.Min(away, cap);
            BigNumber earned = incomePerSecond.Sign <= 0 || credited <= 0 ? BigNumber.Zero : incomePerSecond * credited;
            return new OfflineResult(away, credited, earned);
        }
    }
}
