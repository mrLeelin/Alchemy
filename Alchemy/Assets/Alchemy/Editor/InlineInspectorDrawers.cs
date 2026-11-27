using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Alchemy.Editor.Elements;
using Alchemy.Inspector;
using UnityEditor;
using UnityEngine.UIElements;

namespace Alchemy.Editor.Drawers
{
    internal static class InlineEditorCondition
    {
        public static void Wrap(IEnumerable<Attribute> attributes, VisualElement field)
        {
            bool hide = false, show = false, disable = false;
            foreach (var attribute in attributes)
            {
                hide |= attribute is HideInInlineEditorsAttribute;
                show |= attribute is ShowInInlineEditorsAttribute;
                disable |= attribute is DisableInInlineEditorsAttribute;
            }
            if ((!hide && !show && !disable) || field.parent == null) return;
            // A separate container lets member conditions and prefab restrictions retain their own state.
            var parent = field.parent;
            var row = new VisualElement { name = "inline-editor-condition", style = { flexGrow = 1 } };
            parent.Insert(parent.IndexOf(field), row);
            row.Add(field);
            void Refresh()
            {
                bool inline = row.GetFirstAncestorOfType<InlineEditorObjectField>() != null;
                row.style.display = (hide && inline || show && !inline) ? DisplayStyle.None : DisplayStyle.Flex;
                row.SetEnabled(!disable || !inline);
            }
            row.RegisterCallback<AttachToPanelEvent>(_ => Refresh());
            Refresh();
        }
    }

    [CustomAttributeDrawer(typeof(InlineButtonAttribute))]
    public sealed class InlineButtonDrawer : AlchemyAttributeDrawer
    {
        public override void OnCreateElement()
        {
            var attribute = (InlineButtonAttribute)Attribute;
            var targetType = Target?.GetType() ?? MemberInfo.DeclaringType;
            var method = ReflectionHelper.GetAllMethodsIncludingBaseNonPublic(targetType)
                .FirstOrDefault(m => m.Name == attribute.Action && !m.ContainsGenericParameters && m.GetParameters().Length == 0);
            var label = attribute.Label ?? ObjectNames.NicifyVariableName(attribute.Action);
            var control = new Button { text = label };
            var row = TargetElement;
            row.style.flexDirection = FlexDirection.Row;
            if (row.childCount > 0)
            {
                row[0].style.flexGrow = 1;
                row[0].style.flexShrink = 1;
                row[0].style.minWidth = 0;
            }
            control.style.flexShrink = 0;
            row.Add(control);
            var serialized = SerializedObject;
            bool root = serialized != null && ReferenceEquals(Target, serialized.targetObject);
            object[] owners = root ? serialized.targetObjects : new[] { Target };
            if (method == null || targetType.IsValueType || (!root && serialized?.isEditingMultipleObjects == true))
            {
                control.SetEnabled(false);
                control.tooltip = "This button requires a parameterless method on an editable reference-type owner.";
                return;
            }
            control.clicked += () =>
            {
                serialized?.ApplyModifiedProperties();
                if (serialized != null) Undo.RecordObjects(serialized.targetObjects, label);
                if (method.IsStatic) method.Invoke(null, null);
                else foreach (var owner in owners) method.Invoke(owner, null);
                if (serialized == null) return;
                foreach (var obj in serialized.targetObjects)
                {
                    EditorUtility.SetDirty(obj);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
                }
                serialized.UpdateIfRequiredOrScript();
            };
            if (!string.IsNullOrEmpty(attribute.ShowIf))
            {
                var condition = new ShowIfAttribute(attribute.ShowIf);
                void Refresh()
                {
                    bool visible = owners.All(owner => ReflectionHelper.TryEvaluateCondition(owner, condition, out var matches, out _) && matches);
                    control.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
                }
                Refresh();
                control.schedule.Execute(Refresh).Every(100);
            }
        }
    }
}
