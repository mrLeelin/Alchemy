using System;
using System.Collections.Generic;
using Alchemy.Inspector;
using UnityEngine;

namespace Alchemy.Editor.Examples
{
    [HideScriptField, ExampleTab("Custom Context Menu")]
    internal sealed class CustomContextMenuExample : ScriptableObject
    {
        [CustomContextMenu("Value/Double", nameof(Double)), CustomContextMenu("Value/Reset", nameof(ResetValue))]
        public int MyProperty = 3;
        void Double() => MyProperty *= 2;
        void ResetValue() => MyProperty = 0;
    }

    [HideScriptField, ExampleTab("Disable Context Menu")]
    internal sealed class DisableContextMenuExample : ScriptableObject
    {
        [CustomContextMenu("Reset number", nameof(ResetValue))] public int WithMenu = 10;
        [DisableContextMenu, CustomContextMenu("Reset number", nameof(ResetValue))] public int NoRightClickField = 19;
        [DisableContextMenu] public List<int> NoRightClickList = new List<int> { 2, 3, 5 };
        void ResetValue() => WithMenu = NoRightClickField = 0;
    }

    [HideScriptField, ExampleTab("Hide Duplicate Reference Box")]
    internal sealed class DuplicateReferenceExample : ScriptableObject
    {
        [Serializable] public class ReferenceData { public int Number = 7; }
        [SerializeReference] public ReferenceData FirstObject;
        [SerializeReference] public ReferenceData WithReferenceBox;
        [SerializeReference, HideDuplicateReferenceBox] public ReferenceData WithoutReferenceBox;
        void OnEnable()
        {
            if (FirstObject != null) return;
            FirstObject = new ReferenceData();
            WithReferenceBox = WithoutReferenceBox = FirstObject;
        }
    }

    [HideScriptField, ExampleTab("Inline Property")]
    internal sealed class InlinePropertyExample : ScriptableObject
    {
        public Vector3 Vector3;
        [Serializable, InlineProperty(LabelWidth = 20)] public struct Coordinates { public int X, Y, Z; }
        public Coordinates MyVector3Int;
        [Serializable] public struct Pair { public int X, Y; }
        [InlineProperty(LabelWidth = 20)] public Pair MyVector2Int;
    }

    [HideScriptField, ExampleTab("Suffix Label")]
    internal sealed class SuffixLabelExample : ScriptableObject
    {
        [SuffixLabel("Prefab")] public GameObject GameObject;
        [SuffixLabel("m/s", true)] public float Speed;
        [SuffixLabel("radians", true)] public float Angle;
        [SuffixLabel("$Suffix", true)] public string Suffix = "Dynamic suffix label";
    }

    [HideScriptField, ExampleTab("Property Tooltip")]
    internal sealed class PropertyTooltipExample : ScriptableObject
    {
        [PropertyTooltip("Number of items to collect.")] public int MyInt;
        [PropertyTooltip("$Tooltip")] public string Tooltip = "Dynamic tooltip";
        [PropertyTooltip("$Tooltip"), Button] public void ButtonWithTooltip() => MyInt++;
    }

    [HideScriptField, ExampleTab("Info Box")]
    internal sealed class InfoMessagesExample : ScriptableObject
    {
        [Title("InfoBox message types"), HelpBox("Default info box.")] public int A;
        [HelpBox("Warning info box.", UnityEngine.UIElements.HelpBoxMessageType.Warning)] public int B;
        [HelpBox("Error info box.", UnityEngine.UIElements.HelpBoxMessageType.Error)] public int C;
        [HelpBox("Message without an icon.", UnityEngine.UIElements.HelpBoxMessageType.None)] public int D;
    }

    [HideScriptField, ExampleTab("On Inspector GUI")]
    internal sealed class InspectorGUIExample : ScriptableObject
    {
        [OnInspectorGUI(nameof(DrawPreview), append: true)] public Texture2D Texture;
        void DrawPreview()
        {
            GUILayout.Box(Texture != null ? Texture : Texture2D.whiteTexture, GUILayout.Width(96), GUILayout.Height(96));
        }
        [OnInspectorGUI] void DrawMessage() => GUILayout.Label("Assign a texture to change the preview.");
    }

    [HideScriptField, ExampleTab("On Inspector Init")]
    internal sealed class MemberInitExample : ScriptableObject
    {
        [ShowInInspector] public string CurrentTime => DateTime.Now.ToLongTimeString();
        [ReadOnly] public string TimeWhenOpened;
        [OnInspectorInit] void Initialize() => TimeWhenOpened = DateTime.Now.ToLongTimeString();
    }

    [HideScriptField, ExampleTab("On Inspector Dispose")]
    internal sealed class MemberDisposeExample : ScriptableObject
    {
        [Serializable] public abstract class Step { public string Name = "Step"; }
        [Serializable] public class Timer : Step
        {
            public float Seconds = 1;
            [OnInspectorDispose] void Closing() => Debug.Log("Disposed the timer inspector.");
        }
        [SerializeReference] public Step PolymorphicField = new Timer();
    }

