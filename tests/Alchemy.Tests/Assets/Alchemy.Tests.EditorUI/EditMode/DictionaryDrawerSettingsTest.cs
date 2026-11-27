using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Alchemy.Editor.Elements;
using Alchemy.Inspector;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Alchemy.Tests.EditorUI.EditMode
{
    public class DictionaryDrawerSettingsTest
    {
        sealed class ReflectedHost
        {
            [ShowInInspector, DictionaryDrawerSettings(KeyLabel = "Item", ValueLabel = "Weight", KeyColumnWidth = 82)]
            public Dictionary<string, int> Weights { get; } = new(StringComparer.OrdinalIgnoreCase) { { "First", 1 }, { "Other", 2 } };

            [ShowInInspector, DictionaryDrawerSettings]
            public Dictionary<string, int> Computed => new(Weights);
        }

        [Test]
        public void OneLine_UsesColumnLabelsAndWidthAndEditsThroughOriginalComparer()
        {
            var host = new ReflectedHost();
            var view = new ReflectionField(host, typeof(ReflectedHost).GetProperty(nameof(ReflectedHost.Weights)));
            var header = view.Q("dictionary-column-labels");
            Assert.That(header.Query<Label>().ToList().Select(label => label.text), Is.EqualTo(new[] { "Item", "Weight" }));
            Assert.That(header[0].style.width.value.value, Is.EqualTo(82));

            var row = view.Q<DictionaryField.Item>();
            Commit(row.Q("dictionary-key").Q<GenericField>(), "other");
            Assert.That(host.Weights, Has.Count.EqualTo(2));
            Assert.That(host.Weights["First"], Is.EqualTo(1));
            Commit(row.Q("dictionary-key").Q<GenericField>(), "Updated");
            Assert.That(host.Weights.ContainsKey("First"), Is.False);
            Commit(row.Q<GenericField>("dictionary-value"), 47);
            Assert.That(host.Weights["UPDATED"], Is.EqualTo(47));

            row.OnClose();
            Assert.That(host.Weights.Keys, Is.EquivalentTo(new[] { "Other" }));
        }

        [TestCase(DictionaryDisplayOptions.CollapsedFoldout, false)]
        [TestCase(DictionaryDisplayOptions.ExpandedFoldout, true)]
        public void EntryFoldout_UsesKeyAsHeader(DictionaryDisplayOptions mode, bool expanded)
        {
            var view = new DictionaryField(new Dictionary<string, int> { { "Iron", 12 } }, "Inventory",
                new DictionaryDrawerSettingsAttribute { DisplayMode = mode, ValueLabel = "Quantity" });
            var foldout = view.Q<DictionaryField.Item>().Q<Foldout>();
            Assert.That(foldout.text, Is.EqualTo("Iron"));
            Assert.That(foldout.value, Is.EqualTo(expanded));
            Assert.That(foldout.Q<IntegerField>().label, Is.EqualTo("Quantity"));
        }

        [UnityTest]
        public IEnumerator Foldout_RemembersEachKeyWhenTheDictionaryIsRebuilt()
        {
            var values = new Dictionary<string, int> { { "Iron", 12 }, { "Ore", 4 } };
            var view = new DictionaryField(values, "Inventory", new DictionaryDrawerSettingsAttribute { DisplayMode = DictionaryDisplayOptions.CollapsedFoldout });
            var window = EditModeEditorTestUtility.ShowInWindow(view);
            try
            {
                yield return null;
                var first = view.Q<DictionaryField.Item>().Q<Foldout>();
                first.value = true;
                view.Rebuild();
                var foldouts = view.Query<DictionaryField.Item>().ToList().Select(row => row.Q<Foldout>()).ToArray();
                Assert.That(foldouts.Select(foldout => foldout.value), Is.EqualTo(new[] { true, false }));
            }
            finally { window.Close(); }
        }

        [Test]
        public void FixedKeys_HidesAddRemoveDisablesKeysAndKeepsValuesEditable()
        {
            var values = new Dictionary<string, int> { { "Iron", 12 } };
            var view = new DictionaryField(values, "Inventory", new DictionaryDrawerSettingsAttribute { IsReadOnly = true });
            var row = view.Q<DictionaryField.Item>();
            Assert.That(row.Q("dictionary-key").enabledSelf, Is.False);
            Assert.That(row.Q<Button>("dictionary-remove"), Is.Null);
            Assert.That(view.Query<Button>().ToList().Any(button => button.text == "+ Add"), Is.False);
            Commit(row.Q<GenericField>("dictionary-value"), 42);
            Assert.That(values["Iron"], Is.EqualTo(42));
        }

        [Test]
        public void ComputedGetter_DoesNotOfferEditingADiscardedCopy()
        {
            var view = new ReflectionField(new ReflectedHost(), typeof(ReflectedHost).GetProperty(nameof(ReflectedHost.Computed)));
            Assert.That(view.Q<DictionaryField>().enabledSelf, Is.False);
        }

        [Test]
        public void CallbackBackedDictionary_UndoAndRedoRestoreExistingUnityFields()
        {
            var host = ScriptableObject.CreateInstance<NativeHost>();
            try
            {
                host.Counts.Add("Iron", 12);
                host.Counts.OnBeforeSerialize();
                using var serialized = new SerializedObject(host);
                var property = serialized.FindProperty(nameof(NativeHost.Counts));
                Assert.That(property, Is.Not.Null);
                var inspector = new AlchemyPropertyField(property, typeof(StringCounts));
                var row = inspector.Q<DictionaryField.Item>();
                Assert.That(row, Is.Not.Null);
                Undo.IncrementCurrentGroup();
                Commit(row.Q<GenericField>("dictionary-value"), 43);
                Assert.That(host.Counts["Iron"], Is.EqualTo(43));
                serialized.Update();
                Assert.That(property.FindPropertyRelative("values").GetArrayElementAtIndex(0).intValue, Is.EqualTo(43));
                Undo.FlushUndoRecordObjects();
                Undo.PerformUndo();
                Assert.That(host.Counts["Iron"], Is.EqualTo(12));
                Undo.PerformRedo();
                Assert.That(host.Counts["Iron"], Is.EqualTo(43));
            }
            finally
            {
                Undo.ClearUndo(host);
                UnityEngine.Object.DestroyImmediate(host);
            }
        }

#if ALCHEMY_SUPPORT_SERIALIZATION
        [Test]
        public void GeneratedDictionary_SavesAndLoadsTheEditedValue()
        {
            string path = AssetDatabase.GenerateUniqueAssetPath("Assets/__AlchemyDictionaryInspectorTest.asset");
            var host = ScriptableObject.CreateInstance<DictionaryInspectorSerializationHost>();
            try
            {
                host.counts.Add("Iron", 12);
                AssetDatabase.CreateAsset(host, path);
                var view = new ReflectionField(host, typeof(DictionaryInspectorSerializationHost).GetField(nameof(host.counts)));
                var row = view.Q<DictionaryField.Item>();
                Assert.That(row, Is.Not.Null);
                Commit(row.Q<GenericField>("dictionary-value"), 43);
                AssetDatabase.SaveAssetIfDirty(host);
                Resources.UnloadAsset(host);
                var reloaded = AssetDatabase.LoadAssetAtPath<DictionaryInspectorSerializationHost>(path);
                Assert.That(reloaded.counts["Iron"], Is.EqualTo(43));
            }
            finally { AssetDatabase.DeleteAsset(path); }
        }
#endif

        static void Commit(GenericField field, object value)
        {
            // GenericField delivers a delayed edit on focus loss; exercise that write without a focused EditorWindow.
            var changed = typeof(GenericField).GetField(nameof(GenericField.OnValueChanged), BindingFlags.Instance | BindingFlags.NonPublic);
            ((Action<object>)changed.GetValue(field))(value);
        }

        sealed class NativeHost : ScriptableObject
        {
            [DictionaryDrawerSettings] public StringCounts Counts = new();
        }

        [Serializable]
        public sealed class StringCounts : Dictionary<string, int>, ISerializationCallbackReceiver
        {
            [SerializeField] List<string> keys = new();
            [SerializeField] List<int> values = new();

            public void OnBeforeSerialize()
            {
                keys.Clear();
                values.Clear();
                foreach (var entry in this) { keys.Add(entry.Key); values.Add(entry.Value); }
            }

            public void OnAfterDeserialize()
            {
                Clear();
                for (int i = 0; i < Math.Min(keys.Count, values.Count); i++) this[keys[i]] = values[i];
            }
        }
    }
}
