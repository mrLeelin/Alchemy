using System;
using System.Collections.Generic;
using Alchemy.Inspector;
using UnityEngine;

namespace Alchemy.Editor.Examples
{
    [HideScriptField, ExampleTab("Disallow Modifications In Attribute")]
    internal sealed class InspectorProtectedFieldsExample : ScriptableObject
    {
        [DisallowModificationsIn(PrefabKind.PrefabInstanceAndNonPrefabInstance)] public string InstanceAndNonPrefab;
        [DisallowModificationsIn(PrefabKind.InstanceInScene)] public string InstanceInScene;
        [DisallowModificationsIn(PrefabKind.InstanceInPrefab)] public string InstanceInPrefab;
        [DisallowModificationsIn(PrefabKind.Variant)] public string Variant;
        [DisallowModificationsIn(PrefabKind.NonPrefabInstance)] public string NonPrefabInstance;
        [DisallowModificationsIn(PrefabKind.PrefabInstance)] public string PrefabInstance;
    }

    [HideScriptField, ExampleTab("Asset List")]
    internal sealed class InspectorAssetListExample : ScriptableObject
    {
        [AssetList] public Material SingleObject;
        [AssetList] public List<Material> Assets = new List<Material>();
        [AssetList(AssetNamePrefix = "Default")] public Material[] DefaultMaterials;
        [AssetList(Path = "Assets")] public List<ScriptableObject> ProjectSettingsAssets;
    }

    [HideScriptField, ExampleTab("Asset Selector")]
    internal sealed class InspectorAssetSelectorExample : ScriptableObject
    {
        [AssetSelector] public Material AnyMaterial;
        [AssetSelector] public List<Material> Materials;
        [AssetSelector(FlattenTreeView = true)] public Texture2D FlatTextureMenu;
        [AssetSelector(Paths = "Assets")] public ScriptableObject ProjectAsset;
        [AssetSelector(Filter = "t:Material")] public UnityEngine.Object FilteredAsset;
    }

    [HideScriptField, ExampleTab("Color Palette")]
    internal sealed class InspectorPaletteExample : ScriptableObject
    {
        [ColorPalette] public Color ColorOptions = Color.white;
        [ColorPalette("Underwater")] public Color UnderwaterColor = Color.cyan;
        [ColorPalette("My Palette")] public Color MyColor = Color.white;
        public string DynamicPaletteName = "Country";
        [ColorPalette("$DynamicPaletteName")] public Color DynamicPaletteColor = Color.white;
        [ColorPalette("Country")] public Color[] ColorArray = { Color.yellow, Color.green };
    }

    [HideScriptField, ExampleTab("File Path")]
    internal sealed class InspectorFilePathExample : ScriptableObject
    {
        [FilePath] public string UnityProjectPath;
        [FilePath(ParentFolder = "Assets")] public string RelativeToParentPath;
        [FilePath(ParentFolder = "Assets/Resources", IncludeFileExtension = false)] public string ResourcePath;
        [BoxGroup("Conditions"), FilePath(Extensions = "cs")] public string ScriptFiles;
        [BoxGroup("Conditions"), FilePath(AbsolutePath = true)] public string AbsolutePath;
        [BoxGroup("Conditions"), FilePath(RequireExistingPath = true)] public string ExistingPath;
        [BoxGroup("Conditions"), FilePath(UseBackslashes = true)] public string Backslashes;
        [BoxGroup("Member referencing"), FilePath(ParentFolder = "$DynamicParent", Extensions = "$DynamicExtensions")]
        public string DynamicFilePath;
        [BoxGroup("Member referencing")] public string DynamicParent = "Assets";
        [BoxGroup("Member referencing")] public string DynamicExtensions = "cs, unity, jpg";
        [FilePath] public string[] Files;
    }

    [HideScriptField, ExampleTab("Folder Path")]
    internal sealed class InspectorFolderPathExample : ScriptableObject
    {
        [FolderPath] public string UnityProjectPath;
        [FolderPath(ParentFolder = "Assets")] public string RelativeToParentPath;
        [FolderPath(ParentFolder = "Assets/Resources")] public string ResourcePath;
        [BoxGroup("Conditions"), FolderPath(AbsolutePath = true)] public string AbsolutePath;
        [BoxGroup("Conditions"), FolderPath(RequireExistingPath = true)] public string ExistingPath;
        [BoxGroup("Conditions"), FolderPath(UseBackslashes = true)] public string Backslashes;
        [BoxGroup("Member referencing"), FolderPath(ParentFolder = "$DynamicParent")] public string DynamicFolderPath;
        [BoxGroup("Member referencing")] public string DynamicParent = "Assets";
        [FolderPath] public string[] Folders;
    }