    [HideScriptField, ExampleTab("Another Propertys State")]
    internal sealed class LinkedStateExample : ScriptableObject
    {
        [OnStateUpdate(nameof(ListState))] public List<string> List = new List<string> { "First", "Second" };
        public bool ExpandList;
        InspectorMemberState ListState => new InspectorMemberState { Expanded = ExpandList };
    }

    [HideScriptField, ExampleTab("Expanded State")]
    internal sealed class ExpandedStateExample : ScriptableObject
    {
        public bool ExpandList = true;
        [OnStateUpdate(nameof(ListState))] public List<int> List = new List<int> { 1, 2, 3 };
        InspectorMemberState ListState => new InspectorMemberState { Expanded = ExpandList };
    }

    [HideScriptField, ExampleTab("Visible State")]
    internal sealed class VisibleStateExample : ScriptableObject
    {
        [OnStateUpdate(nameof(NumberState))] public int MyInt = 3;
        public bool ToggleMyInt = true;
        InspectorMemberState NumberState => new InspectorMemberState { Visible = ToggleMyInt };
    }

    [HideScriptField, ExampleTab("Type Selector Settings")]
    internal sealed class TypeSelectorExample : ScriptableObject
    {
        [ShowInInspector, TypeSelectorSettings] public Type Default;
        [ShowInInspector, TypeSelectorSettings(ShowCategories = true)] public Type CategoriesOn;
        [ShowInInspector, TypeSelectorSettings(ShowCategories = false)] public Type CategoriesOff;
        [ShowInInspector, TypeSelectorSettings(PreferNamespaces = true)] public Type NamespaceOn;
        [ShowInInspector, TypeSelectorSettings(PreferNamespaces = false)] public Type NamespaceOff;
        [ShowInInspector, TypeSelectorSettings(ShowNoneItem = true)] public Type NoneOn;
        [ShowInInspector, TypeSelectorSettings(ShowNoneItem = false)] public Type NoneOff;
        [ShowInInspector, TypeSelectorSettings(FilterTypesFunction = nameof(OnlyTextures))] public Type TextureType;
        bool OnlyTextures(Type candidate) => typeof(Texture).IsAssignableFrom(candidate);
    }

    [HideScriptField, ExampleTab("Type Registry Item Settings")]
    internal sealed class TypeRegistryExample : ScriptableObject
    {
        [Serializable] public abstract class PaintingTool { }
        [Serializable, TypeRegistryItem("Painting Tools/Brush")] public class Brush : PaintingTool { public int Size = 8; }
        [Serializable, TypeRegistryItem("Painting Tools/Eraser")] public class Eraser : PaintingTool { public float Strength = 1; }
        [SerializeReference] public PaintingTool PaintingItem;
    }

    [HideScriptField, ExampleTab("Suppress Invalid Attribute Error")]
    internal sealed class SuppressInvalidExample : ScriptableObject
    {
        [Range(0, 10)] public string InvalidAttributeError = "A numeric range on a string.";
        [Range(0, 10), SuppressInvalidAttributeError] public string SuppressedError = "Editable text";
    }

    [HideScriptField, ExampleTab("Show Drawer Chain")]
    internal sealed class ShowDrawerChainExample : ScriptableObject
    {
        [ShowDrawerChain, Range(0, 10)] public float SomeRange;
        public bool ToggleHideIf;
        [ShowDrawerChain, HideIf(nameof(ToggleHideIf)), ProgressBar(0, 5)] public float Meter = 2;
    }

    [HideScriptField, ExampleTab("Show Property Resolver")]
    internal sealed class ShowResolverExample : ScriptableObject
    {
        [ShowPropertyResolver] public string MyString;
        [ShowPropertyResolver] public List<int> MyList = new List<int> { 1, 2 };
        [ShowPropertyResolver, ShowInInspector] public Dictionary<int, Vector3> MyDictionary = new Dictionary<int, Vector3> { { 1, Vector3.one } };
    }

    [HideScriptField, ExampleTab("On Value Changed")]
    internal sealed class ShaderChangedExample : ScriptableObject
    {
        [OnValueChanged(nameof(CreateMaterial))] public Shader Shader;
        [ReadOnly, InlineEditor] public Material Material;
        [NonSerialized] Material previewMaterial;
        void CreateMaterial()
        {
            ReleasePreview();
            if (Shader != null) Material = previewMaterial = new Material(Shader) { hideFlags = HideFlags.DontSave };
        }
        void OnDisable() => ReleasePreview();
        void ReleasePreview()
        {
            if (previewMaterial == null) return;
            if (Material == previewMaterial) Material = null;
            if (Application.isPlaying) Destroy(previewMaterial);
            else DestroyImmediate(previewMaterial);
            previewMaterial = null;
        }
    }
}
