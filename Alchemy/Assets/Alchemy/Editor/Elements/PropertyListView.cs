using Alchemy.Inspector;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.Assertions;
using UnityEngine.UIElements;

namespace Alchemy.Editor.Elements
{
    /// <summary>
    /// Visual Element that draws SerializedProperty of Array or List
    /// </summary>
    public sealed class PropertyListView : BindableElement
    {
        public PropertyListView(SerializedProperty property)
        {
            Assert.IsTrue(property.isArray);

            var parentObj = property.GetDeclaredObject();
            var events = property.GetAttribute<OnListViewChangedAttribute>(true);
            var field = property.GetFieldInfo();
            var settings = GUIHelper.GetListViewSettings(field);
            var drawer = settings as ListDrawerSettingsAttribute;
            listView = GUIHelper.CreateListViewFromFieldInfo(parentObj, field, settings);
            listView.headerTitle = ObjectNames.NicifyVariableName(property.displayName);
            listView.bindItem = (element, index) =>
            {
                var arrayElement = property.GetArrayElementAtIndex(index);
                var e = new AlchemyPropertyField(arrayElement, property.GetPropertyType(true), true, true);
                element.Add(e);
                if (!string.IsNullOrEmpty(drawer?.ListElementLabelName))
                {
                    void UpdateLabel(SerializedProperty current) =>
                        e.Label = GUIHelper.GetListElementLabel(current.GetValue<object>(), drawer.ListElementLabelName, current.displayName);
                    UpdateLabel(arrayElement);
                    e.TrackPropertyValue(arrayElement, UpdateLabel);
                }
                if (drawer?.ShowIndexLabels == true)
                {
                    GUIHelper.ShowListIndex(element, index);
                }
                element.Bind(arrayElement.serializedObject);
                if (!string.IsNullOrEmpty(events?.OnItemChanged))
                {
                    e.TrackPropertyValue(arrayElement, x =>
                    {
                        ReflectionHelper.Invoke(parentObj, events.OnItemChanged,
                            new object[] { index, x.GetValue<object>() });
                    });
                }
            };
            listView.unbindItem = (element, index) =>
            {
                element.Clear();
                element.Unbind();
            };

            var label = listView.Q<Label>();
            if (label != null) label.style.unityFontStyleAndWeight = FontStyle.Bold;

            if (drawer != null)
            {
                // Use a display-only count. The native size field would bypass read-only and button settings.
                listView.showBoundCollectionSize = false;
                if (drawer.ShowFoldout && drawer.DefaultExpandedStateHasValue)
                    property.isExpanded = drawer.DefaultExpandedState;
            }
            listView.BindProperty(property);
            GUIHelper.ApplyListDrawerControls(listView, drawer, nativeFooter: true);
            var count = GUIHelper.CreateListDrawerHeader(listView, drawer);
            if (count != null)
            {
                var size = property.FindPropertyRelative("Array.size");
                count.text = size.hasMultipleDifferentValues ? "—" : size.intValue.ToString();
                count.TrackPropertyValue(size, changed => count.text = changed.hasMultipleDifferentValues ? "—" : changed.intValue.ToString());
            }
            Add(listView);
        }

        readonly ListView listView;

        public string Label
        {
            get => listView.headerTitle;
            set => GUIHelper.SetListTitle(listView, value);
        }
    }
}
