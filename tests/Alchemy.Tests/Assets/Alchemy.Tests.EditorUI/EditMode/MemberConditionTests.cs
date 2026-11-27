using System;
using System.Collections;
using Alchemy.Editor;
using Alchemy.Inspector;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Alchemy.Tests.EditorUI.EditMode
{
    public class MemberConditionTests
    {
        enum Mode { Off, Active }

        [Serializable]
        struct Nested
        {
            public Mode mode;
            [ShowIf(nameof(mode), Mode.Active, animate: false)] public int value;
        }

        class NestedHost : ScriptableObject
        {
            public Nested[] values;
        }

        class BaseOwner
        {
            static Mode StaticMode => Mode.Active;
            protected string message => "non-null";
        }

        class Owner : BaseOwner
        {
            public Mode mode;
            public bool ready = true;
            public UnityEngine.Object reference;
            new string message => null;

            Mode ReadMode() => mode;
            Mode ReadMode(int ignored) => Mode.Active;
            bool Broken() => throw new InvalidOperationException("condition failed");

            [ShowIf(nameof(mode), Mode.Active, animate: false), HideIf(nameof(ready), optionalValue: false, animate: false)]
            public int shown;

            [EnableIf("StaticMode", Mode.Active), DisableIf(nameof(ReadMode), Mode.Off)]
            public int ConditionalProperty { get; set; }

            [ShowIf(nameof(mode), Mode.Active), DisableIf(nameof(ready), optionalValue: false)]
            public void Run() { }
        }

        static VisualElement Apply(object owner, string memberName)
        {
            var parent = new VisualElement();
            var element = new VisualElement();
            parent.Add(element);
            AlchemyAttributeDrawer.ExecutePropertyDrawers(null, null, owner, typeof(Owner).GetMember(memberName)[0], element);
            return element;
        }

        [TestCase(false, false, false)]
        [TestCase(false, true, false)]
        [TestCase(true, false, false)]
        [TestCase(true, true, true)]
        public void CombinedFieldConditions_UseEnumAndBooleanValue(bool active, bool ready, bool visible)
        {
            var target = new Owner { mode = active ? Mode.Active : Mode.Off, ready = ready };
            Assert.That(Apply(target, nameof(target.shown)).style.display.value, Is.EqualTo(visible ? DisplayStyle.Flex : DisplayStyle.None));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Conditions_OnPropertyAndMethod_ResolveInheritedAndOverloadedSources(bool active)
        {
            var owner = new Owner { mode = active ? Mode.Active : Mode.Off, ready = false };
            Assert.That(Apply(owner, nameof(owner.ConditionalProperty)).enabledSelf, Is.EqualTo(active));
            var button = Apply(owner, nameof(owner.Run));
            Assert.That(button.enabledSelf, Is.False);
            Assert.That(button.style.display.value, Is.EqualTo(active ? DisplayStyle.Flex : DisplayStyle.None));
        }

        [Test]
        public void NullComparison_RespectsDerivedMemberAndDestroyedUnityObjects()
        {
            var owner = new Owner();
            AssertMatch(owner, new ShowIfAttribute("message", null), true);
            var go = new GameObject("test-condition-reference");
            try
            {
                owner.reference = go;
                AssertMatch(owner, new ShowIfAttribute(nameof(owner.reference)), true);
                AssertMatch(owner, new HideIfAttribute(nameof(owner.reference), null), false);
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
            AssertMatch(owner, new ShowIfAttribute(nameof(owner.reference)), false);
            AssertMatch(owner, new HideIfAttribute(nameof(owner.reference), null), true);
        }

        [TestCase("doesNotExist")]
        [TestCase("@this.mode == Mode.Active")]
        [TestCase("Broken")]
        public void InvalidSources_ReturnADiagnosticInsteadOfMatchingExplicitNull(string source)
        {
            bool resolved = ReflectionHelper.TryEvaluateCondition(new Owner(), new ShowIfAttribute(source, null), out bool matches, out string error);
            Assert.That(resolved, Is.False);
            Assert.That(matches, Is.False);
            Assert.That(error, Does.Contain(source));
        }

        [Test]
        public void PositionalBool_SetsVisibilityAnimation_WhileNamedOptionalValueCompares()
        {
            var owner = new Owner { ready = true };
            var simple = new ShowIfAttribute(nameof(owner.ready), false);
            Assert.That(simple.Animate, Is.False);
            AssertMatch(owner, simple, true);
            AssertMatch(owner, new ShowIfAttribute(nameof(owner.ready), optionalValue: false), false);
            AssertMatch(owner, new ShowIfAttribute(nameof(owner.ready)) { Value = false, Animate = false }, false);
        }

        [UnityTest]
        public IEnumerator NestedStructInMultiSelection_RefreshesEachCurrentOwner()
        {
            var first = ScriptableObject.CreateInstance<NestedHost>();
            var second = ScriptableObject.CreateInstance<NestedHost>();
            EditorWindow window = null;
            try
            {
                first.values = new[] { new Nested { mode = Mode.Active } };
                second.values = new[] { new Nested { mode = Mode.Off } };
                using var serialized = new SerializedObject(new UnityEngine.Object[] { first, second });
                var parent = new VisualElement();
                var element = new VisualElement();
                parent.Add(element);
                AlchemyAttributeDrawer.ExecutePropertyDrawers(serialized, serialized.FindProperty("values.Array.data[0].value"),
                    first.values[0], typeof(Nested).GetField("value"), element);
                Assert.That(element.style.display.value, Is.EqualTo(DisplayStyle.None));
                window = EditModeEditorTestUtility.ShowInWindow(parent);
                second.values[0].mode = Mode.Active;
                foreach (var wait in EditModeEditorTestUtility.WaitUntil(() => element.style.display.value == DisplayStyle.Flex)) yield return wait;
            }
            finally
            {
                if (window != null) UnityEngine.Object.DestroyImmediate(window);
                UnityEngine.Object.DestroyImmediate(first);
                UnityEngine.Object.DestroyImmediate(second);
            }
        }

        [UnityTest]
        public IEnumerator ReflectedCondition_UpdatesAttachedControlAndRestoresItsNaturalHeight()
        {
            var owner = new Owner { mode = Mode.Active };
            var element = Apply(owner, nameof(owner.Run));
            element.style.height = 30;
            EditorWindow window = EditModeEditorTestUtility.ShowInWindow(element.parent);
            try
            {
                yield return null;
                owner.mode = Mode.Off;
                foreach (var wait in EditModeEditorTestUtility.WaitUntil(() => element.style.display.value == DisplayStyle.None)) yield return wait;
                owner.mode = Mode.Active;
                // Layout can round the final animation frame to 30 before inline styles are restored.
                foreach (var wait in EditModeEditorTestUtility.WaitUntil(() =>
                    element.style.display.value == DisplayStyle.Flex && element.style.height.value.value == 30 &&
                    element.style.overflow.keyword == StyleKeyword.Null)) yield return wait;
                Assert.That(element.style.height.value.value, Is.EqualTo(30));
            }
            finally { UnityEngine.Object.DestroyImmediate(window); }
        }

        static void AssertMatch(Owner owner, MemberConditionAttribute condition, bool expected)
        {
            Assert.That(ReflectionHelper.TryEvaluateCondition(owner, condition, out bool matches, out string error), Is.True, error);
            Assert.That(matches, Is.EqualTo(expected));
        }
    }
}
