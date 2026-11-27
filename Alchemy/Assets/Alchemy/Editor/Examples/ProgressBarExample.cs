using Alchemy.Inspector;
using UnityEngine;

namespace Alchemy.Editor.Examples
{
    [HideScriptField, ExampleTab("Progress Bar", Instructions =
        "Click or drag a bar to change its value. The white bar starts at −100, so a value of 50 fills three quarters of its track. Each green segment represents one unit.\n\n" +
        "Edit Min and Max to change the dynamic bar’s range. Move the Stacked Health slider past 100 and 200 to see the next layer of health fill over the previous one.")]
    internal sealed class ProgressBarExample : ScriptableObject
    {
        [ProgressBar(0, 100)]
        public int ProgressBar = 50;

        [HideLabel, ProgressBar(-100, 100, 1, 1, 1, Height = 30)]
        public short BigColoredProgressBar = 50;

        [ProgressBar(0, 10, 0, 1, 0, Segmented = true)]
        public int SegmentedColoredBar = 5;

        [ProgressBar(0, 100, ColorGetter = nameof(HealthColor))]
        public float DynamicHealthBarColor = 50;

        [BoxGroup("Dynamic Range"), ProgressBar(nameof(Min), nameof(Max))]
        public float DynamicProgressBar = 50;

        [BoxGroup("Dynamic Range")] public float Min;
        [BoxGroup("Dynamic Range")] public float Max = 100;

        [BoxGroup("Stacked Health"), HideLabel, Range(0, 300)]
        public float StackedHealth = 150;

        [BoxGroup("Stacked Health"), HideLabel, ShowInInspector]
        [ProgressBar(0, 100, ColorGetter = nameof(LayerColor), BackgroundColorGetter = nameof(PreviousLayerColor), DrawValueLabel = false)]
        float StackedHealthProgressBar => Mathf.Clamp(StackedHealth - 100 * Layer, 0, 100);

        Color HealthColor(float value)
        {
            float fraction = Mathf.Clamp01(value / 100);
            return Color.Lerp(Color.red, Color.green, fraction * fraction);
        }

        int Layer => Mathf.Clamp(Mathf.CeilToInt(StackedHealth / 100) - 1, 0, 2);
        Color LayerColor => Layer == 2 ? Color.white : Layer == 1 ? Color.green : Color.red;
        Color PreviousLayerColor => Layer == 2 ? Color.green : Layer == 1 ? Color.red : new Color(.16f, .16f, .16f);
    }
}
