using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using Alchemy.Editor.Elements;
using Alchemy.Editor.Examples;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Alchemy.Tests.EditorUI.EditMode
{
    public class TableInspectorTest
    {
        sealed class Preview : EditorWindow { }

        [UnityTest]
        public IEnumerator ExpandedTableAndMatrixPaintInAnInspectorWindow()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                Assert.Ignore("This test opens an editor window and requires a graphics device.");
            var tableHost = ScriptableObject.CreateInstance<TableListExample>();
            var matrixHost = ScriptableObject.CreateInstance<TableMatrixExample>();
            var tableEditor = UnityEditor.Editor.CreateEditor(tableHost, typeof(ExamplePreviewEditor));
            var matrixEditor = UnityEditor.Editor.CreateEditor(matrixHost, typeof(ExamplePreviewEditor));
            var window = ScriptableObject.CreateInstance<Preview>();
            try
            {
                window.position = new Rect(75, 75, 700, 640);
                window.Show();
                window.rootVisualElement.Add(new InspectorElement(tableEditor));
                window.rootVisualElement.Add(new InspectorElement(matrixEditor));
                for (int i = 0; i < 4; i++) { window.Repaint(); yield return null; }
                Assert.That(window.rootVisualElement.Query<TableListField>().ToList().Count, Is.EqualTo(4));
                Assert.That(window.rootVisualElement.Query<TableMatrixField>().ToList().Count, Is.EqualTo(2));
                Assert.That(matrixHost.SquareCelledMatrix[0, 0], Is.EqualTo(Texture2D.whiteTexture));
            }
            finally
            {
                window.Close();
                Object.DestroyImmediate(tableEditor); Object.DestroyImmediate(matrixEditor);
                Object.DestroyImmediate(tableHost); Object.DestroyImmediate(matrixHost);
            }
        }

        [Test]
        public void HiddenColumnIsOmittedOnlyInsideTable()
        {
            var host = ScriptableObject.CreateInstance<HiddenColumnExample>();
            try
            {
                using var serialized = new SerializedObject(host);
                var list = serialized.FindProperty("Table");
                var member = typeof(HiddenColumnExample).GetField("Table");
                var field = new AlchemyPropertyField(list, member.FieldType);
                var table = field.Q<TableListField>();
                Assert.That(table, Is.Not.Null);
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                typeof(TableListField).GetMethod("GetColumns", flags).Invoke(table, new object[] { list.GetArrayElementAtIndex(0) });
                var columns = (IEnumerable)typeof(TableListField).GetField("columns", flags).GetValue(table);
                var names = columns.Cast<object>().Select(c => (string)c.GetType().GetField("Name").GetValue(c)).ToArray();
                Assert.That(names, Is.EqualTo(new[] { "Name", "Quantity" }));
                Assert.That(serialized.FindProperty("Item.InternalId").intValue, Is.EqualTo(9));
            }
            finally { Object.DestroyImmediate(host); }
        }

        [Test]
        public void MatrixGalleryHasAllThreeOriginalTabsAndExportsItsSerializedBacking()
        {
            var page = AttributeExampleCatalog.GetPages().Single(p => p.Name == "Table Matrix");
            var names = page.Examples.Select(t => t.GetCustomAttribute<ExampleTabAttribute>().Title);
            Assert.That(names, Is.EqualTo(new[] { "Table Matrix", "Table Matrix Title", "Transpose" }));
            foreach (var example in page.Examples)
            {
                Assert.That(ExampleSource.For(example).Component, Does.Contain("SerializableMatrix<").And.Contain("MonoBehaviour"));
            }
        }

        [Test]
        public void ReflectedMatrixCellPersistsAndUndoWorksWithBothOrientations()
        {
            var host = ScriptableObject.CreateInstance<TransposedMatrixExample>();
            try
            {
                var field = new ReflectionField(host, typeof(TransposedMatrixExample).GetProperty("Transposed"));
                var matrix = field.Q<TableMatrixField>();
                Assert.That(matrix, Is.Not.Null);
                var data = host.Transposed;
                data[4, 1] = true;
                typeof(TableMatrixField).GetMethod("Commit", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(matrix, new object[] { data });
                Assert.That(host.CustomCellDrawing[4, 1], Is.True);
                using var serialized = new SerializedObject(host);
                Assert.That(serialized.FindProperty("switches.cells.Array.data[9]").boolValue, Is.True);
                var saved = EditorJsonUtility.ToJson(host);
                var copy = ScriptableObject.CreateInstance<TransposedMatrixExample>();
                try
                {
                    EditorJsonUtility.FromJsonOverwrite(saved, copy);
                    Assert.That(copy.Transposed[4, 1], Is.True);
                    Assert.That(copy.Transposed.GetLength(0), Is.EqualTo(5));
                }
                finally { Object.DestroyImmediate(copy); }
                Undo.FlushUndoRecordObjects();
                Undo.PerformUndo();
                Assert.That(host.Transposed[4, 1], Is.False);
            }
            finally { Undo.ClearUndo(host); Object.DestroyImmediate(host); }
        }

        [Test]
        public void StructuralMatrixEditsKeepOtherCellsInOriginalOrder()
        {
            var src = new int[,] { { 1, 2 }, { 3, 4 }, { 5, 6 } };
            var inserted = (int[,])TableMatrixField.ChangeAxis(src, 0, 1, 1);
            Assert.That(inserted[1, 0], Is.Zero);
            Assert.That(inserted[2, 1], Is.EqualTo(4));
            var moved = (int[,])TableMatrixField.ChangeAxis(src, 0, 2, 0, 0);
            Assert.That(moved, Is.EqualTo(new int[,] { { 5, 6 }, { 1, 2 }, { 3, 4 } }));
            var removed = (int[,])TableMatrixField.ChangeAxis(src, 1, 0, -1);
            Assert.That(removed, Is.EqualTo(new int[,] { { 2 }, { 4 }, { 6 } }));
        }
    }
}
