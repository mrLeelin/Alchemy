using System;

namespace Alchemy.Inspector
{
    /// <summary>Controls list and one-dimensional array editing in the Inspector.</summary>
    /// <alchemy-attr-category>General</alchemy-attr-category>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
    public sealed class ListDrawerSettingsAttribute : ListViewSettingsAttribute
    {
        bool? defaultExpandedState;
        bool? paging;
        int? itemsPerPage;

        /// <summary>Limits visible rows to one page. Setting a page size also opts into paging unless explicitly disabled.</summary>
        public bool ShowPaging { get => paging ?? itemsPerPage.HasValue; set => paging = value; }
        public bool PagingHasValue => paging.HasValue;
        public int NumberOfItemsPerPage { get => itemsPerPage ?? 15; set => itemsPerPage = Math.Max(1, value); }
        public bool NumberOfItemsPerPageHasValue => itemsPerPage.HasValue;

        public bool DraggableItems { get => Reorderable; set => Reorderable = value; }
        public bool ShowFoldout { get => ShowFoldoutHeader; set => ShowFoldoutHeader = value; }

        /// <summary>Always shows the rows and omits the foldout when true.</summary>
        public bool Expanded { get => !ShowFoldout; set => ShowFoldout = !value; }

        /// <summary>Initial state of the foldout each time the collection Inspector is created.</summary>
        public bool DefaultExpandedState { get => defaultExpandedState ?? false; set => defaultExpandedState = value; }
        public bool DefaultExpandedStateHasValue => defaultExpandedState.HasValue;

        /// <summary>Prevents resizing or reordering. Existing row values remain editable.</summary>
        public bool IsReadOnly { get; set; }
        public bool HideAddButton { get; set; }
        public bool HideRemoveButton { get; set; }
        public bool ShowItemCount { get; set; } = true;
        public bool ShowIndexLabels { get; set; }

        /// <summary>Name of a field, readable property, or parameterless method on each element to use as its label.</summary>
        public string ListElementLabelName { get; set; }
    }
}
