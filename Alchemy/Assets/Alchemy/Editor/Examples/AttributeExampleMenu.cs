using System.Collections.Generic;
using System.Linq;
using Alchemy.Inspector;
using UnityEngine;

namespace Alchemy.Editor.Examples
{
    internal static partial class AttributeExampleCatalog
    {
        // Several entries intentionally appear under more than one heading.
        static readonly (string category, string[] names)[] menu =
        {
            ("Essentials", new[]
            {
                "Assets Only", "Custom Value Drawer", "Delayed Property", "Detailed Info Box",
                "Enable GUI", "GUIColor", "Hide Label", "Property Order",
                "Property Space", "Read Only", "Required", "Required In",
                "Searchable", "Show In Inspector", "Title", "Type Filter",
                "Type Info Box", "Validate Input", "Value Dropdown",
            }),
            ("Buttons", new[]
            {
                "Button", "Button Group", "Enum Paging", "Enum Toggle Buttons",
                "Inline Button", "Responsive Button Group",
            }),
            ("Collections", new[]
            {
                "Dictionary Drawer Settings", "List Drawer Settings", "Table Column Width", "Table List",
                "Table Matrix", "Value Dropdown",
            }),
            ("Conditionals", new[]
            {
                "Disable If", "Disable In", "Disable In Editor Mode", "Disable In Inline Editors",
                "Disable In Play Mode", "Enable If", "Enable In", "Hide If",
                "Hide If Group", "Hide In", "Hide In Editor Mode", "Hide In Play Mode",
                "Show If", "Show If Group", "Show In", "Show In Inline Editors",
            }),
            ("Groups", new[]
            {
                "Box Group", "Button", "Button Group", "Foldout Group",
                "Hide If Group", "Horizontal Group", "Responsive Button Group", "Show If Group",
                "Tab Group", "Title Group", "Toggle Group", "Vertical Group",
            }),
            ("Numbers", new[]
            {
                "Max Value", "Min Max Slider", "Min Value", "Progress Bar",
                "Property Range", "Unit", "Wrap",
            }),
            ("Type Specifics", new[]
            {
                "Asset List", "Asset Selector", "Child Game Objects Only", "Color Palette",
                "Display As String", "Enum Paging", "Enum Toggle Buttons", "File Path",
                "Folder Path", "Hide In Inline Editors", "Hide In Tables", "Hide Mono Script",
                "Hide Network Behaviour Fields", "Hide Reference Object Picker", "Inline Editor", "Multi Line Property",
                "Preview Field", "Polymorphic Drawer Settings", "Type Drawer Settings", "Scene Objects Only",
                "Table List", "Table Matrix", "Toggle", "Toggle Left",
            }),
            ("Validation", new[]
            {
                "Assets Only", "Child Game Objects Only", "Disallow Modifications In", "File Path",
                "Folder Path", "Max Value", "Min Max Slider", "Min Value",
                "Property Range", "Range", "Required", "Required In",
                "Required List Length", "Scene Objects Only", "Validate Input",
            }),
            ("Misc", new[]
            {
                "Custom Context Menu", "Disable Context Menu", "Draw With Unity", "Hide Duplicate Reference Box",
                "Indent", "Info Box", "Inline Property", "Label Text",
                "Label Width", "On Collection Changed", "On Inspector Dispose", "On Inspector GUI",
                "On Inspector Init", "On State Update", "On Value Changed", "Type Selector Settings",
                "Type Registry Item", "Property Tooltip", "Suffix Label",
            }),
            ("Meta", new[]
            {
                "Suppress Invalid Error",
            }),
            ("Unity", new[]
            {
                "Multiline", "Range", "Space", "Text Area",
            }),
            ("Debug", new[]
            {
                "Show Drawer Chain", "Show Property Resolver",
            })
        };

        internal static IEnumerable<IGrouping<string, ExamplePage>> GetMenuGroups(IEnumerable<ExamplePage> pages)
        {
            var byName = pages.ToDictionary(page => page.Name);
            var included = new HashSet<string>();
            var entries = new List<(string category, ExamplePage page)>();
            foreach (var group in menu)
            {
                foreach (string name in group.names)
                {
                    entries.Add((group.category, byName[name]));
                    included.Add(name);
                }
            }

            // Keep the reference navigation intact and expose Alchemy's own additions below it.
            foreach (var page in byName.Values.Where(page => !included.Contains(page.Name)))
                entries.Add(("Alchemy", page));
            return entries.GroupBy(entry => entry.category, entry => entry.page);
        }

