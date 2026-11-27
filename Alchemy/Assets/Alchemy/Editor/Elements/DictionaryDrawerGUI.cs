using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Alchemy.Inspector;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Alchemy.Editor.Elements
{
    internal static class DictionaryDrawerGUI
    {
        public static bool TryCreateSerialized(SerializedProperty property, Type type, MemberInfo member, out VisualElement element)
        {
            element = null;
            if (DictionaryField.FindDictionaryType(type) == null) return false;
            member ??= property.GetFieldInfo();
            var settings = member?.GetCustomAttribute<DictionaryDrawerSettingsAttribute>();
            if (settings == null || !typeof(ISerializationCallbackReceiver).IsAssignableFrom(type)) return false;

            // A callback-backed Dictionary subclass has a normal Unity property holding its keys/values.
            // Edit the dictionary through its public API so custom storage and its comparer stay intact.
            var serializedObject = property.serializedObject;
            var owner = serializedObject.targetObject;
            string path = property.propertyPath;
            var container = new VisualElement();
            var expandedEntries = new Dictionary<object, bool>();
            void Refresh()
            {
                container.Clear();
                var backing = serializedObject.FindProperty(path);
                if (backing == null || backing.GetValue<object>() is not IDictionary dictionary) return;
                var label = member.GetCustomAttribute<LabelTextAttribute>()?.Text ?? backing.displayName;
                var field = new DictionaryField(dictionary, label, settings, expandedEntries);
                field.BeforeCollectionChange += () => Undo.RegisterCompleteObjectUndo(owner, "Edit " + backing.displayName);
                field.OnValueChanged += _ =>
                {
                    ((ISerializationCallbackReceiver)dictionary).OnBeforeSerialize();
                    MarkChanged(owner);
                    serializedObject.UpdateIfRequiredOrScript();
                };
                container.Add(field);
            }
            Refresh();
            container.SetEnabled(!serializedObject.isEditingMultipleObjects);
            container.TrackPropertyValue(property, _ => Refresh());
            element = container;
            return true;
        }

        public static bool TryCreateReflection(object target, MemberInfo member, Action beforeWrite, Action afterWrite, ref Dictionary<object, bool> entryState, out VisualElement element)
        {
            element = null;
            var settings = member.GetCustomAttribute<DictionaryDrawerSettingsAttribute>();
            if (settings == null) return false;

            Type type;
            Func<object> read;
            Action<object> assign = null;
            switch (member)
            {
                case FieldInfo field when field.IsStatic || target != null:
                    type = field.FieldType;
                    read = () => field.GetValue(target);
                    if (!field.IsInitOnly) assign = value => field.SetValue(target, value);
                    break;
                case PropertyInfo property when property.CanRead && property.GetIndexParameters().Length == 0 &&
                                                property.IsDefined(typeof(ShowInInspectorAttribute), true) && (property.GetMethod.IsStatic || target != null):
                    type = property.PropertyType;
                    read = () => property.GetValue(target);
                    if (property.CanWrite) assign = value => property.SetValue(target, value);
                    break;
                default: return false;
            }

            object current = read();
            if (DictionaryField.FindDictionaryType(current?.GetType() ?? type) == null) return false;
            string label = member.GetCustomAttribute<LabelTextAttribute>()?.Text ?? ObjectNames.NicifyVariableName(member.Name);
            var container = new VisualElement();
            var expandedEntries = entryState ??= new Dictionary<object, bool>();
            void BeforeWrite()
            {
                beforeWrite?.Invoke();
                if (target is UnityEngine.Object owner) Undo.RegisterCompleteObjectUndo(owner, "Edit " + label);
            }
            void AfterWrite()
            {
                if (target is ISerializationCallbackReceiver receiver) receiver.OnBeforeSerialize();
                if (target is UnityEngine.Object owner) MarkChanged(owner);
                afterWrite?.Invoke();
            }
            void Refresh()
            {
                container.Clear();
                if (read() is IDictionary dictionary)
                {
                    var field = new DictionaryField(dictionary, label, settings, expandedEntries);
                    field.BeforeCollectionChange += BeforeWrite;
                    field.OnValueChanged += _ =>
                    {
                        assign?.Invoke(dictionary);
                        AfterWrite();
                    };
                    // A computed getter can return a fresh dictionary. Don't offer to edit a discarded copy.
                    field.SetEnabled(assign != null || ReferenceEquals(dictionary, read()));
                    container.Add(field);
                }
                else
                {
                    container.Add(new Label(label + " (Null)"));
                    if (assign != null && !settings.IsReadOnly && TypeHelper.HasDefaultConstructor(type))
                    {
                        container.Add(new Button(() =>
                        {
                            BeforeWrite();
                            assign(Activator.CreateInstance(type));
                            AfterWrite();
                            Refresh();
                        }) { text = "Create..." });
                    }
                }
            }
            Refresh();
            void RefreshAfterUndo() => container.schedule.Execute(Refresh);
            container.RegisterCallback<AttachToPanelEvent>(_ => Undo.undoRedoPerformed += RefreshAfterUndo);
            container.RegisterCallback<DetachFromPanelEvent>(_ => Undo.undoRedoPerformed -= RefreshAfterUndo);
            element = container;
            return true;
        }

        static void MarkChanged(UnityEngine.Object owner)
        {
            EditorUtility.SetDirty(owner);
            if (PrefabUtility.IsPartOfPrefabInstance(owner)) PrefabUtility.RecordPrefabInstancePropertyModifications(owner);
        }
    }
}
