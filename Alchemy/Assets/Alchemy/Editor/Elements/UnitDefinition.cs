using System;
using System.Globalization;
using System.Collections.Generic;
using System.Linq;
using Alchemy.Inspector;

namespace Alchemy.Editor.Elements
{
    internal sealed class UnitDefinition
    {
        internal readonly Units Unit;
        internal readonly string Dimension, Symbol, DisplayName;
        readonly string[] symbols;
        internal string OverviewSymbol => symbols[0];
        internal IReadOnlyList<string> SymbolAliases => symbols;
        // canonical quantity = value * scale + offset (temperature scales need an origin).
        readonly double scale, offset;
        UnitDefinition(Units unit, string dimension, string displayName, string symbol, double scale, params string[] symbols)
            : this(unit, dimension, displayName, symbol, scale, 0, symbols) { }

        UnitDefinition(Units unit, string dimension, string displayName, string symbol, double scale, double offset, params string[] symbols)
        {
            Unit = unit;
            Dimension = dimension;
            DisplayName = displayName;
            Symbol = symbol;
            this.scale = scale;
            this.offset = offset;
            this.symbols = symbols.Length == 0 ? new[] { symbol } : symbols;
        }

        internal UnitDefinition CreateRelative(string name, string symbol, double factor)
        {
            var newScale = scale * factor;
            if (newScale <= 0 || double.IsNaN(newScale) || double.IsInfinity(newScale))
                throw new ArgumentOutOfRangeException(nameof(factor), "The unit conversion factor must be positive and finite.");
            return new UnitDefinition(Units.Unset, Dimension, name, symbol, newScale, offset);
        }

        internal bool HasSameConversion(UnitDefinition other) =>
            Dimension == other.Dimension && scale == other.scale && offset == other.offset;

        // A trailing unit applies to the whole expression. Without a suffix the input is in this unit.
        internal bool TryParseQuantity(string text, out double value)
        {
            value = 0;
            if (string.IsNullOrWhiteSpace(text)) return false;
            text = text.Trim();
            if (TryReadNumber(text, out value)) return true;
            for (int i = 1; i < text.Length; i++)
            {
                if (char.IsWhiteSpace(text[i]) || !(char.IsDigit(text[i - 1]) || text[i - 1] == ')' || char.IsWhiteSpace(text[i - 1]))) continue;
                var suffix = Find(Units.Unset, text.Substring(i), Dimension);
                if (suffix == null || !TryReadNumber(text.Substring(0, i).TrimEnd(), out double entered)) continue;
                value = suffix.ConvertTo(entered, this);
                return !double.IsInfinity(value) && !double.IsNaN(value);
            }
            return false;
        }

        static bool TryReadNumber(string text, out double value)
        {
            bool parsed = double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
            if (!parsed)
            {
                // Reject unrecognized unit text before handing arithmetic to Unity's expression evaluator.
                if (text.Length == 0 || !(char.IsDigit(text[text.Length - 1]) || text[text.Length - 1] == ')')) return false;
                if (!text.All(c => char.IsDigit(c) || char.IsWhiteSpace(c) || ".eE+-*/^()%".IndexOf(c) >= 0)) return false;
                parsed = UnityEngine.ExpressionEvaluator.Evaluate(text, out value);
            }
            return parsed && !double.IsNaN(value) && !double.IsInfinity(value);
        }

        internal double ConvertTo(double value, UnitDefinition to)
        {
            if (Dimension != to.Dimension) throw new ArgumentException("Units have different dimensions.");
            return ReferenceEquals(this, to) ? value : (value * scale + offset - to.offset) / to.scale;
        }

        internal static UnitDefinition Find(Units unit, string name, string dimension = null)
        {
            if (string.IsNullOrWhiteSpace(name)) return All.FirstOrDefault(x => x.Unit == unit);
            name = name.Trim();
            if (name == "mph") name = "MilesPerHour";
            if (name == "lbs") name = "Pounds";
            var candidates = All.Where(x => dimension == null || x.Dimension == dimension);
            return candidates.FirstOrDefault(x => x.Symbol == name) ??
                   candidates.FirstOrDefault(x => string.Equals(x.Unit.ToString(), name, StringComparison.OrdinalIgnoreCase)) ??
                   candidates.FirstOrDefault(x => x.symbols.Contains(name) ||
                       string.Equals(x.DisplayName, name, StringComparison.OrdinalIgnoreCase)) ??
                   UnitRegistry.Find(name, dimension);
        }

