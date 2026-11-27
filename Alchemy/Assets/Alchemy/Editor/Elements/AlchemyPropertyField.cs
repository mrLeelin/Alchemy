using System;
using System.Reflection;
using Alchemy.Inspector;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Alchemy.Editor.Elements
{
    /// <summary>
    /// Visual Element that draws properties based on Alchemy attributes
    /// </summary>
    public sealed class AlchemyPropertyField : BindableElement
    {
        public AlchemyPropertyField(SerializedProperty property, Type type, bool isArrayElement = false)
            : this(property, type, isArrayElement, false) { }

        internal AlchemyPropertyField(SerializedProperty property, Type type, bool isArrayElement, bool ignoreValueDropdown, MemberInfo memberInfo = null)
        {
            var labelText = ObjectNames.NicifyVariableName(property.displayName);
            if (!isArrayElement && property.propertyType == SerializedPropertyType.String &&
                memberInfo?.IsDefined(typeof(UnityEngine.RangeAttribute), true) == true &&
                memberInfo.IsDefined(typeof(SuppressInvalidAttributeErrorAttribute), true))
            {
                var text = new TextField(labelText);
                text.BindProperty(property);
                element = text;
                Add(text);
                return;
            }

            if (!isArrayElement && property.isArray && type != typeof(string) &&
                (memberInfo ?? property.GetFieldInfo())?.GetCustomAttribute<Alchemy.Inspector.TableListAttribute>() is { } table &&
                (type.IsArray || type.IsGenericType && type.GetGenericArguments().Length == 1))
            {
                element = new TableListField(property, type, table);
                Add(element);
                return;
            }

            if (!isArrayElement && DictionaryDrawerGUI.TryCreateSerialized(property, type, memberInfo, out var dictionary))
            {
                element = dictionary;
                Add(element);
                return;
            }

            if (!ignoreValueDropdown && ValueDropdownGUI.TryCreateSerialized(property, type, memberInfo, out var dropdown))
            {
                element = dropdown;
                Add(element);
                return;
            }

            switch (property.propertyType)
            {
                // NOTE: RectOffset is a generic property type, but it doesn't have a SerializeField. Instead, use PropertyField.
                case SerializedPropertyType.Generic when property.type == "RectOffset":
                default:
                    element = new PropertyField(property);
                    break;
                case SerializedPropertyType.ObjectReference:
                    if (property.GetAttribute<InlineEditorAttribute>() != null)
                    {
                        element = new InlineEditorObjectField(property, type);
                    }
                    else
                    {
                        element = GUIHelper.CreateObjectPropertyField(property, type);
                    }
                    break;
                case SerializedPropertyType.Generic:
                    var targetType = property.GetPropertyType(isArrayElement);
                    var isManagedReferenceProperty = property.propertyType == SerializedPropertyType.ManagedReference;

                    if (InternalAPIHelper.GetDrawerTypeForType(targetType, isManagedReferenceProperty) != null)
                    {
                        element = new PropertyField(property);
                    }
                    else if (property.isArray)
                    {
                        var search = !isArrayElement ? (memberInfo ?? property.GetFieldInfo())?.GetCustomAttribute<Alchemy.Inspector.SearchableAttribute>() : null;
                        element = search == null ? new PropertyListView(property) :
                            new SearchableList(property, type.IsArray ? type.GetElementType() : type.GetGenericArguments()[0], search);
                    }
                    else if ((memberInfo?.GetCustomAttribute<InlinePropertyAttribute>() ?? targetType.GetCustomAttribute<InlinePropertyAttribute>()) is { } inline)
                    {
                        var row = new VisualElement { style = { flexDirection = FlexDirection.Row } };
                        row.Add(new Label(labelText));
                        var fields = new VisualElement { style = { flexDirection = FlexDirection.Row, flexGrow = 1, minWidth = 0 } };
                        row.Add(fields);
                        object CurrentTarget() => property.GetValue<object>();
                        InspectorHelper.BuildElements(property.serializedObject, fields, CurrentTarget(), name => property.FindPropertyRelative(name), CurrentTarget);
                        foreach (var child in fields.Children())
                        {
                            child.style.width = 0;
                            child.style.minWidth = 0;
                            child.style.flexGrow = 1;
                            if (inline.LabelWidth > 0) GUIHelper.ScheduleSetLabelWidth(child, inline.LabelWidth);
                        }
                        element = row;
                    }
                    else if (targetType.TryGetCustomAttribute<PropertyGroupAttribute>(out var groupAttribute)) // custom group
                    {
                        var drawer = AlchemyEditorUtility.CreateGroupDrawer(groupAttribute, targetType);

                        object CurrentTarget() => property.GetValue<object>();
                        var target = CurrentTarget();
                        var root = drawer.CreateRootElement(labelText, target, CurrentTarget);
                        InspectorHelper.BuildElements(property.serializedObject, root, target, name => property.FindPropertyRelative(name), CurrentTarget);
                        if (root is BindableElement bindableElement) bindableElement.BindProperty(property);
                        element = root;
                    }
                    else
                    {
                        var foldout = new Foldout() { text = labelText };

                        var clickable = InternalAPIHelper.GetClickable(foldout.Q<Toggle>());
                        InternalAPIHelper.SetAcceptClicksIfDisabled(clickable, true);
                        object CurrentTarget() => property.GetValue<object>();
                        var search = !isArrayElement ? (memberInfo ?? property.GetFieldInfo())?.GetCustomAttribute<Alchemy.Inspector.SearchableAttribute>() : null;
                        InspectorHelper.BuildElements(property.serializedObject, foldout, CurrentTarget(), name => property.FindPropertyRelative(name), CurrentTarget, search);
                        foldout.BindProperty(property);
                        element = foldout;
                    }
                    break;
                case SerializedPropertyType.ManagedReference:
                    element = new SerializeReferenceField(property);
                    break;
            }
            Add(element);
        }

        readonly VisualElement element;

        public VisualElement FieldElement => element;

        public string Label
        {
            get
            {
                return element switch
                {
                    IValueDropdownLabel dropdown => dropdown.Label,
                    Foldout foldout => foldout.text,
                    PropertyField propertyField => propertyField.label,
                    SerializeReferenceField serializeReferenceField => serializeReferenceField.foldout.text,
                    InlineEditorObjectField inlineEditorObjectField => inlineEditorObjectField.Label,
                    PropertyListView propertyListView => propertyListView.Label,
                    _ => null,
                };
            }
            set
            {
                switch (element)
                {
                    case IValueDropdownLabel dropdown:
                        dropdown.Label = value;
                        break;
                    case Foldout foldout:
                        foldout.text = value;
                        break;
                    case PropertyField propertyField:
                        propertyField.label = value;
                        break;
                    case SerializeReferenceField serializeReferenceField:
                        serializeReferenceField.foldout.text = value;
                        break;
                    case InlineEditorObjectField inlineEditorObjectField:
                        inlineEditorObjectField.Label = value;
                        break;
                    case PropertyListView propertyListView:
                        propertyListView.Label = value;
                        break;
                }
            }
        }
    }
}
