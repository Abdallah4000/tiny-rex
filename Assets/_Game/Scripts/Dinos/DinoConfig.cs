using System.Collections.Generic;
using UnityEngine;

namespace TinyRex.Dinos
{
    /// <summary>Dino life tuning: growing up, needs, walking, eggs. Asset: Data/Dinos/DinoConfig.asset.</summary>
    [CreateAssetMenu(fileName = "DinoConfig", menuName = "Tiny Rex/Dino Config")]
    public sealed class DinoConfig : ScriptableObject
    {
        [Tooltip("All species that can hatch.")]
        public List<DinoSpecies> species = new List<DinoSpecies>();

        [Header("Growing up")]
        [Tooltip("Seconds of well-cared-for time to finish Baby, Kid and Teen.")]
        public float[] stageSeconds = { 90f, 150f, 210f };

        [Tooltip("Dinos only grow while their average need level (needs with an open building) is at least this.")]
        [Range(0f, 100f)] public float growNeedThreshold = 35f;

        [Tooltip("Model scale per stage: Baby, Kid, Teen, Adult.")]
        public float[] stageScale = { 0.55f, 0.7f, 0.85f, 1f };

        [Header("Needs")]
        [Tooltip("Need points lost per second (100 = full).")]
        [Min(0f)] public float needDecayPerSecond = 0.55f;

        [Tooltip("A dino goes to a building when its need drops below this.")]
        [Range(0f, 100f)] public float urgentNeed = 60f;

        [Tooltip("Seconds a visit takes (sleeping, eating, playing…).")]
        [Min(0.5f)] public float visitSeconds = 7f;

        [Tooltip("Need level after a visit.")]
        [Range(0f, 100f)] public float needAfterVisit = 100f;

        [Header("Moving")]
        [Tooltip("Walking speed in units per second (babies walk a bit slower).")]
        [Min(0.1f)] public float walkSpeed = 2.4f;

        [Tooltip("Most dinos walking around at once (more stay inside the Nursery as a count).")]
        [Min(1)] public int maxAgents = 40;

        [Header("Eggs")]
        [Tooltip("Eggs the player starts with.")]
        [Min(0)] public int startEggs = 1;

        [Tooltip("Coin price of the first bought egg.")]
        public double eggBasePrice = 150;

        [Tooltip("Each bought egg costs this much more than the previous one.")]
        [Min(1f)] public float eggPriceGrowth = 1.6f;

        [Tooltip("Gem price of one egg in the shop.")]
        [Min(0)] public int eggGemPrice = 20;

        [Tooltip("Seconds between free eggs from a rewarded ad.")]
        [Min(0f)] public float freeEggCooldownSeconds = 240f;

        [Tooltip("Hours between the free gift eggs (no video; claimed on the hatch screen, which shows the countdown).")]
        [Min(0.01f)] public float giftEggHours = 48f;

        [Tooltip("Most dinos the town can hold.")]
        [Min(1)] public int maxDinos = 40;
    }
}
