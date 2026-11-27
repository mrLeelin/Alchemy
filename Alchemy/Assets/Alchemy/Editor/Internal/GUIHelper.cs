using System;
using System.Reflection;
using Alchemy.Inspector;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.Assertions;
using UnityEngine.UIElements;

namespace Alchemy.Editor
{
    internal static class GUIHelper
    {
        public static Color LineColor => EditorGUIUtility.isProSkin ? new(0.4f, 0.4f, 0.4f) : new(0.6f, 0.6f, 0.6f);
        public static Color SubtitleColor => new(0.5f, 0.5f, 0.5f);
        public static Color TextColor => EditorGUIUtility.isProSkin ? new(0.725f, 0.725f, 0.725f) : new(0.141f, 0.141f, 0.141f);

        public static float CalculateFieldWidth(VisualElement element, VisualElement root)
        {
            var labelWidth = CalculateLabelWidth(element, root);
            return root.resolvedStyle.width - labelWidth - 27f;
        }

        public static float CalculateLabelWidth(VisualElement element, VisualElement root)
        {
            // This code is a partial modification of the Label width calculation method actually used inside PropertyField.
            var num = root.resolvedStyle.paddingLeft;
            var num2 = 37f;
            var num3 = 123f;
            var num4 = element.GetFirstAncestorOfType<Foldout>() == null ? 0f : 15f;

            var width = root.resolvedStyle.width;
            var a = width * 0.45f - num2 - num - num4;
            var b = Mathf.Max(num3 - num - num4, 0f);

            return Mathf.Max(a, b) + 12f;
        }

        public static ListView CreateDefaultListView(string label)
        {
            return new ListView()
            {
                reorderable = true,
                reorderMode = ListViewReorderMode.Animated,
                showBorder = true,
                showFoldoutHeader = true,
                headerTitle = label,
                showAddRemoveFooter = true,
                fixedItemHeight = 20f,
                virtualizationMethod = CollectionVirtualizationMethod.DynamicHeight,
                showAlternatingRowBackgrounds = AlternatingRowBackground.None,
            };
        }

        public static ListView CreateListViewFromFieldInfo(object target, FieldInfo fieldInfo, ListViewSettingsAttribute settings)
        {
            var listView = new ListView();
            ApplyListViewSettings(listView, settings);
            listView.showBoundCollectionSize = settings == null ? true : (settings.ShowFoldoutHeader && settings.ShowBoundCollectionSize);
            listView.showAddRemoveFooter = settings == null ? true : settings.ShowAddRemoveFooter;
            listView.fixedItemHeight = 20f;
            listView.virtualizationMethod = CollectionVirtualizationMethod.DynamicHeight;

            var events = fieldInfo.GetCustomAttribute<OnListViewChangedAttribute>();
            if (events != null)
            {
                listView.itemsAdded += indices =>
                {
                    if (events.OnItemsAdded == null) return;
                    ReflectionHelper.Invoke(target, events.OnItemsAdded, new object[] { indices });
                };
                listView.itemsRemoved += indices =>
                {
                    if (events.OnItemsRemoved == null) return;
                    ReflectionHelper.Invoke(target, events.OnItemsRemoved, new object[] { indices });
                };
#if UNITY_2022_1_OR_NEWER
                listView.itemsChosen += items =>
                {
                    if (events.OnItemsChosen == null) return;
                    ReflectionHelper.Invoke(target, events.OnItemsChosen, new object[] { items });
                };
#else
                 listView.onItemsChosen += items =>
                {
                    if (events.OnItemsChosen == null) return;
                    ReflectionHelper.Invoke(target, events.OnItemsChosen, new object[] { items });
                };
#endif

                listView.itemIndexChanged += (before, after) =>
                {
                    if (events.OnItemIndexChanged == null) return;
                    ReflectionHelper.Invoke(target, events.OnItemIndexChanged, new object[] { before, after });
                };
#if UNITY_2022_1_OR_NEWER
                listView.selectionChanged += items =>
                {
                    if (events.OnSelectionChanged == null) return;
                    ReflectionHelper.Invoke(target, events.OnSelectionChanged, new object[] { items });
                };

                listView.selectedIndicesChanged += indices =>
                {
                    if (events.OnSelectedIndicesChanged == null) return;
                    ReflectionHelper.Invoke(target, events.OnSelectedIndicesChanged, new object[] { indices });
                };
#else
                listView.onSelectionChange += items =>
                {
                    if (events.OnSelectionChanged == null) return;
                    ReflectionHelper.Invoke(target, events.OnSelectionChanged, new object[] { items });
                };

                listView.onSelectedIndicesChange += indices =>
                {
                    if (events.OnSelectedIndicesChanged== null) return;
                    ReflectionHelper.Invoke(target, events.OnSelectedIndicesChanged, new object[] { indices });
                };
#endif
                listView.itemsSourceChanged += () =>
                {
                    if (events.OnItemsSourceChanged == null) return;
                    ReflectionHelper.Invoke(target, events.OnItemsSourceChanged, null);
                };
            }

            return listView;
        }

