using System;
using System.Collections.Generic;
using System.Reflection;
using Alchemy.Inspector;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Alchemy.Editor.Elements
{
    internal interface IValueDropdownLabel
    {
        string Label { get; set; }
    }

    internal static class ValueDropdownGUI
    {
        static bool IsPagedList(MemberInfo member)
        {
            if (member?.GetCustomAttribute<ListDrawerSettingsAttribute>()?.ShowPaging != true) return false;
            var type = member is FieldInfo field ? field.FieldType : (member as PropertyInfo)?.PropertyType;
            return type != null && (type.IsArray && type.GetArrayRank() == 1 ||
                type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>));
        }

        public static bool HasValueControl(MemberInfo member) =>
            InspectorTextPresentation.IsRequested(member) || ValueDropdownSource.GetAttribute(member) != null || EnumValueElement.IsRequested(member) ||
            NumericControlElement.IsRequested(member) || ProgressBarElement.IsRequested(member) || member?.IsDefined(typeof(CustomValueDrawerAttribute), true) == true || IsPagedList(member);

        static bool TryGetValueControl(MemberInfo member, out ValueDropdownAttribute dropdown)
        {
            dropdown = ValueDropdownSource.GetAttribute(member);
            return (InspectorTextPresentation.IsRequested(member) || dropdown != null || EnumValueElement.IsRequested(member) || NumericControlElement.IsRequested(member) || ProgressBarElement.IsRequested(member) ||
                member?.IsDefined(typeof(CustomValueDrawerAttribute), true) == true || IsPagedList(member)) && !member.IsDefined(typeof(DisableAlchemyEditorAttribute), true);
        }

        public static bool TryCreateSerialized(SerializedProperty property, Type type, MemberInfo member, out VisualElement element)
        {
            element = null;
            member ??= property.GetFieldInfo();
            if (!TryGetValueControl(member, out var attribute)) return false;
            var binding = new ValueDropdownBinding(property, member, type);
            element = Create(binding, attribute, ObjectNames.NicifyVariableName(property.displayName));
            return true;
        }

        public static bool TryCreateReflection(object target, MemberInfo member, Action beforeWrite, Action afterWrite, out VisualElement element)
        {
            element = null;
            if (!TryGetValueControl(member, out var attribute)) return false;
            Type type;
            Func<object> read;
            Action<object> assign = null;
            if (member is FieldInfo field)
            {
                type = field.FieldType;
                read = () => field.GetValue(field.IsStatic ? null : target);
                if (!field.IsInitOnly && !field.IsLiteral && (field.IsStatic || target != null))
                    assign = value => field.SetValue(field.IsStatic ? null : target, value);
            }
            else if (member is PropertyInfo property && property.CanRead && property.GetIndexParameters().Length == 0 && property.IsDefined(typeof(ShowInInspectorAttribute), true))
            {
                type = property.PropertyType;
                read = () => property.GetValue(property.GetGetMethod(true).IsStatic ? null : target);
                if (property.CanWrite && (property.GetGetMethod(true).IsStatic || target != null))
                    assign = value => property.SetValue(property.GetSetMethod(true).IsStatic ? null : target, value);
            }
            else return false;
            var callback = member.GetCustomAttribute<OnValueChangedAttribute>();
            var callbacks = callback != null && target != null
                ? Drawers.OnValueChangedDrawer.FindCallbacks(target.GetType(), callback.MethodName, type)
                : Array.Empty<MethodInfo>();
            // Nonserialized CLR storage cannot itself participate in Undo. A setter can, however,
            // update Unity-serialized data on its owning object, which must be captured first.
            var undoOwner = attribute == null || IsPagedList(member) ? target as UnityEngine.Object : null;
            var binding = new ValueDropdownBinding(target, member, type, read, assign, () =>
            {
                beforeWrite?.Invoke();
                if (undoOwner) Undo.RecordObject(undoOwner, "Change " + member.Name);
            }, value =>
            {
                if (target is ISerializationCallbackReceiver receiver) receiver.OnBeforeSerialize();
                if (undoOwner)
                {
                    if (PrefabUtility.IsPartOfPrefabInstance(undoOwner)) PrefabUtility.RecordPrefabInstancePropertyModifications(undoOwner);
                    EditorUtility.SetDirty(undoOwner);
                }
                afterWrite?.Invoke();
                Drawers.OnValueChangedDrawer.InvokeCallbacks(target, callbacks, () => value);
            });
            element = Create(binding, attribute, ObjectNames.NicifyVariableName(member.Name));
            return true;
        }

        static VisualElement Create(ValueDropdownBinding binding, ValueDropdownAttribute attribute, string label)
        {
            if (attribute == null && InspectorTextPresentation.IsRequested(binding.Member))
                return InspectorTextPresentation.Draw(binding, label);
            if (binding.IsCollection) return new ValueDropdownCollectionElement(binding, attribute, label);
            if (attribute == null && binding.Member.GetCustomAttribute<CustomValueDrawerAttribute>() is { } custom)
                return new CustomValueDrawerElement(binding, -1, label, custom);
            if (attribute == null && NumericControlElement.IsRequested(binding.Member))
                return new NumericControlElement(binding, label);
            if (attribute == null && binding.Member.GetCustomAttribute<ProgressBarAttribute>() is { } bar)
                return new ProgressBarElement(binding, bar, label);
            if (attribute == null) return new EnumValueElement(binding, label);
            var field = new ValueDropdownElement(binding, attribute, () => -1, label);
            binding.Track(field);
            return field;
        }

        // edited receives a reflected field's own edits before they are written.
        public static VisualElement DefaultField(ValueDropdownBinding binding, int index, string label, Action<object> edited = null)
        {
            if (binding.SerializedObject != null)
            {
                var property = binding.FindProperty(index);
                if (property == null) return new Label("Property unavailable");
                VisualElement field = InternalAPIHelper.GetDrawerTypeForType(binding.ValueType, property.propertyType == SerializedPropertyType.ManagedReference) != null
                    ? new PropertyField(property, label)
                    : new AlchemyPropertyField(property, binding.ValueType, index >= 0, true) { Label = label };
                field.Bind(binding.SerializedObject);
                return field;
            }
            var reflected = new GenericField(binding.Read(0, index), binding.ValueType, label, true);
            reflected.OnValueChanged += value =>
            {
                edited?.Invoke(value);
                binding.Set(index, new[] { value });
            };
            return reflected;
        }

        public static void StyleLabel(VisualElement element, MemberInfo member)
        {
            var label = element.Q<Label>();
            if (label == null) return;
            var width = member.GetCustomAttribute<LabelWidthAttribute>();
            if (width == null) GUIHelper.ScheduleAdjustLabelWidth(element);
            else GUIHelper.SetMinAndCurrentWidth(label, width.Width);
        }
    }

    internal sealed class ValueDropdownElement : VisualElement, IValueDropdownLabel
    {
        sealed class DisplayField : BaseField<string>
        {
            public DisplayField(string label, Button input) : base(label, input)
            {
                AddToClassList("unity-base-field__aligned");
            }
        }

        readonly ValueDropdownBinding binding;
        readonly ValueDropdownAttribute attribute;
        readonly Func<int> index;
        readonly Button button;
        readonly DisplayField display;
        VisualElement original;
        object originalValue;
        HelpBox error;
        readonly Action<Exception> reportError;
        readonly bool adding;
        ValueDropdownPopup popup;
        string label;
        bool subscribed;

        // Collection rows pass reportError. Their collection shows their errors and refreshes them, so they do not subscribe to changes.
        public ValueDropdownElement(ValueDropdownBinding binding, ValueDropdownAttribute attribute, Func<int> index, string label, bool adding = false, Action<Exception> reportError = null)
        {
            this.binding = binding;
            this.attribute = attribute;
            this.index = index;
            this.label = label;
            this.adding = adding;
            this.reportError = reportError;
            button = new Button(Open);
            if (adding)
            {
                button.text = "Add from dropdown";
                Add(button);
            }
            else if (attribute.Mode == ValueDropdownMode.Replace)
            {
                display = new DisplayField(label, button);
                button.style.flexGrow = 1;
                Add(display);
                ValueDropdownGUI.StyleLabel(display, binding.Member);
            }
            else
            {
                var row = new VisualElement();
                row.style.flexDirection = FlexDirection.Row;
                original = CreateOriginal();
                row.Add(original);
                button.text = "▾";
                button.tooltip = "Select from available values";
                button.style.width = 24;
                row.Add(button);
                Add(row);
                // PropertyField creates its label after construction. Reflected fields do not support LabelWidth.
                var width = binding.Member.GetCustomAttribute<LabelWidthAttribute>();
                if (width != null && binding.SerializedObject != null) GUIHelper.ScheduleSetLabelWidth(original, width.Width);
            }
            RegisterCallback<AttachToPanelEvent>(_ =>
            {
                if (!subscribed && reportError == null) { binding.Changed += OnChanged; subscribed = true; }
                Refresh();
            });
            RegisterCallback<DetachFromPanelEvent>(_ =>
            {
                popup?.Close();
                if (subscribed) { binding.Changed -= OnChanged; subscribed = false; }
            });
            this.AddManipulator(new ContextualMenuManipulator(evt =>
            {
                if (Drawers.InspectorPresentation.IsContextMenuDisabled(evt.target as VisualElement)) return;
                var i = index();
                if (i >= -1 && binding.SerializedObject != null && binding.IsPrefabOverride(i))
                    evt.menu.AppendAction("Revert", _ =>
                    {
                        try { binding.Revert(i); }
                        catch (Exception exception) { ShowError(exception); }
                    }, binding.CanWrite && enabledInHierarchy ? DropdownMenuAction.Status.Normal : DropdownMenuAction.Status.Disabled);
            }));
        }

        VisualElement CreateOriginal()
        {
            var i = index();
            var field = ValueDropdownGUI.DefaultField(binding, i, label, value => originalValue = value);
            if (binding.SerializedObject == null) originalValue = binding.Read(0, i);
            field.style.flexGrow = 1;
            field.SetEnabled(binding.CanWrite && attribute.Mode != ValueDropdownMode.AppendReadOnly);
            return field;
        }

        public string Label
        {
            get => label;
            set
            {
                label = value;
                if (display != null) display.label = value;
                else if (original is AlchemyPropertyField field) field.Label = value;
                else if (original is PropertyField propertyField) propertyField.label = value;
                else if (original != null && original.Q<Label>() is Label originalLabel) originalLabel.text = value;
            }
        }

        void OnChanged()
        {
            popup?.Close();
            Refresh();
        }

        public void ResetBinding()
        {
            popup?.Close();
            if (error != null) error.style.display = DisplayStyle.None;
        }

        public void Refresh()
        {
            var i = index();
            if (i < -1) return;
            try
            {
                var canWrite = binding.CanWrite;
                button.SetEnabled(adding ? binding.CanResize : canWrite);
                if (original != null)
                {
                    // Reflected fields are not bound. Rebuild one when its value changed elsewhere, such as in the picker.
                    if (binding.SerializedObject == null && !Equals(originalValue, binding.Read(0, i)))
                    {
                        var replacement = CreateOriginal();
                        original.parent.Insert(original.parent.IndexOf(original), replacement);
                        original.RemoveFromHierarchy();
                        original = replacement;
                    }
                    original.SetEnabled(canWrite && attribute.Mode != ValueDropdownMode.AppendReadOnly);
                }
                if (display != null)
                {
                    button.text = binding.DisplayText(i, attribute) + "  ▾";
                    display.labelElement.style.unityFontStyleAndWeight = binding.IsPrefabOverride(i) ? FontStyle.Bold : FontStyle.Normal;
                }
                if (error != null) error.style.display = DisplayStyle.None;
            }
            catch (Exception exception) { ShowError(exception); }
        }

        void Open()
        {
            var i = index();
            if (i < -1 || !enabledInHierarchy || !button.enabledInHierarchy) return;
            try
            {
                popup?.Close();
                popup = null;
                if (error != null) error.style.display = DisplayStyle.None;
                var session = new ValueDropdownSession(binding, attribute, i, adding);
                // The session evaluated the provider again, so refresh the label shown for the current value.
                var current = session.CurrentChoice;
                if (!adding && display != null && current >= 0)
                {
                    binding.RememberLabel(i, session.Snapshot.Entries[current].Text);
                    Refresh();
                }
                popup = new ValueDropdownPopup(button, session, attribute, ShowError, () => popup = null);
                UnityEditor.PopupWindow.Show(button.worldBound, popup);
            }
            catch (Exception exception)
            {
                popup?.Close();
                popup = null;
                ShowError(exception);
            }
        }

        void ShowError(Exception exception)
        {
            if (reportError != null) { reportError(exception); return; }
            if (error == null) { error = new HelpBox(string.Empty, HelpBoxMessageType.Error); Add(error); }
            error.text = $"ValueDropdown ({attribute.ValuesGetter}): {exception.GetBaseException().Message}";
            error.style.display = DisplayStyle.Flex;
        }
    }

    internal sealed class ValueDropdownCollectionElement : VisualElement, IValueDropdownLabel
    {
        sealed class Row : VisualElement
        {
            public int Index;
            public ValueDropdownElement Dropdown;
        }

        readonly ValueDropdownBinding binding;
        readonly ValueDropdownAttribute attribute;
        readonly ListView list;
        readonly List<int> indices = new();
        readonly VisualElement footer;
        readonly Label countLabel;
        readonly ListDrawerSettingsAttribute drawer;
        readonly OnListViewChangedAttribute events;
        readonly int pageSize;
        readonly VisualElement pager;
        readonly Label pageNumber;
        readonly Button previousPage, nextPage;
        int page;
        int previousCount = -1;
        int PageOffset => page * pageSize;
        readonly HelpBox error;
        bool subscribed;
        bool refreshQueued;

        public ValueDropdownCollectionElement(ValueDropdownBinding binding, ValueDropdownAttribute attribute, string label)
        {
            this.binding = binding;
            this.attribute = attribute;
            var settings = GUIHelper.GetListViewSettings(binding.Member);
            drawer = settings as ListDrawerSettingsAttribute;
            pageSize = drawer?.ShowPaging == true ? drawer.NumberOfItemsPerPage : 0;
            events = pageSize > 0 ? binding.Member.GetCustomAttribute<OnListViewChangedAttribute>() : null;
            list = GUIHelper.CreateDefaultListView(label);
            // The items are local indices, not a bound collection, so the size field and default footer stay hidden.
            list.showBoundCollectionSize = false;
            list.showAddRemoveFooter = false;
#if UNITY_6000_0_OR_NEWER
            // The native commands resize itemsSource, which is a projection of the underlying collection.
            list.allowAdd = false;
            list.allowRemove = false;
#endif
            GUIHelper.ApplyListViewSettings(list, settings);
            list.viewDataKey = "alchemy-value-dropdown-" + binding.Key;
            list.virtualizationMethod = attribute?.Mode == ValueDropdownMode.Replace && attribute.ListMode != ValueDropdownListMode.AddOnly
                ? CollectionVirtualizationMethod.FixedHeight : CollectionVirtualizationMethod.DynamicHeight;
            list.fixedItemHeight = 24;
            list.style.maxHeight = 340;
            list.makeItem = () => new Row();
            list.bindItem = (element, i) => Bind((Row)element, i);
            list.unbindItem = (element, _) =>
            {
                var row = (Row)element;
                row.Index = -2;
                row.Dropdown?.ResetBinding();
                if (attribute?.Mode != ValueDropdownMode.Replace || attribute.ListMode == ValueDropdownListMode.AddOnly)
                {
                    element.Unbind();
                    row.Clear();
                    row.Dropdown = null;
                }
            };
            list.itemIndexChanged += (from, to) => Execute(() =>
            {
                binding.Move(PageOffset + from, PageOffset + to);
                if (pageSize != 0) QueueRefresh();
            });
            list.itemsSource = indices;
            if (events != null)
            {
#if UNITY_2022_1_OR_NEWER
                list.selectionChanged += items => NotifySelectedValues(events.OnSelectionChanged, items);
                list.itemsChosen += items => NotifySelectedValues(events.OnItemsChosen, items);
                list.selectedIndicesChanged += NotifySelectedIndices;
#else
                list.onSelectionChange += items => NotifySelectedValues(events.OnSelectionChanged, items);
                list.onItemsChosen += items => NotifySelectedValues(events.OnItemsChosen, items);
                list.onSelectedIndicesChange += NotifySelectedIndices;
#endif
            }
            GUIHelper.ApplyListDrawerControls(list, drawer, nativeFooter: false);
            countLabel = GUIHelper.CreateListDrawerHeader(list, drawer);
            Add(list);
            if (pageSize != 0)
            {
                pager = new VisualElement { name = "alchemy-list-pager" };
                pager.style.flexDirection = FlexDirection.Row;
                pager.style.justifyContent = Justify.FlexEnd;
                previousPage = new Button(() => SetPage(page - 1)) { text = "◀", tooltip = "Previous page" };
                nextPage = new Button(() => SetPage(page + 1)) { text = "▶", tooltip = "Next page" };
                pageNumber = new Label { name = "alchemy-list-page-number" };
                pager.Add(previousPage);
                pager.Add(pageNumber);
                pager.Add(nextPage);
                Add(pager);
                if (list.Q<Foldout>() is { } foldout)
                    foldout.RegisterValueChangedCallback(_ => RefreshPageControls(binding.Count));
            }
            if ((settings?.ShowAddRemoveFooter ?? true) && !(drawer?.IsReadOnly ?? false) &&
                !(drawer is { HideAddButton: true, HideRemoveButton: true }))
            {
                footer = new VisualElement();
                footer.style.flexDirection = FlexDirection.Row;
                if (!(drawer?.HideAddButton ?? false))
                {
                    VisualElement add = attribute != null && attribute.ListMode != ValueDropdownListMode.ElementsOnly
                        ? new ValueDropdownElement(binding, attribute, () => -1, label, true)
                        : new Button(() => Execute(binding.AppendDefault)) { text = "+" };
                    footer.Add(add);
                }
                if (!(drawer?.HideRemoveButton ?? false))
                {
                    footer.Add(new Button(() => Execute(RemoveSelected)) { text = "Remove selected" });
                }
                Add(footer);
            }
            error = new HelpBox(string.Empty, HelpBoxMessageType.Error);
            error.style.display = DisplayStyle.None;
            Add(error);
            RegisterCallback<AttachToPanelEvent>(_ =>
            {
                if (!subscribed)
                {
                    binding.Changed += OnBindingChanged;
                    if (pageSize > 0 && binding.SerializedObject == null) Undo.undoRedoPerformed += QueueRefresh;
                    subscribed = true;
                }
                Refresh();
            });
            RegisterCallback<DetachFromPanelEvent>(_ =>
            {
                if (subscribed)
                {
                    binding.Changed -= OnBindingChanged;
                    if (pageSize > 0 && binding.SerializedObject == null) Undo.undoRedoPerformed -= QueueRefresh;
                    subscribed = false;
                }
            });
            binding.Track(this);
            if (pageSize != 0) Refresh();
        }

        public string Label { get => list.headerTitle; set => GUIHelper.SetListTitle(list, value); }

        void NotifySelectedIndices(IEnumerable<int> selected)
        {
            if (events.OnSelectedIndicesChanged == null) return;
            var global = new List<int>();
            foreach (int index in selected) global.Add(PageOffset + index);
            for (int t = 0; t < binding.TargetCount; t++)
                ReflectionHelper.Invoke(binding.Owner(t), events.OnSelectedIndicesChanged, new object[] { global });
        }

        void NotifySelectedValues(string method, IEnumerable<object> items)
        {
            if (method == null) return;
            for (int t = 0; t < binding.TargetCount; t++)
            {
                var values = new List<object>();
                foreach (int global in items)
                    if (global >= 0 && global < binding.Count) values.Add(binding.Read(t, global));
                ReflectionHelper.Invoke(binding.Owner(t), method, new object[] { values });
            }
        }

        internal void SetPage(int index)
        {
            if (pageSize == 0) return;
            list.ClearSelection();
            page = Mathf.Clamp(index, 0, LastPage(binding.Count));
            Refresh();
            if (list.panel != null && indices.Count > 0) list.ScrollToItem(0);
        }

        int LastPage(int count) => Math.Max(0, count - 1) / pageSize;

        void RefreshPageControls(int count)
        {
            int last = LastPage(count);
            pageNumber.text = (page + 1) + " / " + (last + 1);
            previousPage.SetEnabled(page > 0);
            nextPage.SetEnabled(page < last);
            pager.style.display = last > 0 && list.Q<Foldout>()?.value != false ? DisplayStyle.Flex : DisplayStyle.None;
        }

        internal void RemoveSelected()
        {
            var selected = new List<int>(list.selectedIndices);
            if (selected.Count == 0) return;
            for (int i = 0; i < selected.Count; i++) selected[i] += PageOffset;
            binding.Remove(selected.ToArray());
            // Selection is by index; do not let it move onto the elements that shift into place.
            list.ClearSelection();
        }

        void Bind(Row row, int index)
        {
            index += PageOffset;
            row.Index = index;
            var label = string.IsNullOrEmpty(drawer?.ListElementLabelName) ? "Element " + index :
                GUIHelper.GetListElementLabel(binding.Read(0, index), drawer.ListElementLabelName, "Element " + index);
            if (attribute == null || attribute.ListMode == ValueDropdownListMode.AddOnly)
            {
                row.Clear();
                var custom = binding.Member.GetCustomAttribute<CustomValueDrawerAttribute>();
                VisualElement field = custom != null && attribute == null
                    ? new CustomValueDrawerElement(binding, index, label, custom)
                    : ValueDropdownGUI.DefaultField(binding, index, label);
                if ((events?.OnItemChanged != null || !string.IsNullOrEmpty(drawer?.ListElementLabelName)) &&
                    binding.FindProperty(index) is { } property)
                {
                    field.TrackPropertyValue(property, _ =>
                    {
                        if (row.Index != index || index >= binding.Count) return;
                        if (!string.IsNullOrEmpty(drawer?.ListElementLabelName))
                        {
                            string text = GUIHelper.GetListElementLabel(binding.Read(0, index), drawer.ListElementLabelName, "Element " + index);
                            if (field is PropertyField unityField) unityField.label = text;
                            else if (field is AlchemyPropertyField alchemyField) alchemyField.Label = text;
                        }
                        if (events?.OnItemChanged != null)
                            for (int t = 0; t < binding.TargetCount; t++)
                                ReflectionHelper.Invoke(binding.Owner(t), events.OnItemChanged, new object[] { index, binding.Read(t, index) });
                    });
                }
                row.Add(field);
            }
            else
            {
                if (row.Dropdown == null || attribute.Mode != ValueDropdownMode.Replace)
                {
                    row.Clear();
                    row.Dropdown = new ValueDropdownElement(binding, attribute, () => row.Index, label, reportError: ShowError);
                    row.Add(row.Dropdown);
                }
                row.Dropdown.Label = label;
                row.Dropdown.Refresh();
            }
            if (drawer?.ShowIndexLabels == true) GUIHelper.ShowListIndex(row, index);
        }

        void OnBindingChanged()
        {
            // Serialized rows follow their own property bindings. Rebuilding the page on each
            // keystroke would replace the focused text field and interrupt editing.
            if (attribute == null && binding.SerializedObject != null && binding.Count == previousCount) return;
            QueueRefresh();
        }

        void QueueRefresh()
        {
            if (refreshQueued) return;
            refreshQueued = true;
            schedule.Execute(() => { refreshQueued = false; if (panel != null) Refresh(); });
        }

        void Refresh()
        {
            Execute(() =>
            {
                var count = binding.Count;
                if (previousCount >= 0 && previousCount != count && events?.OnItemsSourceChanged != null)
                    for (int t = 0; t < binding.TargetCount; t++) ReflectionHelper.Invoke(binding.Owner(t), events.OnItemsSourceChanged);
                previousCount = count;
                if (countLabel != null) countLabel.text = count.ToString();
                if (pageSize != 0)
                {
                    page = Math.Min(page, LastPage(count));
                    RefreshPageControls(count);
                }
                int visible = pageSize == 0 ? count : Math.Min(pageSize, count - PageOffset);
                // Unity reorders this view's temporary source while dragging. Keep it independent of the stored list.
                if (indices.Count != visible || pageSize > 0)
                {
                    indices.Clear();
                    for (int i = 0; i < visible; i++) indices.Add(PageOffset + i);
                }
                list.SetEnabled(binding.CanWrite);
                footer?.SetEnabled(binding.CanResize);
                list.RefreshItems();
            });
        }

        void ShowError(Exception exception)
        {
            error.text = exception.GetBaseException().Message;
            error.style.display = DisplayStyle.Flex;
        }

        void Execute(Action action)
        {
            // Clear first: rows refreshed by the action report their errors here.
            error.style.display = DisplayStyle.None;
            try { action(); }
            catch (Exception exception) { ShowError(exception); }
        }
    }
}
