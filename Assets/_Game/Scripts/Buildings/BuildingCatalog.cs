using System.Collections.Generic;
using UnityEngine;

namespace TinyRex.Buildings
{
    /// <summary>All buildings of the town in unlock order. Asset: Data/Buildings/BuildingCatalog.asset.</summary>
    [CreateAssetMenu(fileName = "BuildingCatalog", menuName = "Tiny Rex/Building Catalog")]
    public sealed class BuildingCatalog : ScriptableObject
    {
        public List<BuildingDefinition> buildings = new List<BuildingDefinition>();

        [Tooltip("Version of the prices written by Update Project (set 999 to keep your own tuning of every building).")]
        public int economyVersion;

        public BuildingDefinition Find(string id)
        {
            foreach (BuildingDefinition b in buildings)
                if (b != null && b.id == id) return b;
            return null;
        }
    }
}
