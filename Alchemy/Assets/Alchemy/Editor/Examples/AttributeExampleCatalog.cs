using System;
using System.Collections.Generic;
using Alchemy.Inspector;
using UnityEngine;

namespace Alchemy.Editor.Examples
{
    internal static partial class AttributeExampleCatalog
    {
        const string Guides = "https://annulusgames.github.io/Alchemy/articles/en/";
        const string Attributes = Guides + "attributes/";
        const string UnityApi = "https://docs.unity3d.com/ScriptReference/";

        internal static IEnumerable<ExamplePage> GetPages()
        {
            yield return new ExamplePage("Essentials", "Assets Only", "Choose a project asset for a reference. The object field excludes scene instances.", Attributes + "assets-only.html", typeof(AssetsOnlyExample));
            yield return new ExamplePage("Essentials", "Custom Value Drawer", "Draw a field or collection row with a named static or instance IMGUI method. Change From and To to adjust the limits.", null, typeof(CustomValueDrawerExample));
            yield return new ExamplePage("Essentials", "Delayed Property", "Enter the value or leave the field to commit an edit to a field or writable property.", UnityApi + "DelayedAttribute.html", typeof(DelayedFieldExample)) { SingleExampleTitle = "Delayed Property" };
            yield return new ExamplePage("Essentials", "Detailed Info Box", "Expand the summary to read the details, then collapse it to return to the field.", null, typeof(DetailedInfoBoxExample));
            yield return new ExamplePage("Essentials", "Enable GUI", "Compare a disabled getter with a getter whose control allows focus and copying.", null, typeof(EnableGUIExample));
            yield return new ExamplePage("Essentials", "GUIColor", "Tint fields and buttons using numbers, a named color, a hex string or a color member.", null, typeof(GUIColorExample));
            yield return new ExamplePage("Essentials", "Hide Label", "Remove the field label while keeping the control itself.", Attributes + "hide-label.html", typeof(HideLabelExample));
            yield return new ExamplePage("Essentials", "Property Order", "Alchemy uses Order. Lower values place members earlier among their siblings.", Attributes + "order.html", typeof(OrderExample)) { SingleExampleTitle = "Property Order" };
            yield return new ExamplePage("Essentials", "Property Space", "Add space before or after a field, property or method.", null, typeof(SpaceExample));
            yield return new ExamplePage("Essentials", "Read Only", "Display the current value and prevent edits through this Inspector.", Attributes + "read-only.html", typeof(ReadOnlyExample));
            yield return new ExamplePage("Essentials", "Required", "An empty reference shows a validation message. Assign an asset to clear it.", Attributes + "required.html", typeof(RequiredExample));
            yield return new ExamplePage("Essentials", "Required In", "Apply a reference requirement only in selected prefab contexts. To observe a prefab-instance rule, save the component and attach it to a prefab instance.", Attributes + "required-in.html", typeof(RequiredInExample));
            yield return new ExamplePage("Essentials", "Searchable", "Filter inspector members or list rows by name, type and serialized value. Clear the search to restore the full inspector.", null, typeof(SearchablePerksExample), typeof(SearchableInspectorExample), typeof(SearchableMembersExample));
            yield return new ExamplePage("Essentials", "Show In Inspector", "Expose a C# property or a nonserialized field for inspection. A getter-only property displays a computed value.", Attributes + "show-in-inspector.html", typeof(PropertyTargetsExample), typeof(InspectPropertiesExample), typeof(StaticInspectorsExample));
            yield return new ExamplePage("Essentials", "Title", "Add a heading and optional subtitle above a member.", Attributes + "title.html", typeof(TitleExample));
            yield return new ExamplePage("Essentials", "Type Filter", "Choose among the concrete types returned by a named provider. Enable movement to add another choice.", Guides + "serialize-reference.html", typeof(TypeFilterExample));
            yield return new ExamplePage("Essentials", "Type Info Box", "Expand the nested settings to see the message declared on their type.", null, typeof(TypeInfoBoxExample));
            yield return new ExamplePage("Essentials", "Validate Input", "Validate the edited value with a named predicate. A negative speed triggers the warning.", Attributes + "validate-input.html", typeof(ValidateInputExample));
            yield return new ExamplePage("Essentials", "Value Dropdown", "Populate a selector using a named field, readable property, or method. The label can differ from the stored value.", Guides + "value-dropdown.html", typeof(ValueDropdownExample));

            yield return new ExamplePage("Buttons", "Button", "Call methods, edit parameters, select an icon or place several buttons side by side.", null, typeof(ButtonExample), typeof(ButtonParametersExample), typeof(IconButtonsExample), typeof(ButtonGroupExample));
            yield return new ExamplePage("Buttons", "Button Group", "Group related methods side by side, including inside titled boxes.", null, typeof(ButtonGroupExample), typeof(BigTitleGroupExample));
            yield return new ExamplePage("Buttons", "Inline Button", "Invoke one or more named methods next to the field they edit.", null, typeof(InlineActionsExample));

            yield return new ExamplePage("Collections", "List Drawer Settings", "Configure list indices, row labels, paging, drag handles and add/remove controls. A structurally read-only list still allows its existing values to be edited.", "package:Documentation~/InspectorExamples.html#list-drawer-settings", typeof(IndexedListExample), typeof(LockedListExample), typeof(NamedRowsExample), typeof(PagedListExample));
            yield return new ExamplePage("Collections", "Dictionary Drawer Settings", "Edit keys and values, label the columns, or lock the key set. ShowInInspector shows an in-memory dictionary. Alchemy serialization is required to save a Dictionary field on a component.", "package:Documentation~/InspectorExamples.html#dictionary-drawer-settings", typeof(DictionaryExample), typeof(LockedDictionaryExample)
#if ALCHEMY_SUPPORT_SERIALIZATION
                , typeof(SerializedDictionaryExample)
#endif
            );
            yield return new ExamplePage("Collections", "Required List Length", "Change the collection size to exercise the minimum and maximum length checks.", Attributes + "required-list-length.html", typeof(ListLengthExample)) { SingleExampleTitle = "Required List Length" };
            yield return new ExamplePage("Collections", "On List View Changed", "Edit a row to receive the changed index and value in a method.", Attributes + "on-list-view-changed.html", typeof(ListCallbackExample));
            yield return new ExamplePage("Collections", "List View Settings", "Use the native Alchemy settings to configure the border, selection, size control and drag behavior of a Unity list.", Attributes + "list-view-settings.html", typeof(ListViewSettingsExample));
            yield return new ExamplePage("Collections", "Table List", "Draw Unity-serialized lists and arrays as editable tables with grouped columns, row actions, pagination and sizing controls.", null, typeof(TableListExample));
            yield return new ExamplePage("Collections", "Table Matrix", "Edit rectangular arrays in a grid. These components store array cells in Unity-serialized fields so edits survive a reload.", null, typeof(TableMatrixExample), typeof(TitledMatrixExample), typeof(TransposedMatrixExample));

            yield return new ExamplePage("Conditionals", "Show If", "Select Ranged to reveal the range, or toggle advanced settings to show a second field.", "package:Documentation~/InspectorExamples.html#member-conditions", typeof(ShowIfExample));
            yield return new ExamplePage("Conditionals", "Hide If", "A named boolean member can hide a field. Multiple conditions can be stacked on a member.", "package:Documentation~/InspectorExamples.html#member-conditions", typeof(HideIfExample));
            yield return new ExamplePage("Conditionals", "Enable If", "Only allow editing when a named condition is satisfied.", "package:Documentation~/InspectorExamples.html#member-conditions", typeof(EnableIfExample));
            yield return new ExamplePage("Conditionals", "Disable If", "Prevent editing when the mode matches the specified enum constant.", "package:Documentation~/InspectorExamples.html#member-conditions", typeof(DisableIfExample));
            yield return new ExamplePage("Conditionals", "Hide In Play Mode", "This field is visible in Edit Mode. Enter Play Mode to hide it.", Attributes + "hide-in-play-mode.html", typeof(HideInPlayModeExample));
            yield return new ExamplePage("Conditionals", "Hide In Edit Mode", "This field appears after entering Play Mode.", Attributes + "hide-in-edit-mode.html", typeof(HideInEditModeExample));
            yield return new ExamplePage("Conditionals", "Disable In Play Mode", "Lock a setting while the game runs.", Attributes + "disable-in-play-mode.html", typeof(DisableInPlayModeExample));
            yield return new ExamplePage("Conditionals", "Disable In Edit Mode", "Enable a member only while the game runs.", Attributes + "disable-in-edit-mode.html", typeof(DisableInEditModeExample));
            yield return new ExamplePage("Conditionals", "Show In", "Show a field on a prefab asset. Save the component and inspect it on a prefab to compare the prefab context with this preview.", Attributes + "show-in.html", typeof(ShowInExample));
            yield return new ExamplePage("Conditionals", "Hide In", "Hide a field on a prefab asset. Save the component and inspect it on a prefab to see the field disappear.", Attributes + "hide-in.html", typeof(HideInExample));
            yield return new ExamplePage("Conditionals", "Enable In", "Enable a field on a prefab instance in a scene. Save the component and attach it to an instance to edit the field.", Attributes + "enable-in.html", typeof(EnableInExample));
            yield return new ExamplePage("Conditionals", "Disable In", "Lock a field on prefab assets. Save the component and inspect it on a prefab to see the disabled control.", Attributes + "disable-in.html", typeof(DisableInExample));

            yield return new ExamplePage("Groups", "Box Group", "BoxGroup organizes related members inside a box with an optional title. Use the same group path on each member to place them together.", "package:Documentation~/InspectorExamples.html#box-group", typeof(BoxGroupExample), typeof(BigTitleGroupExample), typeof(ButtonsInBoxesExample), typeof(MultipleStackedBoxesExample));
            yield return new ExamplePage("Groups", "Foldout Group", "Group fields, properties and methods under a collapsible header. The initial expansion is used until the user saves a preference.", "package:Documentation~/InspectorExamples.html#foldout-group", typeof(FoldoutExample), typeof(ButtonsInBoxesExample), typeof(NestedFoldoutExample));
            yield return new ExamplePage("Groups", "Hide If Group", "Hide an entire group, including its child boxes, when a named condition matches.", null, typeof(HideGroupExample));
            yield return new ExamplePage("Groups", "Horizontal Group", "Lay sibling members out side by side within a group.", Attributes + "horizontal-group.html", typeof(HorizontalGroupExample), typeof(ButtonsInBoxesExample), typeof(MultipleStackedBoxesExample));
            yield return new ExamplePage("Groups", "Responsive Button Group", "Resize the Inspector to wrap the buttons onto additional rows.", null, typeof(ResponsiveButtonsExample), typeof(BigTabsExample));
            yield return new ExamplePage("Groups", "Inline Group", "Group related members inside an undecorated container.", Attributes + "inline-group.html", typeof(InlineGroupExample));
            yield return new ExamplePage("Groups", "Tab Group", "Use different tab names within the same group path to switch between panels.", Attributes + "tab-group.html", typeof(TabGroupExample), typeof(BigTabsExample));
            yield return new ExamplePage("Groups", "Group", "Organize fields using a group path. Use a slash to place a group below another group.", Attributes + "group.html", typeof(GroupExample));

            yield return new ExamplePage("Enums", "Enum Toggle Buttons", "Use buttons to select one enum value or combine flags. The unadorned enum field retains Unity's normal selector.", "package:Documentation~/InspectorExamples.html#enum-toggle-buttons", typeof(EnumButtonsExample), typeof(FlagsExample));
            yield return new ExamplePage("Enums", "Enum Paging", "Step through the named enum values in declaration order, including enums with nonconsecutive values.", "package:Documentation~/InspectorExamples.html#enum-paging", typeof(EnumPagingExample), typeof(ChangingEditorToolExample));

            yield return new ExamplePage("Presentation", "Label Text", "Replace the display label without changing the serialized field name.", Attributes + "label-text.html", typeof(LabelTextExample));
            yield return new ExamplePage("Presentation", "Label Width", "Set the label column width in points.", Attributes + "label-width.html", typeof(LabelWidthExample));
            yield return new ExamplePage("Presentation", "Indent", "Indent a member relative to its siblings.", Attributes + "indent.html", typeof(IndentExample));
            yield return new ExamplePage("Presentation", "Preview", "Show a thumbnail beside an assigned asset reference.", Attributes + "preview.html", typeof(PreviewExample));
            yield return new ExamplePage("Presentation", "Inline Editor", "Display the Inspector for the referenced ScriptableObject inside the field.", Attributes + "inline-editor.html", typeof(InlineEditorExample), typeof(InspectorInlineModesExample));
            yield return new ExamplePage("Presentation", "Horizontal Line", "Draw a separator above the second field.", Attributes + "horizontal-line.html", typeof(HorizontalLineExample));
            yield return new ExamplePage("Presentation", "Blockquote", "Add a short note to a field.", Attributes + "blockquote.html", typeof(BlockquoteExample));
            yield return new ExamplePage("Presentation", "Help Box", "Place a message above a member and choose its severity.", Attributes + "help-box.html", typeof(HelpBoxExample));
            yield return new ExamplePage("Validation", "Scene Objects Only", "Assign a project asset to see the validation error. Save the component and inspect it in a scene to assign a scene reference.", Attributes + "scene-objects-only.html", typeof(SceneObjectsExample));
            yield return new ExamplePage("Validation", "Child Objects Only", "Save the component and attach it to a GameObject. Assigning a transform outside its hierarchy displays the validation error.", Attributes + "child-objects-only.html", typeof(ChildObjectsExample));
            yield return new ExamplePage("Events", "On Value Changed", "Invoke a callback when a serialized field changes. The examples create a temporary preview material and change the active scene tool.", null, typeof(ShaderChangedExample), typeof(ChangingEditorToolExample));
            yield return new ExamplePage("Events", "On Inspector Enable", "Opening the Inspector invokes the marked method and updates the status text.", Attributes + "on-inspector-enable.html", typeof(InspectorLifecycleExample));
            yield return new ExamplePage("Events", "On Inspector Disable", "Closing the current Inspector invokes its disable callback. Inspect the saved component to observe its lifecycle.", Attributes + "on-inspector-disable.html", typeof(InspectorLifecycleExample));
            yield return new ExamplePage("Events", "On Inspector Destroy", "Destroying the current Inspector invokes its destroy callback. Inspect the saved component to observe its lifecycle.", Attributes + "on-inspector-destroy.html", typeof(InspectorLifecycleExample));
            foreach (var page in GetAdditionalPages()) yield return page;
        }
    }

