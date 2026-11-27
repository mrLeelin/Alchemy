using System.Linq;
using System.Collections;
using Alchemy.Editor.Drawers;
using Alchemy.Editor.Elements;
using Alchemy.Editor.Examples;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Alchemy.Tests.EditorUI.EditMode
{
    public class EssentialParityTest
    {
        [UnityTest]
        public IEnumerator SearchFindsSerializedListValuesAndClearsWithoutChangingSource()
        {
            var host = ScriptableObject.CreateInstance<SearchablePerksExample>();
            EditorWindow window = null;
            try
            {
                using var serialized = new SerializedObject(host);
                using var property = serialized.FindProperty("Perks");
                var field = new AlchemyPropertyField(property, typeof(SearchablePerksExample.Perk[]));
                window = EditModeEditorTestUtility.ShowInWindow(field);
                yield return null;
                var search = field.Q<ToolbarSearchField>();
                search.value = "regen";
                Assert.That(field.Q<PropertyListView>().style.display.value, Is.EqualTo(DisplayStyle.None));
                var filtered = field.Q<SearchableList>()[2];
                Assert.That(filtered.childCount, Is.EqualTo(1));
                Assert.That(filtered[0], Is.TypeOf<AlchemyPropertyField>());
                search.value = "";
                Assert.That(field.Q<PropertyListView>().style.display.value, Is.EqualTo(DisplayStyle.Flex));
                Assert.That(host.Perks, Has.Length.EqualTo(4));
            }
            finally { if (window) window.Close(); Object.DestroyImmediate(host); }
        }

        [Test]
        public void GUIColorAcceptsRgbAndHtmlAndRejectsInvalidInput()
        {
            Assert.That(GUIColorDrawer.TryParse("RGBA(0,1, .5,.25)", out var color), Is.True);
            Assert.That(color, Is.EqualTo(new Color(0, 1, .5f, .25f)));
            Assert.That(GUIColorDrawer.TryParse("#ff0000", out color), Is.True);
            Assert.That(color, Is.EqualTo(Color.red));
            Assert.That(GUIColorDrawer.TryParse("RGB(x,0,0)", out _), Is.False);
        }

        [Test]
        public void StaticPropertiesGetActualInspectorControlsAndSearchableExportsKeepTheirAttribute()
        {
            var host = ScriptableObject.CreateInstance<StaticInspectorsExample>();
            var editor = UnityEditor.Editor.CreateEditor(host, typeof(ExamplePreviewEditor));
            try
            {
                var root = editor.CreateInspectorGUI();
                Assert.That(root.Query<ReflectionField>().ToList().Count, Is.EqualTo(2));
                Assert.That(ExampleSource.For(typeof(SearchableInspectorExample)).Component, Does.Contain("[Alchemy.Inspector.Searchable]"));
                Assert.That(ExampleSource.For(typeof(CustomValueDrawerExample)).Component, Does.Contain("#if UNITY_EDITOR"));
            }
            finally { Object.DestroyImmediate(editor); Object.DestroyImmediate(host); }
        }

        [Test]
        public void CustomValueDrawerReplacesScalarAndEachCollectionRow()
        {
            var host = ScriptableObject.CreateInstance<CustomValueDrawerExample>();
            try
            {
                using var serialized = new SerializedObject(host);
                using var scalar = serialized.FindProperty("CustomDrawerInstance");
                Assert.That(new AlchemyPropertyField(scalar, typeof(float)).Q<CustomValueDrawerElement>(), Is.Not.Null);
                using var array = serialized.FindProperty("CustomDrawerArrayNoLabel");
                var view = new AlchemyPropertyField(array, typeof(float[])).Q<ListView>();
                var row = view.makeItem();
                view.bindItem(row, 1);
                Assert.That(row.Q<CustomValueDrawerElement>().Label, Is.EqualTo("Element 1"));
                view.unbindItem(row, 1);
            }
            finally { Object.DestroyImmediate(host); }
        }

        [Test]
        public void ValidatorPublishesTheMessageAndSeverityReturnedByTheMember()
        {
            var host = ScriptableObject.CreateInstance<ValidateInputExample>();
            host.Message = "A renderer is missing";
            host.MessageType = Alchemy.Inspector.InfoMessageType.Warning;
            var editor = UnityEditor.Editor.CreateEditor(host, typeof(ExamplePreviewEditor));
            try
            {
                var boxes = editor.CreateInspectorGUI().Query<HelpBox>().ToList();
                Assert.That(boxes.Any(box => box.text == host.Message && box.messageType == HelpBoxMessageType.Warning), Is.True);
            }
            finally { Object.DestroyImmediate(editor); Object.DestroyImmediate(host); }
        }
    }
}
