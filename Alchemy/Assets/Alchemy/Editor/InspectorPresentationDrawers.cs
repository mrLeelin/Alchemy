using System;
using System.Linq;
using System.Reflection;
using Alchemy.Editor.Elements;
using Alchemy.Inspector;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Alchemy.Editor.Drawers
{
    internal static class InspectorPresentation
    {
        internal static void BindText(VisualElement element, object owner, string text, Action<string> set)
        {
            if (string.IsNullOrEmpty(text) || text[0] != '$' || owner == null) { set(text ?? string.Empty); return; }
            var getter = ReflectionHelper.GetNamedValueGetter(owner.GetType(), text.Substring(1));
            if (getter == null) { set(text); return; }
            void Update() => set(getter(owner)?.ToString() ?? string.Empty);
            Update();
            element.schedule.Execute(Update).Every(200);
        }

        internal static MethodInfo ActionMethod(object owner, string name)
        {
            if (owner == null || string.IsNullOrEmpty(name)) return null;
            return ReflectionHelper.GetAllMethodsIncludingBaseNonPublic(owner.GetType()).FirstOrDefault(m =>
                m.Name == name && !m.ContainsGenericParameters && m.ReturnType == typeof(void) && m.GetParameters().Length == 0);
        }

        internal static VisualElement Callback(object target, string name)
        {
            var method = ActionMethod(target, name);
            if (method == null) return new HelpBox($"Expected a parameterless void method named '{name}'.", HelpBoxMessageType.Error);
            return new IMGUIContainer(() => method.Invoke(target, null));
        }

        internal static VisualElement InsertWrapper(VisualElement element)
        {
            var parent = element.parent;
            var group = new VisualElement();
            parent.Insert(parent.IndexOf(element), group);
            group.Add(element);
            return group;
        }

        internal static bool IsContextMenuDisabled(VisualElement origin)
        {
            bool row = false;
            for (var ancestor = origin; ancestor != null; ancestor = ancestor.parent)
            {
                row |= ancestor.ClassListContains("unity-collection-view__item");
                if (ancestor.ClassListContains(row ? "alchemy-no-row-menu" : "alchemy-no-member-menu")) return true;
            }
            return false;
        }
    }

    [CustomAttributeDrawer(typeof(CustomContextMenuAttribute))]
    public sealed class CustomContextMenuDrawer : AlchemyAttributeDrawer
    {
        public override void OnCreateElement()
        {
            var item = (CustomContextMenuAttribute)Attribute;
            var method = InspectorPresentation.ActionMethod(Target, item.Action);
            string path = item.MenuItem;
            InspectorPresentation.BindText(TargetElement, Target, item.MenuItem, value => path = value);
            TargetElement.AddManipulator(new ContextualMenuManipulator(evt =>
            {
                if (InspectorPresentation.IsContextMenuDisabled(evt.target as VisualElement)) return;
                evt.menu.AppendAction(path, _ =>
                {
                    var root = SerializedObject?.targetObject;
                    if (root != null) Undo.RecordObject(root, path);
                    method.Invoke(Target, null);
                    if (root != null) EditorUtility.SetDirty(root);
                    SerializedObject?.UpdateIfRequiredOrScript();
                }, method != null && (SerializedObject == null || !SerializedObject.isEditingMultipleObjects)
                    ? DropdownMenuAction.Status.Normal : DropdownMenuAction.Status.Disabled);
            }));
        }
    }

    [CustomAttributeDrawer(typeof(DisableContextMenuAttribute))]
    public sealed class DisableContextMenuDrawer : AlchemyAttributeDrawer
    {
        public override void OnCreateElement()
        {
            var settings = (DisableContextMenuAttribute)Attribute;
            if (settings.DisableForMember) TargetElement.AddToClassList("alchemy-no-member-menu");
            if (settings.DisableForCollectionElements) TargetElement.AddToClassList("alchemy-no-row-menu");
        }
    }

    [CustomAttributeDrawer(typeof(PropertyTooltipAttribute))]
    public sealed class PropertyTooltipDrawer : AlchemyAttributeDrawer
    {
        public override void OnCreateElement() =>
            InspectorPresentation.BindText(TargetElement, Target, ((PropertyTooltipAttribute)Attribute).Tooltip, text => TargetElement.tooltip = text);
    }

    [CustomAttributeDrawer(typeof(SuffixLabelAttribute))]
    public sealed class SuffixLabelDrawer : AlchemyAttributeDrawer
    {
        public override void OnCreateElement()
        {
            var attribute = (SuffixLabelAttribute)Attribute;
            var wrapper = InspectorPresentation.InsertWrapper(TargetElement);
            var suffix = new Label { pickingMode = PickingMode.Ignore };
            wrapper.style.flexDirection = FlexDirection.Row;
            TargetElement.style.width = StyleKeyword.Auto;
            TargetElement.style.flexGrow = 1;
            TargetElement.style.minWidth = 0;
            suffix.style.alignSelf = Align.Center;
            suffix.style.marginRight = 4;
            if (attribute.Overlay)
            {
                suffix.style.position = Position.Absolute;
                suffix.style.right = 4;
                suffix.style.top = 1;
            }
            wrapper.Add(suffix);
            InspectorPresentation.BindText(wrapper, Target, attribute.Label, text => suffix.text = text);
        }
    }

    [CustomAttributeDrawer(typeof(OnInspectorGUIAttribute))]
    public sealed class InspectorGUIDrawer : AlchemyAttributeDrawer
    {
        public override void OnCreateElement()
        {
            if (MemberInfo is MethodInfo) return;
            var options = (OnInspectorGUIAttribute)Attribute;
            var group = InspectorPresentation.InsertWrapper(TargetElement);
            if (!string.IsNullOrEmpty(options.Prepend)) group.Insert(0, InspectorPresentation.Callback(Target, options.Prepend));
            if (!string.IsNullOrEmpty(options.Append)) group.Add(InspectorPresentation.Callback(Target, options.Append));
        }
    }

    [CustomAttributeDrawer(typeof(OnStateUpdateAttribute))]
    public sealed class StateUpdateDrawer : AlchemyAttributeDrawer
    {
        public override void OnCreateElement()
        {
            string name = ((OnStateUpdateAttribute)Attribute).Action;
            var state = ReflectionHelper.GetNamedValueGetter(Target.GetType(), name);
            if (state == null)
            {
                TargetElement.Add(new HelpBox($"Expected a member named '{name}' returning InspectorMemberState.", HelpBoxMessageType.Error));
                return;
            }
            void Update()
            {
                if (!(state(Target) is InspectorMemberState result)) return;
                if (result.Visible.HasValue) TargetElement.style.display = result.Visible.Value ? DisplayStyle.Flex : DisplayStyle.None;
                if (result.Enabled.HasValue && TargetElement.enabledSelf != result.Enabled.Value) TargetElement.SetEnabled(result.Enabled.Value);
                if (result.Expanded.HasValue && TargetElement.Q<Foldout>() is Foldout foldout && foldout.value != result.Expanded.Value)
                    foldout.value = result.Expanded.Value;
            }
            Update();
            TargetElement.schedule.Execute(Update).Every(150);
        }
    }

    [CustomAttributeDrawer(typeof(OnInspectorInitAttribute))]
    public sealed class InspectorInitDrawer : AlchemyAttributeDrawer
    {
        public override void OnCreateElement()
        {
            var callback = InspectorPresentation.ActionMethod(Target, ((OnInspectorInitAttribute)Attribute).Action ?? MemberInfo.Name);
            if (callback == null) return;
            if (TargetElement.panel != null) callback.Invoke(Target, null);
            TargetElement.RegisterCallback<AttachToPanelEvent>(evt =>
            {
                if (evt.target == TargetElement) callback.Invoke(Target, null);
            });
        }
    }

    [CustomAttributeDrawer(typeof(OnInspectorDisposeAttribute))]
    public sealed class InspectorDisposeDrawer : AlchemyAttributeDrawer
    {
        public override void OnCreateElement()
        {
            var callback = InspectorPresentation.ActionMethod(Target, ((OnInspectorDisposeAttribute)Attribute).Action ?? MemberInfo.Name);
            if (callback == null) return;
            TargetElement.RegisterCallback<DetachFromPanelEvent>(evt =>
            {
                if (evt.target == TargetElement && !(Target is UnityEngine.Object obj && obj == null))
                    callback.Invoke(Target, null);
            });
        }
    }

    [CustomAttributeDrawer(typeof(ShowDrawerChainAttribute))]
    public sealed class ShowDrawerChainDrawer : AlchemyAttributeDrawer
    {
        public override void OnCreateElement()
        {
            var actual = TargetElement is AlchemyPropertyField field ? field.FieldElement : TargetElement;
            var drawers = MemberInfo.GetCustomAttributes().Select(a => AlchemyAttributeDrawer.GetAttributeDrawerType(a.GetType()))
                .Where(t => t != null).Select(t => t.Name).ToArray();
            var panel = new Foldout { text = "Drawers for " + MemberInfo.Name, value = true };
            panel.Add(new Label(actual.GetType().Name));
            foreach (string drawer in drawers) panel.Add(new Label(drawer));
            InspectorPresentation.InsertWrapper(TargetElement).Insert(0, panel);
        }
    }

    [CustomAttributeDrawer(typeof(ShowPropertyResolverAttribute))]
    public sealed class ShowPropertyResolverDrawer : AlchemyAttributeDrawer
    {
        public override void OnCreateElement()
        {
            string resolver = SerializedProperty == null ? "Reflected " + MemberInfo.MemberType :
                "SerializedProperty." + SerializedProperty.propertyType + " · " + SerializedProperty.propertyPath;
            InspectorPresentation.InsertWrapper(TargetElement).Insert(0, new Label(resolver));
        }
    }
}
