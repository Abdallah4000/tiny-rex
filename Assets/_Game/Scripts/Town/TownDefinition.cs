using System;
using System.Collections.Generic;
using TinyRex.Buildings;
using TinyRex.Quests;
using UnityEngine;

namespace TinyRex.Town
{
    /// <summary>What the dinos of a town wear (built from simple shapes on top of their heads, see DinoOutfit).</summary>
    public enum OutfitStyle { None, SunHat, LeafCrown, Beanie, Cap, HardHat, Bow, TopHat, Crown, Antenna }

    /// <summary>A building renamed (and re-described) for one town; same room design underneath.</summary>
    [Serializable]
    public struct BuildingRename
    {
        public string id;
        public string name;
        [TextArea(1, 2)] public string description;
    }

    /// <summary>
    /// One of the towns the player opens one after another (Data/Towns/Town_{n}.asset). Every town uses the same
    /// room designs with its own names, colour mood, economy scale, quests and dino outfit. Progress (coins,
    /// buildings, dinos, quests) is kept per town; gems and eggs are shared.
    /// </summary>
    [CreateAssetMenu(fileName = "Town", menuName = "Tiny Rex/Town")]
    public sealed class TownDefinition : ScriptableObject
    {
        [Tooltip("Unique id (save data uses the town's index in the atlas; keep the order).")]
        public string id = "dinotown";
        public string displayName = "Dino Town";
        [TextArea(1, 2)] public string tagline = "A sleepy island waiting for its first dinos.";

        [Tooltip("Coins (of the town before) to open this town once every place there is open. 0 = automatic: 5 × the most expensive place of the town before.")]
        [Min(0)] public double openCost;

        [Header("Look")]
        [Tooltip("Main colour of the town (map card, level badge).")]
        public Color color = new Color(0.36f, 0.73f, 0.49f);
        [Tooltip("Colour mood multiplied over the town's ground, trees and buildings (white = unchanged).")]
        public Color worldTint = Color.white;
        [Tooltip("What the dinos of this town wear.")]
        public OutfitStyle outfit = OutfitStyle.None;
        public Color outfitColor = Color.white;
        public Color outfitAccent = Color.white;

        [Header("Buildings")]
        [Tooltip("How many places this town has: the first N buildings of the catalog (0 = all). Later towns have more.")]
        [Min(0)] public int placeCount;
        [Tooltip("New names for buildings in this town (by building id). Others keep their own name.")]
        public List<BuildingRename> renames = new List<BuildingRename>();
        [Tooltip("Costs (unlock, upgrades, managers, items) × this.")]
        [Min(0.01f)] public float costScale = 1f;
        [Tooltip("Income × this.")]
        [Min(0.01f)] public float incomeScale = 1f;

        [Header("Pip")]
        [Tooltip("Quest chain for this town (empty = made automatically from the buildings).")]
        public QuestChain questChain;

        public bool TryRename(string buildingId, out BuildingRename rename)
        {
            foreach (BuildingRename r in renames)
                if (r.id == buildingId) { rename = r; return true; }
            rename = default;
            return false;
        }
    }
}