        static IEnumerable<ExamplePage> GetAdditionalPages()
        {
            yield return new ExamplePage("Collections", "Table Column Width", "Expand List to see a fixed-width icon column and a resizable name column. Drag the boundary in the table header to change its width.", null, typeof(TableWidthExample));

            yield return new ExamplePage("Conditionals", "Disable In Editor Mode", "Alchemy's DisableInEditMode locks the field until Play Mode starts.", Attributes + "disable-in-edit-mode.html", typeof(DisableInEditModeExample));
            yield return new ExamplePage("Conditionals", "Disable In Inline Editors", "Expand the reference and open its Inspector to compare the locked field with the standalone object.", null, typeof(InlineContextExample)) { SingleExampleTitle = "Disable In Inline Editor" };
            yield return new ExamplePage("Conditionals", "Hide In Editor Mode", "Alchemy's HideInEditMode shows the field only in Play Mode.", Attributes + "hide-in-edit-mode.html", typeof(HideInEditModeExample));
            yield return new ExamplePage("Conditionals", "Show In Inline Editors", "Compare the fields visible inside an inline object with the same object in a standalone Inspector.", null, typeof(InlineContextExample));
            yield return new ExamplePage("Conditionals", "Show If Group", "Show a group and its nested controls when a named Boolean or comparison matches.", null, typeof(ShowGroupExample));

            yield return new ExamplePage("Groups", "Title Group", "Organize fields, buttons and nested groups beneath a shared title and separator.", null, typeof(SectionTitleExample), typeof(BigTitleGroupExample), typeof(MultipleStackedBoxesExample));
            yield return new ExamplePage("Groups", "Toggle Group", "The checkbox changes the stored Boolean. The arrow expands the group independently.", null, typeof(ToggleSectionsExample));
            yield return new ExamplePage("Groups", "Vertical Group", "Stack content in a column. Two VerticalGroup columns within a HorizontalGroup divide the available width equally.", null, typeof(ColumnsExample), typeof(MultipleStackedBoxesExample));

            yield return new ExamplePage("Numbers", "Max Value", "Clamp an edited number or each component of a vector to an upper limit.", "package:Documentation~/NumericControls.html#max-value", typeof(NumericLimitsExample));
            yield return new ExamplePage("Numbers", "Min Max Slider", "Edit both ends of a Vector2 range with two handles and optional number fields.", "package:Documentation~/NumericControls.html#min-max-slider", typeof(NumericMinMaxSliderExample));
            yield return new ExamplePage("Numbers", "Min Value", "Clamp an edited number or each component of a vector to a lower limit.", "package:Documentation~/NumericControls.html#min-value", typeof(NumericLimitsExample));
            yield return new ExamplePage("Numbers", "Progress Bar", "Display and edit a numeric value as a horizontal bar.\nUse a continuous fill to show a character’s health, or split the bar into segments to show occupied inventory slots.", "package:Documentation~/InspectorExamples.html#progress-bar", typeof(ProgressBarExample));
            yield return new ExamplePage("Numbers", "Property Range", "Edit a field or writable property with a bounded slider. Bounds can come from other members.", "package:Documentation~/NumericControls.html#property-range", typeof(NumericPropertyRangeExample));
            yield return new ExamplePage("Numbers", "Unit", "Type a quantity such as 6 lb, or right-click to choose another display unit. The stored unit is preserved.", "package:Documentation~/NumericControls.html#unit", typeof(NumericUnitExample));
            yield return new ExamplePage("Numbers", "Wrap", "Wrap numbers and individual vector components that move outside the specified interval.", "package:Documentation~/NumericControls.html#wrap", typeof(NumericWrapExample));

            yield return new ExamplePage("Type Specifics", "Asset List", "Browse matching project assets or populate a serialized array or list. Previous and next select a single asset.", null, typeof(InspectorAssetListExample));
            yield return new ExamplePage("Type Specifics", "Asset Selector", "Choose project assets by type, folder or AssetDatabase search filter.", null, typeof(InspectorAssetSelectorExample));
            yield return new ExamplePage("Type Specifics", "Child Game Objects Only", "Alchemy uses ChildObjectsOnly. Save the component and attach it in a scene to validate descendants against the owner.", Attributes + "child-objects-only.html", typeof(ChildObjectsExample));
            yield return new ExamplePage("Type Specifics", "Color Palette", "Pick colors from a shared palette, select a named palette or edit its swatches in Project Settings.", null, typeof(InspectorPaletteExample));
            yield return new ExamplePage("Type Specifics", "Display As String", "Format a value as read-only text. Choose wrapping, rich text, alignment and font size.", null, typeof(FormattedValueExample));
            yield return new ExamplePage("Type Specifics", "File Path", "Browse or drop a file. Configure relative and absolute paths, file extensions and existence checks.", null, typeof(InspectorFilePathExample));
            yield return new ExamplePage("Type Specifics", "Folder Path", "Browse or drop a directory, optionally relative to a parent folder.", null, typeof(InspectorFolderPathExample));
            yield return new ExamplePage("Type Specifics", "Hide In Inline Editors", "The standalone-only field is hidden inside the nested object Inspector.", null, typeof(InlineContextExample));
            yield return new ExamplePage("Type Specifics", "Hide In Tables", "Expand Item and Table. Internal Id is visible on an individual record and omitted from table columns.", null, typeof(HiddenColumnExample));
            yield return new ExamplePage("Type Specifics", "Hide Mono Script", "Place Alchemy's HideScriptField on the inspected type to remove the script reference at the top of the Inspector.", Attributes + "hide-script-field.html", typeof(ScriptFieldExample)) { SingleExampleTitle = "Hide Mono Script" };
            yield return new ExamplePage("Type Specifics", "Hide Network Behaviour Fields", "Hides members declared by the legacy UnityEngine.Networking.NetworkBehaviour base on marked classes. The reference gallery has no example for this attribute.", null);
            yield return new ExamplePage("Type Specifics", "Hide Reference Object Picker", "Hide the concrete-type picker of a managed reference while retaining its editable fields.", null, typeof(InspectorReferencePickerExample));
            yield return new ExamplePage("Type Specifics", "Multi Line Property", "Compare Unity's multiline fields with a multiline editor for a writable string property.", null, typeof(MultilineExample));
            yield return new ExamplePage("Type Specifics", "Preview Field", "Alchemy uses Preview to display an asset thumbnail with the reference field.", Attributes + "preview.html", typeof(PreviewExample)) { SingleExampleTitle = "Preview Field" };
            yield return new ExamplePage("Type Specifics", "Polymorphic Drawer Settings", "Control the base-type caption or lock replacement of an assigned SerializeReference value.", null, typeof(InspectorPolymorphicSettingsExample));
            yield return new ExamplePage("Type Specifics", "Type Drawer Settings", "Choose a System.Type from a searchable menu. Limit choices by base type or include interfaces, generic or abstract types.", null, typeof(InspectorTypeSettingsExample));
            yield return new ExamplePage("Type Specifics", "Toggle", "Expand the object and use its boolean member to enable or disable its child settings.", null, typeof(InspectorToggleExample));
            yield return new ExamplePage("Type Specifics", "Toggle Left", "Put the checkbox before its label and use it to enable other members.", null, typeof(InspectorToggleLeftExample));

            yield return new ExamplePage("Validation", "Disallow Modifications In", "Protect a field in selected prefab contexts. Attach the exported component to exercise the six contexts and view flagged prefab overrides.", null, typeof(InspectorProtectedFieldsExample));
            yield return new ExamplePage("Validation", "Range", "Use a slider for a serialized field, writable property, or range provided by another member.", "package:Documentation~/NumericControls.html#property-range", typeof(NumericPropertyRangeExample));

            yield return new ExamplePage("Misc", "Custom Context Menu", "Right-click the number and choose an action by name. Changes made by a menu action can be undone.", null, typeof(CustomContextMenuExample));
            yield return new ExamplePage("Misc", "Disable Context Menu", "Disable Alchemy context actions on a field or its collection entries while preserving Unity's native menus.", null, typeof(DisableContextMenuExample));
            yield return new ExamplePage("Misc", "Draw With Unity", "Alchemy's DisableAlchemyEditor selects the default inspector for a class, or the default Unity property field for an individual field.", Attributes + "disable-alchemy-editor.html", typeof(UnityDrawerExample)) { SingleExampleTitle = "Draw With Unity" };
            yield return new ExamplePage("Misc", "Hide Duplicate Reference Box", "Compare two references to the same managed object. The marked field displays the shared object's fields directly.", null, typeof(DuplicateReferenceExample));
            yield return new ExamplePage("Misc", "Info Box", "Display information, a warning, an error or a plain message above a field.", Attributes + "help-box.html", typeof(InfoMessagesExample));
            yield return new ExamplePage("Misc", "Inline Property", "Place the children of a serialized structure next to its label. Set a child label width for compact numeric coordinates.", null, typeof(InlinePropertyExample));
            yield return new ExamplePage("Misc", "On Collection Changed", "For Unity lists, OnListViewChanged supplies callbacks for value changes, additions, removals and reordering. It does not provide Odin's before/after context or dictionary operation callbacks.", Attributes + "on-list-view-changed.html", typeof(ListCallbackExample)) { SingleExampleTitle = "On Collection Changed" };
            yield return new ExamplePage("Misc", "On Inspector Dispose", "Changing the managed reference or closing the inspector detaches its controls and invokes their dispose callbacks.", null, typeof(MemberDisposeExample));
            yield return new ExamplePage("Misc", "On Inspector GUI", "Insert an IMGUI callback before or after a field, or place a parameterless drawing method directly in the Inspector.", null, typeof(InspectorGUIExample));
            yield return new ExamplePage("Misc", "On Inspector Init", "The callback runs when its inspector element is attached. Close and reopen the page to read a fresh opening time.", null, typeof(MemberInitExample));
            yield return new ExamplePage("Misc", "On State Update", "Use a named member returning InspectorMemberState to control expansion, visibility or editability as the inspector changes.", null, typeof(LinkedStateExample), typeof(ExpandedStateExample), typeof(VisibleStateExample));
            yield return new ExamplePage("Misc", "Type Selector Settings", "Choose display categories and namespaces, allow clearing a type, or filter choices using a named predicate.", null, typeof(TypeSelectorExample));
            yield return new ExamplePage("Misc", "Type Registry Item", "Assign a display name and category to your type in the selector. Open Painting Item to choose a brush or eraser.", null, typeof(TypeRegistryExample));
            yield return new ExamplePage("Misc", "Property Tooltip", "Show a hover hint on a field, property or button. Prefix a member name with $ to read changing text.", null, typeof(PropertyTooltipExample));
            yield return new ExamplePage("Misc", "Suffix Label", "Place explanatory text beside a field, or overlay it inside the input area. A named member can supply the text.", null, typeof(SuffixLabelExample));

            yield return new ExamplePage("Meta", "Suppress Invalid Error", "Compare a Range used on a string with a suppressed string field. The latter falls back to ordinary text editing.", null, typeof(SuppressInvalidExample));

            yield return new ExamplePage("Unity", "Multiline", "Use Unity's Multiline to show several lines for a serialized string.", UnityApi + "MultilineAttribute.html", typeof(MultilineExample));
            yield return new ExamplePage("Unity", "Space", "Unity's Space inserts vertical space before a serialized field.", UnityApi + "SpaceAttribute.html", typeof(SpaceExample));
            yield return new ExamplePage("Unity", "Text Area", "Compare a growing text area with a fixed-height multiline field on a serialized string.", UnityApi + "TextAreaAttribute.html", typeof(MultilineExample));

            yield return new ExamplePage("Debug", "Show Drawer Chain", "Display the actual Alchemy field element and decorator drawer types resolved for the member.", null, typeof(ShowDrawerChainExample));
            yield return new ExamplePage("Debug", "Show Property Resolver", "Show how the member is read, including the Unity serialized path or reflected member kind.", null, typeof(ShowResolverExample));
        }
    }

