using System;
using System.Linq;
using Alchemy.Editor;
using Alchemy.Editor.Elements;
using Alchemy.Inspector;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Alchemy.Tests.EditorUI.EditMode
{
    public class EnumControlsTest
    {
        public enum Mode { First = -4, [InspectorName("Second option")] Second = 2, Third = 15 }

        [Flags]
        public enum Access { None = 0, Read = 1, Write = 2, ReadWrite = Read | Write, Other = 8, All = -1 }

        [Flags]
        public enum Wide : ulong { None = 0, Low = 1, High = 1UL << 63 }

        class Host : ScriptableObject
        {
            [EnumToggleButtons] public Mode mode;
            [EnumPaging] public Mode pager;
            [EnumToggleButtons] public Access access;
            public Mode plainMode;

            // Unity only serializes enums up to 32 bits. Store wider flags as an integer
            // and use the reflected enum property to edit them in the inspector.
            [SerializeField] ulong wideAccessBits;
            [ShowInInspector, EnumToggleButtons]
            public Wide WideAccess { get => (Wide)wideAccessBits; set => wideAccessBits = (ulong)value; }
            [ShowInInspector, EnumToggleButtons] public Mode ReadOnly => Mode.First;
            [ShowInInspector, EnumPaging] public Mode Edited { get => mode; set { mode = value; Changes++; } }
            [NonSerialized, ShowInInspector, EnumPaging, OnValueChanged(nameof(Changed))] public Mode fieldWithCallback;
            public int Changes;
            void Changed(Mode _) => Changes++;
        }

        Host first;
        Host second;
        SerializedObject serialized;

        [SetUp]
        public void SetUp()
        {
            first = ScriptableObject.CreateInstance<Host>();
            second = ScriptableObject.CreateInstance<Host>();
            serialized = new SerializedObject(new UnityEngine.Object[] { first, second });
        }

        [TearDown]
        public void TearDown()
        {
            serialized.Dispose();
            Undo.ClearUndo(first);
            Undo.ClearUndo(second);
            UnityEngine.Object.DestroyImmediate(first);
            UnityEngine.Object.DestroyImmediate(second);
        }

        EnumValueElement SerializedField(string name)
        {
            var field = new AlchemyPropertyField(serialized.FindProperty(name), typeof(Host).GetField(name).FieldType);
            return (EnumValueElement)field.FieldElement;
        }

        EnumValueElement Reflected(string name) => new ReflectionField(first, typeof(Host).GetMember(name).Single()).Q<EnumValueElement>();

        [Test]
        public void ButtonsUseEnumValuesAndInspectorNamesAndLeavePlainFieldsAlone()
        {
            var field = SerializedField(nameof(Host.mode));
            Assert.That(field.Query<ToolbarToggle>().ToList().Select(x => x.text), Is.EquivalentTo(new[] { "First", "Second option", "Third" }));
            field.SelectValue(Mode.Second);
            Assert.That(first.mode, Is.EqualTo(Mode.Second));
            Assert.That(second.mode, Is.EqualTo(Mode.Second));
            field.SelectValue(Mode.First);
            Assert.That(first.mode, Is.EqualTo(Mode.First));
            var plain = new AlchemyPropertyField(serialized.FindProperty(nameof(Host.plainMode)), typeof(Mode));
            Assert.That(plain.FieldElement, Is.TypeOf<PropertyField>());
        }

        [Test]
        public void MixedFlagsPreserveEachTargetsUnrelatedBitsAndSupportCompositeZeroAndUndo()
        {
            first.access = Access.Read;
            second.access = Access.Other | (Access)16;
            serialized.Update();
            var field = SerializedField(nameof(Host.access));
            Assert.That(field.Q<ToolbarToggle>("Read").showMixedValue, Is.True);
            field.SelectValue(Access.ReadWrite);
            Assert.That(first.access, Is.EqualTo(Access.ReadWrite));
            Assert.That(second.access, Is.EqualTo(Access.ReadWrite | Access.Other | (Access)16));
            field.SelectValue(Access.ReadWrite);
            Assert.That(first.access, Is.EqualTo(Access.None));
            Assert.That(second.access, Is.EqualTo(Access.Other | (Access)16));
            field.SelectValue(Access.None);
            Assert.That(second.access, Is.EqualTo(Access.None));
            Undo.PerformUndo();
            Assert.That(second.access, Is.EqualTo(Access.Other | (Access)16));
            field.SelectValue(Access.All);
            Assert.That(first.access, Is.EqualTo(Access.All));
            field.SelectValue(Access.All);
            Assert.That(first.access, Is.EqualTo(Access.None));
        }

        [Test]
        public void PagingWrapsAndResolvesAnUnknownValue()
        {
            first.pager = second.pager = (Mode)99;
            serialized.Update();
            var field = SerializedField(nameof(Host.pager));
            field.Step(-1);
            Assert.That(first.pager, Is.EqualTo(Mode.Third));
            field.Step(1);
            Assert.That(first.pager, Is.EqualTo(Mode.First));
            field.Step(1);
            Assert.That(second.pager, Is.EqualTo(Mode.Second));
        }

        [Test]
        public void ShownPropertiesUseSettersCallbacksAndGetterOnlyState()
        {
            var readOnly = Reflected(nameof(Host.ReadOnly));
            Assert.That(readOnly.Q<ToolbarToggle>().enabledInHierarchy, Is.False);
            readOnly.SelectValue(Mode.Second);
            Assert.That(first.ReadOnly, Is.EqualTo(Mode.First));
            var wide = Reflected(nameof(Host.WideAccess));
            wide.SelectValue(Wide.High);
            wide.SelectValue(Wide.Low);
            Assert.That(first.WideAccess, Is.EqualTo(Wide.High | Wide.Low));
            var pager = Reflected(nameof(Host.Edited));
            pager.Step(1);
            Assert.That(first.Changes, Is.EqualTo(1));
            Assert.That(first.mode, Is.EqualTo(Mode.First));
            Reflected(nameof(Host.fieldWithCallback)).Step(1);
            Assert.That(first.Changes, Is.EqualTo(2));
        }
    }
}
