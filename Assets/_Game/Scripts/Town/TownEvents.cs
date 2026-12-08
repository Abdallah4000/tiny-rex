using TinyRex.Economy;

namespace TinyRex.Town
{
    /// <summary>A building's level, unlock, manager or staff changed (refresh its panel / visuals).</summary>
    public readonly struct BuildingChanged
    {
        public readonly string Id;
        public BuildingChanged(string id) => Id = id;
    }

    /// <summary>A room item was bought or upgraded (Level is the new level).</summary>
    public readonly struct RoomItemChanged
    {
        public readonly string BuildingId;
        public readonly int Index, Level;
        public RoomItemChanged(string buildingId, int index, int level)
        {
            BuildingId = buildingId;
            Index = index;
            Level = level;
        }
    }

    /// <summary>A building finished a cycle or a visit. AutoCollected = paid straight into the wallet (manager).</summary>
    public readonly struct BuildingIncome
    {
        public readonly string Id;
        public readonly BigNumber Amount;
        public readonly bool AutoCollected;

        public BuildingIncome(string id, BigNumber amount, bool autoCollected)
        {
            Id = id;
            Amount = amount;
            AutoCollected = autoCollected;
        }
    }

    /// <summary>The player tapped a building and collected its pile.</summary>
    public readonly struct CoinsCollected
    {
        public readonly string Id;
        public readonly BigNumber Amount;

        public CoinsCollected(string id, BigNumber amount)
        {
            Id = id;
            Amount = amount;
        }
    }

    public readonly struct BuildingUpgraded
    {
        public readonly string Id;
        public readonly int Levels;
        public readonly bool MilestoneReached;

        public BuildingUpgraded(string id, int levels, bool milestoneReached)
        {
            Id = id;
            Levels = levels;
            MilestoneReached = milestoneReached;
        }
    }

    public readonly struct BuildingUnlocked
    {
        public readonly string Id;
        public BuildingUnlocked(string id) => Id = id;
    }

    public readonly struct DinoHatched
    {
        public readonly string DinoId;
        public DinoHatched(string dinoId) => DinoId = dinoId;
    }

    public readonly struct DinoGrewUp
    {
        public readonly string DinoId;
        public readonly int Stage;

        public DinoGrewUp(string dinoId, int stage)
        {
            DinoId = dinoId;
            Stage = stage;
        }
    }

    /// <summary>A dino got or lost a job.</summary>
    public readonly struct StaffChanged
    {
        public readonly string DinoId;
        public StaffChanged(string dinoId) => DinoId = dinoId;
    }

    public readonly struct TownLevelUp
    {
        public readonly int Level;
        public TownLevelUp(int level) => Level = level;
    }

    public readonly struct BoostChanged
    {
        public readonly double SecondsLeft;
        public BoostChanged(double secondsLeft) => SecondsLeft = secondsLeft;
    }
}
