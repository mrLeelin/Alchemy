using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Alchemy.Inspector;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Alchemy.Editor.Elements
{
    internal sealed class EnumValueElement : BaseField<Enum>, IValueDropdownLabel
    {
        readonly ValueDropdownBinding binding;
        readonly List<Choice> choices = new();
        readonly bool flags;
        readonly bool unsigned;
        readonly Button selector;
        readonly VisualElement controls;

        sealed class Choice
        {
            public Enum Value;
            public ulong Bits;
            public string Label;
            public ToolbarToggle Toggle;
        }

        public static bool IsRequested(MemberInfo member)
        {
            var type = member is FieldInfo field ? field.FieldType : (member as PropertyInfo)?.PropertyType;
            return type?.IsEnum == true && (member.IsDefined(typeof(EnumToggleButtonsAttribute), true) || member.IsDefined(typeof(EnumPagingAttribute), true));
        }

        public EnumValueElement(ValueDropdownBinding binding, string label) : this(binding, label, new VisualElement()) { }

        EnumValueElement(ValueDropdownBinding binding, string label, VisualElement controls) : base(label, controls)
        {
            this.controls = controls;
            this.binding = binding;
            var type = binding.ValueType;
            flags = type.IsDefined(typeof(FlagsAttribute), false);
            unsigned = Enum.GetUnderlyingType(type) == typeof(ulong);
            AddToClassList("unity-base-field__aligned");
            controls.style.flexDirection = FlexDirection.Row;
            controls.style.flexWrap = Wrap.Wrap;
            var distinct = new HashSet<ulong>();
            foreach (var field in type.GetFields(BindingFlags.Static | BindingFlags.Public))
            {
                if (field.IsDefined(typeof(ObsoleteAttribute), false) || field.IsDefined(typeof(HideInInspector), false)) continue;
                var value = (Enum)field.GetValue(null);
                var bits = Bits(value);
                if (!distinct.Add(bits)) continue;
                choices.Add(new Choice
                {
                    Value = value,
                    Bits = bits,
                    Label = field.GetCustomAttribute<InspectorNameAttribute>()?.displayName ?? ObjectNames.NicifyVariableName(field.Name)
                });
            }

            if (binding.Member.IsDefined(typeof(EnumToggleButtonsAttribute), true))
            {
                foreach (var choice in choices)
                {
                    var toggle = new ToolbarToggle { text = choice.Label, name = choice.Value.ToString() };
                    toggle.style.flexGrow = 1;
                    toggle.RegisterValueChangedCallback(_ => SelectValue(choice.Value));
                    choice.Toggle = toggle;
                    controls.Add(toggle);
                }
            }
            else
            {
                controls.Add(new Button(() => Step(-1)) { text = "◀", tooltip = "Previous value" });
                selector = new Button(OpenSelector) { tooltip = "Select enum value", style = { flexGrow = 1 } };
                controls.Add(selector);
                controls.Add(new Button(() => Step(1)) { text = "▶", tooltip = "Next value" });
            }

            ValueDropdownGUI.StyleLabel(this, binding.Member);
            binding.Track(this);
            binding.Changed += Refresh;
            RegisterCallback<AttachToPanelEvent>(_ => Refresh());
            // Reflected properties can change without a SerializedProperty notification, including on Undo.
            if (binding.SerializedObject == null) schedule.Execute(Refresh).Every(200);
            Refresh();
        }

        string IValueDropdownLabel.Label { get => label; set => label = value; }

        ulong Bits(object value) => unsigned ? Convert.ToUInt64(value) : unchecked((ulong)Convert.ToInt64(value));

        bool IsSelected(ulong current, ulong option) =>
            flags && option != 0 ? (current & option) == option : current == option;

        void Refresh()
        {
            controls.SetEnabled(choices.Count != 0 && binding.CanWrite);
            var first = (Enum)binding.Read(0);
            SetValueWithoutNotify(first);
            if (selector != null)
            {
                var current = choices.Find(choice => choice.Bits == Bits(first));
                selector.text = binding.IsMixed(-1) ? "—" : current?.Label ?? first.ToString();
                return;
            }

            foreach (var choice in choices)
            {
                var selected = IsSelected(Bits(first), choice.Bits);
                bool mixed = false;
                for (int i = 1; i < binding.TargetCount && !mixed; i++)
                    mixed = IsSelected(Bits(binding.Read(i)), choice.Bits) != selected;
                choice.Toggle.SetValueWithoutNotify(selected);
                choice.Toggle.showMixedValue = mixed;
            }
        }

        void OpenSelector()
        {
            if (!enabledInHierarchy || !binding.CanWrite) return;
            var menu = new GenericMenu();
            foreach (var choice in choices)
            {
                bool selected = AllSelected(choice);
                menu.AddItem(new GUIContent(choice.Label), selected, () => SelectValue(choice.Value));
            }
            menu.DropDown(selector.worldBound);
        }

        bool AllSelected(Choice choice)
        {
            for (int i = 0; i < binding.TargetCount; i++)
                if (!IsSelected(Bits(binding.Read(i)), choice.Bits)) return false;
            return true;
        }

        internal void SelectValue(Enum value)
        {
            if (!enabledInHierarchy || !binding.CanWrite) return;
            binding.Flush();
            var choice = choices.Find(candidate => candidate.Bits == Bits(value));
            if (choice == null) return;
            bool remove = flags && AllSelected(choice);
            var values = new object[binding.TargetCount];
            for (int i = 0; i < values.Length; i++)
            {
                if (!flags || choice.Bits == 0) values[i] = choice.Value;
                else
                {
                    var current = Bits(binding.Read(i));
                    values[i] = Enum.ToObject(binding.ValueType, remove ? current & ~choice.Bits : current | choice.Bits);
                }
            }
            binding.Set(-1, values);
        }

        internal void Step(int direction)
        {
            if (!enabledInHierarchy || !binding.CanWrite || choices.Count == 0) return;
            binding.Flush();
            var index = binding.IsMixed(-1) ? -1 : choices.FindIndex(choice => choice.Bits == Bits(binding.Read(0)));
            if (index < 0) index = direction > 0 ? 0 : choices.Count - 1;
            else index = (index + direction + choices.Count) % choices.Count;
            var choice = choices[index];
            binding.Set(-1, Enumerable.Repeat<object>(choice.Value, binding.TargetCount).ToArray());
        }
    }
}
