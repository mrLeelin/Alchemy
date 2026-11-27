using System;
using System.Diagnostics;

namespace Alchemy.Inspector
{
    /// <summary>Displays the named values of an enum as buttons. Flags can be combined.</summary>
    /// <alchemy-attr-category>General</alchemy-attr-category>
    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
    public sealed class EnumToggleButtonsAttribute : Attribute { }

    /// <summary>Displays an enum selector with previous and next buttons for its named values.</summary>
    /// <alchemy-attr-category>General</alchemy-attr-category>
    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
    public sealed class EnumPagingAttribute : Attribute { }
}