    [HideScriptField, ExampleTab("Scene And Assets Only")]
    internal sealed class AssetsOnlyExample : ScriptableObject
    {
        [Title("Assets only"), AssetsOnly] public List<GameObject> OnlyPrefabs = new List<GameObject>();
        [AssetsOnly] public GameObject Prefab;
        [AssetsOnly] public Material Material;
        [AssetsOnly] public MeshRenderer PrefabRenderer;
        [Title("Scene objects only"), SceneObjectsOnly] public List<GameObject> OnlySceneObjects = new List<GameObject>();
        [SceneObjectsOnly] public GameObject SceneObject;
        [SceneObjectsOnly] public MeshRenderer SceneRenderer;
    }

    [HideScriptField]
    internal sealed class DelayedFieldExample : ScriptableObject
    {
        [DelayedProperty] public int DelayedField;
        [ShowInInspector, DelayedProperty] public string DelayedProperty { get; set; }
    }

    [HideScriptField]
    internal sealed class HelpBoxExample : ScriptableObject
    {
        [HelpBox("This setting is shared by every instance.")]
        public float DefaultSpeed = 4;
    }

    [HideScriptField]
    internal sealed class HideLabelExample : ScriptableObject
    {
        [Title("Wide Colors"), HideLabel, ColorPalette] public Color WideColor1;
        [HideLabel, ColorPalette] public Color WideColor2;
        [Title("Wide Vector"), HideLabel] public Vector3 WideVector1;
        [HideLabel] public Vector4 WideVector2;
        [Title("Wide String"), HideLabel] public string WideString;
        [Title("Wide Multiline Text Field"), HideLabel, TextArea(3, 6)] public string WideMultilineTextField;
    }

