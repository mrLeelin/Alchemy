using System;
using System.Linq;
using System.Reflection;
using Alchemy.Inspector;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Alchemy.Editor.Elements
{
    internal sealed class CustomValueDrawerElement : IMGUIContainer, IValueDropdownLabel
    {
        public string Label { get; set; }

        internal CustomValueDrawerElement(ValueDropdownBinding binding, int index, string label, CustomValueDrawerAttribute attribute)
        {
            Label = label;
            var ownerType = binding.Owner(0)?.GetType() ?? binding.Member.DeclaringType;
            var method = ReflectionHelper.GetAllMethodsIncludingBaseNonPublic(ownerType).FirstOrDefault(candidate =>
            {
                if (candidate.Name != attribute.Action || candidate.IsGenericMethod || candidate.ReturnType != binding.ValueType) return false;
                var args = candidate.GetParameters();
                return (args.Length == 1 || args.Length == 2 && args[1].ParameterType == typeof(GUIContent)) &&
                    args[0].ParameterType == binding.ValueType;
            });
            bool hasLabel = method?.GetParameters().Length == 2;
            object[] args = new object[hasLabel ? 2 : 1];
            var guiLabel = new GUIContent();
            onGUIHandler = () =>
            {
                if (method == null)
                {
                    EditorGUILayout.HelpBox($"Expected {binding.ValueType.Name} {attribute.Action}({binding.ValueType.Name} value[, GUIContent label]).", MessageType.Error);
                    return;
                }
                if (index >= 0 && index >= binding.Count) return;
                var value = binding.Read(0, index);
                bool previousMixed = EditorGUI.showMixedValue;
                using var check = new EditorGUI.ChangeCheckScope();
                using var disabled = new EditorGUI.DisabledScope(!binding.CanWrite || !enabledInHierarchy);
                try
                {
                    EditorGUI.showMixedValue = binding.IsMixed(index);
                    args[0] = value;
                    guiLabel.text = Label;
                    if (hasLabel) args[1] = string.IsNullOrEmpty(Label) ? GUIContent.none : guiLabel;
                    var result = method.Invoke(method.IsStatic ? null : binding.Owner(0), args);
                    if (check.changed && binding.CanWrite && enabledInHierarchy)
                        binding.Set(index, Enumerable.Repeat(result, binding.TargetCount).ToArray());
                }
                catch (TargetInvocationException ex) when (ex.InnerException is ExitGUIException)
                {
                    throw ex.InnerException;
                }
                finally { EditorGUI.showMixedValue = previousMixed; }
            };
        }
    }
}
