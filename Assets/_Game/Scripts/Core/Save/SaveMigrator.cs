using System;
using System.Collections.Generic;
using UnityEngine;

namespace TinyRex.Core
{
    /// <summary>
    /// Upgrades old save JSON step by step (v1 → v2 → v3 …) before it is turned into <see cref="SaveData"/>.
    /// Steps work on the raw JSON so they can handle renamed or removed fields.
    /// To add one: bump SaveData.CurrentVersion and register a step keyed by the version it upgrades FROM.
    /// </summary>
    public sealed class SaveMigrator
    {
        /// <summary>Only the "version" field of a save, read before migrating.</summary>
        [Serializable]
        public struct VersionHeader
        {
            public int version;
        }

        private readonly int currentVersion;
        private readonly IReadOnlyDictionary<int, Func<string, string>> steps;

        /// <summary>The game's migrator. No steps yet: version 1 is the first released format.</summary>
        public static SaveMigrator Default { get; } = new SaveMigrator(SaveData.CurrentVersion, new Dictionary<int, Func<string, string>>
        {
            // { 1, json => /* v1 → v2 */ json },
        });

        public SaveMigrator(int currentVersion, IReadOnlyDictionary<int, Func<string, string>> steps)
        {
            this.currentVersion = currentVersion;
            this.steps = steps ?? new Dictionary<int, Func<string, string>>();
        }

        public int CurrentVersion => currentVersion;

        /// <summary>Reads the "version" field (0 if missing).</summary>
        public static int ReadVersion(string json) => JsonUtility.FromJson<VersionHeader>(json).version;

        /// <summary>Returns JSON in the current format. Throws InvalidOperationException if a step is missing.</summary>
        /// <param name="fromVersion">The version the JSON had before migrating.</param>
        public string Migrate(string json, out int fromVersion)
        {
            if (string.IsNullOrEmpty(json)) throw new ArgumentException("Save JSON is empty.", nameof(json));
            fromVersion = ReadVersion(json);
            int v = fromVersion;
            while (v < currentVersion)
            {
                if (!steps.TryGetValue(v, out Func<string, string> step))
                    throw new InvalidOperationException($"No save migration from version {v} to {v + 1}.");
                json = step(json);
                v++;
            }
            return json;
        }
    }
}