    [HideScriptField]
    internal sealed class OrderExample : ScriptableObject
    {
        [Order(1)] public string Second = "Drawn second";
        [Order(-1)] public string First = "Drawn first";
    }

    [HideScriptField, ExampleTab("Space")]
    internal sealed class SpaceExample : ScriptableObject
    {
        public int Minimum = 2;
        [PropertySpace(18, 30)] public int Maximum = 12;
        [ShowInInspector, PropertySpace(8)] public string Property { get; set; }
    }

    [HideScriptField]
    internal sealed class ReadOnlyExample : ScriptableObject
    {
        public int BaseValue = 5;
        [ReadOnly] public string Identifier = "example";
        [ShowInInspector, ReadOnly] public int DoubleValue => BaseValue * 2;
        [ReadOnly] public int[] MyIntList = { 1, 2, 3, 4, 5, 6, 7 };
    }

    [HideScriptField]
    internal sealed class RequiredExample : ScriptableObject
    {
        [Required] public GameObject MyGameObject;
        [Required("Assign a rigidbody.")] public Rigidbody MyRigidbody;
        [Required("$DynamicMessage")] public GameObject GameObject;
        public string DynamicMessage = "Assign an object for this example.";
    }

    [HideScriptField, ExampleTab("Required In Attribute")]
    internal sealed class RequiredInExample : ScriptableObject
    {
        [RequiredIn(PrefabKind.InstanceInScene, "The scene instance needs a target.")]
        public Transform Target;
        [RequiredIn(PrefabKind.InstanceInPrefab)] public GameObject InstanceInPrefab;
        [RequiredIn(PrefabKind.Regular)] public GameObject Regular;
        [RequiredIn(PrefabKind.Variant)] public GameObject Variant;
        [RequiredIn(PrefabKind.NonPrefabInstance)] public GameObject NonPrefabInstance;
        [RequiredIn(PrefabKind.PrefabInstance)] public GameObject PrefabInstance;
        [RequiredIn(PrefabKind.PrefabAsset)] public GameObject PrefabAsset;
        [RequiredIn(PrefabKind.PrefabInstanceAndNonPrefabInstance)] public GameObject PrefabInstanceAndNonPrefabInstance;
    }