        public static ListViewSettingsAttribute GetListViewSettings(MemberInfo member)
        {
            // If both spellings are present, prefer the derived settings rather than throwing
            // AmbiguousMatchException while constructing the remainder of the Inspector.
            return member?.GetCustomAttribute<ListDrawerSettingsAttribute>() ?? member?.GetCustomAttribute<ListViewSettingsAttribute>();
        }

        // The footer and size field depend on how the list is bound.
        public static void ApplyListViewSettings(ListView listView, ListViewSettingsAttribute settings)
        {
            listView.reorderable = (settings?.Reorderable ?? true) && !(settings is ListDrawerSettingsAttribute { IsReadOnly: true });
            listView.reorderMode = settings == null ? ListViewReorderMode.Animated : settings.ReorderMode;
            listView.showBorder = settings == null ? true : settings.ShowBorder;
            listView.showFoldoutHeader = settings == null ? true : settings.ShowFoldoutHeader;
            listView.selectionType = settings == null ? SelectionType.Multiple : settings.SelectionType;
            listView.showAlternatingRowBackgrounds = settings == null ? AlternatingRowBackground.None : settings.ShowAlternatingRowBackgrounds;
        }

        internal static void ApplyListDrawerControls(ListView list, ListDrawerSettingsAttribute settings, bool nativeFooter)
        {
            if (settings == null) return;

            if (nativeFooter)
            {
                list.showAddRemoveFooter = settings.ShowAddRemoveFooter && !settings.IsReadOnly &&
                    !(settings.HideAddButton && settings.HideRemoveButton);
                if (settings.HideAddButton && list.Q<Button>("unity-list-view__add-button") is { } add)
                    add.style.display = DisplayStyle.None;
                if (settings.HideRemoveButton && list.Q<Button>("unity-list-view__remove-button") is { } remove)
                    remove.style.display = DisplayStyle.None;
            }

            if (settings.IsReadOnly)
            {
                list.reorderable = false;
#if UNITY_6000_0_OR_NEWER
                list.allowAdd = false;
                list.allowRemove = false;
#endif
            }
            if (settings.ShowFoldout && settings.DefaultExpandedStateHasValue && list.Q<Foldout>() is { } foldout)
            {
                foldout.value = settings.DefaultExpandedState;
            }
        }

        internal static Label CreateListDrawerHeader(ListView list, ListDrawerSettingsAttribute settings)
        {
            if (settings == null) return null;
            VisualElement header;
            if (settings.ShowFoldout)
            {
                header = list.Q<Foldout>()?.Q<Toggle>();
            }
            else
            {
                // An always-open list still identifies the member, even without a disclosure toggle.
                header = new VisualElement { name = "alchemy-list-open-header", style = { flexDirection = FlexDirection.Row } };
                var title = new Label(list.headerTitle) { name = "alchemy-list-title" };
                title.style.flexGrow = 1;
                title.style.unityFontStyleAndWeight = FontStyle.Bold;
                header.Add(title);
                list.hierarchy.Insert(0, header);
            }
            if (header == null || !settings.ShowItemCount) return null;
            var count = new Label { name = "alchemy-list-item-count", pickingMode = PickingMode.Ignore };
            count.style.unityTextAlign = TextAnchor.MiddleRight;
            count.style.marginRight = 4;
            count.style.marginLeft = StyleKeyword.Auto;
            header.Add(count);
            return count;
        }

