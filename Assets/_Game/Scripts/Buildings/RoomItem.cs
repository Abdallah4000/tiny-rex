using System;
using UnityEngine;

namespace TinyRex.Buildings
{
    /// <summary>
    /// One thing in a room the player can buy and upgrade (a bed, a table, the wallpaper…).
    /// Level 0 = empty slot (dashed square with a +), 1 = basic, 2 = cosy, 3 = deluxe; each level has its own look.
    /// Every level adds income; an item with a station gives dinos one more spot to use (e.g. a bed to sleep in).
    /// </summary>
    [Serializable]
    public sealed class RoomItem
    {
        [Tooltip("Unique within the building (saved by position in the list: add new items at the end).")]
        public string id = "item";

        public string displayName = "Item";

        [Tooltip("Art kind used by Update Project to build its 3 looks (Bed, Incubator, Table, Walls, Floor, …).")]
        public string art = "Plant";

        [Tooltip("Position on the room floor (local, plot centre = 0) and Y rotation.")]
        public Vector3 position;
        public float yaw;

        [Tooltip("Owned from the start (level 1) when the building opens.")]
        public bool startsOwned;

        [Tooltip("Coins to buy it (level 0 → 1).")]
        public double buyCost = 100;

        [Tooltip("Coins for level 2 and level 3.")]
        public double upgradeCost = 250;
        public double deluxeCost = 800;

        [Tooltip("Extra income per level (0.08 = +8% of the building's income per level).")]
        [Range(0f, 1f)] public float incomePerLevel = 0.08f;

        [Tooltip("Index of the dino station this item opens (−1 = none). Stations of items not bought yet are closed.")]
        public int station = -1;

        [Tooltip("What this item is good for, shown in the room window.")]
        public string perk = "";

        [Tooltip("Pictures of the three looks (rendered by Update Project).")]
        public Sprite[] pictures = new Sprite[3];

        public const int MaxLevel = 3;

        public double CostFor(int currentLevel) => currentLevel <= 0 ? buyCost : currentLevel == 1 ? upgradeCost : deluxeCost;

        public Sprite Picture(int level) =>
            pictures == null || pictures.Length == 0 ? null : pictures[Mathf.Clamp(level - 1, 0, pictures.Length - 1)];

        public static string LevelName(int level) => level <= 0 ? "Not bought" : level == 1 ? "Basic" : level == 2 ? "Cosy" : "Deluxe";
    }
}
