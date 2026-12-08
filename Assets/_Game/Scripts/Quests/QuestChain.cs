using System.Collections.Generic;
using UnityEngine;

namespace TinyRex.Quests
{
    /// <summary>Pip's guided quest chain, in order. Asset: Data/Quests/QuestChain.asset.</summary>
    [CreateAssetMenu(fileName = "QuestChain", menuName = "Tiny Rex/Quest Chain")]
    public sealed class QuestChain : ScriptableObject
    {
        [Tooltip("Data version written by Update Project. A newer builder replaces the steps once (bump to keep yours: set it high).")]
        public int version;

        [Tooltip("Name of the guide dino.")]
        public string guideName = "Pip";

        [Tooltip("Pip's very first words on a new game.")]
        [TextArea(1, 3)] public string[] welcome = new string[0];

        [Tooltip("What Pip says after the last quest.")]
        [TextArea(1, 3)] public string[] finished = new string[0];

        public List<QuestStep> steps = new List<QuestStep>();

        [Tooltip("Goals: always-on rewards for things the player does (buy items, upgrade, hatch…), claimed in the Goals screen. Saved by position: add new ones at the end.")]
        public List<QuestStep> goals = new List<QuestStep>();
    }
}