        internal static readonly UnitDefinition[] All =
        {
            new UnitDefinition(Units.Nanometer, "Length", "Nanometer", "nm", 1e-09d),
            new UnitDefinition(Units.Micrometer, "Length", "Micrometer", "µm", 1e-06d, "µm", "um"),
            new UnitDefinition(Units.Millimeter, "Length", "Millimeter", "mm", 0.001d),
            new UnitDefinition(Units.Centimeter, "Length", "Centimeter", "cm", 0.01d),
            new UnitDefinition(Units.Meter, "Length", "Meter", "m", 1d),
            new UnitDefinition(Units.Kilometer, "Length", "Kilometer", "km", 1000d),
            new UnitDefinition(Units.Inch, "Length", "Inch", "in", 0.0254d, "\"", "in"),
            new UnitDefinition(Units.Feet, "Length", "Feet", "ft", 0.3048d, "'", "ft"),
            new UnitDefinition(Units.Mile, "Length", "Mile", "mi", 1609.344d),
            new UnitDefinition(Units.Yard, "Length", "Yard", "yd", 0.9144d),
            new UnitDefinition(Units.NauticalMile, "Length", "Nautical Mile", "nmi", 1852d),
            new UnitDefinition(Units.LightYear, "Length", "Light Year", "ly", 9460730472580800d),
            new UnitDefinition(Units.Parsec, "Length", "Parsec", "pc", 3.085677581491367e+16d),
            new UnitDefinition(Units.AstronomicalUnit, "Length", "Astronomical Unit", "au", 149597870700d, "AU"),
            new UnitDefinition(Units.SquareMicrometer, "Area", "Square Micrometer", "µm²", 1e-12d, "µm²", "um²"),
            new UnitDefinition(Units.SquareMillimeter, "Area", "Square Millimeter", "mm²", 1e-06d),
            new UnitDefinition(Units.SquareCentimeter, "Area", "Square Centimeter", "cm²", 0.0001d),
            new UnitDefinition(Units.SquareMeter, "Area", "Square Meter", "m²", 1d),
            new UnitDefinition(Units.SquareKilometer, "Area", "Square Kilometer", "km²", 1000000d),
            new UnitDefinition(Units.SquareInch, "Area", "Square Inch", "in²", 0.00064516d),
            new UnitDefinition(Units.SquareFeet, "Area", "Square Feet", "ft²", 0.09290304000000001d),
            new UnitDefinition(Units.SquareMile, "Area", "Square Mile", "mi²", 2589988.110336d),
            new UnitDefinition(Units.SquareYard, "Area", "Square Yard", "yd²", 0.83612736d),
            new UnitDefinition(Units.Hectare, "Area", "Hectare", "ha", 10000d),
            new UnitDefinition(Units.Acre, "Area", "Acre", "ac", 4046.8564224d),
            new UnitDefinition(Units.Are, "Area", "Are", "a", 100d),
            new UnitDefinition(Units.CubicMillimeter, "Volume", "Cubic Millimeter", "mm³", 1e-09d),
            new UnitDefinition(Units.CubicCentimeter, "Volume", "Cubic Centimeter", "cm³", 1e-06d),
            new UnitDefinition(Units.CubicMeter, "Volume", "Cubic Meter", "m³", 1d),
            new UnitDefinition(Units.CubicKilometer, "Volume", "Cubic Kilometer", "km³", 1000000000d),
            new UnitDefinition(Units.CubicInch, "Volume", "Cubic Inch", "in³", 1.6387064e-05d),
            new UnitDefinition(Units.CubicFeet, "Volume", "Cubic Feet", "ft³", 0.028316846592d),
            new UnitDefinition(Units.CubicYard, "Volume", "Cubic Yard", "yd³", 0.764554857984d),
            new UnitDefinition(Units.Liter, "Volume", "Liter", "L", 0.001d),
            new UnitDefinition(Units.Milliliter, "Volume", "Milliliter", "mL", 1e-06d, "ml"),
            new UnitDefinition(Units.Centiliter, "Volume", "Centiliter", "cL", 1e-05d, "cl"),
            new UnitDefinition(Units.Deciliter, "Volume", "Deciliter", "dL", 0.0001d, "dl"),
            new UnitDefinition(Units.Hectoliter, "Volume", "Hectoliter", "hL", 0.1d, "hl"),
            new UnitDefinition(Units.AcreFeet, "Volume", "Acre Feet", "ac⋅ft", 1233.48183754752d, "acre ft"),
            new UnitDefinition(Units.BarrelOil, "Volume", "Barrel Oil", "bbl", 0.158987294928d, "bbl (oil)"),
            new UnitDefinition(Units.GallonUS, "Volume", "Gallon (US)", "gal US", 0.003785411784d, "gal (US)"),
            new UnitDefinition(Units.QuartUS, "Volume", "Quart (US)", "qt US", 0.000946352946d, "qt (US)"),
            new UnitDefinition(Units.PintUS, "Volume", "Pint (US)", "pt US", 0.000473176473d, "pt (US)"),
            new UnitDefinition(Units.GillUS, "Volume", "Gill (US)", "gi US", 0.00011829411825d, "gill (US)"),
            new UnitDefinition(Units.CupUS, "Volume", "Cup (US)", "cup US", 0.0002365882365d, "cup (US)"),
            new UnitDefinition(Units.FluidOunceUS, "Volume", "Fluid Ounce (US)", "fl oz US", 2.95735295625e-05d, "fl oz (US)"),
            new UnitDefinition(Units.BarrelUS, "Volume", "Barrel (US)", "bbl US", 0.119240471196d, "bbl (US)"),
            new UnitDefinition(Units.TablespoonUS, "Volume", "Tablespoon (US)", "tbsp US", 1.478676478125e-05d, "tbsp (US)"),
            new UnitDefinition(Units.TeaspoonUS, "Volume", "Teaspoon (US)", "tsp US", 4.92892159375e-06d, "tsp (US)"),
            new UnitDefinition(Units.GallonUK, "Volume", "Gallon (UK)", "gal UK", 0.00454609d, "gal (UK)"),
            new UnitDefinition(Units.QuartUK, "Volume", "Quart (UK)", "qt UK", 0.0011365225d, "qt (UK)"),
            new UnitDefinition(Units.PintUK, "Volume", "Pint (UK)", "pt UK", 0.00056826125d, "pt (UK)"),
            new UnitDefinition(Units.GillUK, "Volume", "Gill (UK)", "gi UK", 0.0001420653125d, "gill (UK)"),
            new UnitDefinition(Units.CupUK, "Volume", "Cup (UK)", "cup UK", 0.000284130625d, "cup (UK)"),
            new UnitDefinition(Units.FluidOunceUK, "Volume", "Fluid Ounce (UK)", "fl oz UK", 2.84130625e-05d, "fl oz (UK)"),
            new UnitDefinition(Units.BarrelUK, "Volume", "Barrel (UK)", "bbl UK", 0.16365924d, "bbl (UK)"),
            new UnitDefinition(Units.TablespoonUK, "Volume", "Tablespoon (UK)", "tbsp UK", 1.77581640625e-05d, "tbsp (UK)"),
            new UnitDefinition(Units.TeaspoonUK, "Volume", "Teaspoon (UK)", "tsp UK", 5.919388020833333e-06d, "tsp (UK)"),
            new UnitDefinition(Units.Joule, "Energy", "Joule", "J", 1d),
            new UnitDefinition(Units.Kilojoule, "Energy", "Kilojoule", "kJ", 1000d),
            new UnitDefinition(Units.WattHour, "Energy", "Watt-hour", "Wh", 3600d, "W*h"),
            new UnitDefinition(Units.KilowattHour, "Energy", "Kilowatt-Hour", "kWh", 3600000d, "kW*h"),
            new UnitDefinition(Units.HorsepowerHour, "Energy", "Horsepower-Hour", "hp⋅h", 2684519.537696173d, "hp*h"),
            new UnitDefinition(Units.Newton, "Force", "Newton", "N", 1d),
            new UnitDefinition(Units.Kilonewton, "Force", "Kilonewton", "kN", 1000d),
            new UnitDefinition(Units.Meganewton, "Force", "Meganewton", "MN", 1000000d),
            new UnitDefinition(Units.Giganewton, "Force", "Giganewton", "GN", 1000000000d),
            new UnitDefinition(Units.Teranewton, "Force", "Teranewton", "TN", 1000000000000d),
            new UnitDefinition(Units.Centinewton, "Force", "Centinewton", "cN", 0.01d),
            new UnitDefinition(Units.Millinewton, "Force", "Millinewton", "mN", 0.001d),
            new UnitDefinition(Units.JouleMeter, "Force", "Joule/Meter", "J/m", 1d),
            new UnitDefinition(Units.JouleCentimeter, "Force", "Joule/Centimeter", "J/cm", 100d),
            new UnitDefinition(Units.GramForce, "Force", "Gram-Force", "gf", 0.00980665d),
            new UnitDefinition(Units.KilogramForce, "Force", "Kilogram-Force", "kgf", 9.806649999999999d),
            new UnitDefinition(Units.TonForce, "Force", "Ton-Force", "tf", 9806.65d),
            new UnitDefinition(Units.PoundForce, "Force", "Pound-Force", "lbf", 4.4482216152605d),
            new UnitDefinition(Units.KilopoundForce, "Force", "Kilopound-Force", "kip", 4448.2216152605d, "klbf"),
            new UnitDefinition(Units.OunceForce, "Force", "Ounce-Force", "ozf", 0.2780138509537812d),
            new UnitDefinition(Units.MetersPerSecond, "Speed", "Meters per Second", "m/s", 1d),
            new UnitDefinition(Units.MetersPerMinute, "Speed", "Meters per Minute", "m/min", 0.01666666666666667d),
            new UnitDefinition(Units.MetersPerHour, "Speed", "Meters per Hour", "m/h", 0.0002777777777777778d),
            new UnitDefinition(Units.KilometersPerSecond, "Speed", "Kilometers per Second", "km/s", 1000d),
            new UnitDefinition(Units.KilometersPerMinute, "Speed", "Kilometers per Minute", "km/min", 16.66666666666667d),
            new UnitDefinition(Units.KilometersPerHour, "Speed", "Kilometers per Hour", "km/h", 0.2777777777777778d),
            new UnitDefinition(Units.CentimetersPerSecond, "Speed", "Centimeters per Second", "cm/s", 0.01d),
            new UnitDefinition(Units.CentimetersPerMinute, "Speed", "Centimeters per Minute", "cm/min", 0.0001666666666666667d),
            new UnitDefinition(Units.CentimetersPerHour, "Speed", "Centimeters per Hour", "cm/h", 2.777777777777778e-06d),
            new UnitDefinition(Units.MillimetersPerSecond, "Speed", "Millimeters per Second", "mm/s", 0.001d),
            new UnitDefinition(Units.MillimetersPerMinute, "Speed", "Millimeters per Minute", "mm/min", 1.666666666666667e-05d),
            new UnitDefinition(Units.MillimetersPerHour, "Speed", "Millimeters per Hour", "mm/h", 2.777777777777778e-07d),
            new UnitDefinition(Units.FeetPerSecond, "Speed", "Feet per Second", "ft/s", 0.3048d, "ft/s", "\"/s"),
            new UnitDefinition(Units.FeetPerMinute, "Speed", "Feet per Minute", "ft/min", 0.00508d, "ft/min", "\"/min"),
            new UnitDefinition(Units.FeetPerHour, "Speed", "Feet per Hour", "ft/h", 8.466666666666667e-05d, "ft/h", "\"/h"),
            new UnitDefinition(Units.YardsPerSecond, "Speed", "Yards per Second", "yd/s", 0.9144d),
            new UnitDefinition(Units.YardsPerMinute, "Speed", "Yards per Minute", "yd/min", 0.01524d),
            new UnitDefinition(Units.YardsPerHour, "Speed", "Yards per Hour", "yd/h", 0.000254d),
            new UnitDefinition(Units.MilesPerSecond, "Speed", "Miles per Second", "mi/s", 1609.344d),
            new UnitDefinition(Units.MilesPerMinute, "Speed", "Miles per Minute", "mi/min", 26.8224d),
            new UnitDefinition(Units.MilesPerHour, "Speed", "Miles per Hour", "mi/h", 0.44704d),
            new UnitDefinition(Units.Knot, "Speed", "Knots", "kn", 0.5144444444444445d),
            new UnitDefinition(Units.KnotUK, "Speed", "Knots (UK)", "kn UK", 0.5147733333333333d, "kt (UK)"),
            new UnitDefinition(Units.SpeedOfLight, "Speed", "Speed of light (Vacuum)", "c", 299792458d),
            new UnitDefinition(Units.Bit, "Data", "Bit", "bit", 1d),
            new UnitDefinition(Units.Byte, "Data", "Byte", "B", 8d),
            new UnitDefinition(Units.Kilobit, "Data", "Kilobit", "kbit", 1000d),
            new UnitDefinition(Units.Kilobyte, "Data", "Kilobyte", "kB", 8000d),
            new UnitDefinition(Units.Kibibyte, "Data", "Kibibyte", "KiB", 8192d, "kiB"),
            new UnitDefinition(Units.Megabit, "Data", "Megabit", "Mbit", 1000000d),
            new UnitDefinition(Units.Megabyte, "Data", "Megabyte", "MB", 8000000d),
            new UnitDefinition(Units.Mebibyte, "Data", "Mebibyte", "MiB", 8388608d),
            new UnitDefinition(Units.Gigabit, "Data", "Gigabit", "Gbit", 1000000000d),
            new UnitDefinition(Units.Gigabyte, "Data", "Gigabyte", "GB", 8000000000d),
            new UnitDefinition(Units.Gibibyte, "Data", "Gibibyte", "GiB", 8589934592d),
            new UnitDefinition(Units.Terabit, "Data", "Terabit", "Tbit", 1000000000000d),
            new UnitDefinition(Units.Terabyte, "Data", "Terabyte", "TB", 8000000000000d),
            new UnitDefinition(Units.Tebibyte, "Data", "Tebibyte", "TiB", 8796093022208d),
            new UnitDefinition(Units.Petabit, "Data", "Petabit", "Pbit", 1000000000000000d),
            new UnitDefinition(Units.Petabyte, "Data", "Petabyte", "PB", 8000000000000000d),
            new UnitDefinition(Units.Pebibyte, "Data", "Pebibyte", "PiB", 9007199254740992d),
            new UnitDefinition(Units.Kilogram, "Mass", "Kilogram", "kg", 1d),
            new UnitDefinition(Units.Hectogram, "Mass", "Hectogram", "hg", 0.1d),
            new UnitDefinition(Units.Dekagram, "Mass", "Dekagram", "dag", 0.01d),
            new UnitDefinition(Units.Gram, "Mass", "Gram", "g", 0.001d),
            new UnitDefinition(Units.Decigram, "Mass", "Decigram", "dg", 0.0001d),
            new UnitDefinition(Units.Centigram, "Mass", "Centigram", "cg", 1e-05d),
            new UnitDefinition(Units.Milligram, "Mass", "Milligram", "mg", 1e-06d),
            new UnitDefinition(Units.MetricTon, "Mass", "Metric Ton", "t", 1000d, "t", "Mg"),
            new UnitDefinition(Units.Pounds, "Mass", "Pounds", "lb", 0.45359237d, "lbs"),
            new UnitDefinition(Units.ShortTon, "Mass", "Short Ton", "ton US", 907.18474d, "sh.tn.", "sh.t."),
            new UnitDefinition(Units.LongTon, "Mass", "Long Ton", "ton UK", 1016.0469088d, "l.tn.", "l.t."),
            new UnitDefinition(Units.Ounce, "Mass", "Ounce", "oz", 0.028349523125d),
            new UnitDefinition(Units.StoneUS, "Mass", "Stone (US)", "st US", 5.669904625d, "stone (US)"),
            new UnitDefinition(Units.StoneUK, "Mass", "Stone (UK)", "st", 6.35029318d, "stone (UK)"),
            new UnitDefinition(Units.QuarterUS, "Mass", "Quarter (US)", "qr US", 11.33980925d, "qr (US)"),
            new UnitDefinition(Units.QuarterUK, "Mass", "Quarter (UK)", "qr UK", 12.70058636d, "qr (UK)"),
            new UnitDefinition(Units.Slug, "Mass", "Slug", "slug", 14.5939029372d),
            new UnitDefinition(Units.Grain, "Mass", "Grain", "gr", 6.479890999999999e-05d),
            new UnitDefinition(Units.Celsius, "Temperature", "Celsius", "°C", 1d, 273.15d, "°C", "C"),
            new UnitDefinition(Units.Fahrenheit, "Temperature", "Fahrenheit", "°F", 0.5555555555555556d, 255.3722222222222d, "°F", "F"),
            new UnitDefinition(Units.Kelvin, "Temperature", "Kelvin", "K", 1d, "°K", "K"),
            new UnitDefinition(Units.Pascal, "Pressure", "Pascal", "Pa", 1d),
            new UnitDefinition(Units.Decipascal, "Pressure", "Decipascal", "dPa", 0.1d),
            new UnitDefinition(Units.Centipascal, "Pressure", "Centipascal", "cPa", 0.01d),
            new UnitDefinition(Units.Millipascal, "Pressure", "Millipascal", "mPa", 0.001d),
            new UnitDefinition(Units.Micropascal, "Pressure", "Micropascal", "µPa", 1e-06d, "µPa", "uPa"),
            new UnitDefinition(Units.Kilopascal, "Pressure", "Kilopascal", "kPa", 1000d),
            new UnitDefinition(Units.Megapascal, "Pressure", "Megapascal", "MPa", 1000000d),
            new UnitDefinition(Units.Gigapascal, "Pressure", "Gigapascal", "GPa", 1000000000d),
            new UnitDefinition(Units.Bar, "Pressure", "Bar", "bar", 100000d),
            new UnitDefinition(Units.Millibar, "Pressure", "Millibar", "mbar", 100d),
            new UnitDefinition(Units.Microbar, "Pressure", "Microbar", "µbar", 0.1d, "µbar", "ubar"),
            new UnitDefinition(Units.PSI, "Pressure", "PSI", "psi", 6894.757293168d),
            new UnitDefinition(Units.KSI, "Pressure", "KSI", "ksi", 6894757.293168d),
            new UnitDefinition(Units.StandardAtmosphere, "Pressure", "Standard Atmosphere", "atm", 101325d),
            new UnitDefinition(Units.Watt, "Power", "Watt", "W", 1d),
            new UnitDefinition(Units.Kilowatt, "Power", "Kilowatt", "kW", 1000d),
            new UnitDefinition(Units.Megawatt, "Power", "Megawatt", "MW", 1000000d),
            new UnitDefinition(Units.Gigawatt, "Power", "Gigawatt", "GW", 1000000000d),
            new UnitDefinition(Units.Terawatt, "Power", "Terawatt", "TW", 1000000000000d),
            new UnitDefinition(Units.Horsepower, "Power", "Horsepower", "hp", 745.6998715822702d, "hp", "ft*lbf/s"),
            new UnitDefinition(Units.JouleSecond, "Power", "Joule/Second", "J/s", 1d),
            new UnitDefinition(Units.JouleMinute, "Power", "Joule/Minute", "J/min", 0.01666666666666667d),
            new UnitDefinition(Units.JouleHour, "Power", "Joule/Hour", "J/h", 0.0002777777777777778d),
            new UnitDefinition(Units.KilojouleSecond, "Power", "Kilojoule/Second", "kJ/s", 1000d),
            new UnitDefinition(Units.KilojouleMinute, "Power", "Kilojoule/Minute", "kJ/min", 16.66666666666667d),
            new UnitDefinition(Units.KilojouleHour, "Power", "Kilojoule/Hour", "kJ/h", 0.2777777777777778d),
            new UnitDefinition(Units.Second, "Time", "Second", "s", 1d),
            new UnitDefinition(Units.Millisecond, "Time", "Millisecond", "ms", 0.001d),
            new UnitDefinition(Units.Microsecond, "Time", "Microsecond", "µs", 1e-06d, "µs", "us"),
            new UnitDefinition(Units.Nanosecond, "Time", "Nanosecond", "ns", 1e-09d),
            new UnitDefinition(Units.Minute, "Time", "Minute", "min", 60d),
            new UnitDefinition(Units.Hour, "Time", "Hour", "h", 3600d),
            new UnitDefinition(Units.Day, "Time", "Day", "d", 86400d),
            new UnitDefinition(Units.Week, "Time", "Week", "wk", 604800d, "week"),
            new UnitDefinition(Units.Radian, "Angle", "Radian", "rad", 1d),
            new UnitDefinition(Units.Degree, "Angle", "Degree", "°", 0.0174532925199433d, "°", "d"),
            new UnitDefinition(Units.Turn, "Angle", "Turn", "turn", 6.283185307179586d, "turns"),
            new UnitDefinition(Units.Grad, "Angle", "Grad", "gon", 0.01570796326794897d, "^g"),
            new UnitDefinition(Units.SecondsOfAngle, "Angle", "Seconds of Angle", "arcsec", 4.84813681109536e-06d, "\""),
            new UnitDefinition(Units.MinutesOfAngle, "Angle", "Minutes of Angle", "arcmin", 0.0002908882086657216d, "'", "MOA"),
            new UnitDefinition(Units.Mil, "Angle", "Mil", "mil", 0.0009817477042468104d),
            new UnitDefinition(Units.MetersPerSecondSquared, "Acceleration", "Meters per second squared", "m/s²", 1d, "m/s²", "m/s/s"),
            new UnitDefinition(Units.DecimetersPerSecondSquared, "Acceleration", "Decimeters per second squared", "dm/s²", 0.1d, "dm/s²", "dm/s/s"),
            new UnitDefinition(Units.CentimetersPerSecondSquared, "Acceleration", "Centimeters per second squared", "cm/s²", 0.01d, "cm/s²", "cm/s/s"),
            new UnitDefinition(Units.MillimetersPerSecondSquared, "Acceleration", "Millimeters per second squared", "mm/s²", 0.001d, "mm/s²", "mm/s/s"),
            new UnitDefinition(Units.MicrometersPerSecondSquared, "Acceleration", "Micrometers per second squared", "µm/s²", 1e-06d, "µm/s²", "µm/s/s"),
            new UnitDefinition(Units.DekametersPerSecondSquared, "Acceleration", "Dekameters per second squared", "dam/s²", 10d, "Dm/s²", "Dm/s/s"),
            new UnitDefinition(Units.HectometersPerSecondSquared, "Acceleration", "Hectometers per second squared", "hm/s²", 100d, "hm/s²", "hm/s/s"),
            new UnitDefinition(Units.KilometersPerSecondSquared, "Acceleration", "Kilometers per second squared", "km/s²", 1000d, "km/s²", "km/s/s"),
            new UnitDefinition(Units.MilePerSecondSquared, "Acceleration", "Mile per second squared", "mi/s²", 1609.344d, "mi/s²", "mi/s/s"),
            new UnitDefinition(Units.YardPerSecondSquared, "Acceleration", "Yard per second squared", "yd/s²", 0.9144d, "yd/s²", "yd/s/s"),
            new UnitDefinition(Units.FeetPerSecondSquared, "Acceleration", "Feet per second squared", "ft/s²", 0.3048d, "ft/s²", "ft/s/s"),
            new UnitDefinition(Units.InchPerSecondSquared, "Acceleration", "Inch per second squared", "in/s²", 0.0254d, "in/s²", "in/s/s"),
            new UnitDefinition(Units.GForce, "Acceleration", "G-Force", "g₀", 9.806649999999999d, "g"),
            new UnitDefinition(Units.NewtonMeter, "Torque", "Newton Meter", "N⋅m", 1d),
            new UnitDefinition(Units.NewtonCentimeter, "Torque", "Newton Centimeter", "N⋅cm", 0.01d),
            new UnitDefinition(Units.NewtonMillimeter, "Torque", "Newton Millimeter", "N⋅mm", 0.001d),
            new UnitDefinition(Units.KilonewtonMeter, "Torque", "Kilonewton Meter", "kN⋅m", 1000d),
            new UnitDefinition(Units.KilogramForceMeter, "Torque", "Kilogram-force Meter", "kgf⋅m", 9.806649999999999d),
            new UnitDefinition(Units.KilogramForceCentimeter, "Torque", "Kilogram-force Centimeter", "kgf⋅cm", 0.0980665d),
            new UnitDefinition(Units.KilogramForceMillimeter, "Torque", "Kilogram-force Millimeter", "kgf⋅mm", 0.00980665d),
            new UnitDefinition(Units.GramForceMeter, "Torque", "Gram-force Meter", "gf⋅m", 0.00980665d),
            new UnitDefinition(Units.GramForceCentimeter, "Torque", "Gram-force Centimeter", "gf⋅cm", 9.80665e-05d),
            new UnitDefinition(Units.GramForceMillimeter, "Torque", "Gram-force Millimeter", "gf⋅mm", 9.80665e-06d),
            new UnitDefinition(Units.PoundFeet, "Torque", "Pound-force Feet", "lbf⋅ft", 1.3558179483314d, "lb⋅ft", "lbf-ft"),
            new UnitDefinition(Units.PoundInch, "Torque", "Pound-force Inch", "lbf⋅in", 0.1129848290276167d, "lb⋅in", "lbf-in"),
            new UnitDefinition(Units.OuncecFeet, "Torque", "Ounce-force Feet", "ozf⋅ft", 0.08473862177071252d, "oz⋅ft"),
            new UnitDefinition(Units.OuncecInch, "Torque", "Ounce-force Inch", "ozf⋅in", 0.007061551814226043d, "oz⋅in"),
            new UnitDefinition(Units.RadiansPerSecond, "AngularSpeed", "Radians per Second", "rad/s", 1d, "rad/s", "r/s"),
            new UnitDefinition(Units.RadiansPerMinute, "AngularSpeed", "Radians per Minute", "rad/min", 0.01666666666666667d, "rad/min", "r/min"),
            new UnitDefinition(Units.RadiansPerHour, "AngularSpeed", "Radians per Hour", "rad/h", 0.0002777777777777778d, "rad/h", "r/h"),
            new UnitDefinition(Units.RadiansPerDay, "AngularSpeed", "Radians per Day", "rad/d", 1.157407407407407e-05d, "rad/d", "r/d"),
            new UnitDefinition(Units.DegreesPerSecond, "AngularSpeed", "Degrees per Second", "°/s", 0.0174532925199433d, "°/s", "d/s"),
            new UnitDefinition(Units.DegreesPerMinute, "AngularSpeed", "Degrees per Minute", "°/min", 0.0002908882086657216d, "°/min", "d/min"),
            new UnitDefinition(Units.DegreesPerHour, "AngularSpeed", "Degrees per Hour", "°/h", 4.84813681109536e-06d, "°/h", "d/h"),
            new UnitDefinition(Units.DegreesPerDay, "AngularSpeed", "Degrees per Day", "°/d", 2.020057004623067e-07d, "°/d", "d/d"),
            new UnitDefinition(Units.RevolutionsPerSecond, "AngularSpeed", "Revolutions per Second", "rev/s", 6.283185307179586d, "rps"),
            new UnitDefinition(Units.RevolutionsPerMinute, "AngularSpeed", "Revolutions per Minute", "rev/min", 0.1047197551196598d, "rpm"),
            new UnitDefinition(Units.RevolutionsPerHour, "AngularSpeed", "Revolutions per Hour", "rev/h", 0.00174532925199433d, "rph"),
            new UnitDefinition(Units.RevolutionsPerDay, "AngularSpeed", "Revolutions per Day", "rev/d", 7.27220521664304e-05d, "rpd"),
            new UnitDefinition(Units.Hertz, "Frequency", "Hertz", "Hz", 1d),
            new UnitDefinition(Units.Kilohertz, "Frequency", "Kilohertz", "kHz", 1000d),
            new UnitDefinition(Units.Megahertz, "Frequency", "Megahertz", "MHz", 1000000d),
            new UnitDefinition(Units.Gigahertz, "Frequency", "Gigahertz", "GHz", 1000000000d),
            new UnitDefinition(Units.PercentMultiplier, "Proportion", "Percent Multiplier", "×", 1d, "%m"),
            new UnitDefinition(Units.Percent, "Proportion", "Percent", "%", 0.01d),
            new UnitDefinition(Units.Permille, "Proportion", "Permille", "‰", 0.001d),
            new UnitDefinition(Units.Permyriad, "Proportion", "Permyriad", "‱", 0.0001d),
        };
    }
}