    [HideScriptField, ExampleTab("Show In Inspector")]
    internal sealed class PropertyTargetsExample : ScriptableObject
    {
        // Unity serializes the backing field. Alchemy displays its field attributes.
        [field: SerializeField, LabelText("Stored Score")] public int StoredScore { get; private set; } = 7;

        // Alchemy can display a property without making it persistent.
        [ShowInInspector] public int TemporaryScore { get; set; } = 3;
        [ShowInInspector] public int Combined => StoredScore + TemporaryScore;
    }

    [HideScriptField]
    internal sealed class TitleExample : ScriptableObject
    {
        public string MyTitle = "Movement";
        public string MySubtitle = "Acceleration settings";
        [Title("Movement", "Travel speed and acceleration")]
        public float Speed = 4;
        [Title("$MyTitle", "$MySubtitle", TitleAlignments.Centered, horizontalLine: false)]
        public float Acceleration = 12;
        [Title("Right aligned", TitleAlignment = TitleAlignments.Right, Bold = false)] public int Steps;
    }

    [HideScriptField]
    internal sealed class SerializeReferenceExample : ScriptableObject
    {
        [Serializable] public abstract class ActionSettings { }
        [Serializable] public class Move : ActionSettings { public float Speed = 2; }
        [Serializable] public class Wait : ActionSettings { public float Seconds = 1; }

        [SerializeReference] public ActionSettings Action = new Move();
    }

    [HideScriptField]
    internal sealed class ValidateInputExample : ScriptableObject
    {
        [ValidateInput(nameof(IsPositive), "Speed must be greater than zero.")]
        public float Speed = -1;

        bool IsPositive(float value) => value > 0;
        [ValidateInput(nameof(CheckRenderer))] public GameObject DynamicMessage;
        [ValidateInput(nameof(CheckSeverity))] public GameObject DynamicMessageAndType;
        public InfoMessageType MessageType = InfoMessageType.Warning;
        public string Message = "Choose a GameObject with a MeshRenderer.";

        bool CheckRenderer(GameObject value, ref string error)
        {
            error = Message;
            return value && value.GetComponent<MeshRenderer>();
        }

        bool CheckSeverity(GameObject value, ref string error, ref InfoMessageType? severity)
        {
            severity = MessageType;
            return CheckRenderer(value, ref error);
        }
    }

    [HideScriptField]
    internal sealed class ValueDropdownExample : ScriptableObject
    {
        [ValueDropdown(nameof(Choices))] public int Size = 64;
        [ValueDropdown(nameof(Choices), Mode = ValueDropdownMode.Append)] public int AppendSize = 64;
        [ValueDropdown(nameof(Keys))] public KeyCode FilteredEnum = KeyCode.Space;
        [ValueDropdown(nameof(Tree))] public List<int> IntTreeView = new List<int> { 1 };
        [ValueDropdown(nameof(Tree), IsUniqueList = true, ListMode = ValueDropdownListMode.AddOnly)]
        public List<int> UniqueValues = new List<int> { 1 };

        static KeyCode[] Keys => new[] { KeyCode.Space, KeyCode.Return, KeyCode.Escape };
        static ValueDropdownList<int> Tree => new ValueDropdownList<int>
        {
            { "Movement/Walk", 1 }, { "Movement/Run", 2 }, { "Combat/Attack", 3 }
        };

        static ValueDropdownList<int> Choices => new ValueDropdownList<int>
        {
            { "Small", 32 }, { "Medium", 64 }, { "Large", 128 }
        };
    }

