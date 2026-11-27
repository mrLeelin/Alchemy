using System.Collections.Generic;
using System.Linq;
using System.Text;
using Alchemy.Editor.Elements;
using Alchemy.Inspector;

namespace Alchemy.Editor.Examples
{
    internal static class UnitOverviewSource
    {
        internal static ExampleSource Create(Units selectedDisplayUnit, IEnumerable<Units> categoryUnits)
            => Create(UnitDefinition.Find(selectedDisplayUnit, null), categoryUnits.Select(unit => UnitDefinition.Find(unit, null)));

        internal static ExampleSource Create(UnitDefinition selectedDisplayUnit, IEnumerable<UnitDefinition> categoryUnits)
        {
            string display = Argument(selectedDisplayUnit);
            string from = selectedDisplayUnit.Unit == Units.Unset ? "SelectedUnit" : selectedDisplayUnit.Unit.ToString();
            var body = new StringBuilder()
                .Append("// The base unit determines how the field stores its value.\n")
                .Append("// The display unit determines what you see and enter in the Inspector.\n")
                .Append("// For example, this distance is stored in meters and edited in centimeters.\n")
                .Append("[Unit(@base: Units.Meter, display: Units.Centimeter)]\n")
                .Append("public float DistanceInMeters;\n\n")
                .Append("// This field displays its value in cm.\n")
                .Append("// Enter 100 in the Inspector and the serialized field holds 1 meter.\n\n")
                .Append("// The display unit stays the same while the storage unit changes.");

            int customIndex = 0;
            UnitDefinition firstAlternative = null;
            foreach (var baseUnit in categoryUnits)
            {
                if (baseUnit == selectedDisplayUnit) continue;
                firstAlternative ??= baseUnit;
                string to = baseUnit.Unit == Units.Unset ? "CustomUnit" + (++customIndex) : baseUnit.Unit.ToString();
                body.Append("\n\n[Unit(@base: ").Append(Argument(baseUnit))
                    .Append(", display: ").Append(display).Append(")]\n")
                    .Append("public float From").Append(from).Append("To").Append(to).Append(';');
            }

            if (firstAlternative != null)
            {
                string pair = "[Unit(@base: " + Argument(firstAlternative) + ", display: " + display;
                body.Append("\n\n// Keep the display unit fixed when editing, or show a read-only formatted value.\n")
                    .Append(pair).Append(", ForceDisplayUnit = true)]\npublic float FixedDisplay;\n\n")
                    .Append(pair).Append(", DisplayAsString = true)]\npublic float FormattedValue;\n\n")
                    .Append("[Unit(@base: ").Append(StringLiteral(firstAlternative.DisplayName))
                    .Append(", display: ").Append(StringLiteral(selectedDisplayUnit.DisplayName))
                    .Append(")]\npublic float UnitsByName;");
            }
            body.Append("\n\n")
                .Append("// Add a project unit to the Distance category when the Editor loads.\n")
                .Append("// One demo tile measures two meters.\n")
                .Append("#if UNITY_EDITOR\n")
                .Append("[UnityEditor.InitializeOnLoadMethod]\n")
                .Append("private static void RegisterTileUnit()\n")
                .Append("{\n")
                .Append("    Alchemy.Editor.UnitRegistry.Register(\"Demo Tile\", \"demoTile\", Units.Meter, 2);\n")
                .Append("}\n")
                .Append("#endif\n\n")
                .Append("[Unit(@base: Units.Meter, display: \"Demo Tile\")]\n")
                .Append("public float DistanceDisplayedInTiles;\n\n");
            return new ExampleSource("UnitOverviewExample", body.ToString(), "using Alchemy.Inspector;\nusing UnityEngine;");
        }

        static string Argument(UnitDefinition unit) =>
            unit.Unit != Units.Unset ? "Units." + unit.Unit : StringLiteral(unit.DisplayName);

        static string StringLiteral(string text)
        {
            var literal = new StringBuilder("\"");
            foreach (char c in text)
            {
                if (c == '"' || c == '\\') literal.Append('\\').Append(c);
                else if (char.IsControl(c) || char.IsSurrogate(c) || c == '\u2028' || c == '\u2029')
                    literal.Append("\\u").Append(((int)c).ToString("x4"));
                else literal.Append(c);
            }
            return literal.Append('"').ToString();
        }
    }
}
