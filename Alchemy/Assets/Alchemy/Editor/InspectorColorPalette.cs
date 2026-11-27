using System;
using System.Collections.Generic;
using System.Linq;
using Alchemy.Inspector;
using UnityEditor;
using UnityEngine;

namespace Alchemy.Editor.Drawers
{
    [UnityEditor.FilePath("ProjectSettings/AlchemyColorPalettes.asset", UnityEditor.FilePathAttribute.Location.ProjectFolder)]
    internal sealed class InspectorColorPalettes : ScriptableSingleton<InspectorColorPalettes>
    {
        [Serializable]
        public sealed class Palette
        {
            public string name;
            public Color[] colors;
        }

        [SerializeField] List<Palette> palettes = new List<Palette>
        {
            new Palette { name = "Country", colors = new[] { new Color(.76f,.62f,.38f), new Color(.92f,.82f,.62f), new Color(.38f,.48f,.29f), new Color(.65f,.30f,.20f) } },
            new Palette { name = "Underwater", colors = new[] { new Color(.45f,.30f,.66f), new Color(.14f,.60f,.70f), new Color(.14f,.42f,.63f), new Color(.05f,.30f,.48f) } }
        };
        public IReadOnlyList<Palette> Items => palettes;
        public void Persist() => Save(true);
        public void Add(string name)
        {
            if (palettes.Any(p => p.name == name)) return;
            Undo.RecordObject(this, "Create color palette");
            palettes.Add(new Palette { name = name, colors = new[] { Color.white, Color.black } });
            Persist();
        }

        [SettingsProvider]
        static SettingsProvider Settings() => new SettingsProvider("Project/Alchemy/Color Palettes", SettingsScope.Project)
        {
            guiHandler = _ =>
            {
                using var serialized = new SerializedObject(instance);
                EditorGUILayout.PropertyField(serialized.FindProperty("palettes"), true);
                if (serialized.ApplyModifiedProperties()) instance.Persist();
            }
        };
    }

    [CustomPropertyDrawer(typeof(ColorPaletteAttribute))]
    internal sealed class InspectorColorPaletteDrawer : PropertyDrawer
    {
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label) =>
            EditorGUIUtility.singleLineHeight * (string.IsNullOrEmpty(((ColorPaletteAttribute)attribute).PaletteName) ? 3 : 2) + 4;

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            if (property.propertyType != SerializedPropertyType.Color)
            {
                EditorGUI.LabelField(position, label.text, "ColorPalette requires a Color.");
                return;
            }
            var config = (ColorPaletteAttribute)attribute;
            var store = InspectorColorPalettes.instance;
            var rect = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
            EditorGUI.BeginProperty(position, label, property);
            try
            {
                EditorGUI.showMixedValue = property.hasMultipleDifferentValues;
                EditorGUI.BeginChangeCheck();
                Color value = EditorGUI.ColorField(rect, label, property.colorValue, true, config.ShowAlpha, false);
                if (EditorGUI.EndChangeCheck()) property.colorValue = value;
                rect.y += rect.height + 1;
                string name = config.PaletteName;
                if (string.IsNullOrEmpty(name))
                {
                    string key = "Alchemy.Palette." + fieldInfo.DeclaringType.FullName + "." + property.propertyPath;
                    var names = store.Items.Select(p => p.name).ToArray();
                    if (names.Length == 0) { DrawSettings(rect); return; }
                    int index = Math.Max(0, Array.IndexOf(names, SessionState.GetString(key, names[0])));
                    int selected = EditorGUI.Popup(rect, index, names);
                    name = names[selected];
                    if (index != selected) SessionState.SetString(key, name);
                    rect.y += rect.height + 1;
                }
                else if (name.StartsWith("$", StringComparison.Ordinal))
                {
                    var owner = property.GetParentObject();
                    var getter = owner == null ? null : ReflectionHelper.GetNamedValueGetter(owner.GetType(), name.Substring(1));
                    name = getter?.Invoke(owner) as string;
                }
                var palette = store.Items.FirstOrDefault(p => p.name == name);
                Rect settings = new Rect(rect.xMax - 24, rect.y, 24, rect.height);
                DrawSettings(settings);
                rect.width -= 26;
                if (palette == null)
                {
                    if (!string.IsNullOrWhiteSpace(name) && GUI.Button(rect, "Create palette: " + name)) store.Add(name);
                    return;
                }
                if (palette.colors == null || palette.colors.Length == 0) return;
                float cell = rect.width / palette.colors.Length;
                foreach (Color color in palette.colors)
                {
                    Rect swatch = new Rect(rect.x, rect.y, cell - 1, rect.height);
                    if (GUI.Button(swatch, GUIContent.none, GUIStyle.none))
                        property.colorValue = config.ShowAlpha ? color : new Color(color.r, color.g, color.b, property.colorValue.a);
                    if (Event.current.type == EventType.Repaint) EditorGUI.DrawRect(swatch, color);
                    rect.x += cell;
                }
            }
            finally { EditorGUI.showMixedValue = false; EditorGUI.EndProperty(); }
        }

        static void DrawSettings(Rect rect)
        {
            if (GUI.Button(rect, EditorGUIUtility.IconContent("Settings"), EditorStyles.miniButton))
                SettingsService.OpenProjectSettings("Project/Alchemy/Color Palettes");
        }
    }
}
