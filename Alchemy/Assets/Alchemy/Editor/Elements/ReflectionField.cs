using System;
using System.Collections.Generic;
using System.Reflection;
using Alchemy.Inspector;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Alchemy.Editor.Elements
{
    public sealed class ReflectionField : VisualElement
    {
        Dictionary<object, bool> dictionaryEntryState;
        public ReflectionField(object target, MemberInfo memberInfo)
        {
            Rebuild(target, memberInfo);
        }

        public void Rebuild(object target, MemberInfo memberInfo)
        {
            Clear();

            if (TableMatrixField.TryCreate(target, memberInfo, () => OnBeforeValueChange?.Invoke(target),
                () => OnValueChanged?.Invoke(target), out var matrix))
            {
                Add(matrix);
                return;
            }

            if (memberInfo is MethodInfo methodInfo)
            {
                if (methodInfo.HasCustomAttribute<ButtonAttribute>())
                {
                    var button = new MethodButton(target, methodInfo);
                    if (methodInfo.TryGetCustomAttribute(out LabelTextAttribute labelText))
                    {
                        button.SetLabelText(labelText.Text);
                    }
                    Add(button);
                }
                return;
            }

            if (Drawers.InspectorTypePicker.TryCreate(target, memberInfo, chosen =>
            {
                if (target is UnityEngine.Object owner) UnityEditor.Undo.RecordObject(owner, "Select type");
                OnBeforeValueChange?.Invoke(target);
                if (memberInfo is FieldInfo field) field.SetValue(target, chosen);
                else ((PropertyInfo)memberInfo).SetValue(target, chosen);
                if (target is UnityEngine.Object changed) UnityEditor.EditorUtility.SetDirty(changed);
                OnValueChanged?.Invoke(target);
            }, out var picker))
            {
                Add(picker);
                return;
            }

            if (ValueDropdownGUI.TryCreateReflection(target, memberInfo,
                () => OnBeforeValueChange?.Invoke(target),
                () => OnValueChanged?.Invoke(target), out var dropdown))
            {
                Add(dropdown);
                return;
            }

            if (DictionaryDrawerGUI.TryCreateReflection(target, memberInfo,
                () => OnBeforeValueChange?.Invoke(target),
                () => OnValueChanged?.Invoke(target), ref dictionaryEntryState, out var dictionary))
            {
                Add(dictionary);
                return;
            }

            object value;
            GenericField element;
            switch (memberInfo)
            {
                default: return;
                case FieldInfo fieldInfo:
                    value = fieldInfo.IsStatic ? fieldInfo.GetValue(null) : target == null ? TypeHelper.GetDefaultValue(fieldInfo.FieldType) : fieldInfo.GetValue(target);
                    var fieldType = target == null ? fieldInfo.FieldType : fieldInfo.GetValue(target)?.GetType() ?? fieldInfo.FieldType;
                    element = new GenericField(value, fieldType, ObjectNames.NicifyVariableName(memberInfo.Name), true, memberInfo);
                    element.OnValueChanged += x =>
                    {
                        OnBeforeValueChange?.Invoke(target);
                        fieldInfo.SetValue(target, x);

                        // Force serialization
                        if (target is ISerializationCallbackReceiver receiver)
                        {
                            receiver.OnBeforeSerialize();
                        }

                        OnValueChanged?.Invoke(target);
                    };
                    break;
                case PropertyInfo propertyInfo:
                    if (!propertyInfo.HasCustomAttribute<ShowInInspectorAttribute>()) return;
                    if (!propertyInfo.CanRead) return;

                    value = propertyInfo.GetMethod.IsStatic ? propertyInfo.GetValue(null) : target == null ? TypeHelper.GetDefaultValue(propertyInfo.PropertyType) : propertyInfo.GetValue(target);
                    var propertyType = target == null ? propertyInfo.PropertyType : propertyInfo.GetValue(target)?.GetType() ?? propertyInfo.PropertyType;
                    element = new GenericField(value, propertyType, ObjectNames.NicifyVariableName(memberInfo.Name), true, memberInfo);
                    element.OnValueChanged += x =>
                    {
                        OnBeforeValueChange?.Invoke(target);
                        if (propertyInfo.CanWrite) propertyInfo.SetValue(target, x);

                        // Force serialization
                        if (target is ISerializationCallbackReceiver receiver)
                        {
                            receiver.OnBeforeSerialize();
                        }

                        OnValueChanged?.Invoke(target);
                    };
                    if (!propertyInfo.CanWrite && propertyInfo.IsDefined(typeof(EnableGUIAttribute), true))
                    {
                        // A getter can expose a focusable/copyable value without gaining a setter.
                        var inputs = element.Query(className: "unity-base-text-field").ToList();
                        foreach (var input in inputs)
                            if (input.GetType().GetProperty("isReadOnly") is { CanWrite: true } readOnly)
                                readOnly.SetValue(input, true);
                    }
                    else element.SetEnabled(propertyInfo.CanWrite);
                    break;
            }

            Add(element);
        }

        public event Action<object> OnBeforeValueChange;
        public event Action<object> OnValueChanged;
    }
}
