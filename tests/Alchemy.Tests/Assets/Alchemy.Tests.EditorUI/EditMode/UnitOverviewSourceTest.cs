using System.Linq;
using System.Text.RegularExpressions;
using Alchemy.Editor.Elements;
using Alchemy.Editor.Examples;
using Alchemy.Inspector;
using NUnit.Framework;

namespace Alchemy.Tests.EditorUI.EditMode
{
    public class UnitOverviewSourceTest
    {
        [Test]
        public void SelectedRowIsDisplayedAndOtherRowsAreStoredInTableOrder()
        {
            var units = new[] { Units.Bit, Units.Byte, Units.Kibibyte };
            var source = UnitOverviewSource.Create(Units.Byte, units);
            var pairs = Regex.Matches(source.Body, @"\[Unit\(@base: Units\.(\w+), display: Units\.(\w+)\)\]")
                .Cast<Match>().Select(match => match.Groups[1].Value + "/" + match.Groups[2].Value);
            Assert.That(pairs, Is.EqualTo(new[] { "Meter/Centimeter", "Bit/Byte", "Kibibyte/Byte" }));
            Assert.That(source.Body, Does.Contain("public float FromByteToBit;"));
            Assert.That(UnitOverviewSource.Create(Units.Bit, units).Body, Does.Contain("public float FromBitToByte;"));
        }

        [Test]
        public void ExportUsesTheChosenComponentNameAndRuntimeApi()
        {
            var source = UnitOverviewSource.Create(Units.Meter, new[] { Units.Meter, Units.Feet });
            Assert.That(source.Component, Does.Contain("public class UnitOverviewExample : MonoBehaviour"));
            Assert.That(source.WithClassName("LengthExample"), Does.Contain("class @LengthExample : MonoBehaviour"));
            Assert.That(source.Component, Does.Contain("using Alchemy.Inspector;"));
            Assert.That(source.Component, Does.Contain("#if UNITY_EDITOR\n    [UnityEditor.InitializeOnLoadMethod]"));
            Assert.That(source.Component, Does.Contain("Alchemy.Editor.UnitRegistry.Register"));
            Assert.That(source.Component.IndexOf("#endif", System.StringComparison.Ordinal),
                Is.GreaterThan(source.Component.IndexOf("UnitRegistry.Register", System.StringComparison.Ordinal)));
        }

        [Test]
        public void RegisteredUnitNamesAreEscapedAndDoNotBecomeIdentifiers()
        {
            var meter = UnitDefinition.Find(Units.Meter, null);
            var custom = meter.CreateRelative("Tile \"A\"\\B", "ta", 2);
            var units = new[] { meter, custom };
            var selected = UnitOverviewSource.Create(custom, units).Body;
            Assert.That(selected, Does.Contain("[Unit(@base: Units.Meter, display: \"Tile \\\"A\\\"\\\\B\")]"));
            Assert.That(selected, Does.Contain("FromSelectedUnitToMeter;"));
            Assert.That(UnitOverviewSource.Create(meter, units).Body, Does.Contain("FromMeterToCustomUnit1;"));
        }
    }
}
