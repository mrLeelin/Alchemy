using System;
using System.Collections.Generic;
using Alchemy.Inspector;
using UnityEngine;

namespace Alchemy.Editor.Examples
{
    [HideScriptField, ExampleTab("Table Column Width")]
    internal sealed class TableWidthExample : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            [TableColumnWidth(52, Resizable = false)] public Texture2D Icon;
            [TableColumnWidth(110)] public string Name;
            public int Value;
        }

        [TableList] public List<Entry> List = new()
        {
            new Entry { Name = "Coal", Value = 2 }, new Entry { Name = "Quartz", Value = 4 },
            new Entry { Name = "Flint", Value = 1 }
        };
    }

    [HideScriptField, ExampleTab("Hide In Tables")]
    internal sealed class HiddenColumnExample : ScriptableObject
    {
        [Serializable]
        public class Record
        {
            public string Name = "Key";
            [HideInTables] public int InternalId = 9;
            public int Quantity = 2;
        }

        public Record Item = new();
        [TableList] public Record[] Table = { new Record(), new Record(), new Record() };
    }

    [HideScriptField, ExampleTab("Table List")]
    internal sealed class TableListExample : ScriptableObject
    {
        [Serializable]
        public class Item
        {
            [TableColumnWidth(60)] public Texture2D Icon;
            [TextArea] public string Description = "Supply crate";
            [VerticalGroup("Combined Column")] public int A;
            [VerticalGroup("Combined Column")] public int B;
            [VerticalGroup("Combined Column")] public int C;
            [Button, VerticalGroup("Actions")] public void Increment() => A++;
            [Button, VerticalGroup("Actions")] public void ResetValues() => A = B = C = 0;
        }

        [TableList(ShowIndexLabels = true)]
        public List<Item> TableListWithIndexLabels = new() { new Item(), new Item() };

        [TableList(DrawScrollView = true, MaxScrollViewHeight = 200, MinScrollViewHeight = 100)]
        public Item[] MinMaxScrollViewTable = { new Item(), new Item() };

        [TableList(AlwaysExpanded = true)]
        public Item[] AlwaysExpandedTable = { new Item(), new Item() };

        [TableList(ShowPaging = true, NumberOfItemsPerPage = 1)]
        public Item[] TableWithPaging = { new Item(), new Item() };
    }

    [HideScriptField, ExampleTab("Table Matrix", Instructions =
        "Drag an index to reorder its row or column. Right-click an index to insert or remove one. The asset fields persist through the serialized backing matrices.")]
    internal sealed class TableMatrixExample : ScriptableObject
    {
        [SerializeField, HideInInspector] SerializableMatrix<Texture2D> tiles = new(8, 4);
        [SerializeField, HideInInspector] SerializableMatrix<Mesh> meshes = new(3, 2);
        [SerializeField, HideInInspector] bool initialized;

        void OnEnable()
        {
            if (initialized) return;
            var textures = tiles.ToArray();
            textures[0, 0] = Texture2D.whiteTexture;
            textures[1, 1] = Texture2D.grayTexture;
            textures[4, 0] = Texture2D.blackTexture;
            tiles.SetArray(textures);
            var shapes = meshes.ToArray();
            shapes[0, 0] = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            shapes[2, 1] = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            meshes.SetArray(shapes);
            initialized = true;
        }

        [ShowInInspector, TableMatrix(HorizontalTitle = "Square Celled Matrix", SquareCells = true)]
        public Texture2D[,] SquareCelledMatrix { get => tiles.ToArray(); set => tiles.SetArray(value); }

        [ShowInInspector, TableMatrix(SquareCells = true)]
        public Mesh[,] PrefabMatrix { get => meshes.ToArray(); set => meshes.SetArray(value); }
    }

    [HideScriptField, ExampleTab("Table Matrix Title")]
    internal sealed class TitledMatrixExample : ScriptableObject
    {
        public enum Message { Info, Warning, Error }
        [SerializeField, HideInInspector] SerializableMatrix<int> numbers = new(3, 2);
        [SerializeField, HideInInspector] SerializableMatrix<Message> messages = new(4, 2);

        [ShowInInspector, TableMatrix(IsReadOnly = true, HorizontalTitle = "Column", VerticalTitle = "Row")]
        public int[,] ReadOnlyMatrix { get => numbers.ToArray(); set => numbers.SetArray(value); }

        [ShowInInspector, TableMatrix(HorizontalTitle = "Messages", VerticalTitle = "Category", Labels = nameof(IndexLabel))]
        public Message[,] LabeledMatrix { get => messages.ToArray(); set => messages.SetArray(value); }

        (string, LabelDirection) IndexLabel(Message[,] cells, TableAxis axis, int index) =>
            (axis == TableAxis.X ? ((char)('A' + index)).ToString() : (index + 1).ToString(), LabelDirection.LeftToRight);
    }

    [HideScriptField, ExampleTab("Transpose")]
    internal sealed class TransposedMatrixExample : ScriptableObject
    {
        [SerializeField, HideInInspector] SerializableMatrix<bool> switches = new(5, 3);

        [ShowInInspector, TableMatrix(SquareCells = true, DrawElementMethod = nameof(DrawSwitch))]
        public bool[,] CustomCellDrawing { get => switches.ToArray(); set => switches.SetArray(value); }

        [ShowInInspector, TableMatrix(SquareCells = true, Transpose = true, DrawElementMethod = nameof(DrawSwitch))]
        public bool[,] Transposed { get => switches.ToArray(); set => switches.SetArray(value); }

        bool DrawSwitch(Rect rect, bool value)
        {
#if UNITY_EDITOR
            UnityEditor.EditorGUI.DrawRect(rect, value ? Color.green : Color.gray);
            if (Event.current.type == EventType.MouseDown && Event.current.button == 0 && rect.Contains(Event.current.mousePosition))
            {
                Event.current.Use();
                return !value;
            }
#endif
            return value;
        }
    }
}
