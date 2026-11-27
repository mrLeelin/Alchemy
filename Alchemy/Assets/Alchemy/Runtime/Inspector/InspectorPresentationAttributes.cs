using System;
using System.Diagnostics;

namespace Alchemy.Inspector
{
    [Conditional("UNITY_EDITOR"), AttributeUsage(AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.Method, AllowMultiple = true)]
    public sealed class CustomContextMenuAttribute : Attribute
    {
        public CustomContextMenuAttribute(string menuItem, string action) { MenuItem = menuItem; Action = action; }
        public string MenuItem { get; }
        public string Action { get; }
    }

    [Conditional("UNITY_EDITOR"), AttributeUsage(AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.Method)]
    public sealed class DisableContextMenuAttribute : Attribute
    {
        public DisableContextMenuAttribute(bool disableForMember = true, bool disableCollectionElements = true)
        {
            DisableForMember = disableForMember;
            DisableForCollectionElements = disableCollectionElements;
        }
        public bool DisableForMember, DisableForCollectionElements;
    }

    [Conditional("UNITY_EDITOR"), AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
    public sealed class SuffixLabelAttribute : Attribute
    {
        public SuffixLabelAttribute(string label, bool overlay = false) { Label = label; Overlay = overlay; }
        public string Label;
        public bool Overlay;
    }

    [Conditional("UNITY_EDITOR"), AttributeUsage(AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.Method)]
    public sealed class PropertyTooltipAttribute : Attribute
    {
        public PropertyTooltipAttribute(string tooltip) => Tooltip = tooltip;
        public string Tooltip;
    }

    [Conditional("UNITY_EDITOR"), AttributeUsage(AttributeTargets.Struct | AttributeTargets.Class | AttributeTargets.Field | AttributeTargets.Property)]
    public sealed class InlinePropertyAttribute : Attribute
    {
        public float LabelWidth;
    }

    [Conditional("UNITY_EDITOR"), AttributeUsage(AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.Method)]
    public sealed class OnInspectorGUIAttribute : Attribute
    {
        public OnInspectorGUIAttribute() { }
        public OnInspectorGUIAttribute(string action, bool append = false)
        {
            if (append) Append = action;
            else Prepend = action;
        }
        public OnInspectorGUIAttribute(string prepend, string append) { Prepend = prepend; Append = append; }
        public string Prepend, Append;
    }

    /// <summary>Values supplied by a named inspector state callback. Null leaves the existing setting alone.</summary>
    public struct InspectorMemberState
    {
        public bool? Visible, Enabled, Expanded;
    }

    [Conditional("UNITY_EDITOR"), AttributeUsage(AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.Method)]
    public sealed class OnInspectorInitAttribute : Attribute
    {
        public OnInspectorInitAttribute(string action = null) => Action = action;
        public string Action;
    }

    [Conditional("UNITY_EDITOR"), AttributeUsage(AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.Method)]
    public sealed class OnInspectorDisposeAttribute : Attribute
    {
        public OnInspectorDisposeAttribute(string action = null) => Action = action;
        public string Action;
    }

    [Conditional("UNITY_EDITOR"), AttributeUsage(AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.Method)]
    public sealed class OnStateUpdateAttribute : Attribute
    {
        public OnStateUpdateAttribute(string action) => Action = action;
        public string Action;
    }

    [Conditional("UNITY_EDITOR"), AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
    public sealed class ShowDrawerChainAttribute : Attribute { }

    [Conditional("UNITY_EDITOR"), AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
    public sealed class ShowPropertyResolverAttribute : Attribute { }

    [Conditional("UNITY_EDITOR"), AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
    public sealed class HideDuplicateReferenceBoxAttribute : Attribute { }

    [Conditional("UNITY_EDITOR"), AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
    public sealed class SuppressInvalidAttributeErrorAttribute : Attribute { }

    [Conditional("UNITY_EDITOR"), AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
    public sealed class TypeSelectorSettingsAttribute : Attribute
    {
        public bool ShowNoneItem = true, ShowCategories = true, PreferNamespaces = true;
        public string FilterTypesFunction;
    }

    [Conditional("UNITY_EDITOR"), AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Enum)]
    public sealed class TypeRegistryItemAttribute : Attribute
    {
        public TypeRegistryItemAttribute(string path) => Path = path;
        public string Path;
    }
}