    [HideScriptField]
    internal sealed class ButtonExample : ScriptableObject
    {
        public string ButtonName = "Dynamic button name";
        public bool Toggle;
        [ReadOnly] public int Count;
        [Button("$ButtonName")] public void DynamicButton() => Count++;
        [Button("Named button")] public void Named() => Toggle = !Toggle;
        [Button("Medium button", 25)] public void Medium() => Count += 2;
        [Button("Large button", 40)] public void Large() => Count += 4;
        [Button("Custom button", 55)] public void Custom() => Count = 0;
    }

    [HideScriptField]
    internal sealed class ButtonGroupExample : ScriptableObject
    {
        [ReadOnly] public int Score;

        [ButtonGroup("Controls"), Button] public void Decrease() => Score--;
        [ButtonGroup("Controls"), Button] public void Increase() => Score++;
    }

    [HideScriptField, ExampleTab("List")]
    internal sealed class IndexedListExample : ScriptableObject
    {
        [Title("List Basics")] public List<float> FloatList = new();
        [Range(0, 1)] public float[] FloatRangeArray = { .3f, .7f };
        [ListDrawerSettings(IsReadOnly = true)] public int[] ReadOnlyArray1 = { 1, 2, 3 };
        [ReadOnly] public int[] ReadOnlyArray2 = { 1, 2, 3 };
        [Serializable] public struct Step { public string Name; public float Weight; }
        public Step[] SomeStructList = { new Step { Name = "Setup", Weight = 1 } };

        [Title("Advanced List Customization"), ListDrawerSettings(ShowPaging = true, NumberOfItemsPerPage = 5)]
        public int[] FiveItemsPerPage = { 1, 2, 3, 4, 5, 6 };

        [ListDrawerSettings(ShowIndexLabels = true, DefaultExpandedState = true, DraggableItems = true)]
        public List<string> Stages = new List<string> { "Prepare", "Execute", "Complete" };
    }

    [HideScriptField, ExampleTab("Paging")]
    internal sealed class PagedListExample : ScriptableObject
    {
        [ListDrawerSettings(ShowPaging = true, NumberOfItemsPerPage = 3, ShowIndexLabels = true, DefaultExpandedState = true)]
        public int[] Scores = { 5, 15, 20, 25, 35, 40, 50 };
    }

    [HideScriptField, ExampleTab("Fixed Size")]
    internal sealed class LockedListExample : ScriptableObject
    {
        // The length and order are locked. Each existing value is editable.
        [ListDrawerSettings(IsReadOnly = true, DefaultExpandedState = true)]
        public float[] Thresholds = { 0.25f, 0.5f, 0.75f };
    }

    [HideScriptField, ExampleTab("Element Labels")]
    internal sealed class NamedRowsExample : ScriptableObject
    {
        [Serializable]
        public class Spawn
        {
            public string Name = "Spawn";
            public int Count = 1;
        }

        [ListDrawerSettings(ListElementLabelName = nameof(Spawn.Name), ShowItemCount = true, DefaultExpandedState = true)]
        public List<Spawn> Waves = new List<Spawn> { new Spawn { Name = "Opening" }, new Spawn { Name = "Finale", Count = 3 } };
    }

    [HideScriptField, ExampleTab("Dictionary")]
    internal sealed class DictionaryExample : ScriptableObject
    {
        public enum Slot { First, Second }
        [Serializable] public class Entry { public string Name; public int Count; }

        [NonSerialized, ShowInInspector, DictionaryDrawerSettings]
        public Dictionary<int, Material> IntMaterialLookup = new() { { 1, null }, { 2, null } };
        [NonSerialized, ShowInInspector, DictionaryDrawerSettings]
        public Dictionary<string, string> StringStringDictionary = new() { { "First", "Rope" }, { "Second", "Potion" } };
        [NonSerialized, ShowInInspector, DictionaryDrawerSettings(KeyLabel = "Custom Key Name", ValueLabel = "Custom Value Name")]
        public Dictionary<Slot, Entry> CustomLabels = new() { { Slot.First, new Entry() }, { Slot.Second, new Entry() } };
        [NonSerialized, ShowInInspector, DictionaryDrawerSettings(DisplayMode = DictionaryDisplayOptions.ExpandedFoldout)]
        public Dictionary<string, List<int>> StringListDictionary = new() { { "Waves", new List<int> { 1, 2, 3 } } };
        [NonSerialized, ShowInInspector, DictionaryDrawerSettings(DisplayMode = DictionaryDisplayOptions.CollapsedFoldout)]
        public Dictionary<Slot, GameObject> EnumObjectLookup = new() { { Slot.First, null }, { Slot.Second, null } };
    }

    [HideScriptField, ExampleTab("Locked Keys")]
    internal sealed class LockedDictionaryExample : ScriptableObject
    {
        [NonSerialized, ShowInInspector, DictionaryDrawerSettings(IsReadOnly = true, DisplayMode = DictionaryDisplayOptions.ExpandedFoldout)]
        public Dictionary<string, Color> Palette = new Dictionary<string, Color> { { "Highlight", Color.cyan }, { "Shadow", Color.black } };
    }

#if ALCHEMY_SUPPORT_SERIALIZATION
    [HideScriptField, Alchemy.Serialization.AlchemySerialize, ExampleTab("Serialized Dictionary")]
    internal sealed partial class SerializedDictionaryExample : ScriptableObject
    {
        // Save this component script into a project with Unity.Serialization to persist the entries.
        [NonSerialized, Alchemy.Serialization.AlchemySerializeField, DictionaryDrawerSettings(KeyLabel = "State", ValueLabel = "Duration")]
        public Dictionary<string, float> Durations = new Dictionary<string, float> { { "Idle", 1 }, { "Run", 0.4f } };
    }
#endif

