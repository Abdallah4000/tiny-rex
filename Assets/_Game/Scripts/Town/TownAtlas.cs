using System.Collections.Generic;
using TinyRex.Buildings;
using UnityEngine;

namespace TinyRex.Town
{
    /// <summary>
    /// All towns in the order they open (Data/Towns/TownAtlas.asset). A town opens when every place of the town
    /// before it is open (no wild land left). Plain helpers here so the rules can be tested.
    /// </summary>
    [CreateAssetMenu(fileName = "TownAtlas", menuName = "Tiny Rex/Town Atlas")]
    public sealed class TownAtlas : ScriptableObject
    {
        public List<TownDefinition> towns = new List<TownDefinition>();

        public int Count => towns.Count;

        public TownDefinition Get(int index) => towns.Count == 0 ? null : towns[Mathf.Clamp(index, 0, towns.Count - 1)];

        /// <summary>
        /// The buildings of a town for this play session: copies of the catalog's buildings with the town's names
        /// and economy scale (the assets themselves are never changed).
        /// </summary>
        public static BuildingCatalog RuntimeCatalog(BuildingCatalog source, TownDefinition town)
        {
            var copy = ScriptableObject.CreateInstance<BuildingCatalog>();
            copy.name = source != null ? source.name + " (" + (town != null ? town.id : "town") + ")" : "Catalog";
            if (source == null) return copy;
            int limit = town != null && town.placeCount > 0 ? town.placeCount : int.MaxValue;
            foreach (BuildingDefinition d in source.buildings)
            {
                if (d == null) continue;
                if (copy.buildings.Count >= limit) break; // this town has fewer places (the rest of its plots stay wild)
                BuildingDefinition c = Object.Instantiate(d);
                c.name = d.name;
                if (town != null)
                {
                    if (town.TryRename(d.id, out BuildingRename r))
                    {
                        if (!string.IsNullOrEmpty(r.name)) c.displayName = r.name;
                        if (!string.IsNullOrEmpty(r.description)) c.description = r.description;
                    }
                    double cs = town.costScale, inc = town.incomeScale;
                    c.unlockCost *= cs;
                    c.baseUpgradeCost *= cs;
                    c.managerCost *= cs;
                    c.baseIncome *= inc;
                    foreach (RoomItem it in c.items)
                    {
                        it.buyCost *= cs;
                        it.upgradeCost *= cs;
                        it.deluxeCost *= cs;
                    }
                }
                copy.buildings.Add(c);
            }
            return copy;
        }
    }
}