    [HideScriptField, ExampleTab("Hide Reference Object Picker")]
    internal sealed class InspectorReferencePickerExample : ScriptableObject
    {
        [Serializable] public class Entry { public int Amount = 3; }
        [HideReferenceObjectPicker, SerializeReference] public Entry HiddenPicker = new Entry();
        [SerializeReference] public Entry VisiblePicker = new Entry();
    }

    [HideScriptField, ExampleTab("Polymorphic Drawer Settings")]
    internal sealed class InspectorPolymorphicSettingsExample : ScriptableObject
    {
        [Serializable] public class Entry { public int Amount; }
        [Serializable] public class NamedEntry : Entry { public string Name; }
        [SerializeReference] public Entry Default;
        [SerializeReference, PolymorphicDrawerSettings(ShowBaseType = false)] public Entry HideBaseType;
        [SerializeReference, PolymorphicDrawerSettings(ReadOnlyIfNotNullReference = true)] public Entry LockTypeWhenAssigned;
    }

    [HideScriptField, ExampleTab("Type Drawer Settings Attribute")]
    internal sealed class InspectorTypeSettingsExample : ScriptableObject
    {
        [SerializeField, HideInInspector] string selectedType;
        [ShowInInspector, TypeDrawerSettings(BaseType = typeof(Component))]
        public Type ComponentType
        {
            get => string.IsNullOrEmpty(selectedType) ? null : Type.GetType(selectedType);
            set => selectedType = value?.AssemblyQualifiedName;
        }

        [ShowInInspector, TypeDrawerSettings(Filter = TypeInclusionFilter.IncludeAll)]
        public Type AnyType { get; set; }

        [ShowInInspector, TypeDrawerSettings(Filter = TypeInclusionFilter.IncludeInterfaces)]
        public Type InterfaceType { get; set; }
    }

    [HideScriptField, ExampleTab("Toggle")]
    internal sealed class InspectorToggleExample : ScriptableObject
    {
        [Serializable]
        public class Options
        {
            public bool Enabled;
            public int Amount = 5;
            public Color Tint = Color.white;
        }

        [Toggle(nameof(Options.Enabled))] public Options Toggler = new Options();
        [Toggle(nameof(Options.Enabled))] public Options Toggleable = new Options { Enabled = true };
    }

    [HideScriptField, ExampleTab("Toggle Left")]
    internal sealed class InspectorToggleLeftExample : ScriptableObject
    {
        [ToggleLeft] public bool LeftToggled;
        [EnableIf(nameof(LeftToggled))] public int A;
        [EnableIf(nameof(LeftToggled))] public bool B;
        [EnableIf(nameof(LeftToggled))] public bool C;
    }

    [HideScriptField, ExampleTab("Modes")]
    internal sealed class InspectorInlineModesExample : ScriptableObject
    {
        public class InlineOptions : ScriptableObject { public float Strength = .75f; }
        [InlineEditor(InlineEditorObjectFieldModes.Boxed)] public InlineOptions Boxed;
        [InlineEditor(InlineEditorObjectFieldModes.Foldout)] public InlineOptions Foldout;
        [InlineEditor(InlineEditorObjectFieldModes.CompletelyHidden)] public InlineOptions CompletelyHidden;
        [InlineEditor(InlineEditorObjectFieldModes.Hidden)] public InlineOptions OnlyHiddenWhenNotNull;
        [NonSerialized] InlineOptions temporary;
        void OnEnable()
        {
            temporary = ScriptableObject.CreateInstance<InlineOptions>();
            temporary.hideFlags = HideFlags.HideInHierarchy | HideFlags.DontSave;
            if (!Boxed) Boxed = temporary;
            if (!Foldout) Foldout = temporary;
            if (!CompletelyHidden) CompletelyHidden = temporary;
            if (!OnlyHiddenWhenNotNull) OnlyHiddenWhenNotNull = temporary;
        }
        void OnDisable() { if (temporary) DestroyImmediate(temporary); }
    }
}
