using System.Collections;
using System.Linq;
using System.Reflection;
using Alchemy.Editor.Elements;
using Alchemy.Editor.Examples;
using Alchemy.Inspector;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Alchemy.Tests.EditorUI.EditMode
{
    public class ProgressBarTest
    {
        const string TrackName = "progress-bar-track";

        sealed class Host : ScriptableObject
        {
            [ProgressBarAttribute(-10, 10)] public int score;

            public float limit = 10;
            public float stored;
            public Color fillColor = Color.red;
            [ProgressBarAttribute(0, nameof(limit))] public float charge;

            [ShowInInspector, ProgressBarAttribute(0, nameof(limit), ColorGetter = nameof(fillColor),
                CustomValueStringGetter = nameof(FormatScore))]
            public float Score { get => stored; set => stored = value; }

            [ShowInInspector, ProgressBarAttribute(0, 10)]
            public float DoubleScore => stored * 2;

            string FormatScore(float value) => "Score " + value.ToString("0");
        }

        [Test]
        public void MultiSelectionUsesEachOwnersRangeAndRefusesAnInvalidRange()
        {
            var first = ScriptableObject.CreateInstance<Host>();
            var second = ScriptableObject.CreateInstance<Host>();
            using var serialized = new SerializedObject(new Object[] { first, second });
            try
            {
                second.limit = 40;
                var field = new AlchemyPropertyField(serialized.FindProperty(nameof(Host.charge)), typeof(float));
                var bar = field.Q<ProgressBarElement>();
                Assert.That(bar, Is.Not.Null);
                bar.SetFraction(.5);
                Assert.That(first.charge, Is.EqualTo(5));
                Assert.That(second.charge, Is.EqualTo(20));

                second.limit = -1;
                bar.SetFraction(.75);
                Assert.That(first.charge, Is.EqualTo(5), "A bad range on the second object must not partly edit the selection.");
                Assert.That(second.charge, Is.EqualTo(20));
            }
            finally
            {
                Undo.ClearUndo(first);
                Undo.ClearUndo(second);
                Object.DestroyImmediate(first);
                Object.DestroyImmediate(second);
            }
        }

        [UnityTest]
        public IEnumerator GalleryOpensEditableProgressBarsAndExportsTheirComponent()
        {
            var page = AttributeExampleCatalog.GetPages().Single(p => p.Category == "Numbers" && p.Name == "Progress Bar");
            Assert.That(page.Examples, Has.Length.EqualTo(1));
            var type = page.Examples.Single();
            Assert.That(type.GetCustomAttribute<ExampleTabAttribute>()?.Title, Is.EqualTo("Progress Bar"));
            var source = ExampleSource.For(type);
            Assert.That(source.Component, Does.Contain("MonoBehaviour").And.Contain("[ProgressBar("));
            var window = ScriptableObject.CreateInstance<AttributeExamplesWindow>();
            try
            {
                window.Show();
                var root = window.rootVisualElement;
                foreach (var wait in EditModeEditorTestUtility.WaitUntil(() => root.Q<ToolbarSearchField>() != null)) yield return wait;
                root.Q<ToolbarSearchField>().value = "Progress Bar";
                var match = root.Q("example-navigation").Query<Button>(className: "example-menu-item").ToList().Single();
                using (var submit = NavigationSubmitEvent.GetPooled())
                {
                    submit.target = match;
                    match.SendEvent(submit);
                }
                var preview = root.Q("example-preview");
                foreach (var wait in EditModeEditorTestUtility.WaitUntil(() => preview.Query<VisualElement>(name: TrackName).ToList().Count == 6)) yield return wait;
                Assert.That(root.Q<Label>("example-heading").text, Is.EqualTo("Progress Bar Attribute"));
                Assert.That(root.Q("example-code-toolbar").enabledInHierarchy, Is.True);
                Assert.That(root.Q<Label>("example-code").text, Does.Contain("Segmented"));
                var meters = preview.Query<ProgressBarElement>().ToList();
                Assert.That(meters.Count(bar => string.IsNullOrEmpty(bar.label)), Is.EqualTo(2),
                    "HideLabel must remove the label column on both the serialized bar and the computed health bar.");
            }
            finally { window.Close(); }
        }

        [UnityTest]
        public IEnumerator SerializedMultiSelectionEditsAndDragsWithinBoundsAndCanUndo()
        {
            var first = ScriptableObject.CreateInstance<Host>();
            var second = ScriptableObject.CreateInstance<Host>();
            EditorWindow window = null;
            first.score = -4;
            second.score = 3;
            using var serialized = new SerializedObject(new UnityEngine.Object[] { first, second });
            try
            {
                var field = new AlchemyPropertyField(serialized.FindProperty(nameof(Host.score)), typeof(int));
                var track = field.Q(TrackName);
                Assert.That(track, Is.Not.Null);
                window = EditModeEditorTestUtility.ShowInWindow(field);
                foreach (var wait in EditModeEditorTestUtility.WaitUntil(() => track.worldBound.width > 10)) yield return wait;

                SendPointer(track, EventType.MouseDown, .75f);
                Assert.That(first.score, Is.EqualTo(5));
                Assert.That(second.score, Is.EqualTo(5));
                SendPointer(track, EventType.MouseDrag, 1.5f);
                SendPointer(track, EventType.MouseUp, 1.5f);
                Assert.That(first.score, Is.EqualTo(10));
                Assert.That(second.score, Is.EqualTo(10));

                Undo.FlushUndoRecordObjects();
                Undo.PerformUndo();
                Assert.That(first.score, Is.EqualTo(-4));
                Assert.That(second.score, Is.EqualTo(3));
            }
            finally
            {
                if (window != null) window.Close();
                Undo.ClearUndo(first);
                Undo.ClearUndo(second);
                Object.DestroyImmediate(first);
                Object.DestroyImmediate(second);
            }
        }

        [UnityTest]
        public IEnumerator ReflectedSetterUsesLiveBoundsAndGetterOnlyValueRemainsReadOnly()
        {
            var host = ScriptableObject.CreateInstance<Host>();
            EditorWindow window = null;
            try
            {
                var writable = new ReflectionField(host, typeof(Host).GetProperty(nameof(Host.Score)));
                var readOnly = new ReflectionField(host, typeof(Host).GetProperty(nameof(Host.DoubleScore)));
                var group = new VisualElement();
                group.Add(writable);
                group.Add(readOnly);
                var track = writable.Q(TrackName);
                var readOnlyTrack = readOnly.Q(TrackName);
                Assert.That(track, Is.Not.Null);
                Assert.That(readOnlyTrack, Is.Not.Null);
                window = EditModeEditorTestUtility.ShowInWindow(group);
                foreach (var wait in EditModeEditorTestUtility.WaitUntil(() => track.worldBound.width > 10)) yield return wait;

                host.limit = 16;
                host.stored = 2;
                host.fillColor = Color.cyan;
                foreach (var wait in EditModeEditorTestUtility.WaitUntil(() => writable.Query<Label>().ToList().Any(l => l.text == "Score 2"))) yield return wait;
                Assert.That(track.Q("progress-bar-fill").style.backgroundColor.value, Is.EqualTo(Color.cyan));
                SendPointer(track, EventType.MouseDown, .5f);
                SendPointer(track, EventType.MouseUp, .5f);
                Assert.That(host.stored, Is.EqualTo(8).Within(.05f));
                Assert.That(readOnlyTrack.enabledInHierarchy, Is.False);
                SendPointer(readOnlyTrack, EventType.MouseDown, 0);
                SendPointer(readOnlyTrack, EventType.MouseUp, 0);
                Assert.That(host.stored, Is.EqualTo(8).Within(.05f));

                Undo.FlushUndoRecordObjects();
                Undo.PerformUndo();
                Assert.That(host.stored, Is.EqualTo(2));
            }
            finally
            {
                if (window != null) window.Close();
                Undo.ClearUndo(host);
                Object.DestroyImmediate(host);
            }
        }

        static void SendPointer(VisualElement target, EventType type, float fraction)
        {
            Rect rect = target.worldBound;
            var input = new Event
            {
                type = type,
                button = 0,
                mousePosition = new Vector2(rect.xMin + rect.width * fraction, rect.center.y)
            };
            using EventBase pointer = type == EventType.MouseDown ? PointerDownEvent.GetPooled(input) :
                type == EventType.MouseUp ? PointerUpEvent.GetPooled(input) : PointerMoveEvent.GetPooled(input);
            pointer.target = target;
            target.SendEvent(pointer);
        }
    }
}
