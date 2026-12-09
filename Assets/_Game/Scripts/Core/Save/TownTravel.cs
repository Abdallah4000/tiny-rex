using System.Collections.Generic;
using TinyRex.Economy;

namespace TinyRex.Core
{
    /// <summary>
    /// Moves the player between towns inside one save: the current town's progress is packed into a snapshot, the
    /// target town's snapshot (or a fresh start) is unpacked into the active fields. Plain C#, tested.
    /// </summary>
    public static class TownTravel
    {
        /// <summary>True if the town can be visited (it is open).</summary>
        public static bool CanVisit(SaveData d, int town) => town >= 0 && town < d.townsOpen;

        /// <summary>Opens the next town after the given one (no-op if it is already open). Returns true if it opened now.</summary>
        public static bool OpenNext(SaveData d, int after, int townCount)
        {
            int want = after + 2; // towns 0..after+1 open
            if (want > townCount || d.townsOpen >= want) return false;
            d.townsOpen = want;
            return true;
        }

        /// <summary>Switches the active town. Returns false if the town is not open or already active.</summary>
        public static bool Travel(SaveData d, int target)
        {
            if (!CanVisit(d, target) || target == d.currentTown) return false;
            Store(d);
            TownSnapshot s = d.towns.Find(t => t.town == target);
            if (s != null)
            {
                Load(d, s);
                d.towns.Remove(s);
            }
            else Fresh(d);
            d.currentTown = target;
            return true;
        }

        /// <summary>Packs the active town into its snapshot (replacing an older one).</summary>
        public static void Store(SaveData d)
        {
            d.towns.RemoveAll(t => t.town == d.currentTown);
            d.towns.Add(new TownSnapshot
            {
                town = d.currentTown, coins = d.coins, lifetimeCoins = d.lifetimeCoins,
                buildings = d.buildings, dinos = d.dinos, nextDinoId = d.nextDinoId, eggsBought = d.eggsBought,
                questIndex = d.questIndex, questIntroSeen = d.questIntroSeen, welcomeSeen = d.welcomeSeen,
                goalsClaimed = d.goalsClaimed, collects = d.collects, starterGiftGiven = d.starterGiftGiven,
            });
        }

        private static void Load(SaveData d, TownSnapshot s)
        {
            d.coins = s.coins;
            d.lifetimeCoins = s.lifetimeCoins;
            d.buildings = s.buildings ?? new List<BuildingSave>();
            d.dinos = s.dinos ?? new List<DinoSave>();
            d.nextDinoId = s.nextDinoId;
            d.eggsBought = s.eggsBought;
            d.questIndex = s.questIndex;
            d.questIntroSeen = s.questIntroSeen;
            d.welcomeSeen = s.welcomeSeen;
            d.goalsClaimed = s.goalsClaimed ?? new List<int>();
            d.collects = s.collects;
            d.starterGiftGiven = s.starterGiftGiven;
        }

        /// <summary>A brand-new town: no coins, no buildings or dinos yet, Pip starts from the beginning.</summary>
        private static void Fresh(SaveData d)
        {
            d.coins = BigNumber.Zero;
            d.lifetimeCoins = BigNumber.Zero;
            d.buildings = new List<BuildingSave>();
            d.dinos = new List<DinoSave>();
            d.nextDinoId = 1;
            d.eggsBought = 0;
            d.questIndex = 0;
            d.questIntroSeen = -1;
            d.welcomeSeen = false;
            d.goalsClaimed = new List<int>();
            d.collects = 0;
            d.starterGiftGiven = false;
        }
    }
}
