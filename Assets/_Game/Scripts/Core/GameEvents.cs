namespace TinyRex.Core
{
    /// <summary>Published once by GameRoot after the save is loaded (or a new game is created).</summary>
    public readonly struct GameLoaded
    {
        public readonly bool IsNewGame;
        public readonly double OfflineSeconds;

        public GameLoaded(bool isNewGame, double offlineSeconds)
        {
            IsNewGame = isNewGame;
            OfflineSeconds = offlineSeconds;
        }
    }

    /// <summary>Published after every successful save.</summary>
    public readonly struct GameSaved
    {
        public readonly long UtcTicks;

        public GameSaved(long utcTicks) => UtcTicks = utcTicks;
    }
}
