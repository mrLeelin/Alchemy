using System.Collections;
using System.Linq;
using Alchemy.Editor;
using Alchemy.Editor.Examples;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Alchemy.Tests.EditorUI.EditMode
{
    public class GroupAndInlineControlsTest
    {
        [UnityTest]
        public IEnumerator FoldoutCaptionTracksItsSourceAndResponsiveButtonsWrapWhenNarrow()
        {
            var groups = ScriptableObject.CreateInstance<FoldoutExample>();
            var buttons = ScriptableObject.CreateInstance<ResponsiveButtonsExample>();
            using var groupObject = new SerializedObject(groups);
            using var buttonObject = new SerializedObject(buttons);
            var root = new VisualElement();
            var narrow = new VisualElement { style = { width = 120 } };
            InspectorHelper.BuildElements(groupObject, root, groups, n => groupObject.FindProperty(n));
            InspectorHelper.BuildElements(buttonObject, narrow, buttons, n => buttonObject.FindProperty(n));
            root.Add(narrow);
            var window = EditModeEditorTestUtility.ShowInWindow(root);
            try
            {
                groups.GroupTitle = "Changed title";
                foreach (var step in EditModeEditorTestUtility.WaitUntil(() => root.Query<Label>().ToList().Any(l => l.text == groups.GroupTitle))) yield return step;
                var wide = narrow.Query<Button>().ToList().Single(b => b.text == "Choose the longest option");
                var small = narrow.Query<Button>().ToList().Single(b => b.text == "ShortAction");
                foreach (var step in EditModeEditorTestUtility.WaitUntil(() => small.worldBound.y > wide.worldBound.y + 2)) yield return step;
            }
            finally { window.Close(); Object.DestroyImmediate(buttons); Object.DestroyImmediate(groups); }
        }

        [UnityTest]
        public IEnumerator HidingAGroupHidesItsNestedBoxAndShowingItRestoresBothFields()
        {
            var host = ScriptableObject.CreateInstance<ShowGroupExample>();
            using var so = new SerializedObject(host);
            var root = new VisualElement();
            InspectorHelper.BuildElements(so, root, host, n => so.FindProperty(n));
            root.Bind(so);
            var box = root.Query<Label>().ToList().Single(l => l.text == "Shown Box").parent;
            var group = box.parent;
            var window = EditModeEditorTestUtility.ShowInWindow(root);
            try
            {
                Assert.That(box.Query<PropertyField>().ToList().Count, Is.EqualTo(2));
                host.Toggle = false;
                foreach (var step in EditModeEditorTestUtility.WaitUntil(() => group.style.display.value == DisplayStyle.None)) yield return step;
                host.Toggle = true;
                foreach (var step in EditModeEditorTestUtility.WaitUntil(() => group.style.display.value == DisplayStyle.Flex)) yield return step;
            }
            finally { window.Close(); Object.DestroyImmediate(host); }
        }

        [UnityTest]
        public IEnumerator ToggleGroupHeaderEditsTheSerializedBooleanAndLocksTheContent()
        {
            var host = ScriptableObject.CreateInstance<ToggleSectionsExample>();
            using var so = new SerializedObject(host);
            var root = new VisualElement();
            InspectorHelper.BuildElements(so, root, host, n => so.FindProperty(n));
            root.Bind(so);
            var window = EditModeEditorTestUtility.ShowInWindow(root);
            try
            {
                var group = root.Query<Foldout>().ToList().First(f => f.text == "Audio Settings");
                var toggle = group.Q<Toggle>("group-enabled");
                foreach (var step in EditModeEditorTestUtility.WaitUntil(() => toggle.value)) yield return step;
                toggle.value = false;
                foreach (var step in EditModeEditorTestUtility.WaitUntil(() => !host.Audio && !group.contentContainer.enabledSelf)) yield return step;
                Assert.That(group.contentContainer.Query<PropertyField>().ToList().Count, Is.EqualTo(1));
            }
            finally { window.Close(); Object.DestroyImmediate(host); }
        }

        [UnityTest]
        public IEnumerator InlineConditionsFollowTheActualAncestorInspector()
        {
            var host = ScriptableObject.CreateInstance<InlineContextExample>();
            using var so = new SerializedObject(host);
            using var nested = new SerializedObject(host.InlineObject);
            var both = new VisualElement();
            var inline = new VisualElement();
            var standalone = new VisualElement();
            both.Add(inline);
            both.Add(standalone);
            InspectorHelper.BuildElements(so, inline, host, n => so.FindProperty(n));
            InspectorHelper.BuildElements(nested, standalone, host.InlineObject, n => nested.FindProperty(n));
            var window = EditModeEditorTestUtility.ShowInWindow(both);
            try
            {
                yield return null;
                var inside = inline.Query<VisualElement>("inline-editor-condition").ToList();
                var outside = standalone.Query<VisualElement>("inline-editor-condition").ToList();
                Assert.That(inside.Count, Is.EqualTo(3));
                Assert.That(outside.Count, Is.EqualTo(3));
                VisualElement Row(VisualElement container, string member) => container.Query<VisualElement>("inline-editor-condition").ToList()
                    .Single(element => element.Q<PropertyField>().bindingPath == member);
                Assert.That(Row(inline, "OnlyInline").style.display.value, Is.EqualTo(DisplayStyle.Flex));
                Assert.That(Row(standalone, "OnlyInline").style.display.value, Is.EqualTo(DisplayStyle.None));
                Assert.That(Row(inline, "OnlyStandalone").style.display.value, Is.EqualTo(DisplayStyle.None));
                Assert.That(Row(standalone, "OnlyStandalone").style.display.value, Is.EqualTo(DisplayStyle.Flex));
                Assert.That(Row(inline, "LockedInline").enabledSelf, Is.False);
                Assert.That(Row(standalone, "LockedInline").enabledSelf, Is.True);
            }
            finally { window.Close(); Object.DestroyImmediate(host); }
        }

        [UnityTest]
        public IEnumerator ChainedInlineActionsExecuteAndUndoChangesOnTheEditedObject()
        {
            var host = ScriptableObject.CreateInstance<InlineActionsExample>();
            using var so = new SerializedObject(host);
            var root = new VisualElement();
            InspectorHelper.BuildElements(so, root, host, n => so.FindProperty(n));
            var window = EditModeEditorTestUtility.ShowInWindow(root);
            try
            {
                yield return null;
                var buttons = root.Query<Button>().ToList();
                var increment = buttons.First(x => x.text == "A");
                var reset = buttons.Single(x => x.text == "Custom Button Name");
                void Click(Button button)
                {
                    using var evt = NavigationSubmitEvent.GetPooled();
                    evt.target = button;
                    button.SendEvent(evt);
                }
                Click(increment);
                Assert.That(host.ChainedButtons, Is.EqualTo(1));
                Undo.FlushUndoRecordObjects();
                Undo.IncrementCurrentGroup();
                Click(reset);
                Assert.That(host.ChainedButtons, Is.Zero);
                Undo.FlushUndoRecordObjects();
                Undo.PerformUndo();
                Assert.That(host.ChainedButtons, Is.EqualTo(1));
            }
            finally { window.Close(); Undo.ClearUndo(host); Object.DestroyImmediate(host); }
        }
    }
}
