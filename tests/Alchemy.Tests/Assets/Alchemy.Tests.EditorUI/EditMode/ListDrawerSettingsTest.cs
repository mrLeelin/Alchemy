using System.Collections.Generic;
using Alchemy.Editor.Elements;
using Alchemy.Inspector;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Alchemy.Tests.EditorUI.EditMode
{
    public sealed class ListDrawerSettingsTest
    {
        sealed class Host : ScriptableObject
        {
            [ListDrawerSettings(ShowIndexLabels = true, IsReadOnly = true, DefaultExpandedState = true)]
            public int[] locked = { 1, 2 };

            [ListDrawerSettings(HideAddButton = true, Expanded = true, DraggableItems = false)]
            public List<int> entries = new() { 10 };

            [ShowInInspector, ListDrawerSettings(HideRemoveButton = true, ShowItemCount = false)]
            public List<int> Reflected { get; set; } = new() { 20 };

            [ValueDropdown(nameof(Options)), ListDrawerSettings(IsReadOnly = true)]
            public List<int> choices = new() { 1 };
            public int[] Options => new[] { 1, 2, 3 };

            [ListDrawerSettings(ShowPaging = true, NumberOfItemsPerPage = 2, ShowIndexLabels = true, Expanded = true)]
            public int[] paged = { 1, 2, 3, 4, 5 };

            [ShowInInspector, ListDrawerSettings(NumberOfItemsPerPage = 2, Expanded = true)]
            public int[] PagedProperty { get => paged; set => paged = value; }

            [ValueDropdown(nameof(Options)), ListDrawerSettings(ShowPaging = true, NumberOfItemsPerPage = 2, Expanded = true)]
            public List<int> pagedChoices = new() { 1, 2, 3, 2, 1 };
        }

        Host host;
        SerializedObject serialized;
        sealed class PagingTestWindow : EditorWindow { }

        [SetUp]
        public void SetUp()
        {
            host = ScriptableObject.CreateInstance<Host>();
            serialized = new SerializedObject(host);
        }

        [TearDown]
        public void TearDown()
        {
            serialized.Dispose();
            Object.DestroyImmediate(host);
        }

        [Test]
        public void ReadOnlyArray_DisablesStructuralControlsButKeepsRowsEditable()
        {
            using var property = serialized.FindProperty(nameof(Host.locked));
            var field = new PropertyListView(property);
            var list = field.Q<ListView>();
            Assert.That(list.reorderable, Is.False);
            Assert.That(list.showAddRemoveFooter, Is.False);
            Assert.That(list.showBoundCollectionSize, Is.False);
            Assert.That(list.Q<Foldout>().value, Is.True);
            Assert.That(list.Q<Label>("alchemy-list-item-count").text, Is.EqualTo("2"));
            var row = new VisualElement();
            list.bindItem(row, 1);
            Assert.That(row.Q<Label>("alchemy-list-row-index").text, Is.EqualTo("1"));
            Assert.That(row.Q<AlchemyPropertyField>().enabledInHierarchy, Is.True);
            list.unbindItem(row, 1);
            list.bindItem(row, 0);
            Assert.That(row.Query<Label>("alchemy-list-row-index").ToList().Count, Is.EqualTo(1));
            Assert.That(row.Q<Label>("alchemy-list-row-index").text, Is.EqualTo("0"));
            list.unbindItem(row, 0);
        }

        [Test]
        public void ExpandedList_AlwaysShowsRowsAndIndependentlyHidesAdd()
        {
            using var property = serialized.FindProperty(nameof(Host.entries));
            var list = new PropertyListView(property).Q<ListView>();
            Assert.That(list.showFoldoutHeader, Is.False);
            Assert.That(list.Q<Label>("alchemy-list-title").text, Is.EqualTo("Entries"));
            Assert.That(list.reorderable, Is.False);
            Assert.That(list.Q<Button>("unity-list-view__add-button").style.display.value, Is.EqualTo(DisplayStyle.None));
            Assert.That(list.Q<Button>("unity-list-view__remove-button").style.display.value, Is.Not.EqualTo(DisplayStyle.None));
        }

        [Test]
        public void ShownProperty_UsesSameListOptions()
        {
            var member = typeof(Host).GetProperty(nameof(Host.Reflected));
            var list = new ReflectionField(host, member).Q<ListView>();
            Assert.That(list.Q<Button>("unity-list-view__remove-button").style.display.value, Is.EqualTo(DisplayStyle.None));
            Assert.That(list.Q<Button>("unity-list-view__add-button").style.display.value, Is.Not.EqualTo(DisplayStyle.None));
            Assert.That(list.Q<Label>("alchemy-list-item-count"), Is.Null);
        }

        [Test]
        public void DropdownList_ReadOnlyHasNoPickerForAddingButKeepsElementPicker()
        {
            using var property = serialized.FindProperty(nameof(Host.choices));
            var listEditor = new AlchemyPropertyField(property, typeof(List<int>));
            var list = listEditor.Q<ListView>();
            Assert.That(list.reorderable, Is.False);
            Assert.That(listEditor.Q<ValueDropdownElement>(), Is.Null);
            var row = list.makeItem();
            list.bindItem(row, 0);
            Assert.That(row.Q<ValueDropdownElement>(), Is.Not.Null);
        }

        [Test]
        public void ElementLabel_ResolvesMemberAndFallsBackForNullOrMissing()
        {
            var item = new NamedRow();
            Assert.That(Alchemy.Editor.GUIHelper.GetListElementLabel(item, "Title", "Element 0"), Is.EqualTo("Row name"));
            Assert.That(Alchemy.Editor.GUIHelper.GetListElementLabel(item, "Missing", "Element 0"), Is.EqualTo("Element 0"));
            Assert.That(Alchemy.Editor.GUIHelper.GetListElementLabel(null, "Title", "Element 0"), Is.EqualTo("Element 0"));
        }

        [Test]
        public void SerializedPage_UsesGlobalPathsAndIndicesForMoveDeleteAndUndo()
        {
            using var property = serialized.FindProperty(nameof(Host.paged));
            var editor = new AlchemyPropertyField(property, typeof(int[])).Q<ValueDropdownCollectionElement>();
            editor.SetPage(1);
            var list = editor.Q<ListView>();
            Assert.That(list.itemsSource, Is.EqualTo(new[] { 2, 3 }));
            var row = list.makeItem();
            list.bindItem(row, 0);
            Assert.That(row.Q<Label>("alchemy-list-row-index").text, Is.EqualTo("2"));
            Assert.That(row.Q<UnityEditor.UIElements.PropertyField>().bindingPath, Is.EqualTo("paged.Array.data[2]"));
            list.unbindItem(row, 0);
            ((BaseListViewController)list.viewController).Move(0, 1);
            Assert.That(host.paged, Is.EqualTo(new[] { 1, 2, 4, 3, 5 }));
            editor.SetPage(2);
            Assert.That(list.itemsSource, Is.EqualTo(new[] { 4 }));
            list.SetSelection(0);
            editor.RemoveSelected();
            Assert.That(host.paged, Is.EqualTo(new[] { 1, 2, 4, 3 }));
            editor.SetPage(2);
            Assert.That(editor.Q<Label>("alchemy-list-page-number").text, Is.EqualTo("2 / 2"));
            Undo.PerformUndo();
            Assert.That(host.paged, Is.EqualTo(new[] { 1, 2, 4, 3, 5 }));
        }

        [Test]
        public void ReflectedPage_EditsAndUndoesTheBackingFieldOnPageTwo()
        {
            var member = typeof(Host).GetProperty(nameof(Host.PagedProperty));
            var editor = new ReflectionField(host, member).Q<ValueDropdownCollectionElement>();
            editor.SetPage(1);
            var list = editor.Q<ListView>();
            var row = list.makeItem();
            list.bindItem(row, 1);
            var window = ScriptableObject.CreateInstance<PagingTestWindow>();
            try
            {
                window.Show();
                window.rootVisualElement.Add(row);
                var nextField = new Button();
                window.rootVisualElement.Add(nextField);
                var input = row.Q<IntegerField>();
                input.Focus();
                input.value = 17;
                // Reflected fields commit pending text when the editor loses focus.
                nextField.Focus();
                Assert.That(host.paged, Is.EqualTo(new[] { 1, 2, 3, 17, 5 }));
                Undo.FlushUndoRecordObjects();
                Undo.PerformUndo();
                Assert.That(host.paged, Is.EqualTo(new[] { 1, 2, 3, 4, 5 }));
            }
            finally
            {
                list.unbindItem(row, 1);
                window.Close();
            }
        }

        [Test]
        public void DropdownPage_UsesTheGlobalIndexAndPreservesOtherPages()
        {
            using var property = serialized.FindProperty(nameof(Host.pagedChoices));
            var editor = new AlchemyPropertyField(property, typeof(List<int>)).Q<ValueDropdownCollectionElement>();
            editor.SetPage(2);
            var list = editor.Q<ListView>();
            var row = list.makeItem();
            list.bindItem(row, 0);
            Assert.That(row.Q<ValueDropdownElement>().Label, Is.EqualTo("Element 4"));
            list.SetSelection(0);
            editor.RemoveSelected();
            Assert.That(host.pagedChoices, Is.EqualTo(new[] { 1, 2, 3, 2 }));
        }

        sealed class NamedRow
        {
            string Title => "Row name";
        }
    }
}
