using System;
using UnityEngine;

namespace TinyRex.Core
{
    /// <summary>
    /// Loads, migrates and saves <see cref="SaveData"/>. Corrupt or unreadable saves are backed up and replaced by a
    /// fresh game instead of crashing. Autosave timing is driven by GameRoot.
    /// </summary>
    public sealed class SaveService
    {
        private readonly ISaveStorage storage;
        private readonly SaveMigrator migrator;
        private readonly TimeService time;
        private readonly EventBus bus;

        public SaveService(ISaveStorage storage, SaveMigrator migrator, TimeService time, EventBus bus)
        {
            this.storage = storage ?? throw new ArgumentNullException(nameof(storage));
            this.migrator = migrator ?? throw new ArgumentNullException(nameof(migrator));
            this.time = time ?? throw new ArgumentNullException(nameof(time));
            this.bus = bus;
        }

        public SaveData Data { get; private set; }

        /// <summary>Loads the save or starts a new game. Returns true if an existing save was loaded.</summary>
        public bool LoadOrCreate()
        {
            if (!storage.TryRead(out string raw))
            {
                Data = CreateNew();
                return false;
            }
            try
            {
                string json = migrator.Migrate(raw, out int fromVersion);
                if (fromVersion > migrator.CurrentVersion)
                    Debug.LogWarning($"Save is from a newer game version ({fromVersion} > {migrator.CurrentVersion}); unknown fields are ignored.");
                SaveData loaded = JsonUtility.FromJson<SaveData>(json);
                Data = loaded ?? throw new FormatException("Save JSON produced no data.");
                Data.version = migrator.CurrentVersion;
                Data.buildings ??= new System.Collections.Generic.List<BuildingSave>();
                Data.settings ??= new SettingsSave();
                return true;
            }
            catch (Exception e) when (e is ArgumentException || e is FormatException || e is InvalidOperationException)
            {
                Debug.LogWarning($"Save could not be loaded ({e.Message}). It was backed up and a new game was started.");
                storage.WriteBackup(raw, "corrupt");
                Data = CreateNew();
                return false;
            }
        }

        /// <summary>Writes the save. Never throws: a failed save is logged and retried at the next autosave.</summary>
        public bool Save()
        {
            if (Data == null) return false;
            Data.lastSeenUtcTicks = Math.Max(Data.lastSeenUtcTicks, time.NowTicks);
            try
            {
                storage.Write(JsonUtility.ToJson(Data));
                bus?.Publish(new GameSaved(Data.lastSeenUtcTicks));
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"Saving failed: {e.Message}");
                return false;
            }
        }

        /// <summary>Deletes the save and starts over (Settings → Reset progress).</summary>
        public void ResetAll()
        {
            storage.Delete();
            Data = CreateNew();
            Save();
        }

        private SaveData CreateNew()
        {
            long now = time.NowTicks;
            return new SaveData { createdUtcTicks = now, lastSeenUtcTicks = now };
        }
    }
}