        internal static void SetListTitle(ListView list, string title)
        {
            list.headerTitle = title;
            if (!list.showFoldoutHeader && list.hierarchy.childCount > 0 &&
                list.hierarchy[0].name == "alchemy-list-open-header" &&
                list.hierarchy[0].Q<Label>("alchemy-list-title") is { } label)
                label.text = title;
        }

        internal static void ShowListIndex(VisualElement row, int index)
        {
            if (row.childCount > 0 && row[0].name == "alchemy-list-row-index")
            {
                ((Label)row[0]).text = index.ToString();
                return;
            }
            var number = new Label(index.ToString()) { name = "alchemy-list-row-index", pickingMode = PickingMode.Ignore };
            number.style.minWidth = 22;
            number.style.unityTextAlign = TextAnchor.UpperRight;
            number.style.marginRight = 4;
            row.style.flexDirection = FlexDirection.Row;
            row.Insert(0, number);
            if (row.childCount > 1)
            {
                row[1].style.flexGrow = 1;
                row[1].style.minWidth = 0;
            }
        }

        internal static string GetListElementLabel(object element, string member, string fallback)
        {
            return string.IsNullOrEmpty(member) ? fallback : ReflectionHelper.GetValue(element, member)?.ToString() ?? fallback;
        }

        public static PropertyField CreateObjectPropertyField(SerializedProperty property, Type type)
        {
            Assert.IsTrue(property.propertyType == SerializedPropertyType.ObjectReference);

            var fieldInfo = property.GetFieldInfo();
            var isAssetsOnly = fieldInfo.HasCustomAttribute<AssetsOnlyAttribute>();

            var propertyField = new PropertyField(property);
            propertyField.RegisterValueChangeCallback(x =>
            {
                var objectField = propertyField.Q<ObjectField>();
                if (objectField == null) return;
                objectField.objectType = type;
                objectField.allowSceneObjects = !isAssetsOnly;
            });

            return propertyField;
        }

        public static void ScheduleAdjustLabelWidth(VisualElement element)
        {
            EventCallback<GeometryChangedEvent> onGeometryChanged = null;
            VisualElement registeredTree = null;

            void Adjust(VisualElement visualElement)
            {
                var label = element.Q<Label>();
                if (label == null) return;
                label.style.minWidth = 0f;
                label.style.width = CalculateLabelWidth(element, visualElement);
            }

            void Unregister()
            {
                if (registeredTree != null && onGeometryChanged != null)
                {
                    registeredTree.UnregisterCallback(onGeometryChanged);
                }

                registeredTree = null;
                onGeometryChanged = null;
            }

            void Register(IPanel panel)
            {
                var visualTree = panel?.visualTree;
                if (visualTree == null) return;
                if (registeredTree == visualTree) return;

                Unregister();
                registeredTree = visualTree;
                onGeometryChanged = _ => Adjust(visualTree);
                visualTree.RegisterCallback(onGeometryChanged);
                Adjust(visualTree);
            }

            element.RegisterCallback<AttachToPanelEvent>(evt => Register(evt.destinationPanel));
            element.RegisterCallback<DetachFromPanelEvent>(_ => Unregister());

            if (element.panel != null)
            {
                Register(element.panel);
            }
        }

        public static IMGUIContainer CreateLine(Color color, float height)
        {
            return new IMGUIContainer(() =>
            {
                var rect = EditorGUILayout.GetControlRect(false, height);
                rect.xMin += 3f;
                rect.y += rect.height * 0.5f;
                rect.height = 1f;
                EditorGUI.DrawRect(rect, color);
            });
        }

        // Retries until the label exists; PropertyField creates its label after construction.
        public static void ScheduleSetLabelWidth(VisualElement element, float width)
        {
            var executed = false;
            element.schedule.Execute(() =>
            {
                var label = element.Q<Label>();
                if (label == null) return;
                SetMinAndCurrentWidth(label, width);
                executed = true;
            }).Until(() => executed);
        }

        public static void SetMinAndCurrentWidth(VisualElement visualElement, float value)
        {
            visualElement.style.minWidth = value;
            visualElement.style.width = value;
        }
    }
}
