using Alchemy.Inspector;
using UnityEngine;

namespace Alchemy.Editor.Examples
{
    [HideScriptField, ExampleTab("Min Max Value Value")]
    internal sealed class NumericLimitsExample : ScriptableObject
    {
        [Title("Int"), MinValue(0)] public int IntMinValue0;
        [MaxValue(0)] public int IntMaxValue0;
        [Title("Float"), MinValue(0)] public float FloatMinValue0;
        [MaxValue(0)] public float FloatMaxValue0;
        [Title("Vectors"), MinValue(0)] public Vector3 Vector3MinValue0;
        [MaxValue(0)] public Vector3 Vector3MaxValue0;
    }

    [HideScriptField, ExampleTab("Min Max Slider", Instructions = "Drag either endpoint to edit the two values of a Vector2. Drag the filled range to move both endpoints together.")]
    internal sealed class NumericMinMaxSliderExample : ScriptableObject
    {
        [MinMaxSlider(-10, 10)] public Vector2 MinMaxValueSlider = new Vector2(-7, -2);
        [MinMaxSlider(-10, 10, true)] public Vector2 WithFields = new Vector2(-3, 4);

        [HelpBox("Ranges can refer to a field, a property, or a parameterless method.")]
        [MinMaxSlider(nameof(DynamicRange), true)] public Vector2 DynamicMinMax = new Vector2(25, 50);
        [MinMaxSlider(nameof(Min), 10, true)] public Vector2 DynamicMin = new Vector2(2, 7);

        [HelpBox("Use a computed property to derive bounds from other Inspector values.")]
        [MinMaxSlider(nameof(Min), nameof(ComputedMaximum), true)] public Vector2 Expressive = new Vector2(0, 450);
        public Vector2 DynamicRange = new Vector2(0, 50);
        float Min => DynamicRange.x;
        float Max => DynamicRange.y;
        float ComputedMaximum => Max * 10;
    }

    [HideScriptField, ExampleTab("Property Range")]
    internal sealed class NumericPropertyRangeExample : ScriptableObject
    {
        [Range(0, 10)] public int Field = 2;
        [SerializeField, HideInInspector] int amount;
        [HelpBox("PropertyRange can draw a writable property as well as a serialized field.")]
        [ShowInInspector, PropertyRange(0, 10)] public int Property { get => amount; set => amount = value; }
        [HelpBox("Change Max to adjust the range of the slider.")]
        [Order(1), PropertyRange(0, nameof(Max))] public int Dynamic = 6;
        [Order(2)] public int Max = 100;
    }

    [HideScriptField, ExampleTab("Unit")]
    internal sealed class NumericUnitExample : ScriptableObject
    {
        [Unit(Units.Kilogram)] public float Weight;
        [Unit(Units.MetersPerSecond, Units.KilometersPerHour)] public float Speed;
        [Unit(Units.Meter, Units.Centimeter)] public float Distance;
        [ShowInInspector, Unit(Units.MetersPerSecond, Units.MilesPerHour, DisplayAsString = true)]
        public float SpeedMilesPerHour => Speed;
    }

    [HideScriptField, ExampleTab("Wrap")]
    internal sealed class NumericWrapExample : ScriptableObject
    {
        [Wrap(0, 100)] public int IntWrapFrom0To100;
        [Wrap(0, 100)] public float FloatWrapFrom0To100;
        [Wrap(0, 100)] public Vector3 Vector3WrapFrom0To100;
        [Wrap(0, 360)] public float AngleWrap;
        [Wrap(0, 2 * Mathf.PI)] public float RadianWrap;
    }
}
