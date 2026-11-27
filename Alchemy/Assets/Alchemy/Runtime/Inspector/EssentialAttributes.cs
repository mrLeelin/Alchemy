using System;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.UIElements;

namespace Alchemy.Inspector
{
    public enum TitleAlignments { Left, Centered, Right, Split }
    public enum InfoMessageType { None, Info, Warning, Error }

    [Conditional("UNITY_EDITOR"), AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
    public sealed class EnableGUIAttribute : Attribute { }

    [Conditional("UNITY_EDITOR"), AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
    public sealed class DelayedPropertyAttribute : Attribute { }

    [Conditional("UNITY_EDITOR"), AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
    public sealed class TypeFilterAttribute : Attribute
    {
        public string FilterGetter;
        public TypeFilterAttribute(string filterGetter) => FilterGetter = filterGetter;
    }

    [Conditional("UNITY_EDITOR"), AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
    public sealed class CustomValueDrawerAttribute : Attribute
    {
        public string Action;
        public CustomValueDrawerAttribute(string action) => Action = action;
    }

    [Conditional("UNITY_EDITOR"), AttributeUsage(AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.Method)]
    public sealed class GUIColorAttribute : Attribute
    {
        public Color Color;
        public string GetColor;
        public GUIColorAttribute(float r, float g, float b, float a = 1) => Color = new Color(r, g, b, a);
        public GUIColorAttribute(string getColor) => GetColor = getColor;
    }

    [Conditional("UNITY_EDITOR"), AttributeUsage(AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.Method)]
    public sealed class PropertySpaceAttribute : Attribute
    {
        public float SpaceBefore, SpaceAfter;
        public PropertySpaceAttribute(float spaceBefore = 8, float spaceAfter = 0)
        {
            SpaceBefore = spaceBefore;
            SpaceAfter = spaceAfter;
        }
    }

    [Conditional("UNITY_EDITOR"), AttributeUsage(AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.Method, AllowMultiple = true)]
    public sealed class DetailedInfoBoxAttribute : Attribute
    {
        public string Message, Details, VisibleIf;
        public HelpBoxMessageType InfoMessageType;
        public DetailedInfoBoxAttribute(string message, string details, HelpBoxMessageType infoMessageType = HelpBoxMessageType.Info, string visibleIf = null)
        {
            Message = message;
            Details = details;
            InfoMessageType = infoMessageType;
            VisibleIf = visibleIf;
        }
    }

    [Conditional("UNITY_EDITOR"), AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Interface)]
    public sealed class TypeInfoBoxAttribute : Attribute
    {
        public string Message;
        public TypeInfoBoxAttribute(string message) => Message = message;
    }

    [Conditional("UNITY_EDITOR"), AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Field | AttributeTargets.Property)]
    public sealed class SearchableAttribute : Attribute
    {
        public bool Recursive = true;
        public bool FuzzySearch = true;
    }
}
