using System;

namespace Alchemy.Inspector
{
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.Method, AllowMultiple = true)]
    public abstract class ConditionalGroupAttribute : PropertyGroupAttribute
    {
        protected ConditionalGroupAttribute(string path, bool animate) : base(path)
        {
            Condition = path.Substring(path.LastIndexOf('/') + 1);
            Animate = animate;
        }

        public string Condition { get; set; }
        public string MemberName { get => Condition; set => Condition = value; }
        public bool Animate { get; set; }
        public object Value { get => expected; set { expected = value; HasValue = true; } }
        public bool HasValue { get; private set; }
        object expected;
    }

    public sealed class HideIfGroupAttribute : ConditionalGroupAttribute
    {
        public HideIfGroupAttribute(string path, bool animate = true) : base(path, animate) { }
        public HideIfGroupAttribute(string path, object value, bool animate = true) : this(path, animate) => Value = value;
    }

    public sealed class ShowIfGroupAttribute : ConditionalGroupAttribute
    {
        public ShowIfGroupAttribute(string path, bool animate = true) : base(path, animate) { }
        public ShowIfGroupAttribute(string path, object value, bool animate = true) : this(path, animate) => Value = value;
    }

    public sealed class ToggleGroupAttribute : PropertyGroupAttribute
    {
        public ToggleGroupAttribute(string toggleMemberName, int order = 0, string groupTitle = null)
            : base(toggleMemberName, order) => ToggleGroupTitle = groupTitle;
        public ToggleGroupAttribute(string toggleMemberName, string groupTitle) : this(toggleMemberName, 0, groupTitle) { }
        public string ToggleGroupTitle { get; set; }
        public bool CollapseOthersOnExpand { get; set; }
    }

    public sealed class ResponsiveButtonGroupAttribute : PropertyGroupAttribute
    {
        public ResponsiveButtonGroupAttribute(string group = "Buttons") : base(group) { }
    }

    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = true)]
    public sealed class InlineButtonAttribute : Attribute
    {
        public InlineButtonAttribute(string action, string label = null) { Action = action; Label = label; }
        public string Action { get; }
        public string Label { get; set; }
        public string ShowIf { get; set; }
    }

    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.Method)]
    public sealed class HideInInlineEditorsAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.Method)]
    public sealed class ShowInInlineEditorsAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.Method)]
    public sealed class DisableInInlineEditorsAttribute : Attribute { }
}
