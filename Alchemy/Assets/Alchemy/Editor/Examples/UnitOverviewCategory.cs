using System.Collections.Generic;
using System.Linq;
using Alchemy.Editor.Elements;

namespace Alchemy.Editor.Examples
{
    internal sealed class UnitOverviewCategory
    {
        // Unit enum order is also the menu and row order in the overview.
        internal static readonly IReadOnlyList<UnitOverviewCategory> All = UnitDefinition.All
            .OrderBy(unit => unit.Unit)
            .GroupBy(unit => unit.Dimension)
            .Select(group => new UnitOverviewCategory(group.Key, group.ToArray()))
            .ToArray();

        UnitOverviewCategory(string dimension, UnitDefinition[] units)
        {
            Name = dimension switch
            {
                "Length" => "Distance",
                "Data" => "DataStorage",
                "Mass" => "Weight",
                "AngularSpeed" => "AngularVelocity",
                "Proportion" => "Percent",
                _ => dimension
            };
            Units = units;
        }

        internal string Name { get; }
        internal IReadOnlyList<UnitDefinition> Units { get; }
        internal int DefaultRowIndex => 0;
    }
}
