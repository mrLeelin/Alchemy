using System;

namespace Alchemy.Inspector
{
    /// <summary>Controls the presentation of a dictionary that is visible in the Inspector.</summary>
    /// <alchemy-attr-category>Collections</alchemy-attr-category>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
    public sealed class DictionaryDrawerSettingsAttribute : Attribute
    {
        public string KeyLabel { get; set; } = "Key";
        public string ValueLabel { get; set; } = "Value";
        public DictionaryDisplayOptions DisplayMode { get; set; } = DictionaryDisplayOptions.OneLine;

        /// <summary>Prevents adding, removing and renaming keys. Existing values remain editable.</summary>
        public bool IsReadOnly { get; set; }

        /// <summary>Preferred width in points of the key column in OneLine mode.</summary>
        public float KeyColumnWidth { get; set; } = 130f;
    }

    public enum DictionaryDisplayOptions
    {
        OneLine,
        Foldout,
        CollapsedFoldout,
        ExpandedFoldout,
    }
}
