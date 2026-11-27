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
using Object = UnityEngine.Object;

namespace Alchemy.Tests.EditorUI.EditMode
{
    public class NumericControlsTest
    {
        sealed class Host : ScriptableObject
        {
            [MinValue(-2), MaxValue(nameof(Maximum))] public Vector3 coordinates = new Vector3(1, 2, 3);
            [Wrap(-180, 180)] public int degrees;
            public int Maximum = 5;
            [MinMaxSlider(nameof(Bounds), true)] public Vector2 interval;
            public Vector2 Bounds = new Vector2(-10, 10);
            [Unit(Units.Kilogram)] public float weight;
            [ShowInInspector, PropertyRange(0, nameof(Maximum))] public int Property { get => degrees; set => degrees = value; }
            [ShowInInspector, PropertyRange(0, 5)] public int Computed => degrees;
        }

        [Test]
        public void LimitsAndWrapOperatePerTargetWithoutReplacingUneditedVectorComponents()
        {
            var a = ScriptableObject.CreateInstance<Host>();
            var b = ScriptableObject.CreateInstance<Host>();
            b.coordinates = new Vector3(1, -1, 4);
            b.Maximum = 3;
            using var serialized = new SerializedObject(new Object[] { a, b });
            try
            {
                var vector = new AlchemyPropertyField(serialized.FindProperty(nameof(Host.coordinates)), typeof(Vector3)).Q<NumericControlElement>();
                vector.Commit(new Vector3(90, 2, 3), a.coordinates);
                Assert.That(a.coordinates, Is.EqualTo(new Vector3(5, 2, 3)));
                Assert.That(b.coordinates, Is.EqualTo(new Vector3(3, -1, 4)));
                var angle = new AlchemyPropertyField(serialized.FindProperty(nameof(Host.degrees)), typeof(int)).Q<NumericControlElement>();
                angle.Commit(-200);
                Assert.That(a.degrees, Is.EqualTo(160));
                angle.Commit(720);
                Assert.That(b.degrees, Is.Zero);
            }
            finally
            {
                Undo.ClearUndo(a); Undo.ClearUndo(b);
                Object.DestroyImmediate(a); Object.DestroyImmediate(b);
            }
        }

        [Test]
        public void SliderUsesDynamicVectorBoundsAndPropertySetter()
        {
            var a = ScriptableObject.CreateInstance<Host>();
            using var serialized = new SerializedObject(a);
            try
            {
                var control = new AlchemyPropertyField(serialized.FindProperty(nameof(Host.interval)), typeof(Vector2)).Q<NumericControlElement>();
                Assert.That(control.Query<FloatField>().ToList().Count, Is.EqualTo(2));
                a.Bounds = new Vector2(-2, 4);
                control.Refresh();
                var slider = control.Q<MinMaxSlider>();
                Assert.That(slider.lowLimit, Is.EqualTo(-2));
                Assert.That(slider.highLimit, Is.EqualTo(4));
                control.Commit(new Vector2(-50, 20));
                Assert.That(a.interval, Is.EqualTo(a.Bounds));
                var property = new ReflectionField(a, typeof(Host).GetProperty(nameof(Host.Property))).Q<NumericControlElement>();
                property.Commit(25);
                Assert.That(a.degrees, Is.EqualTo(5));
                var computed = new ReflectionField(a, typeof(Host).GetProperty(nameof(Host.Computed))).Q<NumericControlElement>();
                computed.Commit(1);
                Assert.That(a.degrees, Is.EqualTo(5));
            }
            finally { Undo.ClearUndo(a); Object.DestroyImmediate(a); }
        }

        sealed class NumberTestWindow : EditorWindow { }

        [Test]
        public void UnitFamiliesAreCompleteAndSupportAffineAndTypedConversions()
        {
            Assert.That(UnitDefinition.All.Select(x => x.Unit), Is.EquivalentTo(Enum.GetValues(typeof(Units)).Cast<Units>().Where(u => u != Units.Unset)));
            var fahrenheit = UnitDefinition.Find(Units.Fahrenheit, null);
            var celsius = UnitDefinition.Find(Units.Celsius, null);
            Assert.That(fahrenheit.ConvertTo(32, celsius), Is.EqualTo(0).Within(.00001));
            var a = ScriptableObject.CreateInstance<Host>();
            using var serialized = new SerializedObject(a);
            try
            {
                var control = new AlchemyPropertyField(serialized.FindProperty(nameof(Host.weight)), typeof(float)).Q<NumericControlElement>();
                var window = ScriptableObject.CreateInstance<NumberTestWindow>();
                try
                {
                    window.Show();
                    window.rootVisualElement.Add(control);
                    var text = control.Q<TextField>();
                    text.value = "6 lb";
                    Assert.That(a.weight, Is.EqualTo(2.72155422f).Within(.00001));
                    text.value = "88 km";
                    Assert.That(a.weight, Is.EqualTo(2.72155422f).Within(.00001));
                }
                finally { window.Close(); }
            }
            finally { Undo.ClearUndo(a); Object.DestroyImmediate(a); }
        }

        [Test]
        public void SevenNumberPagesContainTheReferenceExampleAndAnExportableComponent()
        {
            var pages = AttributeExampleCatalog.GetPages().Where(p => p.Category == "Numbers").ToArray();
            Assert.That(pages.Length, Is.EqualTo(7));
            foreach (var page in pages)
            {
                Assert.That(page.Examples, Has.Length.EqualTo(1), page.Name);
                Assert.That(ExampleSource.For(page.Examples[0]).Component, Does.Contain("MonoBehaviour"), page.Name);
            }
        }
    }
}
