using System;
using System.Collections;
using System.Collections.Generic;
using Alchemy.Inspector;
using UnityEngine;
using UnityEngine.Assertions;
using UnityEngine.UIElements;

namespace Alchemy.Editor.Elements
{
    /// <summary>
    /// Visual Element that draws an IList
    /// </summary>
    public sealed class ListField : VisualElement
    {
        sealed class Item : VisualElement
        {
            public int index;
        }

        public ListField(IList target, string label) : this(target, label, null) { }

        internal ListField(IList target, string label, ListViewSettingsAttribute settings)
        {
            Assert.IsNotNull(target);
            if (target is Array array)
            {
                this.array = array;
                arrayElementType = array.GetType().GetElementType();
                var listType = typeof(List<>).MakeGenericType(arrayElementType);
                list = (IList)Activator.CreateInstance(listType);
                foreach (var item in array) list.Add(item);
            }
            else
            {
                list = target;
            }

            listView = GUIHelper.CreateDefaultListView(label);
            var drawer = settings as ListDrawerSettingsAttribute;
            if (settings != null)
            {
                GUIHelper.ApplyListViewSettings(listView, settings);
                listView.showAddRemoveFooter = settings.ShowAddRemoveFooter;
                listView.showBoundCollectionSize = drawer == null && settings.ShowFoldoutHeader && settings.ShowBoundCollectionSize;
            }
            GUIHelper.ApplyListDrawerControls(listView, drawer, nativeFooter: true);
            countLabel = GUIHelper.CreateListDrawerHeader(listView, drawer);
            if (countLabel != null) countLabel.text = list.Count.ToString();
            listView.makeItem = () => new Item();
            listView.bindItem = (element, index) =>
            {
                ((Item)element).index = index;

                var value = list[index];
                var listType = list.GetType();
                var valueType = value != null ? value.GetType() : listType.IsGenericType ? listType.GenericTypeArguments[0] : typeof(object);
                var elementLabel = GUIHelper.GetListElementLabel(value, drawer?.ListElementLabelName, "Element " + index);
                var fieldElement = new GenericField(value, valueType, elementLabel);
                element.Add(fieldElement);
                if (drawer?.ShowIndexLabels == true) GUIHelper.ShowListIndex(element, index);

                fieldElement.OnValueChanged += x =>
                {
                    var itemIndex = ((Item)element).index;
                    list[itemIndex] = x;
                    NotifyOnElementChanged(itemIndex, x);
                    if (!string.IsNullOrEmpty(drawer?.ListElementLabelName))
                        listView.RefreshItem(itemIndex);
                };
            };
            listView.unbindItem = (element, index) =>
            {
                element.Clear();
            };
            listView.itemsSource = list;
            listView.itemIndexChanged += (prevIndex, index) =>
            {
                NotifyOnValueChanged();
            };
            listView.itemsAdded += indexes => NotifyOnValueChanged();
            listView.itemsRemoved += indexes =>
            {
                if (arrayElementType == null) listView.schedule.Execute(NotifyOnValueChanged);
                else NotifyOnItemsRemoved(indexes);
            };

            var title = listView.Q<Foldout>()?.Q<Label>();
            if (title != null) title.style.unityFontStyleAndWeight = FontStyle.Bold;
            Add(listView);
        }

        readonly IList list;
        readonly ListView listView;
        readonly Label countLabel;
        readonly Type arrayElementType;
        Array array;

        public event Action<object> OnValueChanged;

        void NotifyOnElementChanged(int index, object value)
        {
            if (arrayElementType == null)
            {
                OnValueChanged?.Invoke(list);
                return;
            }

            // Length is unchanged, so callers still receive this array instance.
            if (array.Length == list.Count)
            {
                array.SetValue(value, index);
                OnValueChanged?.Invoke(array);
                return;
            }

            NotifyOnValueChanged();
        }

        void NotifyOnValueChanged()
        {
            if (countLabel != null) countLabel.text = list.Count.ToString();
            if (arrayElementType == null)
            {
                OnValueChanged?.Invoke(list);
                return;
            }

            if (array.Length != list.Count)
            {
                array = Array.CreateInstance(arrayElementType, list.Count);
            }
            list.CopyTo(array, 0);
            OnValueChanged?.Invoke(array);
        }

        void NotifyOnItemsRemoved(IEnumerable<int> indexes)
        {
            var removedIndexes = new HashSet<int>(indexes);
            array = Array.CreateInstance(arrayElementType, list.Count - removedIndexes.Count);
            if (countLabel != null) countLabel.text = array.Length.ToString();
            var destinationIndex = 0;
            for (var i = 0; i < list.Count; i++)
            {
                if (removedIndexes.Contains(i)) continue;
                array.SetValue(list[i], destinationIndex++);
            }
            OnValueChanged?.Invoke(array);
        }
    }
}
