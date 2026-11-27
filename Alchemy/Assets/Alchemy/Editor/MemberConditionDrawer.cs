using System;
using System.Linq;
using System.Reflection;
using Alchemy.Inspector;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.UIElements.Experimental;

namespace Alchemy.Editor.Drawers
{
    /// <summary>Combines all visibility and editability conditions declared on a member.</summary>
    public abstract class MemberConditionDrawer : TrackSerializedObjectAttributeDrawer
    {
        MemberConditionAttribute[] conditions;
        object[] owners;
        string[] ownerPath;
        bool hasVisibility, hasEditability, canShow, canEdit, animate;
        bool? visible;
        HelpBox diagnostic;
        ValueAnimation<float> animation;
        StyleLength originalHeight, originalMinHeight;
        StyleEnum<Overflow> originalOverflow;
        bool savedStyles;
        int revision;
        float expandedHeight;

        public override void OnCreateElement()
        {
            conditions = MemberInfo.GetCustomAttributes<MemberConditionAttribute>().ToArray();
            hasVisibility = conditions.Any(a => a is ShowIfAttribute or HideIfAttribute);
            hasEditability = conditions.Any(a => a is EnableIfAttribute or DisableIfAttribute);
            animate = conditions.All(a => a is not ShowIfAttribute { Animate: false } && a is not HideIfAttribute { Animate: false });
            canShow = !(Application.isPlaying ? MemberInfo.IsDefined(typeof(HideInPlayModeAttribute)) : MemberInfo.IsDefined(typeof(HideInEditModeAttribute)));
            canEdit = TargetElement.enabledSelf && !MemberInfo.IsDefined(typeof(ReadOnlyAttribute)) &&
                !(Application.isPlaying ? MemberInfo.IsDefined(typeof(DisableInPlayModeAttribute)) : MemberInfo.IsDefined(typeof(DisableInEditModeAttribute)));
            if (SerializedProperty != null && !ReferenceEquals(Target, SerializedObject.targetObject))
            {
                // Resolve the current owner at this path. A boxed struct becomes stale after an edit,
                // and a managed-reference or collection element can be replaced on any selected root.
                var path = SerializedProperty.propertyPath.Replace(".Array.data[", "[");
                int lastDot = path.LastIndexOf('.');
                if (lastDot >= 0) ownerPath = path.Substring(0, lastDot).Split('.');
            }
            owners = SerializedObject != null && (ownerPath != null || ReferenceEquals(Target, SerializedObject.targetObject))
                ? SerializedObject.targetObjects : new[] { Target };

            base.OnCreateElement();
            // Reflected properties and methods can change without a serialized-property notification.
            TargetElement.schedule.Execute(OnInspectorChanged).Every(150);
        }

        protected override void OnInspectorChanged()
        {
            bool show = canShow, edit = canEdit;
            string error = null;
            foreach (var root in owners)
            {
                object owner = ownerPath != null ? ResolveOwner(root) : root;
                foreach (var condition in conditions)
                {
                    if (!ReflectionHelper.TryEvaluateCondition(owner, condition, out bool matches, out string message))
                    {
                        error ??= message;
                        continue;
                    }
                    switch (condition)
                    {
                        case ShowIfAttribute _: show &= matches; break;
                        case HideIfAttribute _: show &= !matches; break;
                        case EnableIfAttribute _: edit &= matches; break;
                        case DisableIfAttribute _: edit &= !matches; break;
                    }
                }
            }

            if (error != null && diagnostic == null)
            {
                diagnostic = new HelpBox(error, HelpBoxMessageType.Error);
                var parent = TargetElement.parent;
                parent.Insert(parent.IndexOf(TargetElement), diagnostic);
            }
            if (diagnostic != null && diagnostic.text != (error ?? string.Empty))
            {
                diagnostic.text = error ?? string.Empty;
                diagnostic.style.display = error == null ? DisplayStyle.None : DisplayStyle.Flex;
            }
            if (hasVisibility && visible != show) SetVisible(show);
            if (hasEditability && TargetElement.enabledSelf != edit) TargetElement.SetEnabled(edit);
        }

        object ResolveOwner(object owner)
        {
            foreach (string part in ownerPath)
            {
                int bracket = part.IndexOf('[');
                if (bracket < 0) owner = ReflectionHelper.GetValue(owner, part, allowProperty: false, allowMethod: false);
                else
                {
                    string name = part.Substring(0, bracket);
                    int index = int.Parse(part.Substring(bracket + 1, part.Length - bracket - 2));
                    owner = ReflectionHelper.GetValue(owner, name, index);
                }
            }
            return owner;
        }

        void SetVisible(bool show)
        {
            bool transition = visible.HasValue && animate && TargetElement.panel != null;
            visible = show;
            int version = ++revision;
            float previousHeight = TargetElement.resolvedStyle.height;
            bool wasAnimating = savedStyles;
            animation?.Stop();
            animation = null;
            RestoreStyles();
            var style = TargetElement.style;
            if (!transition)
            {
                style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
                return;
            }

            if (!show)
            {
                if (!wasAnimating) expandedHeight = previousHeight;
                Slide(previousHeight, 0, version);
                return;
            }

            style.display = DisplayStyle.Flex;
            float from = wasAnimating ? previousHeight : 0;
            if (expandedHeight > 0f)
            {
                Slide(from, expandedHeight, version);
                return;
            }
            // Let UI Toolkit measure the natural height, including wrapped labels and nested controls.
            TargetElement.schedule.Execute(() =>
            {
                if (version == revision) Slide(from, TargetElement.resolvedStyle.height, version);
            });
        }

        void Slide(float from, float to, int version)
        {
            var style = TargetElement.style;
            if (float.IsNaN(from) || float.IsNaN(to) || Mathf.Approximately(from, to))
            {
                style.display = visible == true ? DisplayStyle.Flex : DisplayStyle.None;
                return;
            }
            originalHeight = style.height;
            originalMinHeight = style.minHeight;
            originalOverflow = style.overflow;
            savedStyles = true;
            style.minHeight = 0;
            style.overflow = Overflow.Hidden;
            style.height = from;
            animation = TargetElement.experimental.animation.Start(from, to, 150, (element, value) => element.style.height = value);
            animation.OnCompleted(() =>
            {
                if (version != revision) return;
                animation = null;
                RestoreStyles();
                style.display = visible == true ? DisplayStyle.Flex : DisplayStyle.None;
            });
        }

        void RestoreStyles()
        {
            if (!savedStyles) return;
            savedStyles = false;
            var style = TargetElement.style;
            style.height = originalHeight;
            style.minHeight = originalMinHeight;
            style.overflow = originalOverflow;
        }
    }
}
