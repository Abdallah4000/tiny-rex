using System;
using UnityEngine;

namespace TinyRex.Quests
{
    /// <summary>What a quest asks the player to reach.</summary>
    public enum QuestGoal
    {
        HatchDinos = 0,     // hatched at least Target dinos in total
        CollectTimes = 1,   // tapped buildings to collect Target times
        BuildingLevel = 2,  // Building reaches level Target
        UnlockBuilding = 3, // Building is open
        HireManager = 4,    // Building has a manager
        AdultDinos = 5,     // Target dinos are adults
        WorkerDinos = 6,    // Target dinos have a job
        TownLevel = 7,      // town level ≥ Target
        OwnDinos = 8,       // Target dinos live in town
        RoomItems = 9,      // Building has Target room items bought
        TotalItems = 10,    // Target room items bought in the whole town
        Managers = 11,      // Target buildings have a manager
        TotalLevels = 12,   // all building levels added up reach Target
        OpenPage = 13,      // the player opened a page and closed it again (buildingId = page key: dinos, jobs, goals, map, rooms, shop, help)
    }

    /// <summary>One step of Pip's quest chain: what Pip says, what to do, where, and the reward.</summary>
    [Serializable]
    public sealed class QuestStep
    {
        [Tooltip("Short goal shown on the quest tracker, e.g. \"Open the Trike Café\".")]
        public string title = "New quest";

        [Tooltip("What Pip says before the quest (one bubble per line).")]
        [TextArea(1, 3)] public string[] intro = new string[0];

        [Tooltip("What Pip says when the goal is reached.")]
        [TextArea(1, 3)] public string done = "Well done!";

        public QuestGoal goal;

        [Tooltip("Building the quest is about (Pip walks there and the camera flies there). Empty = none.")]
        public string buildingId = "";

        [Tooltip("Amount to reach (dinos, level, times…). Ignored for Unlock / Manager.")]
        [Min(1)] public int target = 1;

        [Header("Tutorial")]
        [Tooltip("Guided step: when the goal is reached the window closes, the reward pops up by itself and the next quest starts.")]
        public bool guided;

        [Tooltip("Pip pays for this step: upgrades of the building up to the target level, the unlock, or the manager are free.")]
        public bool free;

        [Tooltip("Extra help shown when the player taps the quest card (empty = automatic help from the goal).")]
        [TextArea(1, 3)] public string[] help = new string[0];

        [Header("Reward")]
        public double rewardCoins;
        [Min(0)] public int rewardGems;
        [Min(0)] public int rewardEggs;
    }
}
