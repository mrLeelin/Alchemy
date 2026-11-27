using System;
using System.Collections;
using System.Linq;
using Alchemy.Editor.Drawers;
using Alchemy.Editor.Elements;
using Alchemy.Editor.Examples;
using Alchemy.Inspector;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Alchemy.Tests.EditorUI.EditMode
{
    public class TypeSpecificInspectorTest
    {
        [Test]
        public void TypeFilteringCombinesGenericInterfaceAndAbstractPermissions()
        {
            Assert.That(InspectorTypePicker.Matches(typeof(Transform), TypeInclusionFilter.IncludeConcreteTypes), Is.True);
            Assert.That(InspectorTypePicker.Matches(typeof(IServiceProvider), TypeInclusionFilter.IncludeConcreteTypes), Is.False);
            Assert.That(InspectorTypePicker.Matches(typeof(IServiceProvider), TypeInclusionFilter.IncludeInterfaces), Is.True);
            Assert.That(InspectorTypePicker.Matches(typeof(System.Collections.Generic.IList<>), TypeInclusionFilter.IncludeInterfaces), Is.False);
            Assert.That(InspectorTypePicker.Matches(typeof(System.Collections.Generic.IList<>), TypeInclusionFilter.IncludeInterfaces | TypeInclusionFilter.IncludeGenerics), Is.True);
            Assert.That(InspectorTypePicker.Matches(typeof(System.IO.Stream), TypeInclusionFilter.IncludeAbstracts), Is.True);
        }

        [Test]
        public void HiddenPickerPreservesChildrenAndLeavesOrdinaryPickerVisible()
        {
            var host = ScriptableObject.CreateInstance<InspectorReferencePickerExample>();
            try
            {
                using var so = new SerializedObject(host);
                var hidden = new SerializeReferenceField(so.FindProperty("HiddenPicker"));
                var shown = new SerializeReferenceField(so.FindProperty("VisiblePicker"));
                Assert.That(hidden.buttonContainer.style.display.value, Is.EqualTo(DisplayStyle.None));
                Assert.That(hidden.foldout.childCount, Is.GreaterThan(0));
                Assert.That(shown.buttonContainer.style.display.value, Is.EqualTo(DisplayStyle.Flex));
            }
            finally { Object.DestroyImmediate(host); }
        }

        [UnityTest]
        public IEnumerator MultilinePropertyWritesThroughItsSetter()
        {
            var host = ScriptableObject.CreateInstance<MultilineExample>();
            var field = new ReflectionField(host, typeof(MultilineExample).GetProperty(nameof(MultilineExample.EditableNotes)));
            var window = EditModeEditorTestUtility.ShowInWindow(field);
            try
            {
                var input = field.Q<TextField>();
                foreach (var wait in EditModeEditorTestUtility.WaitUntil(() => input.panel != null)) yield return wait;
                Assert.That(input.multiline, Is.True);
                input.value = "first\nsecond";
                Assert.That(host.Notes, Is.EqualTo(input.value));
            }
            finally { window.Close(); Object.DestroyImmediate(host); }
        }

        [UnityTest]
        public IEnumerator HiddenInlineObjectSelectorKeepsItsChildFieldsVisible()
        {
            var host = ScriptableObject.CreateInstance<InspectorInlineModesExample>();
            using var serialized = new SerializedObject(host);
            var field = new InlineEditorObjectField(serialized.FindProperty("CompletelyHidden"), typeof(InspectorInlineModesExample.InlineOptions));
            var window = EditModeEditorTestUtility.ShowInWindow(field);
            try
            {
                foreach (var wait in EditModeEditorTestUtility.WaitUntil(() => field.Q<FloatField>()?.worldBound.height > 0)) yield return wait;
                var strength = field.Q<FloatField>();
                Assert.That(strength.label, Is.EqualTo("Strength"));
                Assert.That(strength.GetFirstAncestorOfType<Foldout>(), Is.Null, "A hidden selector must not collapse the child editor.");
                Assert.That(field.Q<ObjectField>().resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
            }
            finally { window.Close(); Object.DestroyImmediate(host); }
        }

        [Test]
        public void AssetPathsSplitMultipleFoldersAndGalleryLinksToActualExamples()
        {
            var selector = new AssetSelectorAttribute { Paths = "Assets/A|Assets/B" };
            Assert.That(selector.SearchInFolders, Is.EqualTo(new[] { "Assets/A", "Assets/B" }));
            var pages = AttributeExampleCatalog.GetPages().ToDictionary(p => p.Name);
            Assert.That(pages["Inline Editor"].Examples, Has.Length.EqualTo(2));
            foreach (string n in new[] { "Asset List", "File Path", "Folder Path", "Color Palette", "Toggle", "Toggle Left", "Type Drawer Settings" })
                Assert.That(ExampleSource.For(pages[n].Examples.Single()).Component, Does.Contain("MonoBehaviour"), n);
            Assert.That(pages["Hide Network Behaviour Fields"].Examples, Is.Empty);
        }
    }
}
