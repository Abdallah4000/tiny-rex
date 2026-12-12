using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace Plunkiva.Core.EditorTools
{
    /// <summary>Draws [TagSelector] string fields as a dropdown of the project's tags.</summary>
    [CustomPropertyDrawer(typeof(TagSelectorAttribute))]
    public class TagSelectorDrawer : PropertyDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            if (property.propertyType != SerializedPropertyType.String)
            {
                EditorGUI.PropertyField(position, property, label);
                return;
            }

            var options = new List<string> { "(Any)" };
            options.AddRange(InternalEditorUtility.tags);

            DrawPopup(position, property, label, options, "(Any)");
        }

        internal static void DrawPopup(Rect position, SerializedProperty property, GUIContent label,
                                       List<string> options, string emptyLabel)
        {
            EditorGUI.BeginProperty(position, label, property);

            string current = property.stringValue;
            int index = string.IsNullOrEmpty(current) ? 0 : options.IndexOf(current);
            bool missing = index < 0;
            if (missing)
            {
                options.Add(current + " (missing!)");
                index = options.Count - 1;
            }

            var contents = new GUIContent[options.Count];
            for (int i = 0; i < options.Count; i++) contents[i] = new GUIContent(options[i]);

            int chosen = EditorGUI.Popup(position, label, index, contents);
            if (chosen != index && !(missing && chosen == options.Count - 1))
            {
                property.stringValue = chosen == 0 ? string.Empty : options[chosen];
            }

            EditorGUI.EndProperty();
        }
    }

    /// <summary>Draws [SceneSelector] string fields as a dropdown of the scenes in Build Settings.</summary>
    [CustomPropertyDrawer(typeof(SceneSelectorAttribute))]
    public class SceneSelectorDrawer : PropertyDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            if (property.propertyType != SerializedPropertyType.String)
            {
                EditorGUI.PropertyField(position, property, label);
                return;
            }

            var options = new List<string> { "(None)" };
            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            {
                if (!scene.enabled) continue;
                string sceneName = Path.GetFileNameWithoutExtension(scene.path);
                if (!options.Contains(sceneName)) options.Add(sceneName);
            }

            TagSelectorDrawer.DrawPopup(position, property, label, options, "(None)");
        }
    }
}
