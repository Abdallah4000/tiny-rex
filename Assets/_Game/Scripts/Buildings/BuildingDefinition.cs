using System;
using System.Collections.Generic;
using TinyRex.Dinos;
using UnityEngine;

namespace TinyRex.Buildings
{
    /// <summary>A spot inside a building where a dino does its activity (bed, desk, stool) or works (stove, counter).</summary>
    [Serializable]
    public struct StationSpot
    {
        [Tooltip("Position relative to the plot centre (y = height above the floor, e.g. 0.45 on a bed).")]
        public Vector3 position;

        [Tooltip("Direction the dino faces (degrees around Y).")]
        public float yaw;

        [Tooltip("Staff spot (for workers) instead of a visitor spot.")]
        public bool staff;

        [Tooltip("The dino closes its eyes here (beds, sunbeds, mud bath).")]
        public bool sleepy;

        public StationSpot(float x, float y, float z, float yaw, bool staff = false, bool sleepy = false)
        {
            position = new Vector3(x, y, z);
            this.yaw = yaw;
            this.staff = staff;
            this.sleepy = sleepy;
        }
    }

    /// <summary>
    /// Design data of one building (Data/Buildings/{id}.asset). Income per cycle =
    /// baseIncome × level × (1 + staff bonus) × milestones × boost; upgrade cost = baseUpgradeCost × growth^level.
    /// </summary>
    [CreateAssetMenu(fileName = "Building", menuName = "Tiny Rex/Building")]
    public sealed class BuildingDefinition : ScriptableObject
    {
        [Tooltip("Unique id (matches the prefab name and save data; don't change after release).")]
        public string id = "nursery";

        public string displayName = "Nursery";

        [TextArea] public string description = "Eggs hatch here and babies nap.";

        [Tooltip("Plot on the 3 × 3 town grid (−1…1, −1…1). (1, 1) is the top of the screen.")]
        public Vector2Int plot;

        [Tooltip("Need this building refills for visiting dinos.")]
        public NeedType need = NeedType.Sleep;

        [Tooltip("Not built yet in this version: shows 'Coming soon' instead of a price.")]
        public bool comingSoon;

        [Header("Unlock")]
        [Tooltip("Coins to unlock (0 = unlocked from the start, unless a town level is needed).")]
        public double unlockCost;

        [Tooltip("Town level needed before it can be unlocked.")]
        [Min(1)] public int unlockTownLevel = 1;

        [Header("Economy")]
        [Tooltip("Price of level 1 → 2 (grows by Economy Config's cost growth per level).")]
        public double baseUpgradeCost = 10;

        [Tooltip("Coins per cycle at level 1.")]
        public double baseIncome = 3;

        [Tooltip("Seconds per income cycle.")]
        [Min(0.2f)] public float cycleSeconds = 3f;

        [Tooltip("Without a manager, coins pile up to this many cycles and wait for a tap.")]
        [Min(1)] public int pendingCapCycles = 20;

        [Tooltip("Extra coins when a dino finishes a visit, in cycles of income.")]
        [Min(0f)] public float visitBonusCycles = 0.3f;

        [Header("Staff & manager")]
        [Min(0)] public int staffSlots = 2;

        [Tooltip("Coins to hire the manager (collects automatically, also while you're away).")]
        public double managerCost = 500;

        [Tooltip("Building level needed to hire the manager.")]
        [Min(1)] public int managerLevel = 10;

        [Header("Inside")]
        public List<StationSpot> stations = new List<StationSpot>();

        [Header("Room items")]
        [Tooltip("Things in the room the player buys and upgrades (their stations come first in Stations).")]
        public List<RoomItem> items = new List<RoomItem>();

        [Tooltip("Version of the room layout written by Update Project (set 999 to keep your own items and stations).")]
        public int layoutVersion;

        [Header("UI")]
        [Tooltip("Picture of the building for its windows (rendered from the 3D building by Update Project).")]
        public Sprite picture;
    }
}
