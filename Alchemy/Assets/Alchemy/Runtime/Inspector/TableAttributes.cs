using System;
using UnityEngine;

namespace Alchemy.Inspector
{
    /// <summary>Draws serialized list entries in editable columns.</summary>
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class TableListAttribute : Attribute
    {
        public int NumberOfItemsPerPage = 15;
        public bool IsReadOnly;
        public int DefaultMinColumnWidth = 40;
        public bool ShowIndexLabels;
        public bool DrawScrollView = true;
        public int MinScrollViewHeight;
        public int MaxScrollViewHeight = 360;
        public bool AlwaysExpanded;
        public bool HideToolbar;
        public int CellPadding = 2;
        public bool ShowPaging { get; set; }
        public int ScrollViewHeight { get => MaxScrollViewHeight; set => MinScrollViewHeight = MaxScrollViewHeight = value; }
    }

    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Method)]
    public sealed class TableColumnWidthAttribute : Attribute
    {
        public int Width;
        public bool Resizable;
        public TableColumnWidthAttribute(int width, bool resizable = true) { Width = width; Resizable = resizable; }
    }

    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Method)]
    public sealed class HideInTablesAttribute : Attribute { }

    /// <summary>Edits a rectangular array with the first index across and the second index down.</summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
    public sealed class TableMatrixAttribute : Attribute
    {
        public string HorizontalTitle;
        public string VerticalTitle;
        public int RowHeight = 24;
        public bool SquareCells;
        public bool Transpose;
        public bool HideColumnIndices;
        public bool HideRowIndices;
        public bool IsReadOnly;
        public string DrawElementMethod;
        public bool ResizableColumns = true;
        public bool RespectIndentLevel = true;
        public string Labels;
    }

    public enum TableAxis { X, Y }
    public enum LabelDirection { LeftToRight, TopToBottom, BottomToTop }

    /// <summary>A Unity-serializable backing store for a rectangular array property.</summary>
    [Serializable]
    public sealed class SerializableMatrix<T>
    {
        [SerializeField] int width;
        [SerializeField] int height;
        [SerializeField] T[] cells = Array.Empty<T>();

        public SerializableMatrix(int width, int height)
        {
            if (width < 0 || height < 0) throw new ArgumentOutOfRangeException();
            this.width = width;
            this.height = height;
            cells = new T[checked(width * height)];
        }

        public T[,] ToArray()
        {
            var result = new T[width, height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    result[x, y] = cells[y * width + x];
            return result;
        }

        public void SetArray(T[,] value)
        {
            if (value == null) throw new ArgumentNullException(nameof(value));
            width = value.GetLength(0);
            height = value.GetLength(1);
            cells = new T[value.Length];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    cells[y * width + x] = value[x, y];
        }
    }
}
