using System;
using System.Linq;
using System.Reflection;
using Alchemy.Inspector;
using Alchemy.Editor.Elements;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Alchemy.Editor.Drawers
{
    [CustomAttributeDrawer(typeof(DisallowModificationsInAttribute))]
    internal sealed class DisallowModificationsInDrawer : AlchemyAttributeDrawer
    {
        public override void OnCreateElement()
        {
            var kind = ((DisallowModificationsInAttribute)Attribute).PrefabKind;
            if (SerializedProperty == null || !SerializedObject.targetObjects.Any(t => (PrefabKindUtility.GetPrefabKind(t) & kind) != 0)) return;
            TargetElement.SetEnabled(false);
            var warning = new HelpBox("This field has a prefab override in a protected context.", HelpBoxMessageType.Error);
            TargetElement.Insert(0, warning);
            void Refresh(SerializedProperty p) => warning.style.display = p.prefabOverride ? DisplayStyle.Flex : DisplayStyle.None;
            Refresh(SerializedProperty);
            warning.TrackPropertyValue(SerializedProperty, Refresh);
        }
    }

    [CustomPropertyDrawer(typeof(ToggleLeftAttribute))]
    internal sealed class InspectorToggleLeftDrawer : PropertyDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            if (property.propertyType != SerializedPropertyType.Boolean)
            {
                EditorGUI.LabelField(position, label.text, "ToggleLeft requires a bool.");
                return;
            }
            EditorGUI.BeginProperty(position, label, property);
            EditorGUI.showMixedValue = property.hasMultipleDifferentValues;
            EditorGUI.BeginChangeCheck();
            bool next = EditorGUI.ToggleLeft(position, label, property.boolValue);
            if (EditorGUI.EndChangeCheck()) property.boolValue = next;
            EditorGUI.showMixedValue = false;
            EditorGUI.EndProperty();
        }
    }

    [CustomAttributeDrawer(typeof(ToggleAttribute))]
    internal sealed class InspectorToggleDrawer : AlchemyAttributeDrawer
    {
        public override void OnCreateElement()
        {
            var p = SerializedProperty;
            var name = ((ToggleAttribute)Attribute).ToggleMemberName;
            if (p == null || string.IsNullOrEmpty(name)) return;
            var flag = p.FindPropertyRelative(name);
            if (flag == null || flag.propertyType != SerializedPropertyType.Boolean) return;

            TargetElement.Clear();
            var group = new Foldout { text = p.displayName };
            group.SetValueWithoutNotify(p.isExpanded);
            group.RegisterValueChangedCallback(e => { if (e.target == group) p.isExpanded = e.newValue; });
            var enabled = new UnityEngine.UIElements.Toggle { tooltip = name };
            enabled.BindProperty(flag);
            var header = group.Q<UnityEngine.UIElements.Toggle>();
            header.Add(enabled);
            var body = new VisualElement();
            group.Add(body);
            TargetElement.Add(group);
            using var child = p.Copy();
            using var end = p.GetEndProperty();
            for (bool more = child.NextVisible(true); more && !SerializedProperty.EqualContents(child, end); more = child.NextVisible(false))
                if (child.depth == p.depth + 1 && child.name != name)
                    body.Add(new PropertyField(child.Copy()));
            body.SetEnabled(flag.boolValue && !flag.hasMultipleDifferentValues);
            body.TrackPropertyValue(flag, current => body.SetEnabled(current.boolValue && !current.hasMultipleDifferentValues));
            body.Bind(p.serializedObject);
        }
    }

    internal static class InspectorTypePicker
    {
        internal static bool TryCreate(object target, MemberInfo member, Action<Type> write, out VisualElement element)
        {
            element = null;
            var settings = member.GetCustomAttribute<TypeDrawerSettingsAttribute>();
            var selector = member.GetCustomAttribute<TypeSelectorSettingsAttribute>();
            if (settings == null && selector == null) return false;
            var field = member as FieldInfo;
            var property = member as PropertyInfo;
            if ((field?.FieldType ?? property?.PropertyType) != typeof(Type) || property is { CanRead: false }) return false;
            var root = new VisualElement();
            root.style.flexDirection = FlexDirection.Row;
            var label = new Label(ObjectNames.NicifyVariableName(member.Name));
            label.style.minWidth = 120;
            root.Add(label);
            var button = new Button();
            button.style.flexGrow = 1;
            root.Add(button);
            void Refresh()
            {
                var type = (Type)(field != null ? field.GetValue(target) : property.GetValue(target));
                button.text = type?.FullName ?? "None";
            }
            Refresh();
            button.SetEnabled(field != null ? !field.IsInitOnly && !field.IsLiteral : property.CanWrite);
            root.schedule.Execute(Refresh).Every(250);
            button.clicked += () =>
            {
                Type baseType = settings?.BaseType ?? typeof(object);
                var candidates = TypeCache.GetTypesDerivedFrom(baseType).Prepend(baseType).Where(t =>
                    (t.IsPublic || t.IsNestedPublic) && Matches(t, settings?.Filter ?? TypeInclusionFilter.IncludeConcreteTypes));
                var popup = new SerializeReferenceDropdown(SerializeReferenceDropdown.Filter(candidates, selector?.FilterTypesFunction, target),
                    14, new AdvancedDropdownState(), selector);
                popup.onItemSelected += item => { write(item.type); Refresh(); };
                popup.Show(button.worldBound);
            };
            element = root;
            return true;
        }

        internal static bool Matches(Type t, TypeInclusionFilter mask)
        {
            if (t.IsGenericType && (mask & TypeInclusionFilter.IncludeGenerics) == 0) return false;
            if (t.IsInterface) return (mask & TypeInclusionFilter.IncludeInterfaces) != 0;
            if (t.IsAbstract) return (mask & TypeInclusionFilter.IncludeAbstracts) != 0;
            return t.IsGenericType || (mask & TypeInclusionFilter.IncludeConcreteTypes) != 0;
        }
    }
}
