using System;
using Alchemy.Inspector;
using UnityEngine;

namespace Alchemy.Editor.Examples
{
    [HideScriptField, ExampleTab("Box Group")]
    internal sealed class BoxGroupExample : ScriptableObject
    {
        // Two fields with the same path share a box.
        [BoxGroup("Some Title")]
        public string A;

        [BoxGroup("Some Title")]
        public string B;

        // Center the header above these fields.
        [BoxGroup("Centered Title", centerLabel: true)]
        public string C;

        [BoxGroup("Centered Title")]
        public string D;

        [BoxGroup("Dynamic", LabelText = "$DynamicTitle")] public string E = "Dynamic box title 2";
        [BoxGroup("Dynamic")] public string F;
        string DynamicTitle => string.IsNullOrEmpty(F) ? null : F;

        [BoxGroup("First pair", showLabel: false)] public string G;
        [BoxGroup("First pair")] public string H;
        [BoxGroup("Second pair", showLabel: false)] public string I;
        [BoxGroup("Second pair")] public string J;

        [BoxGroup("A Struct In A Box")] public Range Limits;

        [Serializable]
        public struct Range
        {
            public float Minimum;
            public float Maximum;
        }
    }

    [HideScriptField, ExampleTab("Big Title Group")]
    internal sealed class BigTitleGroupExample : ScriptableObject
    {
        [BoxGroup("Titles", showLabel: false), TitleGroup("Titles/First Title")]
        public int A;

        [BoxGroup("Titles/Boxed"), TitleGroup("Titles/Boxed/Second Title")]
        public int B;

        [TitleGroup("Titles/Boxed/Second Title")]
        public int C;

        [TitleGroup("Titles/Horizontal Buttons"), ButtonGroup("Titles/Horizontal Buttons/Actions"), Button, LabelText("First Button")]
        public void FirstButton() => A++;

        [ButtonGroup("Titles/Horizontal Buttons/Actions"), Button, LabelText("Second Button")]
        public void SecondButton() => B++;
    }

    [HideScriptField, ExampleTab("Buttons In Boxes")]
    internal sealed class ButtonsInBoxesExample : ScriptableObject
    {
        [FoldoutGroup("Buttons in Boxes", expanded: false), HorizontalGroup("Buttons in Boxes/Horizontal")]
        [BoxGroup("Buttons in Boxes/Horizontal/One"), Button, LabelText("Button 1")]
        public void Button1() { }

        [BoxGroup("Buttons in Boxes/Horizontal/Two"), Button, LabelText("Button 2")]
        public void Button2() { }

        [BoxGroup("Buttons in Boxes/Horizontal/Double"), Button]
        public void Accept() { }

        [BoxGroup("Buttons in Boxes/Horizontal/Double"), Button]
        public void Cancel() { }
    }

    [HideScriptField, ExampleTab("Multiple Stacked Boxes")]
    internal sealed class MultipleStackedBoxesExample : ScriptableObject
    {
        [TitleGroup("Multiple Stacked Boxes"), HorizontalGroup("Multiple Stacked Boxes/Split")]
        [VerticalGroup("Multiple Stacked Boxes/Split/Left"), BoxGroup("Multiple Stacked Boxes/Split/Left/Box A")]
        public int BoxA;

        [BoxGroup("Multiple Stacked Boxes/Split/Left/Box B")]
        public int BoxB;

        [VerticalGroup("Multiple Stacked Boxes/Split/Right"), BoxGroup("Multiple Stacked Boxes/Split/Right/Box C")]
        public int BoxC;

        [BoxGroup("Multiple Stacked Boxes/Split/Right/Box C")] public int BoxD;
        [BoxGroup("Multiple Stacked Boxes/Split/Right/Box C")] public int BoxE;
    }
}
