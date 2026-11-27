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
            yield return new ExamplePage("Essentials", "Custom Value Drawer", "Odin's per-member CustomValueDrawer attribute has no corresponding Alchemy attribute. Alchemy provides custom attribute drawers for reusable controls.", Guides + "creating-custom-attribute.html");
            yield return new ExamplePage("Essentials", "Delayed Property", "Unity's Delayed attribute commits the new field value on Enter or when the field loses focus.", UnityApi + "DelayedAttribute.html", typeof(DelayedFieldExample));
            yield return new ExamplePage("Essentials", "Detailed Info Box", "Alchemy's HelpBox displays a message above a field. Odin's expandable detail text has no equivalent option here.", Attributes + "help-box.html", typeof(HelpBoxExample));
            yield return new ExamplePage("Essentials", "Enable GUI", "Alchemy's EnableIf conditionally enables a member. It does not override a disabled parent control.", Attributes + "enable-if.html", typeof(EnableIfExample));
            yield return new ExamplePage("Essentials", "GUIColor", "Alchemy does not supply Odin's GUIColor attribute. A custom attribute drawer can style its VisualElement.", Guides + "creating-custom-attribute.html");
            yield return new ExamplePage("Essentials", "Hide Label", "Remove the field label while keeping the control itself.", Attributes + "hide-label.html", typeof(HideLabelExample));
            yield return new ExamplePage("Essentials", "Property Order", "Alchemy uses Order. Lower values place members earlier among their siblings.", Attributes + "order.html", typeof(OrderExample));
            yield return new ExamplePage("Essentials", "Property Space", "Unity's Space adds space above a serialized field. Alchemy does not provide Odin's separate before and after spacing options.", UnityApi + "SpaceAttribute.html", typeof(SpaceExample));
            yield return new ExamplePage("Essentials", "Read Only", "Display the current value and prevent edits through this Inspector.", Attributes + "read-only.html", typeof(ReadOnlyExample));
            yield return new ExamplePage("Essentials", "Required", "An empty reference shows a validation message. Assign an asset to clear it.", Attributes + "required.html", typeof(RequiredExample));
            yield return new ExamplePage("Essentials", "Required In", "Apply a reference requirement only in selected prefab contexts. To observe a prefab-instance rule, save the component and attach it to a prefab instance.", Attributes + "required-in.html", typeof(RequiredInExample));
            yield return new ExamplePage("Essentials", "Searchable", "Alchemy can search choices in ValueDropdown. It does not implement Odin's recursive Searchable inspector.", Guides + "value-dropdown.html", typeof(SearchableDropdownExample));
            yield return new ExamplePage("Essentials", "Show In Inspector", "Expose a C# property or a nonserialized field for inspection. A getter-only property displays a computed value.", Attributes + "show-in-inspector.html", typeof(PropertyTargetsExample));
            yield return new ExamplePage("Essentials", "Title", "Add a heading and optional subtitle above a member.", Attributes + "title.html", typeof(TitleExample));
            yield return new ExamplePage("Essentials", "Type Filter", "Alchemy's SerializeReference type selector exposes concrete implementations. Odin's custom TypeFilter provider has no direct equivalent.", Guides + "serialize-reference.html", typeof(SerializeReferenceExample));
            yield return new ExamplePage("Essentials", "Type Info Box", "Alchemy's HelpBox decorates a member. A class-level TypeInfoBox attribute is not provided.", Attributes + "help-box.html", typeof(HelpBoxExample));
            yield return new ExamplePage("Essentials", "Validate Input", "Validate the edited value with a named predicate. A negative speed triggers the warning.", Attributes + "validate-input.html", typeof(ValidateInputExample));
            yield return new ExamplePage("Essentials", "Value Dropdown", "Populate a selector using a named field, readable property, or method. The label can differ from the stored value.", Guides + "value-dropdown.html", typeof(ValueDropdownExample));

            yield return new ExamplePage("Buttons", "Button", "Expose a method as a clickable control. The second button accepts a parameter.", Attributes + "button.html", typeof(ButtonExample));
            yield return new ExamplePage("Buttons", "Button Group", "Combine ButtonGroup with Button to display related actions side by side.", null, typeof(ButtonGroupExample));
            yield return new ExamplePage("Buttons", "Inline Button", "Alchemy supports standalone method buttons. Odin's field-attached InlineButton has no built-in equivalent.", Attributes + "button.html");

            yield return new ExamplePage("Collections", "List Drawer Settings", "Configure list indices, row labels, paging, drag handles and add/remove controls. A structurally read-only list still allows its existing values to be edited.", "package:Documentation~/InspectorExamples.html#list-drawer-settings", typeof(IndexedListExample), typeof(LockedListExample), typeof(NamedRowsExample), typeof(PagedListExample));
            yield return new ExamplePage("Collections", "Dictionary Drawer Settings", "Edit keys and values, label the columns, or lock the key set. ShowInInspector shows an in-memory dictionary. Alchemy serialization is required to save a Dictionary field on a component.", "package:Documentation~/InspectorExamples.html#dictionary-drawer-settings", typeof(DictionaryExample), typeof(LockedDictionaryExample)
#if ALCHEMY_SUPPORT_SERIALIZATION
                , typeof(SerializedDictionaryExample)
#endif
            );
            yield return new ExamplePage("Collections", "Required List Length", "Change the collection size to exercise the minimum and maximum length checks.", Attributes + "required-list-length.html", typeof(ListLengthExample));
            yield return new ExamplePage("Collections", "On List View Changed", "Edit a row to receive the changed index and value in a method.", Attributes + "on-list-view-changed.html", typeof(ListCallbackExample));
            yield return new ExamplePage("Collections", "List View Settings", "Use the native Alchemy settings to configure the border, selection, size control and drag behavior of a Unity list.", Attributes + "list-view-settings.html", typeof(ListViewSettingsExample));
            yield return new ExamplePage("Collections", "Table List", "Alchemy provides list rows and their controls. It does not supply the generic multi-column TableList drawer.", Attributes + "list-view-settings.html");
            yield return new ExamplePage("Collections", "Table Matrix", "The Alchemy list drawer supports one-dimensional arrays. Odin's two-dimensional TableMatrix editor has no built-in equivalent.", Attributes + "list-view-settings.html");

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
            yield return new ExamplePage("Groups", "Foldout Group", "Group fields, properties and methods under a collapsible header. The initial expansion is used until the user saves a preference.", "package:Documentation~/InspectorExamples.html#foldout-group", typeof(FoldoutExample), typeof(NestedFoldoutExample));
            yield return new ExamplePage("Groups", "Hide If Group", "Use HideIf on individual members. Alchemy does not supply a conditional group that hides its own header.", Attributes + "hide-if.html");
            yield return new ExamplePage("Groups", "Horizontal Group", "Lay sibling members out side by side within a group.", Attributes + "horizontal-group.html", typeof(HorizontalGroupExample));
            yield return new ExamplePage("Groups", "Responsive Button Group", "ButtonGroup lays buttons out in one row. Automatic wrapping to fit each button's width requires a custom group drawer.", null, typeof(ButtonGroupExample));
            yield return new ExamplePage("Groups", "Inline Group", "Group related members inside an undecorated container.", Attributes + "inline-group.html", typeof(InlineGroupExample));
            yield return new ExamplePage("Groups", "Tab Group", "Use different tab names within the same group path to switch between panels.", Attributes + "tab-group.html", typeof(TabGroupExample));
            yield return new ExamplePage("Groups", "Group", "Organize fields using a group path. Use a slash to place a group below another group.", Attributes + "group.html", typeof(GroupExample));

            yield return new ExamplePage("Enums", "Enum Toggle Buttons", "Use buttons to select one enum value or combine flags. The unadorned enum field retains Unity's normal selector.", "package:Documentation~/InspectorExamples.html#enum-toggle-buttons", typeof(EnumButtonsExample), typeof(FlagsExample));
            yield return new ExamplePage("Enums", "Enum Paging", "Step through the named enum values in declaration order, including enums with nonconsecutive values.", "package:Documentation~/InspectorExamples.html#enum-paging", typeof(EnumPagingExample));

            yield return new ExamplePage("Presentation", "Label Text", "Replace the display label without changing the serialized field name.", Attributes + "label-text.html", typeof(LabelTextExample));
            yield return new ExamplePage("Presentation", "Label Width", "Set the label column width in points.", Attributes + "label-width.html", typeof(LabelWidthExample));
            yield return new ExamplePage("Presentation", "Indent", "Indent a member relative to its siblings.", Attributes + "indent.html", typeof(IndentExample));
            yield return new ExamplePage("Presentation", "Preview", "Show a thumbnail beside an assigned asset reference.", Attributes + "preview.html", typeof(PreviewExample));
            yield return new ExamplePage("Presentation", "Inline Editor", "Display the Inspector for the referenced ScriptableObject inside the field.", Attributes + "inline-editor.html", typeof(InlineEditorExample));
            yield return new ExamplePage("Presentation", "Horizontal Line", "Draw a separator above the second field.", Attributes + "horizontal-line.html", typeof(HorizontalLineExample));
            yield return new ExamplePage("Presentation", "Blockquote", "Add a short note to a field.", Attributes + "blockquote.html", typeof(BlockquoteExample));
            yield return new ExamplePage("Presentation", "Help Box", "Place a message above a member and choose its severity.", Attributes + "help-box.html", typeof(HelpBoxExample));
            yield return new ExamplePage("Validation", "Scene Objects Only", "Assign a project asset to see the validation error. Save the component and inspect it in a scene to assign a scene reference.", Attributes + "scene-objects-only.html", typeof(SceneObjectsExample));
            yield return new ExamplePage("Validation", "Child Objects Only", "Save the component and attach it to a GameObject. Assigning a transform outside its hierarchy displays the validation error.", Attributes + "child-objects-only.html", typeof(ChildObjectsExample));
            yield return new ExamplePage("Events", "On Value Changed", "Edit the input to invoke a callback and display the updated result.", Attributes + "on-value-changed.html", typeof(ValueChangedExample));
            yield return new ExamplePage("Events", "On Inspector Enable", "Opening the Inspector invokes the marked method and updates the status text.", Attributes + "on-inspector-enable.html", typeof(InspectorLifecycleExample));
            yield return new ExamplePage("Events", "On Inspector Disable", "Closing the current Inspector invokes its disable callback. Inspect the saved component to observe its lifecycle.", Attributes + "on-inspector-disable.html", typeof(InspectorLifecycleExample));
            yield return new ExamplePage("Events", "On Inspector Destroy", "Destroying the current Inspector invokes its destroy callback. Inspect the saved component to observe its lifecycle.", Attributes + "on-inspector-destroy.html", typeof(InspectorLifecycleExample));
            foreach (var page in GetAdditionalPages()) yield return page;
        }
    }

    [HideScriptField]
    internal sealed class AssetsOnlyExample : ScriptableObject
    {
        [AssetsOnly] public GameObject Prefab;
        [AssetsOnly] public Material Material;
    }

    [HideScriptField]
    internal sealed class DelayedFieldExample : ScriptableObject
    {
        [Delayed] public string Identifier = "main";
        [Delayed] public float Weight = 1;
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
        [HideLabel] public string Message = "A field without a label";
    }

    [HideScriptField]
    internal sealed class OrderExample : ScriptableObject
    {
        [Order(1)] public string Second = "Drawn second";
        [Order(-1)] public string First = "Drawn first";
    }

    [HideScriptField]
    internal sealed class SpaceExample : ScriptableObject
    {
        public int Minimum = 2;
        [Space(12)] public int Maximum = 12;
    }

    [HideScriptField]
    internal sealed class ReadOnlyExample : ScriptableObject
    {
        public int BaseValue = 5;
        [ReadOnly] public string Identifier = "example";
        [ShowInInspector, ReadOnly] public int DoubleValue => BaseValue * 2;
    }

    [HideScriptField]
    internal sealed class RequiredExample : ScriptableObject
    {
        [Required("Assign a texture.")] public Texture2D Texture;
    }

    [HideScriptField]
    internal sealed class RequiredInExample : ScriptableObject
    {
        [RequiredIn(PrefabKind.InstanceInScene, "The scene instance needs a target.")]
        public Transform Target;
    }

    [HideScriptField]
    internal sealed class SearchableDropdownExample : ScriptableObject
    {
        [ValueDropdown(nameof(Names), SearchThreshold = 0)]
        public string Selected = "Oak";

        static string[] Names => new[] { "Oak", "Pine", "Cedar", "Birch", "Ash" };
    }

    [HideScriptField]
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
        [Title("Movement", "Travel speed and acceleration")]
        public float Speed = 4;
        public float Acceleration = 12;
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
    }

    [HideScriptField]
    internal sealed class ValueDropdownExample : ScriptableObject
    {
        [ValueDropdown(nameof(Choices))] public int Size = 64;

        static ValueDropdownList<int> Choices => new ValueDropdownList<int>
        {
            { "Small", 32 }, { "Medium", 64 }, { "Large", 128 }
        };
    }

    [HideScriptField]
    internal sealed class ButtonExample : ScriptableObject
    {
        [ReadOnly] public int Score;

        [Button] public void Increment() => Score++;
        [Button] public void Add(int points = 5) => Score += points;
    }

    [HideScriptField]
    internal sealed class ButtonGroupExample : ScriptableObject
    {
        [ReadOnly] public int Score;

        [ButtonGroup("Controls"), Button] public void Decrease() => Score--;
        [ButtonGroup("Controls"), Button] public void Increase() => Score++;
    }

    [HideScriptField, ExampleTab("Indexed List")]
    internal sealed class IndexedListExample : ScriptableObject
    {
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
        // This dictionary is shown for this instance only.
        [NonSerialized, ShowInInspector, DictionaryDrawerSettings(KeyLabel = "Item", ValueLabel = "Price")]
        public Dictionary<string, int> Prices = new Dictionary<string, int> { { "Potion", 10 }, { "Rope", 5 } };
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

    [HideScriptField]
    internal sealed class ShowIfExample : ScriptableObject
    {
        public enum WeaponType { Melee, Ranged }
        public WeaponType Weapon = WeaponType.Ranged;
        public bool Advanced;

        [ShowIf(nameof(Weapon), WeaponType.Ranged)] public float Range = 10;
        [ShowIf(nameof(Advanced))] public float AimTime = 0.5f;
    }

    [HideScriptField]
    internal sealed class HideIfExample : ScriptableObject
    {
        public bool UseDefaults;
        public bool Locked;
        [HideIf(nameof(UseDefaults)), HideIf(nameof(Locked))] public float CustomSpeed = 4;
    }

    [HideScriptField]
    internal sealed class EnableIfExample : ScriptableObject
    {
        public bool AllowEditing;
        bool CanEdit => AllowEditing;
        [EnableIf(nameof(CanEdit))] public int Capacity = 12;
    }

    [HideScriptField]
    internal sealed class DisableIfExample : ScriptableObject
    {
        public enum Mode { Manual, Automatic }
        public Mode Operation = Mode.Automatic;
        [DisableIf(nameof(Operation), Mode.Automatic)] public float ManualValue = 1;
    }

    [HideScriptField]
    internal sealed class HideInPlayModeExample : ScriptableObject
    {
        [HideInPlayMode] public float AuthoringScale = 1;
    }

    [HideScriptField]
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

    [HideScriptField]
    internal sealed class DisableInEditModeExample : ScriptableObject
    {
        [DisableInEditMode] public float RuntimeAdjustment = 1;
    }

    [HideScriptField, ExampleTab("Foldout Group")]
    internal sealed class FoldoutExample : ScriptableObject
    {
        [FoldoutGroup("Movement", expanded: true)] public float Speed = 4;
        [FoldoutGroup("Movement")] public float TurnRate = 90;
        [FoldoutGroup("Movement"), Button] public void RestoreSpeed() => Speed = 4;
    }

    [HideScriptField, ExampleTab("Nested Foldouts")]
    internal sealed class NestedFoldoutExample : ScriptableObject
    {
        [FoldoutGroup("Camera", expanded: true)] public Transform Target;
        [FoldoutGroup("Camera/Zoom", expanded: true)] public float Near = 2;
        [FoldoutGroup("Camera/Zoom")] public float Far = 10;
        [FoldoutGroup("Camera/Smoothing")] public float Time = 0.2f;
    }

    [HideScriptField]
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

    [HideScriptField, ExampleTab("Single Value")]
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
        [LabelText("Health Points")] public int Hp = 50;
    }

    [HideScriptField]
    internal sealed class LabelWidthExample : ScriptableObject
    {
        [LabelWidth(105)] public float HorizontalSpeed = 4;
        [LabelWidth(105)] public float VerticalSpeed = 2;
    }

    [HideScriptField]
    internal sealed class IndentExample : ScriptableObject
    {
        public float Speed = 4;
        [Indent] public float ExtraSpeed = 1;
    }

    [HideScriptField]
    internal sealed class PreviewExample : ScriptableObject
    {
        [Preview(64)] public Texture2D Thumbnail;
    }

    [HideScriptField]
    internal sealed class InlineEditorExample : ScriptableObject
    {
        [InlineEditor] public ScriptableObject Settings;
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

    [HideScriptField]
    internal sealed class ShowInExample : ScriptableObject
    {
        public int Quantity = 1;
        [ShowIn(PrefabKind.PrefabAsset)] public int StartingQuantity = 2;
    }

    [HideScriptField]
    internal sealed class HideInExample : ScriptableObject
    {
        public int Quantity = 1;
        [HideIn(PrefabKind.PrefabAsset)] public int Remaining = 2;
    }

    [HideScriptField]
    internal sealed class EnableInExample : ScriptableObject
    {
        [EnableIn(PrefabKind.InstanceInScene)] public float InstanceScale = 1;
    }

    [HideScriptField]
    internal sealed class DisableInExample : ScriptableObject
    {
        [DisableIn(PrefabKind.PrefabAsset)] public int InstanceId = 1;
    }

    [HideScriptField]
    internal sealed class SceneObjectsExample : ScriptableObject
    {
        [SceneObjectsOnly] public GameObject SceneTarget;
    }

    [HideScriptField]
    internal sealed class ChildObjectsExample : ScriptableObject
    {
        [ChildObjectsOnly(IncludeSelf = false)] public Transform Child;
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
