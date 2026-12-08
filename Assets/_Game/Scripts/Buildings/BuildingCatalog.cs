using System.Collections.Generic;
using UnityEngine;

namespace TinyRex.Buildings
{
    /// <summary>All buildings of the town in unlock order. Asset: Data/Buildings/BuildingCatalog.asset.</summary>
    [CreateAssetMenu(fileName = "BuildingCatalog", menuName = "Tiny Rex/Building Catalog")]
    public sealed class BuildingCatalog : ScriptableObject
    {
        public List<BuildingDefinition> buildings = new List<BuildingDefinition>();

        public BuildingDefinition Find(string id)
        {
            foreach (BuildingDefinition b in buildings)
                if (b != null && b.id == id) return b;
            return null;
        }
    }
}
