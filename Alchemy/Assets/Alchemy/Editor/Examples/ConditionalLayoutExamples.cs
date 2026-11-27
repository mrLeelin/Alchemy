using Alchemy.Inspector;
using UnityEngine;

namespace Alchemy.Editor.Examples
{
    [HideScriptField, ExampleTab("Inline Button")]
    internal sealed class InlineActionsExample : ScriptableObject
    {
        [InlineButton(nameof(Increment), "A")] public int InlineButtonValue;
        [InlineButton(nameof(Increment), "A"), InlineButton(nameof(ResetValues), "Custom Button Name")] public int ChainedButtons;
        [InlineButton(nameof(Randomize), "Random")] public int RandomValue;
        void Increment() { InlineButtonValue++; ChainedButtons++; }
        void ResetValues() { InlineButtonValue = 0; ChainedButtons = 0; }
        void Randomize() => RandomValue = Random.Range(1, 101);
    }

    [HideScriptField, ExampleTab("Responsive Button Group")]
    internal sealed class ResponsiveButtonsExample : ScriptableObject
    {
        [ReadOnly] public string LastAction;
        [ResponsiveButtonGroup("Actions"), Button] public void Foo() => LastAction = nameof(Foo);
        [ResponsiveButtonGroup("Actions"), Button] public void Bar() => LastAction = nameof(Bar);
        [ResponsiveButtonGroup("Actions"), Button] public void Baz() => LastAction = nameof(Baz);
        [ResponsiveButtonGroup("Sizes"), Button("Choose the longest option")] public void LongAction() => LastAction = nameof(LongAction);
        [ResponsiveButtonGroup("Sizes"), Button] public void ShortAction() => LastAction = nameof(ShortAction);
        [ResponsiveButtonGroup("Sizes"), Button] public void AnotherAction() => LastAction = nameof(AnotherAction);
    }

    [HideScriptField, ExampleTab("Parameters Examples")]
    internal sealed class ButtonParametersExample : ScriptableObject
    {
        [ReadOnly] public string Result;
        [Button] public void Apply(string label = "Item", int count = 2) => Result = label + " x " + count;
        [Button] public void Offset(Vector3 position) => Result = position.ToString();
    }

    [HideScriptField, ExampleTab("Icon Button")]
    internal sealed class IconButtonsExample : ScriptableObject
    {
        public int Counter;
        [Button("Add", Icon = "Toolbar Plus")] public void Add() => Counter++;
        [Button("Remove", Icon = "Toolbar Minus")] public void Remove() => Counter--;
    }

    [HideScriptField, ExampleTab("Changing Editor Tool")]
    internal sealed class ChangingEditorToolExample : ScriptableObject
    {
        public enum EditorTool { Move, Rotate, Scale }
        [EnumPaging, OnValueChanged(nameof(ChangeTool))] public EditorTool Tool;
        void ChangeTool(EditorTool selected)
        {
#if UNITY_EDITOR
            UnityEditor.Tools.current = selected == EditorTool.Scale ? UnityEditor.Tool.Scale :
                selected == EditorTool.Rotate ? UnityEditor.Tool.Rotate : UnityEditor.Tool.Move;
#endif
        }
    }

    [HideScriptField, ExampleTab("Big Tab Group")]
    internal sealed class BigTabsExample : ScriptableObject
    {
        [TabGroup("Settings", "General")] public string DisplayName = "Player";
        [TabGroup("Settings", "Stats")] public int Health = 100;
        [TabGroup("Settings", "Equipment")] public Color Tint = Color.white;
        [TabGroup("Settings", "Quests")] public string Quest = "Find the key";
        [TabGroup("Settings", "Actions"), Button] public void Restore() => Health = 100;
    }