    [HideScriptField]
    internal sealed class ListLengthExample : ScriptableObject
    {
        [RequiredListLength(2, 4), ListDrawerSettings(DefaultExpandedState = true)]
        public List<string> Names = new List<string> { "First" };
    }

    [HideScriptField]
    internal sealed class ListCallbackExample : ScriptableObject
    {
        [OnListViewChanged(OnItemChanged = nameof(Changed)), ListDrawerSettings(DefaultExpandedState = true)]
        public List<int> Scores = new List<int> { 1, 2 };
        [ReadOnly] public string LastChange;

        void Changed(int index, int value) => LastChange = "Index " + index + " changed to " + value;
    }

    [HideScriptField, ExampleTab("Show And Hide If")]
    internal sealed class ShowIfExample : ScriptableObject
    {
        public enum Severity { None, Info, Warning, Error }
        public GameObject SomeObject;
        [EnumToggleButtons] public Severity SomeEnum;
        public bool IsToggled;
        [ShowIf(nameof(SomeEnum), Severity.Info)] public Vector2 Info;
        [ShowIf(nameof(SomeEnum), Severity.Warning)] public Vector2 Warning;
        [ShowIf(nameof(SomeEnum), Severity.Error)] public Vector2 Error;
        [ShowIf(nameof(IsToggled))] public int VisibleWhenToggled;
        [HideIf(nameof(IsToggled))] public int HiddenWhenToggled;
        [ShowIf(nameof(SomeObject), null)] public Vector3 ShowWhenNull;
        [HideIf(nameof(SomeObject), null)] public Vector3 HideWhenNull;
        [ShowIf(nameof(IsWarningOrToggled))] public int CombinedCondition;
        bool IsWarningOrToggled => IsToggled || SomeEnum == Severity.Warning;
    }

    [HideScriptField, ExampleTab("Show And Hide If")]
    internal sealed class HideIfExample : ScriptableObject
    {
        public enum Severity { None, Info, Warning, Error }
        public GameObject SomeObject;
        [EnumToggleButtons] public Severity SomeEnum;
        public bool IsToggled;
        [ShowIf(nameof(SomeEnum), Severity.Info)] public Vector2 Info;
        [ShowIf(nameof(SomeEnum), Severity.Warning)] public Vector2 Warning;
        [ShowIf(nameof(SomeEnum), Severity.Error)] public Vector2 Error;
        [ShowIf(nameof(IsToggled))] public int VisibleWhenToggled;
        [HideIf(nameof(IsToggled))] public int HiddenWhenToggled;
        [ShowIf(nameof(SomeObject), null)] public Vector3 ShowWhenNull;
        [HideIf(nameof(SomeObject), null)] public Vector3 HideWhenNull;
        [HideIf(nameof(IsWarningOrToggled))] public int CombinedCondition;
        bool IsWarningOrToggled => IsToggled || SomeEnum == Severity.Warning;
    }

    [HideScriptField]
    internal sealed class EnableIfExample : ScriptableObject
    {
        public enum Severity { None, Info, Warning, Error }
        public GameObject SomeObject;
        [EnumToggleButtons] public Severity SomeEnum;
        public bool IsToggled;
        [EnableIf(nameof(SomeEnum), Severity.Info)] public Vector2 Info;
        [EnableIf(nameof(SomeEnum), Severity.Warning)] public Vector2 Warning;
        [EnableIf(nameof(SomeEnum), Severity.Error)] public Vector2 Error;
        [EnableIf(nameof(IsToggled))] public int ToggleValue;
        [EnableIf(nameof(SomeObject))] public Vector3 ReferenceValue;
        [EnableIf(nameof(IsWarningOrToggled))] public int CombinedCondition;
        bool IsWarningOrToggled => IsToggled || SomeEnum == Severity.Warning;
    }

    [HideScriptField]
    internal sealed class DisableIfExample : ScriptableObject
    {
        public enum Severity { None, Info, Warning, Error }
        public GameObject SomeObject;
        [EnumToggleButtons] public Severity SomeEnum;
        public bool IsToggled;
        [DisableIf(nameof(SomeEnum), Severity.Info)] public Vector2 Info;
        [DisableIf(nameof(SomeEnum), Severity.Warning)] public Vector2 Warning;
        [DisableIf(nameof(SomeEnum), Severity.Error)] public Vector2 Error;
        [DisableIf(nameof(IsToggled))] public int ToggleValue;
        [DisableIf(nameof(SomeObject))] public Vector3 ReferenceValue;
        [DisableIf(nameof(IsWarningOrToggled))] public int CombinedCondition;
        bool IsWarningOrToggled => IsToggled || SomeEnum == Severity.Warning;
    }

    [HideScriptField]
    internal sealed class HideInPlayModeExample : ScriptableObject
    {
        [HideInPlayMode] public float AuthoringScale = 1;
    }

    [HideScriptField, ExampleTab("Hide In Editor Mode")]
    internal sealed class HideInEditModeExample : ScriptableObject
    {
        public bool ShowStatus = true;
        [HideInEditMode] public string RuntimeStatus = "Playing";
    }

    [HideScriptField]
    internal sealed class DisableInPlayModeExample : ScriptableObject
    {
        [DisableInPlayMode] public int PoolSize = 8;
    }

    [HideScriptField, ExampleTab("Disable In Editor Mode")]
    internal sealed class DisableInEditModeExample : ScriptableObject
    {
        [DisableInEditMode] public float RuntimeAdjustment = 1;
    }

