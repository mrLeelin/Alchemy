using System;
using System.Globalization;
using Alchemy.Inspector;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Alchemy.Editor.Drawers
{
    internal static class MemberText
    {
        internal static void Bind(VisualElement host, object target, string text, Action<string> set)
        {
            if (target == null || string.IsNullOrEmpty(text) || text[0] != '$') return;
            var getter = ReflectionHelper.GetNamedValueGetter(target.GetType(), text.Substring(1));
            if (getter == null) { host.tooltip = "Unknown text member: " + text; return; }
            void Update() => set(getter(target)?.ToString() ?? "");
            Update();
            host.schedule.Execute(Update).Every(150);
        }
    }

    [CustomAttributeDrawer(typeof(DelayedPropertyAttribute))]
    internal sealed class DelayedPropertyDrawer : AlchemyAttributeDrawer
    {
        public override void OnCreateElement()
        {
            void MarkDelayed() => TargetElement.Query(className: "unity-base-text-field").ForEach(field =>
            {
                if (field.GetType().GetProperty("isDelayed") is { CanWrite: true } delayed) delayed.SetValue(field, true);
            });
            MarkDelayed();
            TargetElement.RegisterCallback<GeometryChangedEvent>(_ => MarkDelayed());
        }
    }

    [CustomAttributeDrawer(typeof(PropertySpaceAttribute))]
    internal sealed class PropertySpaceDrawer : AlchemyAttributeDrawer
    {
        public override void OnCreateElement()
        {
            var spacing = (PropertySpaceAttribute)Attribute;
            TargetElement.style.marginTop = spacing.SpaceBefore;
            TargetElement.style.marginBottom = spacing.SpaceAfter;
        }
    }

    [CustomAttributeDrawer(typeof(DetailedInfoBoxAttribute))]
    internal sealed class DetailedInfoBoxDrawer : AlchemyAttributeDrawer
    {
        public override void OnCreateElement()
        {
            var options = (DetailedInfoBoxAttribute)Attribute;
            var panel = new HelpBox("", options.InfoMessageType);
            panel.Q<Label>()?.RemoveFromHierarchy();
            var detail = new Foldout { text = options.Message, value = false, style = { flexGrow = 1 } };
            var detailsLabel = new Label(options.Details) { style = { whiteSpace = WhiteSpace.Normal } };
            detail.Add(detailsLabel);
            MemberText.Bind(panel, Target, options.Message, text => detail.text = text);
            MemberText.Bind(panel, Target, options.Details, text => detailsLabel.text = text);
            panel.Add(detail);
            var parent = TargetElement.parent;
            parent.Insert(parent.IndexOf(TargetElement), panel);
            if (string.IsNullOrEmpty(options.VisibleIf)) return;
            var getter = ReflectionHelper.GetNamedValueGetter(Target.GetType(), options.VisibleIf.TrimStart('$'));
            if (getter == null) { panel.tooltip = "Unknown condition: " + options.VisibleIf; return; }
            void Refresh() => panel.style.display = getter(Target) is true ? DisplayStyle.Flex : DisplayStyle.None;
            Refresh();
            panel.schedule.Execute(Refresh).Every(200);
        }
    }

    [CustomAttributeDrawer(typeof(GUIColorAttribute))]
    internal sealed class GUIColorDrawer : AlchemyAttributeDrawer
    {
        public override void OnCreateElement()
        {
            var options = (GUIColorAttribute)Attribute;
            Color color = options.Color;
            Func<object, object> getter = null;
            if (options.GetColor != null && !TryParse(options.GetColor, out color))
            {
                getter = ReflectionHelper.GetNamedValueGetter(Target.GetType(), options.GetColor.TrimStart('$'));
                if (getter == null) { TargetElement.tooltip = "Unknown GUI color: " + options.GetColor; return; }
            }
            Color? applied = null;
            void Refresh(bool force)
            {
                if (getter != null)
                {
                    if (getter(Target) is not Color current) return;
                    color = current;
                }
                if (!force && applied == color) return;
                applied = color;
                var background = EditorGUIUtility.isProSkin ? new Color(.21f, .21f, .21f) : new Color(.85f, .85f, .85f);
                var button = EditorGUIUtility.isProSkin ? new Color(.38f, .38f, .38f) : new Color(.78f, .78f, .78f);
                TargetElement.style.color = color;
                TargetElement.Query<TextElement>().ForEach(child => child.style.color = color);
                TargetElement.Query(className: "unity-base-field__input").ForEach(input => input.style.backgroundColor = background * color);
                TargetElement.Query<Button>().ForEach(action => action.style.backgroundColor = button * color);
            }
            Refresh(true);
            TargetElement.RegisterCallback<GeometryChangedEvent>(_ => Refresh(true));
            if (getter != null) TargetElement.schedule.Execute(() => Refresh(false)).Every(120);
        }

        internal static bool TryParse(string text, out Color color)
        {
            if (ColorUtility.TryParseHtmlString(text, out color)) return true;
            bool rgba = text.StartsWith("RGBA(", StringComparison.OrdinalIgnoreCase);
            if ((!rgba && !text.StartsWith("RGB(", StringComparison.OrdinalIgnoreCase)) || !text.EndsWith(")")) return false;
            int start = rgba ? 5 : 4;
            var parts = text.Substring(start, text.Length - start - 1).Split(',');
            if (parts.Length != (rgba ? 4 : 3)) return false;
            color = Color.white;
            for (int i = 0; i < parts.Length; i++)
            {
                if (!float.TryParse(parts[i], NumberStyles.Float, CultureInfo.InvariantCulture, out var value)) return false;
                color[i] = value;
            }
            return true;
        }
    }
}
