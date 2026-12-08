using System;

namespace TinyRex.Core
{
    /// <summary>Source of "now", so tests can fake the clock.</summary>
    public interface ITimeSource
    {
        DateTime UtcNow { get; }
    }

    public sealed class SystemTimeSource : ITimeSource
    {
        public DateTime UtcNow => DateTime.UtcNow;
    }

    /// <summary>
    /// Real-world time for offline earnings and timers.
    /// Clock-cheat protection works in two parts:
    /// 1. <see cref="SecondsSince"/> never returns negative time.
    /// 2. The save keeps the latest time ever seen (see SaveService), so moving the clock back and then forward
    ///    again earns nothing twice. Moving it forward is limited by the offline cap anyway.
    /// </summary>
    public sealed class TimeService
    {
        private readonly ITimeSource source;

        public TimeService(ITimeSource source) => this.source = source ?? throw new ArgumentNullException(nameof(source));

        public DateTime UtcNow => source.UtcNow;
        public long NowTicks => source.UtcNow.Ticks;

        /// <summary>Seconds from <paramref name="pastUtcTicks"/> to now. Returns 0 if the clock moved backwards or no time is stored.</summary>
        public double SecondsSince(long pastUtcTicks, out bool clockMovedBack)
        {
            clockMovedBack = false;
            if (pastUtcTicks <= 0) return 0;
            long delta = NowTicks - pastUtcTicks;
            if (delta < 0)
            {
                clockMovedBack = true;
                return 0;
            }
            return delta / (double)TimeSpan.TicksPerSecond;
        }
    }
}
