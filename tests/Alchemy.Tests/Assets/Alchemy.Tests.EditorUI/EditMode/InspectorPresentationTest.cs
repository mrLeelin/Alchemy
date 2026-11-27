using System;
using System.Linq;
using Alchemy.Editor;
using Alchemy.Editor.Elements;
using Alchemy.Editor.Examples;
using Alchemy.Inspector;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Alchemy.Tests.EditorUI.EditMode
{
    public class InspectorPresentationTest
    {
        [Test]
        public void SharedReferences_UseTheFirstPathUnlessTheMemberOptsOut()
        {
            var owner = ScriptableObject.CreateInstance<DuplicateReferenceExample>();
            try
            {
                using var source = new SerializedObject(owner);
                foreach (var name in new[] { "FirstObject", "WithReferenceBox", "WithoutReferenceBox" })
                {
                    var field = new SerializeReferenceField(source.FindProperty(name));
                    bool duplicate = field.Query<Label>().ToList().Any(label => label.text == "Reference to FirstObject");
                    Assert.That(duplicate, Is.EqualTo(name == "WithReferenceBox"), name);
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(owner); }
        }

        [Test]
        public void InspectorGuiAndSuppression_CreateMatchingControls()
        {
            var gui = ScriptableObject.CreateInstance<InspectorGUIExample>();
            var invalid = ScriptableObject.CreateInstance<SuppressInvalidExample>();
            try
            {
                using var serialized = new SerializedObject(gui);
                var root = new VisualElement();
                InspectorHelper.BuildElements(serialized, root, gui, serialized.FindProperty);
                Assert.That(root.Query<IMGUIContainer>().ToList().Count, Is.GreaterThanOrEqualTo(2));
                using var source = new SerializedObject(invalid);
                var member = typeof(SuppressInvalidExample).GetField("SuppressedError");
                var field = new AlchemyPropertyField(source.FindProperty(member.Name), typeof(string), false, false, member);
                Assert.That(field.FieldElement, Is.TypeOf<TextField>());
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(gui);
                UnityEngine.Object.DestroyImmediate(invalid);
            }
        }

        [Test]
        public void NamedTypePredicates_FilterThePickerBeforeItBuildsCategories()
        {
            var owner = ScriptableObject.CreateInstance<TypeSelectorExample>();
            try
            {
                var values = new[] { typeof(string), typeof(Texture2D), typeof(RenderTexture) };
                Assert.That(SerializeReferenceDropdown.Filter(values, "OnlyTextures", owner).ToArray(),
                    Is.EqualTo(new[] { typeof(Texture2D), typeof(RenderTexture) }));
            }
            finally { UnityEngine.Object.DestroyImmediate(owner); }
        }
    }
}
