using System;
using System.Linq;
using System.Reflection;
using Alchemy.Inspector;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.UIElements.Experimental;

namespace Alchemy.Editor.Drawers
{
    public abstract class ConditionalGroupDrawer : AlchemyGroupDrawer
    {
        ConditionalGroupAttribute settings;

        internal override void RegisterDeclaration(PropertyGroupAttribute attribute)
        {
            if (attribute is ConditionalGroupAttribute group &&
                (settings == null || group.HasValue || group.Condition != group.GroupPath.Split('/').Last()))
                settings = group;
        }

        public override VisualElement CreateRootElement(string label) => new VisualElement();

        internal override VisualElement CreateBoundRoot(string label, object target, Func<object> current,
            SerializedObject serialized, Func<string, SerializedProperty> findProperty, Action commitReflected = null)
        {
            var root = new VisualElement();
            if (target == null || settings == null) return root;
            var condition = new ShowIfAttribute(settings.Condition);
            if (settings.HasValue) condition.Value = settings.Value;
            var owners = serialized != null && ReferenceEquals(target, serialized.targetObject) ? serialized.targetObjects : null;
            bool? last = null;
            int revision = 0;
            ValueAnimation<float> transition = null;
            void Refresh()
            {
                bool show = true;
                string error = null;
                bool Visible(object owner)
                {
                    if (!ReflectionHelper.TryEvaluateCondition(owner, condition, out var matches, out error)) return true;
                    return settings is ShowIfGroupAttribute ? matches : !matches;
                }
                if (owners != null)
                {
                    foreach (var owner in owners)
                        if (!Visible(owner)) { show = false; break; }
                }
                else show = Visible(current != null ? current() : target);
                root.tooltip = error;
                if (show == last) return;
                int version = ++revision;
                bool fade = last.HasValue && settings.Animate && root.panel != null;
                last = show;
                transition?.Stop();
                if (!fade)
                {
                    root.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
                    root.style.opacity = show ? 1 : 0;
                    return;
                }
                root.style.display = DisplayStyle.Flex;
                transition = root.experimental.animation.Start(root.resolvedStyle.opacity, show ? 1f : 0f, 150,
                    (element, opacity) => element.style.opacity = opacity);
                transition.OnCompleted(() =>
                {
                    if (version != revision) return;
                    transition = null;
                    if (!show) root.style.display = DisplayStyle.None;
                });
            }
            Refresh();
            root.schedule.Execute(Refresh).Every(100);
            return root;
        }
    }

    [CustomGroupDrawer(typeof(ShowIfGroupAttribute))]
    public sealed class ShowIfGroupDrawer : ConditionalGroupDrawer { }

    [CustomGroupDrawer(typeof(HideIfGroupAttribute))]
    public sealed class HideIfGroupDrawer : ConditionalGroupDrawer { }

    [CustomGroupDrawer(typeof(ToggleGroupAttribute))]
    public sealed class ToggleGroupDrawer : AlchemyGroupDrawer
    {
        ToggleGroupAttribute settings;
        internal override void RegisterDeclaration(PropertyGroupAttribute attribute)
        {
            if (attribute is ToggleGroupAttribute group && (settings == null || group.ToggleGroupTitle != null))
                settings = group;
        }

        public override VisualElement CreateRootElement(string label) => new VisualElement();

