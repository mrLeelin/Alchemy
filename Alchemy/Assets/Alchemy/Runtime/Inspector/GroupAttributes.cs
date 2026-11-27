namespace Alchemy.Inspector
{
    /// <summary>Displays a heading above a group of inspector members.</summary>
    public sealed class TitleGroupAttribute : PropertyGroupAttribute
    {
        public TitleGroupAttribute(string groupPath) : base(groupPath) { }
    }

    /// <summary>Arranges members in a column without drawing a frame.</summary>
    public sealed class VerticalGroupAttribute : PropertyGroupAttribute
    {
        public VerticalGroupAttribute(string groupPath) : base(groupPath) { }
    }

    /// <summary>Arranges method buttons side by side within the named group.</summary>
    public sealed class ButtonGroupAttribute : PropertyGroupAttribute
    {
        public ButtonGroupAttribute(string groupPath = "Buttons") : base(groupPath) { }
    }

    /// <summary>
    /// Creates a group to display multiple members together.
    /// </summary>
    /// <alchemy-attr-category>Groups</alchemy-attr-category>
    public sealed class GroupAttribute : PropertyGroupAttribute
    {
        public GroupAttribute() { }

        public GroupAttribute(string groupPath) : base(groupPath) { }

        public GroupAttribute(int order) : base(order) { }

        public GroupAttribute(string groupPath, int order) : base(groupPath, order) { }
    }

    /// <summary>
    /// Creates a group that wraps multiple members in a box for display.
    /// </summary>
    /// <alchemy-attr-category>Groups</alchemy-attr-category>
    public sealed class BoxGroupAttribute : PropertyGroupAttribute
    {
        public BoxGroupAttribute() { }

        public BoxGroupAttribute(string groupPath) : base(groupPath) { }

        public BoxGroupAttribute(int order) : base(order) { }

        public BoxGroupAttribute(string groupPath, int order) : base(groupPath, order) { }

        public BoxGroupAttribute(string groupPath, bool showLabel = true, bool centerLabel = false) : base(groupPath)
        {
            ShowLabel = showLabel;
            CenterLabel = centerLabel;
        }

        public BoxGroupAttribute(string groupPath, bool showLabel, bool centerLabel, int order) : base(groupPath, order)
        {
            ShowLabel = showLabel;
            CenterLabel = centerLabel;
        }

        public bool ShowLabel { get; set; } = true;
        public bool CenterLabel { get; set; }
        /// <summary>Overrides the group name in the header. Prefix a member name with $ to read the title from it.</summary>
        public string LabelText { get; set; }
    }

    /// <summary>
    /// Creates a group that divides multiple members into tabs.
    /// Order controls this tab group among sibling groups only; tab order follows member declaration order.
    /// </summary>
    /// <alchemy-attr-category>Groups</alchemy-attr-category>
    public sealed class TabGroupAttribute : PropertyGroupAttribute
    {
        public TabGroupAttribute(string tabName)
        {
            TabName = tabName;
        }

        public TabGroupAttribute(string groupPath, string tabName) : base(groupPath)
        {
            TabName = tabName;
        }

        public TabGroupAttribute(string tabName, int order) : base(order)
        {
            TabName = tabName;
        }

        public TabGroupAttribute(string groupPath, string tabName, int order) : base(groupPath, order)
        {
            TabName = tabName;
        }

        /// <summary>
        /// The name of the tab.
        /// </summary>
        public string TabName { get; }
    }

    /// <summary>
    /// Creates collapsible groups for multiple members.
    /// </summary>
    /// <alchemy-attr-category>Groups</alchemy-attr-category>
    public sealed class FoldoutGroupAttribute : PropertyGroupAttribute
    {
        public FoldoutGroupAttribute() { }

        public FoldoutGroupAttribute(string groupPath) : base(groupPath) { }

        public FoldoutGroupAttribute(int order) : base(order) { }

        public FoldoutGroupAttribute(string groupPath, int order) : base(groupPath, order) { }

        public FoldoutGroupAttribute(string groupPath, bool expanded) : base(groupPath) => Expanded = expanded;

        public FoldoutGroupAttribute(string groupPath, bool expanded, int order) : base(groupPath, order) => Expanded = expanded;

        /// <summary>Initial expansion when there is no previously saved state for this group.</summary>
        public bool Expanded
        {
            get => expanded;
            set
            {
                expanded = value;
                HasDefinedExpanded = true;
            }
        }

        public bool HasDefinedExpanded { get; private set; }
        bool expanded;
    }

    /// <summary>
    /// Creates a group that displays multiple members horizontally.
    /// </summary>
    /// <alchemy-attr-category>Groups</alchemy-attr-category>
    public sealed class HorizontalGroupAttribute : PropertyGroupAttribute
    {
        public HorizontalGroupAttribute() { }

        public HorizontalGroupAttribute(string groupPath) : base(groupPath) { }

        public HorizontalGroupAttribute(int order) : base(order) { }

        public HorizontalGroupAttribute(string groupPath, int order) : base(groupPath, order) { }
    }

    /// <summary>
    /// Creates an inline group that displays members without additional visual chrome.
    /// </summary>
    /// <alchemy-attr-category>Groups</alchemy-attr-category>
    public sealed class InlineGroupAttribute : PropertyGroupAttribute
    {
        public InlineGroupAttribute() { }

        public InlineGroupAttribute(string groupPath) : base(groupPath) { }

        public InlineGroupAttribute(int order) : base(order) { }

        public InlineGroupAttribute(string groupPath, int order) : base(groupPath, order) { }
    }
}