    [HideScriptField, ExampleTab("Title Group")]
    internal sealed class SectionTitleExample : ScriptableObject
    {
        [TitleGroup("Ints")] public int SomeInt1;
        [TitleGroup("Ints")] public int SomeInt2;
        [TitleGroup("Strings")] public string SomeString1;
        [TitleGroup("Strings")] public string SomeString2;
        [TitleGroup("Vectors")] public Vector2 SomeVector1;
    }

    [HideScriptField, ExampleTab("Vertical Group")]
    internal sealed class ColumnsExample : ScriptableObject
    {
        public enum Kind { None, First, Second }
        [HorizontalGroup("Row"), VerticalGroup("Row/Labels")] public Kind First;
        [VerticalGroup("Row/Labels")] public Kind Second;
        [VerticalGroup("Row/Values")] public int FirstValue;
        [VerticalGroup("Row/Values")] public int SecondValue;
    }

    [HideScriptField, ExampleTab("Show If Group")]
    internal sealed class ShowGroupExample : ScriptableObject
    {
        public enum Severity { Info, Warning, Error }
        public bool Toggle = true;
        [ShowIfGroup(nameof(Toggle)), BoxGroup("Toggle/Shown Box")] public int A;
        [BoxGroup("Toggle/Shown Box")] public int B;
        [BoxGroup("Box")] public Severity Level;
        [ShowIfGroup("Box/Info", Severity.Info, Condition = nameof(Level))] public Vector3 X;
        [ShowIfGroup("Box/Info", Severity.Info, Condition = nameof(Level))] public Vector3 Y;
    }

    [HideScriptField, ExampleTab("Hide If Group")]
    internal sealed class HideGroupExample : ScriptableObject
    {
        public enum Severity { Info, Warning, Error }
        public bool Toggle = true;
        [HideIfGroup(nameof(Toggle)), BoxGroup("Toggle/Hidden Box")] public int A;
        [BoxGroup("Toggle/Hidden Box")] public int B;
        [BoxGroup("Box")] public Severity Level;
        [HideIfGroup("Box/Info", Severity.Info, Condition = nameof(Level))] public Vector3 X;
        [HideIfGroup("Box/Info", Severity.Info, Condition = nameof(Level))] public Vector3 Y;
    }

    [HideScriptField, ExampleTab("Toggle Group")]
    internal sealed class ToggleSectionsExample : ScriptableObject
    {
        [ToggleGroup(nameof(Audio), "Audio Settings")] public bool Audio = true;
        [ToggleGroup(nameof(Audio))] public float Volume = .5f;
        [ToggleGroup(nameof(Effects), "Effects Settings", CollapseOthersOnExpand = true)] public bool Effects;
        [ToggleGroup(nameof(Effects))] public Color Tint = Color.white;
    }

    [HideScriptField, ExampleTab("Show And Hide In Inline Editor", Instructions = "Expand Inline Object to inspect the nested settings. Open its Inspector to compare which fields appear when inspected directly.")]
    internal sealed class InlineContextExample : ScriptableObject
    {
        public sealed class Settings : ScriptableObject
        {
            public string AlwaysVisible;
            [ShowInInlineEditors] public string OnlyInline;
            [HideInInlineEditors] public string OnlyStandalone;
            [DisableInInlineEditors] public string LockedInline;
        }

        [InlineEditor] public Settings InlineObject;
        [System.NonSerialized] Settings temporary;

        void OnEnable()
        {
            if (InlineObject != null) return;
            temporary = ScriptableObject.CreateInstance<Settings>();
            temporary.hideFlags = HideFlags.HideInHierarchy | HideFlags.DontSave;
            temporary.name = "Inline settings";
            InlineObject = temporary;
        }

        [Button("Open object Inspector")]
        void OpenSettings()
        {
#if UNITY_EDITOR
            if (InlineObject != null) UnityEditor.EditorUtility.OpenPropertyEditor(InlineObject);
#endif
        }

        void OnDestroy()
        {
            if (temporary == null) return;
            if (Application.isPlaying) Destroy(temporary);
            else DestroyImmediate(temporary);
        }
    }
}
