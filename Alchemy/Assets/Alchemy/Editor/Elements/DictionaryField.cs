using System;
using System.Collections;
using System.Collections.Generic;
using Alchemy.Inspector;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Alchemy.Editor.Elements
{
    public sealed class DictionaryField : HashMapFieldBase
    {
        readonly IDictionary dictionary;
        readonly Type keyType;
        readonly Type valueType;
        readonly Type pairType;
        readonly DictionaryDrawerSettingsAttribute settings;
        readonly Dictionary<object, bool> expandedEntries;

        public DictionaryField(object collection, string label) : this(collection, label, null) { }

        public DictionaryField(object collection, string label, DictionaryDrawerSettingsAttribute settings)
            : this(collection, label, settings, null) { }

        internal DictionaryField(object collection, string label, DictionaryDrawerSettingsAttribute settings, Dictionary<object, bool> expandedEntries)
            : base(collection, label, true, settings?.IsReadOnly == true || collection == null)
        {
            this.settings = settings;
            if (settings != null && settings.DisplayMode != DictionaryDisplayOptions.OneLine)
                this.expandedEntries = expandedEntries ?? new Dictionary<object, bool>();
            dictionary = (IDictionary)collection;
            if (dictionary != null)
            {
                Type type = FindDictionaryType(collection.GetType());
                if (type == null) throw new ArgumentException("Expected a Dictionary<TKey, TValue>.", nameof(collection));
                keyType = type.GetGenericArguments()[0];
                valueType = type.GetGenericArguments()[1];
                pairType = typeof(KeyValuePair<,>).MakeGenericType(keyType, valueType);
                if (settings?.DisplayMode == DictionaryDisplayOptions.OneLine)
                {
                    var header = new VisualElement { name = "dictionary-column-labels", style = { flexDirection = FlexDirection.Row } };
                    var key = new Label(settings.KeyLabel);
                    SetColumnWidth(key, settings.KeyColumnWidth);
                    header.Add(key);
                    header.Add(new Label(settings.ValueLabel));
                    this.Q<Foldout>().Insert(0, header);
                }
            }
            Rebuild();
        }

        internal static Type FindDictionaryType(Type type)
        {
            for (; type != null; type = type.BaseType)
            {
                if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Dictionary<,>)) return type;
            }
            return null;
        }

        static void SetColumnWidth(VisualElement element, float width)
        {
            element.style.width = Mathf.Max(0, width);
            element.style.maxWidth = Length.Percent(80);
            element.style.minWidth = 0;
            element.style.flexShrink = 0;
        }

        public override string CollectionTypeName => "Dictionary";

        public override bool CheckElement(object element)
        {
            var key = ReadKey(element);
            return key == null || key is string text && text.Length == 0 || dictionary.Contains(key);
        }

        static object NewEntryPart(Type type) => type.IsAbstract || type.IsInterface ||
            !type.IsValueType && type != typeof(string) && !TypeHelper.HasDefaultConstructor(type)
            ? null : TypeHelper.CreateDefaultInstance(type);

        public override object CreateElement() => Activator.CreateInstance(pairType,
            NewEntryPart(keyType), NewEntryPart(valueType));

        public override void AddElement(object element) => dictionary.Add(ReadKey(element), ReadValue(element));

        public override bool RemoveElement(object element)
        {
            var key = ReadKey(element);
            if (!dictionary.Contains(key)) return false;
            dictionary.Remove(key);
            expandedEntries?.Remove(key);
            return true;
        }

        public override void ClearElements()
        {
            dictionary.Clear();
            expandedEntries?.Clear();
        }

        public override HashMapItemBase CreateItem(object collection, object elementObj, string label) =>
            new Item(collection, elementObj, settings, NotifyBeforeChange, expandedEntries);

        static object ReadKey(object item) => ReflectionHelper.GetPropertyValue(item, item.GetType(), "Key");
        static object ReadValue(object item) => ReflectionHelper.GetPropertyValue(item, item.GetType(), "Value");

        public sealed class Item : HashMapItemBase
        {
            readonly IDictionary dictionary;
            readonly Type pairType;
            readonly Type keyType;
            readonly Action beforeChange;
            readonly DictionaryDrawerSettingsAttribute settings;
            readonly VisualElement keyHost = new();
            readonly Button removeButton;
            readonly Foldout foldout;
            readonly Dictionary<object, bool> expandedEntries;
            object key;
            object value;
            bool existing;

            public Item(object collection, object keyValuePair) : this(collection, keyValuePair, null, null, null) { }

            internal Item(object collection, object keyValuePair, DictionaryDrawerSettingsAttribute settings, Action beforeChange, Dictionary<object, bool> expandedEntries)
            {
                this.settings = settings;
                this.beforeChange = beforeChange;
                this.expandedEntries = expandedEntries;
                dictionary = (IDictionary)collection;
                pairType = keyValuePair.GetType();
                keyType = pairType.GetGenericArguments()[0];
                key = ReadKey(keyValuePair);
                value = ReadValue(keyValuePair);

                var box = new Box { style = { marginBottom = 3.5f, marginRight = -2f, flexDirection = FlexDirection.Row } };
                var fields = new VisualElement { style = { flexGrow = 1, minWidth = 0 } };
                box.Add(fields);
                bool oneLine = settings?.DisplayMode == DictionaryDisplayOptions.OneLine;
                if (oneLine)
                {
                    fields.style.flexDirection = FlexDirection.Row;
                    SetColumnWidth(keyHost, settings.KeyColumnWidth);
                }
                if (settings != null && !oneLine)
                {
                    foldout = new Foldout { text = key?.ToString() ?? settings.KeyLabel, value = true };
                    fields.Add(foldout);
                    fields = foldout;
                }

                keyHost.name = "dictionary-key";
                fields.Add(keyHost);
                BuildKeyInput();
                var valueField = new GenericField(value, pairType.GetGenericArguments()[1], oneLine ? null : settings?.ValueLabel ?? "Value")
                {
                    name = "dictionary-value", style = { minWidth = 0, flexGrow = 1 }
                };
                valueField.OnValueChanged += SetValue;
                fields.Add(valueField);

                removeButton = new Button(() => OnClose?.Invoke())
                {
                    name = "dictionary-remove", text = "X", style = { width = EditorGUIUtility.singleLineHeight, height = EditorGUIUtility.singleLineHeight }
                };
                box.Add(removeButton);
                Add(box);
            }

            void BuildKeyInput()
            {
                keyHost.Clear();
                string label = settings?.DisplayMode == DictionaryDisplayOptions.OneLine ? null : settings?.KeyLabel ?? "Key";
                var field = new GenericField(key, keyType, label, existing);
                field.OnValueChanged += SetKey;
                keyHost.Add(field);
            }

            public override object Value => Activator.CreateInstance(pairType, key, value);

            public override void Lock()
            {
                existing = true;
                bool editableKey = settings != null && !settings.IsReadOnly && (keyType.IsValueType || keyType == typeof(string));
                if (editableKey) BuildKeyInput();
                else keyHost.SetEnabled(false);
                if (settings?.IsReadOnly == true) removeButton.RemoveFromHierarchy();
                if (foldout != null)
                {
                    bool defaultState = settings.DisplayMode == DictionaryDisplayOptions.ExpandedFoldout ||
                        settings.DisplayMode == DictionaryDisplayOptions.Foldout && AlchemySettings.GetOrCreateSettings().ExpandFoldoutGroupsByDefault;
                    foldout.SetValueWithoutNotify(expandedEntries.TryGetValue(key, out bool expanded) ? expanded : defaultState);
                    foldout.RegisterValueChangedCallback(evt =>
                    {
                        if (evt.target == foldout) expandedEntries[key] = evt.newValue;
                    });
                }
            }

            void SetKey(object newKey)
            {
                if (existing)
                {
                    if (Equals(key, newKey)) return;
                    if (newKey == null || newKey is string text && text.Length == 0 || dictionary.Contains(newKey))
                    {
                        BuildKeyInput();
                        keyHost.Add(new HelpBox("Choose a nonempty, unique key.", HelpBoxMessageType.Warning));
                        return;
                    }
                    keyHost.Q<HelpBox>()?.RemoveFromHierarchy();
                    beforeChange?.Invoke();
                    dictionary.Add(newKey, value);
                    dictionary.Remove(key);
                    if (expandedEntries != null && expandedEntries.TryGetValue(key, out bool expanded))
                    {
                        expandedEntries.Remove(key);
                        expandedEntries[newKey] = expanded;
                    }
                }
                key = newKey;
                if (foldout != null) foldout.text = key?.ToString() ?? settings.KeyLabel;
                OnValueChanged?.Invoke(Value);
            }

            void SetValue(object newValue)
            {
                if (existing)
                {
                    beforeChange?.Invoke();
                    dictionary[key] = newValue;
                }
                value = newValue;
                OnValueChanged?.Invoke(Value);
            }
        }
    }
}
