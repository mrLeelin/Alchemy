using System;
using UnityEngine;

namespace Alchemy.Inspector
{
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
    public sealed class DisplayAsStringAttribute : Attribute
    {
        public DisplayAsStringAttribute(bool overflow = true, int fontSize = 0, TextAlignment alignment = TextAlignment.Left, bool enableRichText = false)
        {
            Overflow = overflow;
            FontSize = fontSize;
            Alignment = alignment;
            EnableRichText = enableRichText;
        }
        public bool Overflow;
        public TextAlignment Alignment;
        public int FontSize;
        public bool EnableRichText;
        public string Format;
    }

    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
    public sealed class MultiLinePropertyAttribute : Attribute
    {
        public MultiLinePropertyAttribute(int lines = 3) => Lines = lines;
        public int Lines;
    }

    public abstract class AssetPathPickerAttributeBase : PropertyAttribute
    {
        public bool AbsolutePath;
        public string ParentFolder;
        public bool RequireExistingPath;
        public bool UseBackslashes;
    }

    public sealed class FilePathAttribute : AssetPathPickerAttributeBase
    {
        public string Extensions;
        public bool IncludeFileExtension = true;
        public bool ReadOnly;
    }

    public sealed class FolderPathAttribute : AssetPathPickerAttributeBase { }

    [AttributeUsage(AttributeTargets.Field)]
    public sealed class AssetListAttribute : Attribute
    {
        public string AssetNamePrefix, Path, Tags, LayerNames, CustomFilterMethod;
        public bool AutoPopulate;
    }

    [AttributeUsage(AttributeTargets.Field)]
    public sealed class AssetSelectorAttribute : Attribute
    {
        public string[] SearchInFolders;
        public string Filter;
        public bool FlattenTreeView;
        public bool IsUniqueList = true;

        public string Paths
        {
            get => SearchInFolders == null ? null : string.Join("|", SearchInFolders);
            set => SearchInFolders = value?.Split('|');
        }
    }

    public sealed class ColorPaletteAttribute : PropertyAttribute
    {
        public ColorPaletteAttribute() { }
        public ColorPaletteAttribute(string paletteName) => PaletteName = paletteName;
        public string PaletteName;
        public bool ShowAlpha = true;
    }

    public sealed class ToggleLeftAttribute : PropertyAttribute { }

    [AttributeUsage(AttributeTargets.Field)]
    public sealed class ToggleAttribute : Attribute
    {
        public ToggleAttribute(string toggleMemberName) => ToggleMemberName = toggleMemberName;
        public string ToggleMemberName;
    }

    [AttributeUsage(AttributeTargets.Field)]
    public sealed class HideReferenceObjectPickerAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Class, Inherited = true)]
    public sealed class HideNetworkBehaviourFieldsAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Field)]
    public sealed class DisallowModificationsInAttribute : Attribute
    {
        public DisallowModificationsInAttribute(PrefabKind prefabKind) => PrefabKind = prefabKind;
        public PrefabKind PrefabKind { get; }
    }

    [AttributeUsage(AttributeTargets.Field)]
    public sealed class PolymorphicDrawerSettingsAttribute : Attribute
    {
        public bool ShowBaseType = true;
        public bool ReadOnlyIfNotNullReference;
    }

    [Flags]
    public enum TypeInclusionFilter
    {
        None = 0, IncludeConcreteTypes = 1, IncludeGenerics = 2, IncludeAbstracts = 4,
        IncludeInterfaces = 8, IncludeAll = 15
    }

    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
    public sealed class TypeDrawerSettingsAttribute : Attribute
    {
        public Type BaseType;
        public TypeInclusionFilter Filter = TypeInclusionFilter.IncludeConcreteTypes;
    }
}
