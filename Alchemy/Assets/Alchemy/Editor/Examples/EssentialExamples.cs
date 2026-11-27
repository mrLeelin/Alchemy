using System;
using Alchemy.Inspector;
using UnityEngine;

namespace Alchemy.Editor.Examples
{
    [HideScriptField, ExampleTab("Enable GUI")]
    internal sealed class EnableGUIExample : ScriptableObject
    {
        [ShowInInspector] public int GuiDisabledProperty => 10;
        [ShowInInspector, EnableGUI] public int GuiEnabledProperty => 10;
    }

    [HideScriptField, ExampleTab("Type Filter")]
    internal sealed class TypeFilterExample : ScriptableObject
    {
        [Serializable] public abstract class ActionSettings { }
        [Serializable] public class Move : ActionSettings { public float Speed = 1; }
        [Serializable] public class Wait : ActionSettings { public float Seconds = 2; }
        public bool IncludeMovement;
        public Type[] Choices => IncludeMovement ? new[] { typeof(Move), typeof(Wait) } : new[] { typeof(Wait) };
        [SerializeReference, TypeFilter(nameof(Choices))] public ActionSettings Action;
    }

    [HideScriptField, ExampleTab("Custom Value Drawer")]
    internal sealed class CustomValueDrawerExample : ScriptableObject
    {
        public float From = 2, To = 7;
        [CustomValueDrawer("FixedSlider")] public float CustomDrawerStatic;
        [CustomValueDrawer("BoundedSlider")] public float CustomDrawerInstance = 2;
        [CustomValueDrawer("NumberAndSlider")] public float AppendRange = 2;
        [CustomValueDrawer("RowSlider")] public float[] CustomDrawerArrayNoLabel = { 3, 5, 6 };

        #if UNITY_EDITOR
        static float FixedSlider(float current, GUIContent label) =>
            UnityEditor.EditorGUILayout.Slider(label, current, 0, 10);

        float BoundedSlider(float current, GUIContent label) =>
            UnityEditor.EditorGUILayout.Slider(label, current, Mathf.Min(From, To), Mathf.Max(From, To));

        float NumberAndSlider(float current, GUIContent label)
        {
            current = UnityEditor.EditorGUILayout.FloatField(label, current);
            return RowSlider(current);
        }

        float RowSlider(float current) =>
            UnityEditor.EditorGUILayout.Slider(current, Mathf.Min(From, To), Mathf.Max(From, To));
        #endif
    }

    [HideScriptField, ExampleTab("GUIColor")]
    internal sealed class GUIColorExample : ScriptableObject
    {
        [GUIColor(.3f, .8f, .8f)] public int ColoredInt1;
        [GUIColor(.3f, .8f, .8f)] public int ColoredInt2;
        [GUIColor("#FF0000")] public int Hex1;
        [GUIColor("#FF000077")] public int Hex2;
        [GUIColor("RGB(0, 1, 0)")] public int Rgb;
        [GUIColor("RGBA(0, 1, 0, .55)")] public int Rgba;
        [GUIColor("orange")] public int NamedColors;
        [Button, ButtonGroup("Actions"), GUIColor("green")] public void Apply() => NamedColors++;
        [Button, ButtonGroup("Actions"), GUIColor(1f, .5f, .3f)] public void Cancel() => NamedColors = 0;
        public Color Tint = Color.green;
        [Button, GUIColor(nameof(Tint))] public void ChangeTint() => Tint = Tint == Color.green ? Color.cyan : Color.green;
    }

    [HideScriptField, ExampleTab("Detailed Info Box")]
    internal sealed class DetailedInfoBoxExample : ScriptableObject
    {
        [DetailedInfoBox("Show the field details", "The detail panel can hold a longer explanation without taking up space when it is closed.")]
        public int Field;
    }

    [HideScriptField, ExampleTab("Type Info Box")]
    internal sealed class TypeInfoBoxExample : ScriptableObject
    {
        [Serializable, TypeInfoBox("These settings describe a single ability.")]
        public class Ability
        {
            public string Name;
            public int Cost;
        }
        public Ability MyObject = new Ability();
    }

    [HideScriptField, ExampleTab("Inspect Properties")]
    internal sealed class InspectPropertiesExample : ScriptableObject
    {
        [SerializeField] int amount;
        [ShowInInspector] public int Double { get => amount * 2; set => amount = value / 2; }
        [ShowInInspector] public bool Positive => amount > 0;
    }

    [HideScriptField, ExampleTab("Static Inspectors")]
    internal sealed class StaticInspectorsExample : ScriptableObject
    {
        [ShowInInspector] public static string SharedText { get; set; } = "Shared between instances";
        [ShowInInspector] public static int Length => SharedText?.Length ?? 0;
    }

    [HideScriptField, ExampleTab("Searchable Perks")]
    internal sealed class SearchablePerksExample : ScriptableObject
    {
        [Serializable] public struct Perk { public string Name; public int Cost; }
        [Searchable]
        public Perk[] Perks =
        {
            new Perk { Name = "Quick Step", Cost = 2 }, new Perk { Name = "Regeneration", Cost = 6 },
            new Perk { Name = "Wisdom", Cost = 3 }, new Perk { Name = "Stamina", Cost = 1 }
        };
    }

    [HideScriptField, Searchable, ExampleTab("Searchable Inspector")]
    internal sealed class SearchableInspectorExample : ScriptableObject
    {
        public float Speed = 3;
        public string Nickname = "Forest mage";
        public int Health = 10;
        [Button] public void RestoreHealth() => Health = 10;
    }

    [HideScriptField, ExampleTab("Searchable Members")]
    internal sealed class SearchableMembersExample : ScriptableObject
    {
        [Serializable] public class Settings { public string Scene = "Forest"; public int MaxPlayers = 5; }
        [Searchable] public Settings Config = new Settings();
        public bool Enabled = true;
    }
}
