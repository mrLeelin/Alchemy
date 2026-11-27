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
            yield return new ExamplePage("Collections", "Table Column Width", "Alchemy list rows have no table columns. The fork's DictionaryDrawerSettings provides KeyColumnWidth for dictionary keys.", Attributes + "list-view-settings.html");

            yield return new ExamplePage("Conditionals", "Disable In Editor Mode", "Alchemy's DisableInEditMode locks the field until Play Mode starts.", Attributes + "disable-in-edit-mode.html", typeof(DisableInEditModeExample));
            yield return new ExamplePage("Conditionals", "Disable In Inline Editors", "Alchemy does not expose the inline-inspector context to a field condition.", null);
            yield return new ExamplePage("Conditionals", "Hide In Editor Mode", "Alchemy's HideInEditMode shows the field only in Play Mode.", Attributes + "hide-in-edit-mode.html", typeof(HideInEditModeExample));
            yield return new ExamplePage("Conditionals", "Show In Inline Editors", "Alchemy has no field condition for detecting an inline inspector. InlineEditor embeds an object's Inspector.", Attributes + "inline-editor.html");
            yield return new ExamplePage("Conditionals", "Show If Group", "Alchemy can apply ShowIf to individual members. Hiding a group header and its entire contents together requires a group drawer.", Attributes + "show-if.html");

            yield return new ExamplePage("Groups", "Title Group", "Organize fields, buttons and nested groups beneath a shared title and separator.", null, typeof(BigTitleGroupExample));
            yield return new ExamplePage("Groups", "Toggle Group", "A boolean and ShowIf can control individual fields. Alchemy does not supply a group header with an integrated toggle.", Attributes + "show-if.html");
            yield return new ExamplePage("Groups", "Vertical Group", "Stack content in a column. Two VerticalGroup columns within a HorizontalGroup divide the available width equally.", null, typeof(MultipleStackedBoxesExample));

            yield return new ExamplePage("Numbers", "Max Value", "Use ValidateInput to report a value above the maximum. Values are validated without clamping.", Attributes + "validate-input.html", typeof(MaximumExample));
            yield return new ExamplePage("Numbers", "Min Max Slider", "Unity Range edits one numeric value. Alchemy has no built-in two-handle Vector2 min/max slider.", null);
            yield return new ExamplePage("Numbers", "Min Value", "Unity's Min attribute enforces the minimum on a serialized numeric field.", UnityApi + "MinAttribute.html", typeof(MinimumExample));
            yield return new ExamplePage("Numbers", "Progress Bar", "Display and edit a numeric value as a horizontal bar.\nUse a continuous fill to show a character’s health, or split the bar into segments to show occupied inventory slots.", "package:Documentation~/InspectorExamples.html#progress-bar", typeof(ProgressBarExample));
            yield return new ExamplePage("Numbers", "Property Range", "Unity's Range supplies a slider for a serialized float or int field. This does not expose a C# property.", UnityApi + "RangeAttribute.html", typeof(RangeSliderExample));
            yield return new ExamplePage("Numbers", "Unit", "Alchemy has no built-in unit conversion attribute or editable unit selector.", null);
            yield return new ExamplePage("Numbers", "Wrap", "Alchemy has no built-in numeric wrap attribute. Implement wrapping in the setter or an explicit value-change callback when required.", null);

            yield return new ExamplePage("Type Specifics", "Asset List", "AssetsOnly restricts individual references. Alchemy does not automatically enumerate project assets into a collection.", Attributes + "assets-only.html");
            yield return new ExamplePage("Type Specifics", "Asset Selector", "Alchemy's AssetsOnly object field uses Unity's asset picker. Odin's configurable selector and asset filters require a separate provider.", Attributes + "assets-only.html", typeof(AssetsOnlyExample));
            yield return new ExamplePage("Type Specifics", "Child Game Objects Only", "Alchemy uses ChildObjectsOnly. Save the component and attach it in a scene to validate descendants against the owner.", Attributes + "child-objects-only.html", typeof(ChildObjectsExample));
            yield return new ExamplePage("Type Specifics", "Color Palette", "Unity's Color field provides its standard color picker. Shared named Inspector palettes have no built-in Alchemy drawer.", null);
            yield return new ExamplePage("Type Specifics", "Display As String", "Expose a formatted read-only string property with ShowInInspector. Other object values retain their ordinary Inspector controls.", Attributes + "show-in-inspector.html", typeof(FormattedValueExample));
            yield return new ExamplePage("Type Specifics", "File Path", "Alchemy has no built-in file browser for string fields.", null);
            yield return new ExamplePage("Type Specifics", "Folder Path", "Alchemy has no built-in folder browser for string fields.", null);
            yield return new ExamplePage("Type Specifics", "Hide In Inline Editors", "Alchemy has no built-in condition for hiding a field only inside an inline inspector.", null);
            yield return new ExamplePage("Type Specifics", "Hide In Tables", "Alchemy has no general-purpose TableList column drawer to hide a column.", null);
            yield return new ExamplePage("Type Specifics", "Hide Mono Script", "Place Alchemy's HideScriptField on the inspected type to remove the script reference at the top of the Inspector.", Attributes + "hide-script-field.html", typeof(ScriptFieldExample));
            yield return new ExamplePage("Type Specifics", "Hide Network Behaviour Fields", "Alchemy does not special-case fields inherited from network behaviour types.", null);
            yield return new ExamplePage("Type Specifics", "Hide Reference Object Picker", "Alchemy's SerializeReference selector supports choosing a concrete type. A per-member switch for hiding just the picker is not provided.", Guides + "serialize-reference.html");
            yield return new ExamplePage("Type Specifics", "Multi Line Property", "Unity's Multiline configures the text field height of a serialized string. A C# property needs its own drawing and storage.", UnityApi + "MultilineAttribute.html", typeof(MultilineExample));
            yield return new ExamplePage("Type Specifics", "Preview Field", "Alchemy uses Preview to display an asset thumbnail with the reference field.", Attributes + "preview.html", typeof(PreviewExample));
            yield return new ExamplePage("Type Specifics", "Polymorphic Drawer Settings", "Alchemy uses Unity SerializeReference and a concrete-type selector. It does not offer Odin's polymorphic drawer options.", Guides + "serialize-reference.html", typeof(SerializeReferenceExample));
            yield return new ExamplePage("Type Specifics", "Type Drawer Settings", "Alchemy has no corresponding attribute for configuring how System.Type itself is drawn.", null);
            yield return new ExamplePage("Type Specifics", "Toggle", "Alchemy has no dedicated toggle header that pairs a controlling boolean with another object's inspector.", null);
            yield return new ExamplePage("Type Specifics", "Toggle Left", "Alchemy draws booleans using Unity's Inspector toggle. The dedicated Odin left-aligned control is not supplied.", null);

            yield return new ExamplePage("Validation", "Disallow Modifications In", "Prefab conditions can disable a control in selected contexts. They only affect that Inspector's editing interface.", Attributes + "disable-in.html", typeof(DisableInExample));
            yield return new ExamplePage("Validation", "Range", "Apply Unity's Range to a serialized number to edit it using a bounded slider.", UnityApi + "RangeAttribute.html", typeof(RangeSliderExample));

            yield return new ExamplePage("Misc", "Custom Context Menu", "Alchemy has no per-member context menu attribute. Custom drawers can register their own UI Toolkit menu.", null);
            yield return new ExamplePage("Misc", "Disable Context Menu", "Alchemy has no per-member attribute for suppressing Unity's Inspector context menu.", null);
            yield return new ExamplePage("Misc", "Draw With Unity", "Alchemy's DisableAlchemyEditor selects the default inspector for a class, or the default Unity property field for an individual field.", Attributes + "disable-alchemy-editor.html", typeof(UnityDrawerExample));
            yield return new ExamplePage("Misc", "Hide Duplicate Reference Box", "Alchemy has no shared-object reference box with this per-member visibility option.", null);
            yield return new ExamplePage("Misc", "Info Box", "Alchemy's HelpBox places a message above the decorated field.", Attributes + "help-box.html", typeof(HelpBoxExample));
            yield return new ExamplePage("Misc", "Inline Property", "Alchemy's InlineGroup places separate members in an undecorated container. Flattening an arbitrary nested object into its parent layout requires a custom drawer.", Attributes + "inline-group.html");
            yield return new ExamplePage("Misc", "On Collection Changed", "For Unity lists, OnListViewChanged supplies callbacks for value changes, additions, removals and reordering. It does not provide Odin's before/after context or dictionary operation callbacks.", Attributes + "on-list-view-changed.html", typeof(ListCallbackExample));
            yield return new ExamplePage("Misc", "On Inspector Dispose", "Alchemy's OnInspectorDestroy runs when its Editor is destroyed. It applies to a method on the inspected type.", Attributes + "on-inspector-destroy.html", typeof(InspectorLifecycleExample));
            yield return new ExamplePage("Misc", "On Inspector GUI", "Alchemy has no method attribute for per-repaint IMGUI. UI Toolkit supports custom drawers and editors.", Guides + "creating-custom-attribute.html");
            yield return new ExamplePage("Misc", "On Inspector Init", "Alchemy's OnInspectorEnable runs when its Editor is enabled. It applies to a method on the inspected type.", Attributes + "on-inspector-enable.html", typeof(InspectorLifecycleExample));
            yield return new ExamplePage("Misc", "On State Update", "Alchemy has no arbitrary per-member Inspector state-update attribute.", null);
            yield return new ExamplePage("Misc", "Type Selector Settings", "Alchemy offers a concrete-type selector on SerializeReference fields. Per-member picker options from Odin are not available.", Guides + "serialize-reference.html", typeof(SerializeReferenceExample));
            yield return new ExamplePage("Misc", "Type Registry Item", "Alchemy has no attribute for registering named or grouped types in an Odin-style type registry.", null);
            yield return new ExamplePage("Misc", "Property Tooltip", "Unity's Tooltip supplies hover text on a serialized field.", UnityApi + "TooltipAttribute.html", typeof(TooltipExample));
            yield return new ExamplePage("Misc", "Suffix Label", "Alchemy's LabelText changes the field label. It does not draw an independent suffix after an editable value.", Attributes + "label-text.html");

            yield return new ExamplePage("Meta", "Suppress Invalid Error", "Alchemy has no corresponding per-member attribute for suppressing invalid-attribute diagnostics.", null);

            yield return new ExamplePage("Unity", "Multiline", "Use Unity's Multiline to show several lines for a serialized string.", UnityApi + "MultilineAttribute.html", typeof(MultilineExample));
            yield return new ExamplePage("Unity", "Space", "Unity's Space inserts vertical space before a serialized field.", UnityApi + "SpaceAttribute.html", typeof(SpaceExample));
            yield return new ExamplePage("Unity", "Text Area", "Unity's TextArea grows a serialized string field between the selected minimum and maximum line counts.", UnityApi + "TextAreaAttribute.html", typeof(TextAreaExample));

            yield return new ExamplePage("Debug", "Show Drawer Chain", "Alchemy has no Inspector attribute for displaying its active drawer chain.", null);
            yield return new ExamplePage("Debug", "Show Property Resolver", "Alchemy has no Inspector attribute for displaying property resolver diagnostics.", null);
        }
    }

    [HideScriptField]
    internal sealed class MaximumExample : ScriptableObject
    {
        [ValidateInput(nameof(WithinBudget), "The budget must be 100 or less.")]
        public int Budget = 110;

        bool WithinBudget(int value) => value <= 100;
    }

    [HideScriptField]
    internal sealed class MinimumExample : ScriptableObject
    {
        [Min(1)] public int Capacity = 8;
    }

    [HideScriptField]
    internal sealed class RangeSliderExample : ScriptableObject
    {
        [Range(0, 1)] public float Volume = 0.75f;
    }

    [HideScriptField]
    internal sealed class FormattedValueExample : ScriptableObject
    {
        public float Seconds = 1.5f;
        [ShowInInspector] public string Duration => Seconds.ToString("0.00") + " s";
    }

    [HideScriptField]
    internal sealed class ScriptFieldExample : ScriptableObject
    {
        public int Score = 5;
    }

    [HideScriptField]
    internal sealed class MultilineExample : ScriptableObject
    {
        [Multiline(3)] public string Notes = "First line\nSecond line";
    }

    [HideScriptField]
    internal sealed class TextAreaExample : ScriptableObject
    {
        [TextArea(2, 5)] public string Description = "Enter a description.";
    }

    [HideScriptField]
    internal sealed class UnityDrawerExample : ScriptableObject
    {
        [DisableAlchemyEditor] public Vector3 Position;
    }

    [HideScriptField]
    internal sealed class TooltipExample : ScriptableObject
    {
        [Tooltip("Number of units spawned in one wave.")] public int UnitCount = 5;
    }
}
