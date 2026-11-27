using System.Collections;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Alchemy.Editor.Examples;
using NUnit.Framework;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Alchemy.Tests.EditorUI.EditMode
{
    public class AttributeExamplesWindowTest
    {
        [Test]
        public void CatalogExposesFourNamedBoxGroupTabsAndUniquePageNames()
        {
            var pages = AttributeExampleCatalog.GetPages().ToArray();
            Assert.That(pages.Select(p => p.Name), Is.Unique);
            var box = pages.Single(p => p.Category == "Groups" && p.Name == "Box Group");
            Assert.That(box.Examples.Select(t => t.GetCustomAttribute<ExampleTabAttribute>()?.Title),
                Is.EqualTo(new[] { "Box Group", "Big Title Group", "Buttons In Boxes", "Multiple Stacked Boxes" }));
            Assert.That(box.Documentation, Is.Not.Empty);
            Assert.That(pages.Any(p => p.Name == "Foldout Group" && p.Examples.Length > 0), Is.True);
        }

        [Test]
        public void MenuKeepsReferenceCategoriesAndSharedPagesInTheirOriginalOrder()
        {
            var pages = AttributeExampleCatalog.GetPages().ToArray();
            var groups = AttributeExampleCatalog.GetMenuGroups(pages).ToArray();
            Assert.That(groups.Select(group => group.Key), Is.EqualTo(new[]
            {
                "Essentials", "Buttons", "Collections", "Conditionals", "Groups", "Numbers",
                "Type Specifics", "Validation", "Misc", "Meta", "Unity", "Debug", "Alchemy"
            }));
            var reference = UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>(
                UnityEditor.AssetDatabase.GUIDToAssetPath("79b6138bf81741128daf923fef15bfd5"));
            Assert.That(reference, Is.Not.Null, "Missing the reference menu captured from Odin.");
            var rows = reference.text.Split(new[] { '\r', '\n' }, System.StringSplitOptions.RemoveEmptyEntries)
                .Select(line => line.Split('\t')).ToArray();
            var actual = groups.Where(group => group.Key != "Alchemy")
                .SelectMany(group => group.Select(page => group.Key + "/" + page.Name));
            Assert.That(actual, Is.EqualTo(rows.Select(row => row[0])));
            var pagesByName = pages.ToDictionary(page => page.Name);
            foreach (var row in rows)
            {
                var page = pagesByName[row[0].Split('/')[1]];
                var tabs = Enumerable.Range(0, page.Examples.Length).Select(page.TabTitle).ToArray();
                Assert.That(tabs.Take(row.Length - 1), Is.EqualTo(row.Skip(1)), row[0]);
            }
            var layout = groups.Single(group => group.Key == "Groups");
            var buttons = groups.Single(group => group.Key == "Buttons");
            Assert.That(layout.Single(page => page.Name == "Button Group"),
                Is.SameAs(buttons.Single(page => page.Name == "Button Group")));
            Assert.That(groups.SelectMany(group => group).Distinct(), Is.EquivalentTo(pages));
        }

        [Test]
        public void AllRunnableExamplesCanLoadTheirActualSourceAndExportRuntimeComponents()
        {
            foreach (var page in AttributeExampleCatalog.GetPages())
            {
                foreach (var type in page.Examples)
                {
                    Assert.That(typeof(ScriptableObject).IsAssignableFrom(type), Is.True, type.FullName);
                    var source = ExampleSource.For(type);
                    Assert.That(source.Body, Is.Not.Empty, type.FullName);
                    Assert.That(source.Component, Does.Contain("MonoBehaviour"), type.FullName);
                    string renamed = source.WithClassName("ExportedExample");
                    Assert.That(Regex.IsMatch(renamed, @"\bclass\s+@?ExportedExample\s*:\s*MonoBehaviour\b"), Is.True, type.FullName);
                    Assert.That(renamed, Does.Not.Contain("using UnityEditor"), type.FullName);
                    Assert.That(renamed, Does.Not.Contain("using Alchemy.Editor"), type.FullName);
                    Assert.That(renamed, Does.Not.Contain("ExampleTab("), type.FullName);
                    if (type.IsDefined(typeof(Alchemy.Inspector.HideScriptFieldAttribute), true))
                        Assert.That(renamed, Does.Contain("HideScriptField"), type.FullName);
                }
            }
        }

        [UnityTest]
        public IEnumerator BrowserFiltersGroupsAndBindsSelectedTabsToTheirInspectorAndCode()
        {
            var window = ScriptableObject.CreateInstance<AttributeExamplesWindow>();
            window.position = new Rect(0, 0, 850, 740);
            try
            {
                window.Show();
                var root = window.rootVisualElement;
                foreach (var wait in EditModeEditorTestUtility.WaitUntil(() => root.Q<InspectorElement>() != null)) yield return wait;
                var heading = root.Q<Label>("example-heading");
                Assert.That(heading.text, Is.EqualTo("Box Group Attribute"));
                var preview = root.Q("example-preview");
                foreach (var wait in EditModeEditorTestUtility.WaitUntil(() => preview.Query<TextField>().ToList().Any(input => input.label == "A"))) yield return wait;
                var editable = preview.Query<TextField>().ToList().First(input => input.label == "A");
                Assert.That(editable.enabledInHierarchy, Is.True);
                editable.value = "edited from the preview";
                var editor = (UnityEditor.Editor)typeof(AttributeExamplesWindow).GetField("previewEditor",
                    BindingFlags.Instance | BindingFlags.NonPublic).GetValue(window);
                foreach (var wait in EditModeEditorTestUtility.WaitUntil(() => ((BoxGroupExample)editor.target).A == "edited from the preview")) yield return wait;
                var code = root.Q<Label>("example-code");
                var tab = root.Q("example-tabs").Query<Button>().ToList().Single(b => b.Q<Label>().text == "Buttons In Boxes");
                Press(tab);
                foreach (var wait in EditModeEditorTestUtility.WaitUntil(() => code.text.Contains("Button1"))) yield return wait;
                var foldout = root.Q("example-preview").Q<Foldout>();
                Assert.That(foldout.text, Is.EqualTo("Buttons in Boxes"));
                Assert.That(foldout.Query<Button>().ToList().Any(b => b.text == "Button 1"), Is.True);
                Press(root.Q<Button>("source-mode"));
                foreach (var wait in EditModeEditorTestUtility.WaitUntil(() => code.text.Contains("MonoBehaviour"))) yield return wait;
                Assert.That(code.text, Does.Contain("ButtonsInBoxesExample"));
                Assert.That(root.Q("example-code-toolbar").Query<Button>().ToList().Select(b => b.text),
                    Does.Contain("Copy View"));

                root.Q<ToolbarSearchField>("example-search").value = "FoLdOuT";
                var navigation = root.Q("example-navigation");
                var matches = navigation.Query<Button>(className: "example-menu-item").ToList();
                Assert.That(matches.Select(b => b.text), Does.Contain("Foldout Group"));
                Assert.That(matches.Select(b => b.text), Does.Not.Contain("Box Group"));
                Press(matches.Single(b => b.text == "Foldout Group"));
                foreach (var wait in EditModeEditorTestUtility.WaitUntil(() => heading.text == "Foldout Group Attribute")) yield return wait;
                Assert.That(root.Q("example-preview").Q<InspectorElement>(), Is.Not.Null);
                Assert.That(code.text, Does.Contain("FoldoutGroup"));
            }
            finally
            {
                window.Close();
            }
        }

        static void Press(Button button)
        {
            using var submit = NavigationSubmitEvent.GetPooled();
            submit.target = button;
            button.SendEvent(submit);
        }
    }
}
