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
        public SettingsSave settings = new SettingsSave();
    }

    /// <summary>Saved state of one building (filled in by phase 4).</summary>
    [Serializable]
    public sealed class BuildingSave
    {
        public string id;
        public int level;
        public bool unlocked;
        public bool hasManager;
        public List<string> staffDinoIds = new List<string>();
    }

    [Serializable]
    public sealed class SettingsSave
    {
        public bool music = true;
        public bool sound = true;
        public bool haptics = true;
    }
}
