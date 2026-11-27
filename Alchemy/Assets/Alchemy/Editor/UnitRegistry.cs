using System;
using System.Collections.Generic;
using System.Linq;
using Alchemy.Editor.Elements;
using Alchemy.Inspector;

namespace Alchemy.Editor
{
    /// <summary>Registers named display or storage units for the current Unity editor domain.</summary>
    public static class UnitRegistry
    {
        static readonly List<UnitDefinition> custom = new List<UnitDefinition>();
        internal static IEnumerable<UnitDefinition> CustomUnits => custom;
        internal static IEnumerable<UnitDefinition> Options(string dimension) =>
            UnitDefinition.All.Concat(custom).Where(unit => unit.Dimension == dimension);

        /// <summary>One custom unit equals the specified number of reference units, with the same zero point.</summary>
        public static void Register(string name, string symbol, Units relativeTo, double unitsOfReferencePerUnit)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("A unit name is required.", nameof(name));
            if (string.IsNullOrWhiteSpace(symbol)) throw new ArgumentException("A unit symbol is required.", nameof(symbol));
            name = name.Trim();
            symbol = symbol.Trim();
            var basis = UnitDefinition.Find(relativeTo, null) ?? throw new ArgumentOutOfRangeException(nameof(relativeTo));
            var unit = basis.CreateRelative(name, symbol, unitsOfReferencePerUnit);
            var existing = UnitDefinition.Find(Units.Unset, name);
            if (existing != null && existing.Unit == Units.Unset && existing.DisplayName == name &&
                existing.Symbol == symbol && existing.HasSameConversion(unit)) return;
            if (existing != null || UnitDefinition.Find(Units.Unset, symbol) != null)
                throw new ArgumentException($"The unit name '{name}' or symbol '{symbol}' is already registered.");
            custom.Add(unit);
        }

        /// <summary>Removes a custom unit registered under this name.</summary>
        public static bool Unregister(string name) => custom.RemoveAll(unit =>
            string.Equals(name, unit.DisplayName, StringComparison.OrdinalIgnoreCase)) != 0;

        internal static UnitDefinition Find(string name, string dimension) => custom.FirstOrDefault(unit =>
            (dimension == null || dimension == unit.Dimension) &&
            (unit.Symbol == name || string.Equals(unit.DisplayName, name, StringComparison.OrdinalIgnoreCase)));
    }
}