    [HideScriptField, ExampleTab("Foldout Group Attribute")]
    internal sealed class FoldoutExample : ScriptableObject
    {
        [FoldoutGroup("Group 1")] public float A, B, C;
        [FoldoutGroup("Collapsed group", expanded: false)] public float D, E;
        [FoldoutGroup("$GroupTitle", expanded: true)] public float One, Two;
        public string GroupTitle = "Dynamic group title";
    }

    [HideScriptField, ExampleTab("Nested Foldouts")]
    internal sealed class NestedFoldoutExample : ScriptableObject
    {
        [FoldoutGroup("Camera", expanded: true)] public Transform Target;
        [FoldoutGroup("Camera/Zoom", expanded: true)] public float Near = 2;
        [FoldoutGroup("Camera/Zoom")] public float Far = 10;
        [FoldoutGroup("Camera/Smoothing")] public float Time = 0.2f;
    }

    [HideScriptField, ExampleTab("Horizontal Group Attribute")]
    internal sealed class HorizontalGroupExample : ScriptableObject
    {
        [HorizontalGroup("Limits")] public float Minimum;
        [HorizontalGroup("Limits")] public float Maximum = 8;
    }

    [HideScriptField]
    internal sealed class InlineGroupExample : ScriptableObject
    {
        [InlineGroup("Move")] public float Speed = 3;
        [InlineGroup("Move")] public bool CanRun = true;
    }

    [HideScriptField]
    internal sealed class TabGroupExample : ScriptableObject
    {
        [TabGroup("Character", "Movement")] public float Speed = 4;
        [TabGroup("Character", "Movement")] public float Jump = 2;
        [TabGroup("Character", "Combat")] public int MaxHealth = 100;
        [TabGroup("Character", "Combat")] public float Armour = 2;
    }

    [HideScriptField]
    internal sealed class GroupExample : ScriptableObject
    {
        [Group("Audio")] public float Volume = 1;
        [Group("Audio")] public bool Mute;
    }

    [HideScriptField, ExampleTab("Enum Toggle Buttons")]
    internal sealed class EnumButtonsExample : ScriptableObject
    {
        public enum Direction { North, East, South, West }
        public Direction Dropdown;
        [EnumToggleButtons] public Direction Buttons = Direction.East;
    }

    [HideScriptField, ExampleTab("Flags")]
    internal sealed class FlagsExample : ScriptableObject
    {
        [Flags] public enum Channels { None = 0, Music = 1, Effects = 2, Voice = 4, All = Music | Effects | Voice }
        [EnumToggleButtons] public Channels Audible = Channels.Music | Channels.Voice;
    }

    [HideScriptField]
    internal sealed class EnumPagingExample : ScriptableObject
    {
        public enum Quality { Low = 1, Medium = 4, High = 8 }
        [EnumPaging] public Quality Level = Quality.Medium;
    }

    [HideScriptField]
    internal sealed class LabelTextExample : ScriptableObject
    {
        [LabelText("1")] public int One = 1;
        [LabelText("2")] public int Two = 12;
        [LabelText("3")] public int Three = 123;
        [LabelText("$Three")] public string DynamicLabel = "Edit entry 3 to change this label.";
    }

    [HideScriptField]
    internal sealed class LabelWidthExample : ScriptableObject
    {
        public int DefaultWidth;
        [LabelWidth(50)] public int Thin;
        [LabelWidth(250)] public int Wide;
    }

    [HideScriptField]
    internal sealed class IndentExample : ScriptableObject
    {
        [Title("Indented fields"), Indent(1)] public int A;
        [Indent(2)] public int B;
        [Indent(3)] public int C;
        [Indent(4)] public int D;
        [Title("Changing indentation"), Indent(1)] public int E;
        public int F;
        [Indent(-1)] public int G;
    }

    [HideScriptField]
    internal sealed class PreviewExample : ScriptableObject
    {
        [Preview(64)] public Texture2D Thumbnail;
    }

    [HideScriptField, ExampleTab("Inline Editor")]
    internal sealed class InlineEditorExample : ScriptableObject
    {
        [InlineEditor] public ScriptableObject Settings;
        [InlineEditor(InlineEditorModes.GUIAndHeader)] public Material WithHeader;
        [InlineEditor(InlineEditorModes.GUIAndPreview)] public Material WithPreview;
        [InlineEditor(InlineEditorModes.LargePreview)] public Texture2D LargePreview;
        void OnEnable() { if (!LargePreview) LargePreview = Texture2D.grayTexture; }
    }

    [HideScriptField]
    internal sealed class HorizontalLineExample : ScriptableObject
    {
        public float Minimum;
        [HorizontalLine] public float Maximum = 5;
    }

    [HideScriptField]
    internal sealed class BlockquoteExample : ScriptableObject
    {
        [Blockquote("Distances are measured in world units.")] public float Radius = 2;
    }

    [HideScriptField]
    internal sealed class ValueChangedExample : ScriptableObject
    {
        [OnValueChanged(nameof(UpdateSquare))] public int Input = 3;
        [ReadOnly] public int Square = 9;

        void UpdateSquare() => Square = Input * Input;
    }

    [HideScriptField]
    internal sealed class ListViewSettingsExample : ScriptableObject
    {
        [ListViewSettings(ShowBorder = true, ShowBoundCollectionSize = false, Reorderable = false)]
        public List<int> Slots = new List<int> { 2, 4, 8 };
    }