    [HideScriptField]
    internal sealed class RangeSliderExample : ScriptableObject
    {
        [Range(0, 1)] public float Volume = 0.75f;
    }

    [HideScriptField, ExampleTab("Display As String")]
    internal sealed class FormattedValueExample : ScriptableObject
    {
        public float Seconds = 1.5f;
        [DisplayAsString] public Color SomeColor = Color.cyan;
        [ShowInInspector, DisplayAsString(Format = "0.00 s")] public float Duration => Seconds;
        [DisplayAsString(false)] public string SingleLine = "A long value stays on one line.";
        [HideLabel, DisplayAsString(true, 18, TextAlignment.Center, true)] public string Rich = "A <b>large</b> centered heading";
    }

    [HideScriptField]
    internal sealed class ScriptFieldExample : ScriptableObject
    {
        public int Score = 5;
    }

    [HideScriptField, ExampleTab("Multi Line Property")]
    internal sealed class MultilineExample : ScriptableObject
    {
        [Multiline(3)] public string Notes = "First line\nSecond line";
        [TextArea(2, 5)] public string TextArea;
        [ShowInInspector, MultiLineProperty(4)] public string EditableNotes { get => Notes; set => Notes = value; }
    }

    [HideScriptField]
    internal sealed class TextAreaExample : ScriptableObject
    {
        [TextArea(2, 5)] public string Description = "Enter a description.";
    }

    [HideScriptField]
    internal sealed class UnityDrawerExample : ScriptableObject
    {
        public GameObject ObjectDrawnWithAlchemy;
        [DisableAlchemyEditor] public GameObject ObjectDrawnWithUnity;
    }

    [HideScriptField]
    internal sealed class TooltipExample : ScriptableObject
    {
        [Tooltip("Number of units spawned in one wave.")] public int UnitCount = 5;
    }
}
