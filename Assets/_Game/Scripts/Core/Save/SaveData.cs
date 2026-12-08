using System;
using System.Collections.Generic;
using TinyRex.Economy;

namespace TinyRex.Core
{
    /// <summary>
    /// Everything that is saved, as one JsonUtility-serializable object.
    /// Rules for later updates:
    ///  - adding a field: give it a default value; old saves just get the default, no migration needed;
    ///  - renaming / removing / changing the meaning of a field: bump <see cref="CurrentVersion"/> and add a step in
    ///    <see cref="SaveMigrator.Default"/>.
    /// </summary>
    [Serializable]
    public sealed class SaveData
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;

        /// <summary>UTC ticks of the first launch.</summary>
        public long createdUtcTicks;

        /// <summary>Latest UTC time ever seen when saving (never goes backwards; offline time is measured from it).</summary>
        public long lastSeenUtcTicks;

        public BigNumber coins;
        public BigNumber gems;
        public BigNumber eggs;
        public BigNumber lifetimeCoins;

        public List<BuildingSave> buildings = new List<BuildingSave>();
        public List<DinoSave> dinos = new List<DinoSave>();
        public int nextDinoId = 1;
        public int eggsBought;
        public long boostEndUtcTicks;
        public long lastFreeEggUtcTicks;
        public int tutorialStep;
        /// <summary>Index of Pip's current quest.</summary>
        public int questIndex;
        /// <summary>Highest quest index whose intro dialogue was shown (−1 = none yet).</summary>
        public int questIntroSeen = -1;
        /// <summary>Pip's welcome was shown.</summary>
        public bool welcomeSeen;
        /// <summary>Goals (QuestChain.goals, by index) whose reward was claimed.</summary>
        public List<int> goalsClaimed = new List<int>();
        /// <summary>Times the player collected coins from a building (for quests).</summary>
        public int collects;
        public bool starterGiftGiven;
        public SettingsSave settings = new SettingsSave();
    }

    /// <summary>Saved state of one building.</summary>
    [Serializable]
    public sealed class BuildingSave
    {
        public string id;
        public int level;
        public bool unlocked;
        public bool hasManager;
        public List<string> staffDinoIds = new List<string>();
        /// <summary>Coins waiting to be collected (tap the building).</summary>
        public BigNumber pending;
        /// <summary>Progress of the current income cycle, 0–1.</summary>
        public float cycle;
        /// <summary>Level of each room item (0 = not bought, 1–3 = its look), in the building's item order.</summary>
        public List<int> items = new List<int>();
    }

    /// <summary>Saved state of one dino.</summary>
    [Serializable]
    public sealed class DinoSave
    {
        public string id;
        public string species;
        public int variant;
        public int stage;
        /// <summary>Progress through the current life stage, 0–1.</summary>
        public float growth;
        /// <summary>Need levels 0–100, indexed by NeedType.</summary>
        public float[] needs = new float[6];
        /// <summary>Building id where this adult works ("" = no job).</summary>
        public string job = string.Empty;
    }

    [Serializable]
    public sealed class SettingsSave
    {
        public bool music = true;
        public bool sound = true;
        public bool haptics = true;
    }
}
