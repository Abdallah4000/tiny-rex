using System;
using System.Collections.Generic;
using UnityEngine;

namespace TinyRex.Economy
{
    /// <summary>A level at which a building's income is multiplied (e.g. ×2 at level 25).</summary>
    [Serializable]
    public struct LevelMilestone
    {
        [Tooltip("Building level that unlocks this multiplier.")]
        [Min(1)] [SerializeField] private int level;

        [Tooltip("Income multiplier applied from this level on (stacks with earlier milestones).")]
        [Min(1f)] [SerializeField] private float multiplier;

        public LevelMilestone(int level, float multiplier)
        {
            this.level = level;
            this.multiplier = multiplier;
        }

        public int Level => level;
        public double Multiplier => multiplier;
    }

    /// <summary>
    /// Global economy tuning. One asset: Assets/_Game/Data/Economy/EconomyConfig.asset (made by "Tiny Rex → Build Boot Scene").
    /// Per-building numbers (base cost, base income) live on each BuildingDefinition (phase 4).
    /// </summary>
    [CreateAssetMenu(fileName = "EconomyConfig", menuName = "Tiny Rex/Economy Config")]
    public sealed class EconomyConfig : ScriptableObject
    {
        [Header("Upgrades")]
        [Tooltip("Each level costs this much more than the previous one: cost = baseCost × growth^level.")]
        [Min(1.0001f)] [SerializeField] private float costGrowth = 1.15f;

        [Tooltip("Highest level a building can reach.")]
        [Min(1)] [SerializeField] private int maxBuildingLevel = 100;

        [Tooltip("Building levels that multiply its income. They stack (×2 at 25 and ×2 at 50 = ×4 from level 50).")]
        [SerializeField] private List<LevelMilestone> milestones = new List<LevelMilestone>
        {
            new LevelMilestone(25, 2), new LevelMilestone(50, 2), new LevelMilestone(100, 2),
        };

        [Header("Staff")]
        [Tooltip("Income bonus per grown-up dino working in a building: income × (1 + bonus × staff).")]
        [Min(0f)] [SerializeField] private float staffBonusPerWorker = 0.1f;

        [Header("Offline earnings")]
        [Tooltip("Hours of offline income a new player can collect.")]
        [Min(0f)] [SerializeField] private float offlineBaseCapHours = 2f;

        [Tooltip("Highest offline cap reachable through upgrades, in hours.")]
        [Min(0f)] [SerializeField] private float offlineMaxCapHours = 8f;

        [Tooltip("Multiplier for 'Collect ×2' on the welcome-back popup (rewarded ad).")]
        [Min(1f)] [SerializeField] private float offlineAdMultiplier = 2f;

        [Tooltip("Show the welcome-back popup only after at least this many seconds away.")]
        [Min(0f)] [SerializeField] private float offlinePopupMinSeconds = 60f;

        [Header("Boost")]
        [Tooltip("Income multiplier while the x2 boost (rewarded ad) is active.")]
        [Min(1f)] [SerializeField] private float boostMultiplier = 2f;

        [Tooltip("How long one boost lasts, in seconds.")]
        [Min(1f)] [SerializeField] private float boostDurationSeconds = 240f;

        [Tooltip("Boosts stack up to this many seconds.")]
        [Min(1f)] [SerializeField] private float boostMaxSeconds = 3600f;

        [Header("Town")]
        [Tooltip("Total building levels per town level (town level = 1 + all levels ÷ this).")]
        [Min(1)] [SerializeField] private int levelsPerTownLevel = 10;

        public float BoostMaxSeconds => boostMaxSeconds;
        public int LevelsPerTownLevel => levelsPerTownLevel;

        // float → double via decimal text, so 1.15f becomes exactly 1.15 (not 1.14999997…).
        public double CostGrowth => Precise(costGrowth);
        public int MaxBuildingLevel => maxBuildingLevel;
        public IReadOnlyList<LevelMilestone> Milestones => milestones;
        public double StaffBonusPerWorker => Precise(staffBonusPerWorker);
        public double OfflineBaseCapSeconds => offlineBaseCapHours * 3600.0;
        public double OfflineMaxCapSeconds => offlineMaxCapHours * 3600.0;
        public float OfflineAdMultiplier => offlineAdMultiplier;
        public float OfflinePopupMinSeconds => offlinePopupMinSeconds;
        public float BoostMultiplier => boostMultiplier;
        public float BoostDurationSeconds => boostDurationSeconds;

        public double MilestoneMultiplier(int level) => EconomyMath.MilestoneMultiplier(level, milestones);

        private static double Precise(float v) => double.Parse(v.ToString("R", System.Globalization.CultureInfo.InvariantCulture), System.Globalization.CultureInfo.InvariantCulture);
    }
}
