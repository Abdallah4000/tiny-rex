using UnityEngine;

namespace TinyRex.Buildings
{
    /// <summary>Marks a room item in a building prefab (its index in BuildingDefinition.items) so taps can find it.</summary>
    public sealed class RoomItemTag : MonoBehaviour
    {
        [Tooltip("Index of the item in the building's item list.")]
        public int Index;
    }
}
