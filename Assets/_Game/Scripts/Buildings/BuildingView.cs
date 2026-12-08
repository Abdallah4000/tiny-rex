using UnityEngine;

namespace TinyRex.Buildings
{
    /// <summary>
    /// One plot in the scene: shows the open building or the locked plot, and marks where the coin bubble floats.
    /// Setup (done by the town builder): Building Id, Built Root (building prefab), Locked Root (locked-plot prefab).
    /// Taps reach it through the colliders on its children.
    /// </summary>
    public sealed class BuildingView : MonoBehaviour
    {
        [Tooltip("Id of the BuildingDefinition this plot shows.")]
        [SerializeField] private string buildingId;

        [Tooltip("Shown once the building is open.")]
        [SerializeField] private GameObject builtRoot;

        [Tooltip("Shown while the plot is locked.")]
        [SerializeField] private GameObject lockedRoot;

        [Tooltip("Where the coin bubble floats, relative to the plot centre.")]
        [SerializeField] private Vector3 bubbleOffset = new Vector3(0f, 4.4f, 0f);

        public string Id => buildingId;
        public Vector3 BubbleWorld => transform.position + bubbleOffset;
        public Vector3 Center => transform.position;

        public void Refresh(BuildingState state)
        {
            bool open = state != null && state.Unlocked;
            if (builtRoot != null) builtRoot.SetActive(open);
            if (lockedRoot != null) lockedRoot.SetActive(!open);
        }
    }
}
