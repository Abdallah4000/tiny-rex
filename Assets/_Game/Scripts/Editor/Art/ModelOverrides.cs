using System;
using System.Collections.Generic;
using UnityEngine;

namespace TinyRex.EditorTools
{
    /// <summary>One replaceable piece of art: a prop ("Bed", "Palm", …) or a dino species ("Dino_Rex", …).</summary>
    [Serializable]
    public sealed class ModelOverride
    {
        [Tooltip("Prop or dino name (filled in automatically; don't rename).")]
        public string name;

        [Tooltip("Drag a model here (FBX / OBJ / prefab from a pack, Blender, Meshy, Tripo…). Empty = generated placeholder.")]
        public GameObject model;

        [Tooltip("Scale the model to the placeholder's size (recommended). Off = use the model's own size × Scale.")]
        public bool fitToPlaceholder = true;

        [Tooltip("Extra scale on top of the fit (1 = exact fit).")]
        [Min(0.01f)] public float scale = 1f;

        [Tooltip("Turn the model if it faces the wrong way (degrees around Y). Props face −Z (towards the room), dinos face +Z.")]
        public float yaw;

        [Tooltip("Draw the dark toon outline around this model.")]
        public bool outline = true;
    }

    /// <summary>
    /// The art swap list: Assets/_Game/Data/Art/ModelOverrides.asset. Every prop and dino species has a row.
    /// Drop a model into a row, run "Tiny Rex → Update Project", and it replaces the placeholder everywhere:
    /// fitted to size, standing on the floor, converted to the toon look (its textures and colours are kept).
    /// </summary>
    [CreateAssetMenu(fileName = "ModelOverrides", menuName = "Tiny Rex/Model Overrides")]
    public sealed class ModelOverrides : ScriptableObject
    {
        public List<ModelOverride> entries = new List<ModelOverride>();

        public ModelOverride Find(string name)
        {
            foreach (ModelOverride e in entries)
                if (e != null && e.name == name) return e;
            return null;
        }

        /// <summary>Adds a row for a name if it doesn't exist yet. Returns true if added.</summary>
        public bool EnsureRow(string name)
        {
            if (Find(name) != null) return false;
            entries.Add(new ModelOverride { name = name });
            return true;
        }
    }
}
