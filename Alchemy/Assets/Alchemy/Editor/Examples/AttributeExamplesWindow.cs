using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Alchemy.Editor.Examples
{
    [AttributeUsage(AttributeTargets.Class)]
    internal sealed class ExampleTabAttribute : Attribute
    {
        public ExampleTabAttribute(string title) => Title = title;
        public string Title { get; }
        public string Instructions { get; set; }
    }

    internal sealed class ExamplePage
    {
        public ExamplePage(string category, string name, string description, string docUrl, params Type[] examples)
        {
            Category = category;
            Name = name;
            Description = description;
            Documentation = docUrl;
            Examples = examples;
        }

        public string Category { get; }
        public string Name { get; }
        public string Description { get; }
        public string Documentation { get; }
        public Type[] Examples { get; }
        internal string SingleExampleTitle { get; set; }

        internal string TabTitle(int index)
        {
            var type = Examples[index];
            return (Examples.Length == 1 ? SingleExampleTitle : null)
                ?? type.GetCustomAttribute<ExampleTabAttribute>()?.Title
                ?? ObjectNames.NicifyVariableName(type.Name.Replace("Example", ""));
        }
    }

    internal sealed class ExamplePreviewEditor : AlchemyEditor { }

    public sealed class AttributeExamplesWindow : EditorWindow
    {
        const string StylesGuid = "dc080fc47290413ab9ac9cf8c6f92073";
        const string WindowTitle = "Attributes Example Window";
        [SerializeField] string selectedName = "Box Group";
        [SerializeField] string selectedCategory = "Groups";
        [SerializeField] string search = "";
        [SerializeField] int tabIndex;
        [SerializeField] bool componentCode;
        [SerializeField] List<string> openCategories = new List<string> { "Essentials", "Groups" };

        ExamplePage[] pages;
        IGrouping<string, ExamplePage>[] menuGroups;
        ExamplePage page;
        VisualElement navigation, tabs, codeToolbar;
        ScrollView inspectorScroll, codeScroll;
        Label heading, explanation, code;
        Button documentation;
        ScriptableObject preview;
        UnityEditor.Editor previewEditor;
        ExampleSource source;

        [MenuItem("Tools/Alchemy/Attributes Example Window")]
        public static void Open()
        {
            var window = GetWindow<AttributeExamplesWindow>(WindowTitle);
            window.minSize = new Vector2(580, 400);
            window.Show();
        }

        void CreateGUI()
        {
            ReleasePreview();
            pages = AttributeExampleCatalog.GetPages().ToArray();
            menuGroups = AttributeExampleCatalog.GetMenuGroups(pages).ToArray();
            var root = rootVisualElement;
            root.Clear();
            root.AddToClassList("attribute-examples");
            root.EnableInClassList("dark", EditorGUIUtility.isProSkin);
            var style = AssetDatabase.LoadAssetAtPath<StyleSheet>(AssetDatabase.GUIDToAssetPath(StylesGuid));
            if (style != null && !root.styleSheets.Contains(style)) root.styleSheets.Add(style);

            var split = new TwoPaneSplitView(0, 248, TwoPaneSplitViewOrientation.Horizontal) { name = "example-layout" };
            root.Add(split);
            var sidebar = new VisualElement { name = "example-sidebar" };
            split.Add(sidebar);
            var filter = new ToolbarSearchField { name = "example-search", value = search };
            filter.RegisterValueChangedCallback(evt => { search = evt.newValue; BuildNavigation(); });
            sidebar.Add(filter);
            var navigationScroll = new ScrollView(ScrollViewMode.Vertical) { name = "example-navigation" };
            sidebar.Add(navigationScroll);
            navigation = navigationScroll.contentContainer;

            var main = new VisualElement { name = "example-main" };
            split.Add(main);
            var header = new VisualElement { name = "example-header" };
            main.Add(header);
            var titleRow = new VisualElement { name = "example-title-row" };
            header.Add(titleRow);
            heading = new Label { name = "example-heading" };
            titleRow.Add(heading);
            documentation = new Button(OpenDocumentation) { text = "Documentation" };
            titleRow.Add(documentation);
            explanation = new Label { name = "example-description" };
            header.Add(explanation);
            tabs = new VisualElement { name = "example-tabs" };
            main.Add(tabs);

            var verticalSplit = new TwoPaneSplitView(1, 228, TwoPaneSplitViewOrientation.Vertical) { name = "example-vertical-layout" };
            main.Add(verticalSplit);
            inspectorScroll = new ScrollView(ScrollViewMode.Vertical) { name = "example-preview", horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            verticalSplit.Add(inspectorScroll);
            var codePanel = new VisualElement { name = "example-code-panel" };
            verticalSplit.Add(codePanel);
            codeToolbar = new VisualElement { name = "example-code-toolbar" };
            codePanel.Add(codeToolbar);
            codeScroll = new ScrollView(ScrollViewMode.VerticalAndHorizontal) { name = "example-code-scroll" };
            codePanel.Add(codeScroll);
            code = new Label { name = "example-code", enableRichText = true };
            codeScroll.Add(code);

            SelectPage(pages.FirstOrDefault(p => p.Name == selectedName) ?? pages.First());
        }

        void BuildNavigation()
        {
            navigation.Clear();
            bool searching = !string.IsNullOrWhiteSpace(search);
            string term = search.Trim();
            foreach (var group in menuGroups)
            {
                var matches = group.Where(item => !searching || item.Name.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0 || group.Key.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
                if (matches.Count == 0) continue;
                bool expanded = searching || openCategories.Contains(group.Key);
                var category = new Button(() =>
                {
                    if (searching) return;
                    if (!openCategories.Remove(group.Key)) openCategories.Add(group.Key);
                    BuildNavigation();
                }) { name = "category-" + group.Key };
                category.AddToClassList("example-category");
                category.Add(new Label(group.Key));
                category.Add(new Label(expanded ? "▼" : "▶") { name = "disclosure" });
                navigation.Add(category);
                if (!expanded) continue;
                foreach (var item in matches)
                {
                    var button = new Button(() => { selectedCategory = group.Key; SelectPage(item); }) { text = item.Name, tooltip = item.Name };
                    button.AddToClassList("example-menu-item");
                    button.EnableInClassList("selected", item == page && group.Key == selectedCategory);
                    navigation.Add(button);
                }
            }
            if (navigation.childCount == 0) navigation.Add(new Label("No matching attributes."));
        }

        void OpenDocumentation()
        {
            const string prefix = "package:";
            string link = page.Documentation;
            if (!link.StartsWith(prefix, StringComparison.Ordinal))
            {
                Application.OpenURL(link);
                return;
            }
            string folder = AssetDatabase.GUIDToAssetPath("b66cbd06167147778eec84305bbfc885");
            var package = UnityEditor.PackageManager.PackageInfo.FindForAssetPath(folder);
            string root = package?.resolvedPath ?? Path.GetFullPath(Path.Combine(folder, "../.."));
            string[] parts = link.Substring(prefix.Length).Split('#');
            string file = Path.Combine(root, parts[0]);
            Application.OpenURL(new Uri(file).AbsoluteUri + (parts.Length > 1 ? "#" + parts[1] : ""));
        }

        void SelectPage(ExamplePage next)
        {
            if (selectedName != next.Name) tabIndex = 0;
            page = next;
            selectedName = next.Name;
            heading.text = next.Name + " Attribute";
            explanation.text = next.Description;
            documentation.SetEnabled(!string.IsNullOrEmpty(next.Documentation));
            BuildNavigation();
            SelectTab(Mathf.Clamp(tabIndex, 0, Mathf.Max(0, next.Examples.Length - 1)));
        }

        void SelectTab(int index)
        {
            inspectorScroll.Clear();
            ReleasePreview();
            inspectorScroll.scrollOffset = Vector2.zero;
            tabs.Clear();
            tabs.style.display = page.Examples.Length > 1 ? DisplayStyle.Flex : DisplayStyle.None;
            tabIndex = index;
            for (int t = 0; t < page.Examples.Length; t++)
            {
                int next = t;
                var button = new Button(() => SelectTab(next));
                button.AddToClassList("example-tab");
                button.EnableInClassList("selected", t == index);
                button.Add(new Image { image = EditorGUIUtility.IconContent("cs Script Icon").image, pickingMode = PickingMode.Ignore });
                button.Add(new Label(page.TabTitle(t)));
                tabs.Add(button);
            }
            source = null;
            if (page.Examples.Length > 0)
            {
                var type = page.Examples[index];
                var instructions = type.GetCustomAttribute<ExampleTabAttribute>()?.Instructions;
                if (!string.IsNullOrEmpty(instructions))
                {
                    var guide = new Label(instructions);
                    guide.AddToClassList("example-instructions");
                    inspectorScroll.Add(guide);
                }
                preview = CreateInstance(type);
                // HideAndDontSave includes NotEditable, which disables Unity's bound property fields.
                preview.hideFlags = HideFlags.HideInHierarchy | HideFlags.DontSave;
                previewEditor = UnityEditor.Editor.CreateEditor(preview, typeof(ExamplePreviewEditor));
                var inspector = new InspectorElement(previewEditor);
                inspectorScroll.Add(inspector);
                if (page.Name == "Box Group") ConfigureBoxPreview(inspector);
                source = ExampleSource.For(type);
            }
            else inspectorScroll.Add(new HelpBox("No examples available.", HelpBoxMessageType.Info));
            UpdateSource();
        }

        static void ConfigureBoxPreview(InspectorElement inspector)
        {
            foreach (var property in inspector.Query<PropertyField>().ToList())
            {
                // Align against this box's column, including when two boxes share a row.
                void Align()
                {
                    var label = property.Q<Label>(className: "unity-base-field__label");
                    if (label == null || float.IsNaN(property.layout.width)) return;
                    label.parent.RemoveFromClassList("unity-base-field__aligned");
                    label.parent.style.marginLeft = 0;
                    label.style.minWidth = 0;
                    label.style.width = Mathf.Max(32, Mathf.Round(property.layout.width * .42f - 29));
                }
                property.RegisterCallback<GeometryChangedEvent>(_ => property.schedule.Execute(Align));
                property.schedule.Execute(Align);
            }
        }

        void UpdateSource()
        {
            codeToolbar.Clear();
            var mode = new Button(() => { componentCode = !componentCode; UpdateSource(); }) { name = "source-mode", text = componentCode ? "View Example Code" : "View Component Code" };
            codeToolbar.Add(mode);
            codeToolbar.Add(new VisualElement { name = "source-toolbar-spacer" });
            codeToolbar.Add(new Button(() => EditorGUIUtility.systemCopyBuffer = CurrentSource()) { text = "Copy View" });
            codeToolbar.Add(new Button(SaveComponent) { text = "Save Component Script" });
            codeToolbar.SetEnabled(source != null);
            code.text = source != null ? ExampleSource.Highlight(CurrentSource(), EditorGUIUtility.isProSkin) : string.Empty;
            codeScroll.scrollOffset = Vector2.zero;
        }

        string CurrentSource() => componentCode ? source.Component : source.Body;

        void SaveComponent()
        {
            string path = EditorUtility.SaveFilePanelInProject("Save Component Script", source.ClassName, "cs", "Choose a folder for the example component.");
            if (string.IsNullOrEmpty(path)) return;
            string className = System.IO.Path.GetFileNameWithoutExtension(path);
            if (!ExampleSource.IsComponentName(className))
            {
                EditorUtility.DisplayDialog("Save Component Script", "Choose a file name that is a valid C# class name.", "OK");
                return;
            }
            System.IO.File.WriteAllText(path, source.WithClassName(className));
            AssetDatabase.ImportAsset(path);
        }

        void ReleasePreview()
        {
            if (previewEditor != null) DestroyImmediate(previewEditor);
            if (preview != null) DestroyImmediate(preview);
        }

        void OnDisable() => ReleasePreview();
    }
}