    [HideScriptField, ExampleTab("Show In Attribute")]
    internal sealed class ShowInExample : ScriptableObject
    {
        [ShowIn(PrefabKind.InstanceInScene)] public string InstanceInScene = "Instance In Scene";
        [ShowIn(PrefabKind.InstanceInPrefab)] public string InstanceInPrefab = "Instance In Prefab";
        [ShowIn(PrefabKind.Regular)] public string Regular = "Regular";
        [ShowIn(PrefabKind.Variant)] public string Variant = "Variant";
        [ShowIn(PrefabKind.NonPrefabInstance)] public string NonPrefabInstance = "Non Prefab Instance";
        [ShowIn(PrefabKind.PrefabInstance)] public string PrefabInstance = "Prefab Instance";
        [ShowIn(PrefabKind.PrefabAsset)] public string PrefabAsset = "Prefab Asset";
        [ShowIn(PrefabKind.PrefabInstanceAndNonPrefabInstance)] public string PrefabInstanceAndNonPrefabInstance = "Prefab Instance And Non Prefab Instance";
    }

    [HideScriptField, ExampleTab("Hide In Attribute")]
    internal sealed class HideInExample : ScriptableObject
    {
        [HideIn(PrefabKind.InstanceInScene)] public string InstanceInScene = "Instance In Scene";
        [HideIn(PrefabKind.InstanceInPrefab)] public string InstanceInPrefab = "Instance In Prefab";
        [HideIn(PrefabKind.Regular)] public string Regular = "Regular";
        [HideIn(PrefabKind.Variant)] public string Variant = "Variant";
        [HideIn(PrefabKind.NonPrefabInstance)] public string NonPrefabInstance = "Non Prefab Instance";
        [HideIn(PrefabKind.PrefabInstance)] public string PrefabInstance = "Prefab Instance";
        [HideIn(PrefabKind.PrefabAsset)] public string PrefabAsset = "Prefab Asset";
        [HideIn(PrefabKind.PrefabInstanceAndNonPrefabInstance)] public string PrefabInstanceAndNonPrefabInstance = "Prefab Instance And Non Prefab Instance";
    }

    [HideScriptField, ExampleTab("Enable In Attribute")]
    internal sealed class EnableInExample : ScriptableObject
    {
        [EnableIn(PrefabKind.InstanceInScene)] public string InstanceInScene = "Instance In Scene";
        [EnableIn(PrefabKind.InstanceInPrefab)] public string InstanceInPrefab = "Instance In Prefab";
        [EnableIn(PrefabKind.Regular)] public string Regular = "Regular";
        [EnableIn(PrefabKind.Variant)] public string Variant = "Variant";
        [EnableIn(PrefabKind.NonPrefabInstance)] public string NonPrefabInstance = "Non Prefab Instance";
        [EnableIn(PrefabKind.PrefabInstance)] public string PrefabInstance = "Prefab Instance";
        [EnableIn(PrefabKind.PrefabAsset)] public string PrefabAsset = "Prefab Asset";
        [EnableIn(PrefabKind.PrefabInstanceAndNonPrefabInstance)] public string PrefabInstanceAndNonPrefabInstance = "Prefab Instance And Non Prefab Instance";
    }

    [HideScriptField, ExampleTab("Disable In Attribute")]
    internal sealed class DisableInExample : ScriptableObject
    {
        [DisableIn(PrefabKind.InstanceInScene)] public string InstanceInScene = "Instance In Scene";
        [DisableIn(PrefabKind.InstanceInPrefab)] public string InstanceInPrefab = "Instance In Prefab";
        [DisableIn(PrefabKind.Regular)] public string Regular = "Regular";
        [DisableIn(PrefabKind.Variant)] public string Variant = "Variant";
        [DisableIn(PrefabKind.NonPrefabInstance)] public string NonPrefabInstance = "Non Prefab Instance";
        [DisableIn(PrefabKind.PrefabInstance)] public string PrefabInstance = "Prefab Instance";
        [DisableIn(PrefabKind.PrefabAsset)] public string PrefabAsset = "Prefab Asset";
        [DisableIn(PrefabKind.PrefabInstanceAndNonPrefabInstance)] public string PrefabInstanceAndNonPrefabInstance = "Prefab Instance And Non Prefab Instance";
    }

    [HideScriptField, ExampleTab("Scene And Assets Only")]
    internal sealed class SceneObjectsExample : ScriptableObject
    {
        [Title("Assets only"), AssetsOnly] public GameObject[] OnlyPrefabs;
        [AssetsOnly] public GameObject SomePrefab;
        [AssetsOnly] public Material MaterialAsset;
        [AssetsOnly] public MeshRenderer SomeMeshRendererOnPrefab;
        [Title("Scene objects only"), SceneObjectsOnly] public GameObject[] OnlySceneObjects;
        [SceneObjectsOnly] public GameObject SceneTarget;
        [SceneObjectsOnly] public MeshRenderer SomeMeshRenderer;
    }

    [HideScriptField, ExampleTab("Child Game Objects Only Attribute")]
    internal sealed class ChildObjectsExample : ScriptableObject
    {
        [ChildObjectsOnly] public Transform ChildOrSelfTransform;
        [ChildObjectsOnly(IncludeSelf = false)] public GameObject ChildGameObject;
        [ChildObjectsOnly] public Light[] Lights;
    }

    [HideScriptField]
    internal sealed class InspectorLifecycleExample : ScriptableObject
    {
        [NonSerialized, ShowInInspector, ReadOnly] public string InspectorState;

        [OnInspectorEnable] void Opened() => InspectorState = "Enabled";
        [OnInspectorDisable] void Closed() => InspectorState = "Disabled";
        [OnInspectorDestroy] void Released() => InspectorState = "Destroyed";
    }
}
