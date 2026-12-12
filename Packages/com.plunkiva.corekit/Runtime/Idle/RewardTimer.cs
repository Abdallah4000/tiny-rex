using System;

namespace Plunkiva.Core.Idle
{
    /// <summary>
    /// A free reward that comes back every N hours (daily chest, gift egg, free spin…). Plain C#, no Unity calls:
    /// the game keeps one <c>long</c> (UTC ticks of the last claim) in its save data and passes "now", so it's easy to
    /// test and immune to frame time. The first reward comes <see cref="Hours"/> after <c>firstStartTicks</c>
    /// (the save's creation time), or right away when that is 0.
    /// <code>
    /// var gift = new RewardTimer(48);
    /// double left = gift.SecondsLeft(save.lastGiftTicks, save.createdTicks, DateTime.UtcNow.Ticks);
    /// if (gift.TryClaim(ref save.lastGiftTicks, save.createdTicks, DateTime.UtcNow.Ticks)) GiveEgg();
    /// label.text = RewardTimer.Clock(left);   // "47:59:12"
    /// </code>
    /// </summary>
    public sealed class RewardTimer
    {
        /// <summary>Hours between two rewards.</summary>
        public double Hours { get; set; }

        public RewardTimer(double hours) => Hours = hours;

        /// <summary>Seconds until the next reward (0 = ready now).</summary>
        public double SecondsLeft(long lastClaimTicks, long firstStartTicks, long nowTicks)
        {
            long from = lastClaimTicks > 0 ? lastClaimTicks : firstStartTicks;
            if (from <= 0) return 0;
            double since = (nowTicks - from) / (double)TimeSpan.TicksPerSecond;
            return Math.Max(0.0, Hours * 3600.0 - since);
        }

        public bool IsReady(long lastClaimTicks, long firstStartTicks, long nowTicks) => SecondsLeft(lastClaimTicks, firstStartTicks, nowTicks) <= 0;

        /// <summary>Claims the reward if it's ready: stores "now" as the last claim and returns true.</summary>
        public bool TryClaim(ref long lastClaimTicks, long firstStartTicks, long nowTicks)
        {
            if (!IsReady(lastClaimTicks, firstStartTicks, nowTicks)) return false;
            lastClaimTicks = nowTicks;
            return true;
        }

        /// <summary>A countdown clock: "47:59:12" (hours keep counting past 24), "0:42" under a minute… "5:07" under an hour.</summary>
        public static string Clock(double seconds)
        {
            int s = (int)Math.Ceiling(Math.Max(0.0, seconds));
            if (s >= 3600) return $"{s / 3600}:{s / 60 % 60:00}:{s % 60:00}";
            return $"{s / 60}:{s % 60:00}";
        }
    }
}
