using System;
using System.Collections.Generic;
using System.Globalization;
using Alchemy.Inspector;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Alchemy.Editor.Elements
{
    internal sealed class InspectorSearch : ToolbarSearchField
    {
        readonly List<(VisualElement shell, string name, Func<SerializedProperty> property)> members = new();

        internal InspectorSearch(SearchableAttribute options)
        {
            style.flexGrow = 0;
            style.width = Length.Percent(100);
            this.RegisterValueChangedCallback(evt =>
            {
                foreach (var entry in members)
                {
                    using var property = entry.property();
                    bool match = Matches(entry.name, evt.newValue, options.FuzzySearch) || Matches(property, evt.newValue, options);
                    entry.shell.style.display = match ? DisplayStyle.Flex : DisplayStyle.None;
                }
            });
        }

        internal VisualElement Track(VisualElement element, string name, Func<SerializedProperty> property)
        {
            var shell = new VisualElement { style = { width = Length.Percent(100) } };
            shell.Add(element);
            members.Add((shell, name, property));
            return shell;
        }

        internal static bool Matches(SerializedProperty property, string query, SearchableAttribute options)
        {
            if (string.IsNullOrEmpty(query)) return true;
            if (property == null) return false;
            using var item = property.Copy();
            using var end = item.GetEndProperty();
            var visited = new HashSet<long>();
            bool enter;
            do
            {
                if (Matches(item.displayName, query, options.FuzzySearch) || Matches(item.type, query, options.FuzzySearch)) return true;
                string content = item.propertyType switch
                {
                    SerializedPropertyType.String => item.stringValue,
                    SerializedPropertyType.Integer => item.longValue.ToString(CultureInfo.InvariantCulture),
                    SerializedPropertyType.Float => item.doubleValue.ToString(CultureInfo.InvariantCulture),
                    SerializedPropertyType.Boolean => item.boolValue.ToString(),
                    SerializedPropertyType.ObjectReference => item.objectReferenceValue ? item.objectReferenceValue.name : "",
                    SerializedPropertyType.Enum when item.enumValueIndex >= 0 && item.enumValueIndex < item.enumDisplayNames.Length => item.enumDisplayNames[item.enumValueIndex],
                    _ => ""
                };
                if (Matches(content, query, options.FuzzySearch)) return true;
                enter = item.propertyType == SerializedPropertyType.Generic ||
                    item.propertyType == SerializedPropertyType.ManagedReference && visited.Add(item.managedReferenceId);
            } while (options.Recursive && item.NextVisible(enter) &&
                     !SerializedProperty.EqualContents(item, end));
            return false;
        }

        static bool Matches(string value, string query, bool fuzzy)
        {
            if (string.IsNullOrEmpty(query)) return true;
            if (string.IsNullOrEmpty(value)) return false;
            if (!fuzzy) return value.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
            int matched = 0;
            foreach (char c in value)
                if (char.ToUpperInvariant(c) == char.ToUpperInvariant(query[matched]) && ++matched == query.Length) return true;
            return false;
        }
    }

    // Results bind directly to the original indices; resizing and reordering use the normal list view.
    internal sealed class SearchableList : VisualElement, IValueDropdownLabel
    {
        readonly PropertyListView list;
        public string Label { get => list.Label; set => list.Label = value; }

        internal SearchableList(SerializedProperty property, Type itemType, SearchableAttribute options)
        {
            var filter = new ToolbarSearchField();
            Add(filter);
            list = new PropertyListView(property);
            Add(list);
            var results = new VisualElement();
            Add(results);
            string path = property.propertyPath;
            var serialized = property.serializedObject;
            void Filter(string query)
            {
                results.Clear();
                list.style.display = string.IsNullOrEmpty(query) ? DisplayStyle.Flex : DisplayStyle.None;
                if (string.IsNullOrEmpty(query)) return;
                serialized.UpdateIfRequiredOrScript();
                using var current = serialized.FindProperty(path);
                if (current == null) return;
                for (int i = 0; i < current.arraySize; i++)
                {
                    var item = current.GetArrayElementAtIndex(i);
                    if (!InspectorSearch.Matches(item, query, options)) continue;
                    var row = new AlchemyPropertyField(item, itemType, true, true);
                    results.Add(row);
                    row.Bind(serialized);
                }
                if (results.childCount == 0) results.Add(new Label("No matching items."));
            }
            filter.RegisterValueChangedCallback(evt => Filter(evt.newValue));
            int size = property.arraySize;
            this.TrackSerializedObjectValue(serialized, _ =>
            {
                using var current = serialized.FindProperty(path);
                if (current == null || size == current.arraySize) return;
                size = current.arraySize;
                Filter(filter.value);
            });
        }
    }
}
