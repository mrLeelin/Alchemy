using System.Collections;
using System.Linq;
using Alchemy.Editor.Examples;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Alchemy.Tests.EditorUI.EditMode
{
    public class UnitOverviewWindowTest
    {
        static readonly string[] Categories =
        {
            "Distance", "Volume", "Area", "Energy", "Force", "Speed", "DataStorage", "Weight",
            "Temperature", "Pressure", "Power", "Time", "Angle", "Acceleration", "Torque",
            "AngularVelocity", "Frequency", "Percent"
        };

        const string PreferencesKey = "Alchemy.UnitOverview.State";
        string previousPreferences;
        UnitOverviewWindow window;
        VisualElement Root => window.rootVisualElement;

        [UnitySetUp]
        public IEnumerator OpenWindow()
        {
            previousPreferences = EditorPrefs.HasKey(PreferencesKey) ? EditorPrefs.GetString(PreferencesKey) : null;
            window = ScriptableObject.CreateInstance<UnitOverviewWindow>();
            window.position = new Rect(0, 0, 762, 562);
            window.Show();
            foreach (var wait in EditModeEditorTestUtility.WaitUntil(() => Root.Q<ToolbarSearchField>() != null))
                yield return wait;
        }

        [TearDown]
        public void CloseWindow()
        {
            if (window != null) window.Close();
            if (previousPreferences == null) EditorPrefs.DeleteKey(PreferencesKey);
            else EditorPrefs.SetString(PreferencesKey, previousPreferences);
        }

        [Test]
        public void CategorySearchPreservesReferenceOrderAndRestoresTheFullMenu()
        {
            var openMethods = TypeCache.GetMethodsWithAttribute<MenuItem>()
                .Where(method => method.DeclaringType == typeof(UnitOverviewWindow));
            Assert.That(openMethods.Any(method => method.GetCustomAttributes(typeof(MenuItem), false)
                .Cast<MenuItem>().Any(item => item.menuItem == "Tools/Alchemy/Unit Overview Window" && !item.validate)), Is.True);
            var search = Root.Q<ToolbarSearchField>();
            search.value = string.Empty;
            Assert.That(VisibleCategories(), Is.EqualTo(Categories));
            search.value = "DaTaStOrAgE";
            Assert.That(VisibleCategories(), Is.EqualTo(new[] { "DataStorage" }));
            search.value = "byte";
            Assert.That(VisibleCategories(), Is.Empty, "The menu searches category names.");
            search.value = "no matching dimension";
            Assert.That(VisibleCategories(), Is.Empty);
            search.value = string.Empty;
            Assert.That(VisibleCategories(), Is.EqualTo(Categories));
        }

        [Test]
        public void OpeningEachCategoryShowsEveryBuiltInRowAndAllSymbolAliases()
        {
            int rowsChecked = 0;
            foreach (var category in UnitOverviewCategory.All)
            {
                SelectCategory(category.Name);
                var rows = Root.Q<ScrollView>("unit-rows").Query<VisualElement>(className: "unit-row").ToList();
                Assert.That(rows.Select(row => row.name),
                    Is.EqualTo(category.Units.Select(unit => "unit-row-" + unit.Unit)), category.Name);
                for (int i = 0; i < rows.Count; i++)
                {
                    var definition = category.Units[i];
                    Assert.That(rows[i].Q<Button>("unit-name-" + definition.Unit).text, Is.EqualTo(definition.DisplayName));
                    Assert.That(rows[i].Query<Button>(className: "unit-symbol").ToList().Select(button => button.text),
                        Is.EqualTo(definition.SymbolAliases), definition.DisplayName);
                }
                rowsChecked += rows.Count;
            }
            Assert.That(rowsChecked, Is.EqualTo(228));
        }

        [Test]
        public void EditingDataStorageRecalculatesDecimalAndBinaryRows()
        {
            SelectCategory("DataStorage");
            Click(FindButton("Reset"));
            SetValue("Byte", 8);
            Assert.That(GetValue("Bit"), Is.EqualTo(64).Within(.000001));
            Assert.That(GetValue("Byte"), Is.EqualTo(8).Within(.000001));
            SetValue("Kibibyte", 1);
            Assert.That(GetValue("Byte"), Is.EqualTo(1024).Within(.000001));
            Assert.That(GetValue("Kilobyte"), Is.EqualTo(1.024).Within(.000001));
        }

        [Test]
        public void SelectingAnotherCategoryPreservesItsQuantityAndResetAppliesToCurrentCategory()
        {
            SelectCategory("DataStorage");
            SetValue("Byte", 3);
            SelectCategory("Temperature");
            SetValue("Fahrenheit", 32);
            Assert.That(GetValue("Celsius"), Is.EqualTo(0).Within(.00001));
            Assert.That(GetValue("Kelvin"), Is.EqualTo(273.15).Within(.00001));
            SelectCategory("DataStorage");
            Assert.That(GetValue("Bit"), Is.EqualTo(24).Within(.00001));
            Click(FindButton("Reset"));
            Assert.That(GetValue("Bit"), Is.EqualTo(1).Within(.00001));
            SelectCategory("Temperature");
            Assert.That(GetValue("Fahrenheit"), Is.EqualTo(32).Within(.00001));
        }

        [Test]
        public void PickingAUnitChangesTheCopiedCodeWithoutChangingTheQuantity()
        {
            SelectCategory("DataStorage");
            Click(FindButton("Reset"));
            var clipboard = EditorGUIUtility.systemCopyBuffer;
            try
            {
                Click(Root.Q<Button>("unit-name-Byte"));
                Assert.That(EditorGUIUtility.systemCopyBuffer, Is.EqualTo("Byte"));
                Assert.That(GetValue("Bit"), Is.EqualTo(1).Within(.00001));
                var mode = Root.Query<Button>().ToList().Single(b => b.text == "View Component Code" || b.text == "View Shortened Code");
                if (mode.text == "View Shortened Code") Click(mode);
                Click(FindButton("Copy View"));
                string snippet = EditorGUIUtility.systemCopyBuffer;
                Assert.That(snippet, Does.Contain("Units.Byte"));
                Assert.That(snippet, Does.Contain("[Unit(@base: Units.Bit, display: Units.Byte)]"));
                Assert.That(snippet, Does.Not.Contain(": MonoBehaviour"));
                Click(FindButton("View Component Code"));
                Click(FindButton("Copy View"));
                string component = EditorGUIUtility.systemCopyBuffer;
                Assert.That(component, Does.Contain("MonoBehaviour"));
                Assert.That(component, Does.Contain("Units.Byte"));
                Assert.That(FindButton("Save Component Script").enabledInHierarchy, Is.True);
                Click(Root.Q("unit-row-Kilobit").Q<Button>(className: "unit-symbol"));
                Assert.That(EditorGUIUtility.systemCopyBuffer, Is.EqualTo("kbit"));
                Click(FindButton("Reset"));
                Click(FindButton("Copy View"));
                Assert.That(EditorGUIUtility.systemCopyBuffer, Does.Contain("FromKilobitToBit;"));
            }
            finally
            {
                EditorGUIUtility.systemCopyBuffer = clipboard;
            }
        }

        [Test]
        public void TypedUnitsExpressionsAndInvalidInputUpdateTheVisibleTable()
        {
            SelectCategory("DataStorage");
            var bytes = Root.Q<TextField>("unit-value-Byte");
            bytes.value = "2 kB";
            Assert.That(GetValue("Bit"), Is.EqualTo(16000));
            bytes.value = "2*3";
            Assert.That(GetValue("Bit"), Is.EqualTo(48));
            bytes.value = "3kB";
            Assert.That(GetValue("Byte"), Is.EqualTo(3000));
            bytes.value = "4 seconds";
            Assert.That(GetValue("Byte"), Is.EqualTo(3000));
        }

        double GetValue(string unit) => double.Parse(Root.Q<TextField>("unit-value-" + unit).value, System.Globalization.CultureInfo.InvariantCulture);

        void SetValue(string unit, double value) => Root.Q<TextField>("unit-value-" + unit).value = value.ToString(System.Globalization.CultureInfo.InvariantCulture);

        Button FindButton(string text) => Root.Query<Button>().ToList().Single(b => b.text == text);

        void SelectCategory(string name)
        {
            Root.Q<ToolbarSearchField>().value = string.Empty;
            Click(Root.Q<ScrollView>("unit-navigation").Query<Button>().ToList().Single(b => b.text == name));
        }

        string[] VisibleCategories() => Root.Q<ScrollView>("unit-navigation").Query<Button>().ToList()
            .Where(b => Categories.Contains(b.text) && b.style.display.value != DisplayStyle.None)
            .Select(b => b.text).ToArray();

        static void Click(Button button)
        {
            using var submit = NavigationSubmitEvent.GetPooled();
            submit.target = button;
            button.SendEvent(submit);
        }
    }
}
