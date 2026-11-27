using System;
using System.Linq;
using Alchemy.Editor;
using Alchemy.Editor.Elements;
using Alchemy.Inspector;
using NUnit.Framework;

namespace Alchemy.Tests.EditorUI.EditMode
{
    public class UnitRegistryTest
    {
        const string Name = "Alchemy registry test tile";
        const string Symbol = "alchemy-test-tile";

        [TearDown]
        public void TearDown() => UnitRegistry.Unregister(Name);

        [Test]
        public void RegistrationResolvesInTheInspectorAndCanBeRepeatedAfterImport()
        {
            var meter = UnitDefinition.Find(Units.Meter, null);
            UnitRegistry.Register(Name, Symbol, Units.Meter, 2);
            UnitRegistry.Register(Name, Symbol, Units.Meter, 2);
            var tile = UnitDefinition.Find(Units.Unset, Name);
            Assert.That(tile, Is.SameAs(UnitDefinition.Find(Units.Unset, Symbol, meter.Dimension)));
            Assert.That(tile.ConvertTo(3, meter), Is.EqualTo(6));
            Assert.That(meter.ConvertTo(1, tile), Is.EqualTo(.5));
            Assert.That(UnitRegistry.Options(meter.Dimension).Count(u => u == tile), Is.EqualTo(1));
            Assert.That(UnitDefinition.Find(Units.Unset, Name, "Temperature"), Is.Null);
            Assert.Throws<ArgumentException>(() => UnitRegistry.Register(Name, Symbol, Units.Meter, 5));
            Assert.That(UnitRegistry.Unregister(Name), Is.True);
            Assert.That(UnitDefinition.Find(Units.Unset, Name), Is.Null);
        }

        [Test]
        public void InvalidFactorsAndBuiltInAliasesCannotOverwriteExistingUnits()
        {
            Assert.Throws<ArgumentException>(() => UnitRegistry.Register(Name, "mph", Units.Meter, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => UnitRegistry.Register(Name, Symbol, Units.Unset, 1));
            foreach (double value in new[] { 0d, -1d, double.NaN, double.PositiveInfinity })
                Assert.Throws<ArgumentOutOfRangeException>(() => UnitRegistry.Register(Name, Symbol, Units.Meter, value));
            Assert.That(UnitDefinition.Find(Units.Unset, Name), Is.Null);
        }

        [TestCase(Units.Byte, "2 kB", 2000d)]
        [TestCase(Units.Bit, "3kB", 24000d)]
        [TestCase(Units.Byte, "2*3", 6d)]
        [TestCase(Units.Meter, "(2+3)*4 cm", .2d)]
        [TestCase(Units.Celsius, "32 °F", 0d)]
        [TestCase(Units.PercentMultiplier, "50%", .5d)]
        public void QuantityInputsUseTheRowDimension(Units unit, string text, double expected)
        {
            var row = UnitDefinition.Find(unit, null);
            Assert.That(row.TryParseQuantity(text, out double value), Is.True);
            Assert.That(value, Is.EqualTo(expected).Within(1e-9));
            Assert.That(row.TryParseQuantity("2 unknown-unit", out _), Is.False);
            Assert.That(row.TryParseQuantity("3+", out _), Is.False);
            Assert.That(row.TryParseQuantity("NaN", out _), Is.False);
        }
    }
}
