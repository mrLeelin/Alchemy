using System;
using System.IO;
using System.Linq;
using Alchemy.Inspector;
using UnityEditor;
using UnityEngine;

namespace Alchemy.Editor.Drawers
{
    [CustomPropertyDrawer(typeof(Inspector.FilePathAttribute))]
    [CustomPropertyDrawer(typeof(FolderPathAttribute))]
    internal sealed class InspectorPathDrawer : PropertyDrawer
    {
        const float MessageHeight = 26;
        static string ProjectRoot => Path.GetDirectoryName(Application.dataPath);
        AssetPathPickerAttributeBase Options => (AssetPathPickerAttributeBase)attribute;
        bool IsFolder => Options is FolderPathAttribute;

        string Resolve(SerializedProperty property, string value)
        {
            if (string.IsNullOrEmpty(value) || value[0] != '$') return value;
            var owner = property.GetParentObject() ?? property.serializedObject.targetObject;
            var getter = ReflectionHelper.GetNamedValueGetter(owner.GetType(), value.Substring(1));
            return getter?.Invoke(owner) as string;
        }

        string Parent(SerializedProperty property)
        {
            string parent = Resolve(property, Options.ParentFolder);
            return Path.GetFullPath(Path.Combine(ProjectRoot, parent ?? ""));
        }

        string[] Extensions(SerializedProperty property)
        {
            string text = Resolve(property, (Options as Inspector.FilePathAttribute)?.Extensions);
            return (text ?? "").Split(new[] { ',', ';', '|' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(e => e.Trim().TrimStart('*', '.')).Where(e => e.Length > 0).ToArray();
        }

        bool Valid(SerializedProperty property)
        {
            if (!Options.RequireExistingPath || property.hasMultipleDifferentValues) return true;
            string value = property.stringValue;
            if (string.IsNullOrWhiteSpace(value)) return false;
            try
            {
                string path = Path.Combine(Parent(property), value.Replace('\\', '/'));
                if (IsFolder) return Directory.Exists(path);
                if (File.Exists(path)) return true;
                return Options is Inspector.FilePathAttribute { IncludeFileExtension: false } &&
                    Extensions(property).Any(ext => File.Exists(path + "." + ext));
            }
            catch (Exception) { return false; }
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label) =>
            EditorGUIUtility.singleLineHeight + (property.propertyType == SerializedPropertyType.String && !Valid(property) ? MessageHeight : 0);

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            if (property.propertyType != SerializedPropertyType.String)
            {
                EditorGUI.LabelField(position, label.text, "Path fields must be strings.");
                return;
            }
            EditorGUI.BeginProperty(position, label, property);
            try
            {
                if (!Valid(property))
                {
                    EditorGUI.HelpBox(new Rect(position.x, position.y, position.width, MessageHeight - 2), "The path does not exist.", MessageType.Error);
                    position.y += MessageHeight;
                }
                position.height = EditorGUIUtility.singleLineHeight;
                Rect input = position;
                input.width -= 23;
                EditorGUI.showMixedValue = property.hasMultipleDifferentValues;
                using (new EditorGUI.DisabledScope(Options is Inspector.FilePathAttribute { ReadOnly: true }))
                {
                    EditorGUI.BeginChangeCheck();
                    string typed = EditorGUI.TextField(input, label, property.stringValue);
                    if (EditorGUI.EndChangeCheck()) property.stringValue = typed;
                    if (GUI.Button(new Rect(input.xMax + 2, input.y, 21, input.height), EditorGUIUtility.IconContent("Folder Icon"), EditorStyles.miniButton))
                    {
                        string parent = Parent(property);
                        string current = Path.Combine(parent, property.stringValue.Replace('\\', '/'));
                        string start = Directory.Exists(current) ? current : Path.GetDirectoryName(current);
                        if (!Directory.Exists(start)) start = Directory.Exists(parent) ? parent : ProjectRoot;
                        string[] extensions = Extensions(property);
                        string picked = IsFolder ? EditorUtility.OpenFolderPanel("Select folder", start, "") :
                            extensions.Length == 0 ? EditorUtility.OpenFilePanel("Select file", start, "") :
                            EditorUtility.OpenFilePanelWithFilters("Select file", start, new[] { "Matching files", string.Join(",", extensions) });
                        if (!string.IsNullOrEmpty(picked)) SetPath(property, picked);
                    }
                    var evt = Event.current;
                    if (GUI.enabled && position.Contains(evt.mousePosition) && (evt.type == EventType.DragUpdated || evt.type == EventType.DragPerform))
                    {
                        string source = DragAndDrop.paths.FirstOrDefault();
                        if (!string.IsNullOrEmpty(source) && Directory.Exists(source) == IsFolder && (IsFolder || File.Exists(source)))
                        {
                            var allowed = Extensions(property);
                            if (IsFolder || allowed.Length == 0 || allowed.Contains(Path.GetExtension(source).TrimStart('.'), StringComparer.OrdinalIgnoreCase))
                            {
                                DragAndDrop.visualMode = DragAndDropVisualMode.Link;
                                if (evt.type == EventType.DragPerform) { DragAndDrop.AcceptDrag(); SetPath(property, source); }
                                evt.Use();
                            }
                        }
                    }
                }
            }
            finally { EditorGUI.showMixedValue = false; EditorGUI.EndProperty(); }
        }

        void SetPath(SerializedProperty property, string selected)
        {
            string absolute = Path.GetFullPath(selected);
            string value = Options.AbsolutePath ? absolute : Path.GetRelativePath(Parent(property), absolute);
            if (!IsFolder && Options is Inspector.FilePathAttribute { IncludeFileExtension: false }) value = Path.ChangeExtension(value, null);
            property.stringValue = Options.UseBackslashes ? value.Replace('/', '\\') : value.Replace('\\', '/');
        }
    }
}
