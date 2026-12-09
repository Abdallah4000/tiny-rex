using System.Collections.Generic;
using TinyRex.Buildings;
using TinyRex.Quests;
using UnityEngine;

namespace TinyRex.Town
{
    /// <summary>
    /// Pip's quests for a town that has no hand-written chain: hatch an egg, then open every place in order and
    /// bring it to level 10 (managers for the first two). Goals (the long-term list) are shared with the first town.
    /// </summary>
    public static class TownQuests
    {
        public static QuestChain Build(BuildingCatalog catalog, TownDefinition town, QuestChain shared)
        {
            var chain = ScriptableObject.CreateInstance<QuestChain>();
            chain.name = "Quests (" + (town != null ? town.id : "town") + ")";
            string townName = town != null ? town.displayName : "the new town";
            chain.guideName = shared != null ? shared.guideName : "Pip";
            chain.goals = shared != null ? shared.goals : new List<QuestStep>();
            chain.welcome = new[]
            {
                $"Welcome to {townName}! {(town != null ? town.tagline : "")}",
                "Everything starts again here: new places, new coins and new friends. Let's build it up together!",
            };
            chain.finished = new[]
            {
                $"{townName} is complete! You're the best town builder I know.",
                "Open every place to clear the wild land, then check the Map for the next town!",
            };

            var steps = new List<QuestStep>
            {
                Step($"Hatch a dino in {townName}", QuestGoal.HatchDinos, "", 1,
                    new[] { "Every town needs dinos. Let's hatch the first one here!", "Tap the egg button below." },
                    "Hello, little one! Look at that outfit!", eggs: 1),
            };
            // a short welcome tour only (the player already knows how to play): Pip pays for it
            var order = new List<BuildingDefinition>(catalog.buildings);
            order.RemoveAll(b => b == null);
            order.Sort((x, y) => x.unlockCost.CompareTo(y.unlockCost)); // cheapest first, the order they can be opened
            BuildingDefinition home = order.Find(b => b.unlockCost <= 0 && b.unlockTownLevel <= 1);
            BuildingDefinition next = order.Find(b => b != home && !b.comingSoon && b.unlockCost > 0);
            if (home != null)
                steps.Add(Step($"Upgrade the {home.displayName} to level 5", QuestGoal.BuildingLevel, home.id, 5,
                    new[] { $"The {home.displayName} is where it all starts here.", "These first upgrades are on me!" },
                    "It's growing already!", coins: 200));
            if (next != null)
                steps.Add(Step($"Open the {next.displayName}", QuestGoal.UnlockBuilding, next.id, 1,
                    new[] { $"Let's open the {next.displayName} too. My treat!", "Tap its plot in the wild land and press Build." },
                    $"The {next.displayName} is open! {townName} is all yours now.", gems: 10));
            foreach (QuestStep s in steps) { s.free = true; s.guided = true; }
            chain.steps = steps;
            return chain;
        }

        /// <summary>
        /// A copy of the chain (tutorial / welcome) with endless quests after it, so there's always a next quest.
        /// The extra quests are not guided: no camera flight or talk when they start; tapping the quest bar shows the way.
        /// </summary>
        public static QuestChain WithEndless(QuestChain chain, BuildingCatalog catalog)
        {
            if (chain == null) return null;
            QuestChain copy = Object.Instantiate(chain);
            copy.name = chain.name + " (+endless)";
            copy.steps = new List<QuestStep>(chain.steps);
            copy.steps.AddRange(Endless(catalog, chain.steps));
            return copy;
        }

        /// <summary>
        /// Rounds over the town's places in the order they can be opened: open it, level 10, buy room things, hire its
        /// manager; later rounds: levels 25, 50, 100 and more room things. Dino quests are mixed in.
        /// </summary>
        public static List<QuestStep> Endless(BuildingCatalog catalog, List<QuestStep> already)
        {
            var steps = new List<QuestStep>();
            var order = new List<BuildingDefinition>(catalog.buildings);
            order.RemoveAll(b => b == null || b.comingSoon);
            order.Sort((x, y) => x.unlockCost.CompareTo(y.unlockCost));
            bool Done(QuestGoal g, string id, int target) =>
                already != null && already.Exists(s => s.goal == g && (s.buildingId ?? "") == (id ?? "") && s.target >= target);
            int[] levels = { 10, 25, 50, 100 };
            int dinoRound = 0, sinceDino = 0;
            void Add(QuestStep s)
            {
                if (Done(s.goal, s.buildingId, s.target)) return;
                steps.Add(s);
                if (++sinceDino < 4) return;
                sinceDino = 0;
                dinoRound++;
                // every few quests: grow the family or put grown-ups to work
                steps.Add(dinoRound % 2 == 1
                    ? Step($"Have {2 + dinoRound * 2} dinos", QuestGoal.OwnDinos, "", 2 + dinoRound * 2,
                        new string[0], "What a big dino family!", eggs: 1, help: new[] { "Tap the egg button and hatch eggs. Buy eggs in the Shop or with coins on the hatch screen." })
                    : Step($"Give {dinoRound / 2} dino{(dinoRound / 2 == 1 ? "" : "s")} a job", QuestGoal.WorkerDinos, "", dinoRound / 2,
                        new string[0], "Hard workers, more coins!", gems: 5, help: new[] { "Babies grow up when they sleep, eat and play.", "Then tap Jobs, pick a grown-up and a place to work." }));
            }
            for (int round = 0; round < levels.Length; round++)
            {
                foreach (BuildingDefinition b in order)
                {
                    double coins = System.Math.Max(100.0, System.Math.Round(b.baseUpgradeCost * 15.0 * (round + 1)));
                    bool startsOpen = b.unlockCost <= 0 && b.unlockTownLevel <= 1;
                    if (round == 0 && !startsOpen)
                        Add(Step($"Open the {b.displayName}", QuestGoal.UnlockBuilding, b.id, 1, new string[0], $"The {b.displayName} is open!", coins: coins));
                    Add(Step($"Upgrade the {b.displayName} to level {levels[round]}", QuestGoal.BuildingLevel, b.id, levels[round], new string[0], "Level up!", coins: coins));
                    int owned = 0;
                    foreach (RoomItem it in b.items) if (it.startsOwned) owned++;
                    int itemsTarget = Mathf.Min(b.items.Count, owned + 3 * (round + 1));
                    if (b.items.Count > 0 && itemsTarget > owned && round < 3)
                        Add(Step($"Have {itemsTarget} things in the {b.displayName}", QuestGoal.RoomItems, b.id, itemsTarget, new string[0], "What a lovely room!", gems: round == 0 ? 3 : 5));
                    if (round == 0 && b.managerCost > 0)
                        Add(Step($"Hire the {b.displayName} manager", QuestGoal.HireManager, b.id, 1, new string[0], "It runs by itself now!", coins: coins));
                }
            }
            if (steps.Count > 0)
                steps[0].intro = new[]
                {
                    "From now on I'll always have a little quest for you up top.",
                    "Psst… when babies grow up, give them Jobs: hard-working dinos make places earn more.",
                    "And check Goals (the star) now and then. There are prizes waiting!",
                };
            return steps;
        }

        private static QuestStep Step(string title, QuestGoal goal, string building, int target, string[] intro, string done,
            double coins = 0, int gems = 0, int eggs = 0, string[] help = null) => new QuestStep
        {
            title = title, goal = goal, buildingId = building, target = target, intro = intro, done = done,
            rewardCoins = coins, rewardGems = gems, rewardEggs = eggs, help = help ?? new string[0],
        };
    }
}
