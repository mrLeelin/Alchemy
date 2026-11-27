using System;
using System.Linq;
using Alchemy.Editor.Elements;
using Alchemy.Editor.Examples;
using Alchemy.Inspector;
using NUnit.Framework;

namespace Alchemy.Tests.EditorUI.EditMode
{
    public class UnitOverviewDataTest
    {
        [Test]
        public void CatalogListsTheReferenceCategoriesAndEveryBuiltInRowInMenuOrder()
        {
            var categories = UnitOverviewCategory.All;
            Assert.That(categories.Select(c => c.Name), Is.EqualTo(new[]
            {
                "Distance", "Volume", "Area", "Energy", "Force", "Speed", "DataStorage", "Weight",
                "Temperature", "Pressure", "Power", "Time", "Angle", "Acceleration", "Torque",
                "AngularVelocity", "Frequency", "Percent"
            }));
            var builtInRows = categories.SelectMany(c => c.Units).Select(u => u.Unit);
            Assert.That(builtInRows, Is.EqualTo(Enum.GetValues(typeof(Units)).Cast<Units>().Where(u => u != Units.Unset)));
            Assert.That(categories.Select(c => c.Units.Count), Is.EqualTo(new[]
            {
                14, 32, 12, 5, 15, 24, 17, 18, 3, 14, 12, 8, 7, 13, 14, 12, 4, 4
            }));
        }

        [Test]
        public void OverviewAliasesPreserveTheInspectorsPreferredSymbolAndResolveInContext()
        {
            var kibibyte = UnitDefinition.Find(Units.Kibibyte, null);
            Assert.That(kibibyte.Symbol, Is.EqualTo("KiB"));
            Assert.That(kibibyte.OverviewSymbol, Is.EqualTo("kiB"));
            Assert.That(UnitDefinition.Find(Units.Unset, "kiB", "Data"), Is.SameAs(kibibyte));
            Assert.That(UnitDefinition.Find(Units.Unset, "KiB", "Data"), Is.SameAs(kibibyte));
            var inches = UnitDefinition.Find(Units.Inch, null);
            Assert.That(inches.SymbolAliases, Is.EqualTo(new[] { "\"", "in" }));
            Assert.That(UnitDefinition.Find(Units.Unset, "\"", "Length"), Is.SameAs(inches));
            Assert.That(UnitDefinition.Find(Units.Unset, "\"", "Angle").Unit, Is.EqualTo(Units.SecondsOfAngle));
            Assert.That(UnitDefinition.Find(Units.Unset, "Speed of light (Vacuum)", "Speed").Unit, Is.EqualTo(Units.SpeedOfLight));
        }

        [Test]
        public void TheSameQuantityConvertsAcrossDecimalBinaryAndAffineScales()
        {
            double Convert(double value, Units from, Units to) =>
                UnitDefinition.Find(from, null).ConvertTo(value, UnitDefinition.Find(to, null));
            Assert.That(Convert(1, Units.Bit, Units.Byte), Is.EqualTo(.125));
            Assert.That(Convert(1, Units.Kibibyte, Units.Kilobyte), Is.EqualTo(1.024).Within(1e-12));
            Assert.That(Convert(32, Units.Fahrenheit, Units.Celsius), Is.EqualTo(0).Within(1e-10));
            Assert.That(Convert(-40, Units.Celsius, Units.Fahrenheit), Is.EqualTo(-40).Within(1e-10));
            Assert.That(Convert(0, Units.Celsius, Units.Kelvin), Is.EqualTo(273.15).Within(1e-10));
            Assert.That(Convert(1, Units.JouleCentimeter, Units.Newton), Is.EqualTo(100));
            Assert.Throws<ArgumentException>(() => Convert(1, Units.Second, Units.Meter));
        }
    }
}
