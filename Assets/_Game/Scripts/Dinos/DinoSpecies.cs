using System.Collections.Generic;
using UnityEngine;

namespace TinyRex.Dinos
{
    /// <summary>One dino species (Rex, Trike, …): hatch chance, staff bonus and its colour variants (prefabs).</summary>
    [CreateAssetMenu(fileName = "Species", menuName = "Tiny Rex/Dino Species")]
    public sealed class DinoSpecies : ScriptableObject
    {
        [Tooltip("Unique id saved with each dino (don't change after release).")]
        public string id = "rex";

        [Tooltip("Name shown to the player.")]
        public string displayName = "Rex";

        public Rarity rarity = Rarity.Common;

        [Tooltip("Relative chance when an egg hatches (all species' weights are summed).")]
        [Min(0f)] public float hatchWeight = 10f;

        [Tooltip("How much this species counts as staff: 1 = +10% income per worker, 2 = +20%, …")]
        [Min(0f)] public float staffMultiplier = 1f;

        [Tooltip("Colour variants (prefabs from Prefabs/Dinos). One is picked at hatch.")]
        public List<GameObject> variants = new List<GameObject>();

        [Tooltip("Colour of the species in lists and the hatch reveal.")]
        public Color uiColor = Color.white;

        [Tooltip("Picture of each colour variant (same order as Variants), rendered from the 3D model by Update Project.")]
        public List<Sprite> portraits = new List<Sprite>();

        /// <summary>Portrait for a variant (or null).</summary>
        public Sprite Portrait(int variant) =>
            portraits.Count == 0 ? null : portraits[Mathf.Clamp(variant, 0, portraits.Count - 1)];
    }
}
