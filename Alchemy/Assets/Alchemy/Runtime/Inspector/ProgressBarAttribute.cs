using System;
using System.Diagnostics;
using UnityEngine;

namespace Alchemy.Inspector
{
    /// <summary>Draws an editable numeric meter with fixed or member-provided bounds.</summary>
    /// <alchemy-attr-category>Numbers</alchemy-attr-category>
    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
    public sealed class ProgressBarAttribute : Attribute
    {
        public ProgressBarAttribute(double min, double max, float r = 0.15f, float g = 0.47f, float b = 0.74f)
        {
            Min = min;
            Max = max;
            R = r;
            G = g;
            B = b;
        }

        public ProgressBarAttribute(string minGetter, double max, float r = 0.15f, float g = 0.47f, float b = 0.74f)
            : this(0, max, r, g, b) => MinGetter = minGetter;

        public ProgressBarAttribute(double min, string maxGetter, float r = 0.15f, float g = 0.47f, float b = 0.74f)
            : this(min, 0, r, g, b) => MaxGetter = maxGetter;

        public ProgressBarAttribute(string minGetter, string maxGetter, float r = 0.15f, float g = 0.47f, float b = 0.74f)
            : this(0, maxGetter, r, g, b) => MinGetter = minGetter;

        public double Min, Max;
        public string MinGetter, MaxGetter;
        public float R, G, B;
        public Color Color => new Color(R, G, B);
        public int Height = 12;
        public bool Segmented;
        public string ColorGetter, BackgroundColorGetter, CustomValueStringGetter;

        bool drawValueLabel = true;
        TextAlignment valueLabelAlignment = TextAlignment.Center;
        public bool DrawValueLabel
        {
            get => drawValueLabel;
            set { drawValueLabel = value; DrawValueLabelHasValue = true; }
        }
        public bool DrawValueLabelHasValue { get; private set; }
        public TextAlignment ValueLabelAlignment
        {
            get => valueLabelAlignment;
            set { valueLabelAlignment = value; ValueLabelAlignmentHasValue = true; }
        }
        public bool ValueLabelAlignmentHasValue { get; private set; }

        [Obsolete("Use MinGetter instead.")] public string MinMember { get => MinGetter; set => MinGetter = value; }
        [Obsolete("Use MaxGetter instead.")] public string MaxMember { get => MaxGetter; set => MaxGetter = value; }
        [Obsolete("Use ColorGetter instead.")] public string ColorMember { get => ColorGetter; set => ColorGetter = value; }
        [Obsolete("Use BackgroundColorGetter instead.")] public string BackgroundColorMember { get => BackgroundColorGetter; set => BackgroundColorGetter = value; }
        [Obsolete("Use CustomValueStringGetter instead.")] public string CustomValueStringMember { get => CustomValueStringGetter; set => CustomValueStringGetter = value; }
    }
}
