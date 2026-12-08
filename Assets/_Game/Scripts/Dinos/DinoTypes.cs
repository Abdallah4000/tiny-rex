namespace TinyRex.Dinos
{
    /// <summary>What a dino needs. Each need is refilled by one kind of building.</summary>
    public enum NeedType
    {
        Sleep = 0,
        Food = 1,
        Fun = 2,
        Learning = 3,
        Health = 4,
        Hygiene = 5,
    }

    public enum LifeStage
    {
        Baby = 0,
        Kid = 1,
        Teen = 2,
        Adult = 3,
    }

    public enum Rarity
    {
        Common = 0,
        Rare = 1,
        Epic = 2,
        Legendary = 3,
    }

    public static class DinoText
    {
        public static readonly string[] NeedNames = { "Sleep", "Food", "Fun", "Learning", "Health", "Hygiene" };
        public static readonly string[] StageNames = { "Baby", "Kid", "Teen", "Adult" };
        public static readonly string[] RarityNames = { "Common", "Rare", "Epic", "Legendary" };
        public const int NeedCount = 6;
    }
}