        internal override VisualElement CreateBoundRoot(string label, object target, Func<object> current,
            SerializedObject serialized, Func<string, SerializedProperty> findProperty, Action commitReflected = null)
        {
            if (target == null || settings == null) return new VisualElement();
            var foldout = new Foldout { text = settings.ToggleGroupTitle ?? ObjectNames.NicifyVariableName(label) };
            foldout.AddToClassList("alchemy-toggle-group");
            InspectorGroupStyle.Apply(foldout);
            var key = UniqueId + "_ToggleGroup";
            foldout.SetValueWithoutNotify(bool.TryParse(EditorUserSettings.GetConfigValue(key), out var open) && open);
            var header = foldout.Q<Toggle>();
            header.AddToClassList("alchemy-inspector-group__header");
            var toggle = new Toggle { name = "group-enabled", tooltip = "Enable group" };
            header.parent.Insert(0, toggle);
            toggle.style.position = Position.Absolute;
            toggle.style.left = 16;
            toggle.style.top = 1;
            header.style.paddingLeft = 22;
            toggle.BringToFront();
            foldout.contentContainer.AddToClassList("alchemy-inspector-group__content");
            var bound = findProperty?.Invoke(label);
            if (bound != null && bound.propertyType == SerializedPropertyType.Boolean)
            {
                toggle.BindProperty(bound);
                void Sync()
                {
                    foldout.contentContainer.SetEnabled(toggle.value && !toggle.showMixedValue);
                }
                toggle.RegisterValueChangedCallback(_ => Sync());
                foldout.schedule.Execute(Sync).Every(100);
                foldout.contentContainer.SetEnabled(!bound.hasMultipleDifferentValues && bound.boolValue);
            }
            else
            {
                var getter = ReflectionHelper.GetNamedValueGetter(target.GetType(), label);
                var property = ReflectionHelper.GetProperty(target.GetType(), label, includingBaseNonPublic: true);
                var field = ReflectionHelper.GetField(target.GetType(), label, includingBaseNonPublic: true);
                bool writable = (property?.PropertyType == typeof(bool) && property.CanWrite) ||
                    (field?.FieldType == typeof(bool) && !field.IsInitOnly);
                writable &= (serialized == null || !serialized.isEditingMultipleObjects) && (!target.GetType().IsValueType || commitReflected != null);
                toggle.SetEnabled(writable);
                object Owner() => current != null ? current() : target;
                void Sync()
                {
                    bool enabled = getter?.Invoke(Owner()) is bool value && value;
                    toggle.SetValueWithoutNotify(enabled);
                    foldout.contentContainer.SetEnabled(enabled);
                }
                toggle.RegisterValueChangedCallback(evt =>
                {
                    var owner = Owner();
                    if (!writable || owner == null) return;
                    if (serialized != null) Undo.RecordObjects(serialized.targetObjects, "Toggle " + label);
                    if (property != null) property.SetValue(owner, evt.newValue);
                    else field.SetValue(owner, evt.newValue);
                    if (serialized != null)
                        foreach (var obj in serialized.targetObjects) { EditorUtility.SetDirty(obj); PrefabUtility.RecordPrefabInstancePropertyModifications(obj); }
                    commitReflected?.Invoke();
                    Sync();
                });
                Sync();
                foldout.schedule.Execute(Sync).Every(100);
            }
            foldout.RegisterValueChangedCallback(evt =>
            {
                if (evt.target != foldout) return;
                EditorUserSettings.SetConfigValue(key, evt.newValue.ToString());
                if (evt.newValue && settings.CollapseOthersOnExpand && foldout.parent != null)
                    foreach (var sibling in foldout.parent.Children().OfType<Foldout>())
                        if (sibling != foldout && sibling.ClassListContains("alchemy-toggle-group")) sibling.value = false;
            });
            return foldout;
        }
    }

    [CustomGroupDrawer(typeof(ResponsiveButtonGroupAttribute))]
    public sealed class ResponsiveButtonGroupDrawer : AlchemyGroupDrawer
    {
        public override VisualElement CreateRootElement(string label)
        {
            var group = new VisualElement { style = { flexDirection = FlexDirection.Row, flexWrap = Wrap.Wrap } };
            group.schedule.Execute(() =>
            {
                foreach (var item in group.Children())
                {
                    item.style.width = StyleKeyword.Auto;
                    item.style.flexGrow = 1;
                    item.style.flexShrink = 0;
                }
            });
            return group;
        }
    }
}
