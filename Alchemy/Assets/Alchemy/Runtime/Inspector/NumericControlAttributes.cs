using System;
using System.Diagnostics;

namespace Alchemy.Inspector
{
    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
    public abstract class NumericControlAttribute : Attribute { }

    public sealed class MinValueAttribute : NumericControlAttribute
    {
        public double MinValue;
        public string Expression;
        public MinValueAttribute(double minValue) => MinValue = minValue;
        public MinValueAttribute(string expression) => Expression = expression;
    }

    public sealed class MaxValueAttribute : NumericControlAttribute
    {
        public double MaxValue;
        public string Expression;
        public MaxValueAttribute(double maxValue) => MaxValue = maxValue;
        public MaxValueAttribute(string expression) => Expression = expression;
    }

    public sealed class WrapAttribute : NumericControlAttribute
    {
        public double Min, Max;
        public WrapAttribute(double min, double max) { Min = min; Max = max; }
    }

    public sealed class PropertyRangeAttribute : NumericControlAttribute
    {
        public double Min, Max;
        public string MinGetter, MaxGetter;
        public PropertyRangeAttribute(double min, double max) { Min = min; Max = max; }
        public PropertyRangeAttribute(string minGetter, double max) { MinGetter = minGetter; Max = max; }
        public PropertyRangeAttribute(double min, string maxGetter) { Min = min; MaxGetter = maxGetter; }
        public PropertyRangeAttribute(string minGetter, string maxGetter) { MinGetter = minGetter; MaxGetter = maxGetter; }
        [Obsolete("Use MinGetter.")] public string MinMember { get => MinGetter; set => MinGetter = value; }
        [Obsolete("Use MaxGetter.")] public string MaxMember { get => MaxGetter; set => MaxGetter = value; }
    }

    public sealed class MinMaxSliderAttribute : NumericControlAttribute
    {
        public float MinValue, MaxValue;
        public string MinValueGetter, MaxValueGetter, MinMaxValueGetter;
        public bool ShowFields;
        public MinMaxSliderAttribute(float minValue, float maxValue, bool showFields = false)
        { MinValue = minValue; MaxValue = maxValue; ShowFields = showFields; }
        public MinMaxSliderAttribute(string minValueGetter, float maxValue, bool showFields = false) : this(0, maxValue, showFields)
            => MinValueGetter = minValueGetter;
        public MinMaxSliderAttribute(float minValue, string maxValueGetter, bool showFields = false) : this(minValue, 0, showFields)
            => MaxValueGetter = maxValueGetter;
        public MinMaxSliderAttribute(string minValueGetter, string maxValueGetter, bool showFields = false) : this(0, 0, showFields)
        { MinValueGetter = minValueGetter; MaxValueGetter = maxValueGetter; }
        public MinMaxSliderAttribute(string minMaxValueGetter, bool showFields = false) : this(0, 0, showFields)
            => MinMaxValueGetter = minMaxValueGetter;
        [Obsolete("Use MinValueGetter.")] public string MinMember { get => MinValueGetter; set => MinValueGetter = value; }
        [Obsolete("Use MaxValueGetter.")] public string MaxMember { get => MaxValueGetter; set => MaxValueGetter = value; }
        [Obsolete("Use MinMaxValueGetter.")] public string MinMaxMember { get => MinMaxValueGetter; set => MinMaxValueGetter = value; }
    }

    public sealed class UnitAttribute : NumericControlAttribute
    {
        public Units Base = Units.Unset, Display = Units.Unset;
        public string BaseName, DisplayName;
        public bool DisplayAsString, ForceDisplayUnit;
        public UnitAttribute(Units unit) => Base = unit;
        public UnitAttribute(string unit) => BaseName = unit;
        public UnitAttribute(Units @base, Units display) { Base = @base; Display = display; }
        public UnitAttribute(Units @base, string display) { Base = @base; DisplayName = display; }
        public UnitAttribute(string @base, Units display) { BaseName = @base; Display = display; }
        public UnitAttribute(string @base, string display) { BaseName = @base; DisplayName = display; }
    }
}
