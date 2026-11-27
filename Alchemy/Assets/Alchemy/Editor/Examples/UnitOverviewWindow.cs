using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Alchemy.Editor.Elements;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Alchemy.Editor.Examples
{
    public sealed class UnitOverviewWindow : EditorWindow
    {
        const string Title = "Unit Overview Window";
        const string StyleGuid = "e2edcb7d946441e0a1665b85fad2df76";
        const string PreferencesKey = "Alchemy.UnitOverview.State";
        const string NumberFormat = "0.#####";
        const int RowHeight = 25;

        [Serializable]
        sealed class CategoryState
        {
            public string category;
            public int selection;
            public double quantity = 1;
        }

        [Serializable]
        sealed class WindowState
        {
            public string category = "Distance";
            public List<CategoryState> categories = new List<CategoryState>();
        }

        sealed class UnitRow
        {
            internal UnitDefinition definition;
            internal VisualElement root, nameCell, symbolCell;
            internal TextField field;
            internal Label suffix;
        }

        [SerializeField] WindowState state;
        [SerializeField] string search = "";
        [SerializeField] bool componentCode;
        readonly List<UnitRow> rows = new List<UnitRow>();
        UnitOverviewCategory category;
        CategoryState current;
        ScrollView navigation, table, codeScroll;
        Label heading, code;
        Button mode;
        VisualElement nameHeader, symbolHeader;
        VisualElement emptyGrid, nameGuide, symbolGuide;
        ExampleSource source;

        [MenuItem("Tools/Alchemy/Unit Overview Window")]
        public static void Open()
        {
            var window = GetWindow<UnitOverviewWindow>(Title);
            window.Show();
        }

        void OnEnable()
        {
            titleContent = new GUIContent(Title);
            minSize = new Vector2(530, 355);
            if (state == null)
                state = JsonUtility.FromJson<WindowState>(EditorPrefs.GetString(PreferencesKey, "{}")) ?? new WindowState();
            state.categories ??= new List<CategoryState>();
        }

        void OnDisable()
        {
            if (state != null) EditorPrefs.SetString(PreferencesKey, JsonUtility.ToJson(state));
        }

        void CreateGUI()
        {
            var root = rootVisualElement;
            root.Clear();
            root.AddToClassList("unit-overview");
            root.EnableInClassList("dark", EditorGUIUtility.isProSkin);
            var sheet = AssetDatabase.LoadAssetAtPath<StyleSheet>(AssetDatabase.GUIDToAssetPath(StyleGuid));
            if (sheet != null && !root.styleSheets.Contains(sheet)) root.styleSheets.Add(sheet);

            var split = new TwoPaneSplitView(0, 250, TwoPaneSplitViewOrientation.Horizontal) { name = "unit-layout", viewDataKey = "unit-horizontal-split" };
            root.Add(split);
            var sidebar = new VisualElement { name = "unit-sidebar" };
            split.Add(sidebar);
            var filter = new ToolbarSearchField { name = "unit-search", value = search };
            filter.RegisterValueChangedCallback(evt => { search = evt.newValue; BuildNavigation(); });
            sidebar.Add(filter);
            navigation = new ScrollView(ScrollViewMode.Vertical) { name = "unit-navigation" };
            sidebar.Add(navigation);

            var main = new VisualElement { name = "unit-main" };
            split.Add(main);
            var header = new VisualElement { name = "unit-header" };
            main.Add(header);
            heading = new Label { name = "unit-heading" };
            header.Add(heading);
            var reset = new Button(ResetCategory) { name = "unit-reset", text = "Reset", tooltip = "Reset the value in this category" };
            var resetIcon = EditorGUIUtility.IconContent("Refresh").image as Texture2D;
            if (resetIcon != null)
                reset.Add(new Image { image = resetIcon, pickingMode = PickingMode.Ignore, name = "unit-reset-icon" });
            header.Add(reset);

            var vertical = new TwoPaneSplitView(1, 230, TwoPaneSplitViewOrientation.Vertical) { name = "unit-vertical", viewDataKey = "unit-vertical-split" };
            main.Add(vertical);
            table = new ScrollView(ScrollViewMode.Vertical) { name = "unit-rows", horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            vertical.Add(table);
            table.contentViewport.RegisterCallback<GeometryChangedEvent>(_ => LayoutEmptyGrid());

            var codePanel = new VisualElement { name = "unit-code-panel" };
            vertical.Add(codePanel);
            var toolbar = new VisualElement { name = "unit-toolbar" };
            codePanel.Add(toolbar);
            mode = new Button(() => { componentCode = !componentCode; UpdateCode(); }) { name = "unit-source-mode" };
            toolbar.Add(mode);
            toolbar.Add(new VisualElement { name = "unit-toolbar-spacer" });
            toolbar.Add(new Button(() => EditorGUIUtility.systemCopyBuffer = CurrentCode()) { name = "unit-copy", text = "Copy View" });
            toolbar.Add(new Button(() => source.SaveComponent()) { name = "unit-save", text = "Save Component Script" });
            codeScroll = new ScrollView(ScrollViewMode.VerticalAndHorizontal) { name = "unit-code-scroll" };
            codePanel.Add(codeScroll);
            code = new Label { name = "unit-code", enableRichText = true };
            codeScroll.Add(code);

            SelectCategory(UnitOverviewCategory.All.FirstOrDefault(c => c.Name == state.category) ?? UnitOverviewCategory.All[0]);
        }

        void BuildNavigation()
        {
            navigation.Clear();
            string term = search?.Trim() ?? "";
            foreach (var item in UnitOverviewCategory.All)
            {
                if (item.Name.IndexOf(term, StringComparison.OrdinalIgnoreCase) < 0) continue;
                var button = new Button(() => SelectCategory(item)) { name = "category-" + item.Name, text = item.Name };
                button.AddToClassList("unit-category");
                button.EnableInClassList("selected", item == category);
                var separator = new VisualElement { pickingMode = PickingMode.Ignore };
                separator.AddToClassList("unit-menu-rule");
                button.Add(separator);
                navigation.Add(button);
            }
        }

        void SelectCategory(UnitOverviewCategory item)
        {
            category = item;
            state.category = item.Name;
            current = state.categories.Find(s => s.category == item.Name);
            if (current == null)
            {
                current = new CategoryState { category = item.Name, selection = item.DefaultRowIndex };
                state.categories.Add(current);
            }
            if (!IsFinite(current.quantity)) current.quantity = 1;
            heading.text = item.Name;
            BuildNavigation();
            BuildTable();
            RefreshSource();
        }

        void BuildTable()
        {
            table.Clear();
            table.scrollOffset = Vector2.zero;
            rows.Clear();
            var head = new VisualElement { name = "unit-columns" };
            table.Add(head);
            nameHeader = AddHeader(head, "Name");
            AddHeader(head, "Converted").AddToClassList("unit-value-cell");
            symbolHeader = AddHeader(head, "Symbols");
            var units = category.Units.Concat(UnitRegistry.CustomUnits.Where(u => u.Dimension == category.Units[0].Dimension)).ToList();
            current.selection = Mathf.Clamp(current.selection, 0, units.Count - 1);
            foreach (var definition in units)
            {
                int index = rows.Count;
                string id = definition.Unit == Inspector.Units.Unset ? definition.DisplayName : definition.Unit.ToString();
                var row = new UnitRow { definition = definition, root = new VisualElement { name = "unit-row-" + id } };
                rows.Add(row);
                row.root.AddToClassList("unit-row");
                row.root.EnableInClassList("unit-alternating", index % 2 == 0);
                table.Add(row.root);
                row.nameCell = AddCell(row.root, "unit-name-cell");
                var label = new Button(() => { SelectRow(index); EditorGUIUtility.systemCopyBuffer = definition.DisplayName; })
                    { name = "unit-name-" + id, text = definition.DisplayName };
                label.AddToClassList("unit-name");
                row.nameCell.Add(label);

                var valueCell = AddCell(row.root, "unit-value-cell");
                row.field = new TextField { name = "unit-value-" + id, isDelayed = true };
                row.field.AddToClassList("unit-converted");
                valueCell.Add(row.field);
                row.suffix = new Label(definition.OverviewSymbol) { pickingMode = PickingMode.Ignore };
                row.suffix.AddToClassList("unit-suffix");
                row.field.Add(row.suffix);
                row.field.RegisterCallback<FocusInEvent>(_ => SelectRow(index));
                row.field.RegisterCallback<InputEvent>(_ => row.suffix.style.visibility = Visibility.Hidden);
                row.field.RegisterCallback<FocusOutEvent>(_ => row.suffix.style.visibility = Visibility.Visible);
                row.field.RegisterValueChangedCallback(evt =>
                {
                    if (definition.TryParseQuantity(evt.newValue, out double value)) SetValue(index, value);
                    else UpdateValues();
                });
                row.field.RegisterCallback<GeometryChangedEvent>(_ => PositionSuffix(row));

                row.symbolCell = AddCell(row.root, "unit-symbol-cell");
                int aliasIndex = 0;
                foreach (var alias in definition.SymbolAliases)
                {
                    var badge = new Button(() => { SelectRow(index); EditorGUIUtility.systemCopyBuffer = alias; })
                        { text = alias, name = "unit-symbol-" + id + (aliasIndex == 0 ? "" : "-" + aliasIndex) };
                    badge.AddToClassList("unit-symbol");
                    row.symbolCell.Add(badge);
                    aliasIndex++;
                }
                row.root.RegisterCallback<PointerDownEvent>(_ => SelectRow(index), TrickleDown.TrickleDown);
                row.root.EnableInClassList("selected", index == current.selection);
            }
            emptyGrid = new VisualElement { name = "unit-empty-grid", pickingMode = PickingMode.Ignore };
            table.Add(emptyGrid);
            nameGuide = new VisualElement { pickingMode = PickingMode.Ignore };
            symbolGuide = new VisualElement { pickingMode = PickingMode.Ignore };
            nameGuide.AddToClassList("unit-grid-guide");
            symbolGuide.AddToClassList("unit-grid-guide");
            emptyGrid.Add(nameGuide);
            emptyGrid.Add(symbolGuide);
            LayoutEmptyGrid();
            UpdateValues();
            head.RegisterCallback<GeometryChangedEvent>(_ => SizeColumns());
            head.schedule.Execute(SizeColumns);
        }

        void LayoutEmptyGrid()
        {
            if (emptyGrid == null || emptyGrid.parent == null) return;
            float height = Mathf.Floor(table.contentViewport.layout.height - (rows.Count + 1) * RowHeight);
            if (float.IsNaN(height)) return;
            height = Mathf.Max(0, height);
            emptyGrid.style.height = height;
            int bands = Mathf.CeilToInt(height / RowHeight);
            while (emptyGrid.childCount - 2 > bands) emptyGrid.RemoveAt(0);
            while (emptyGrid.childCount - 2 < bands)
            {
                int index = emptyGrid.childCount - 2;
                var band = new VisualElement { pickingMode = PickingMode.Ignore };
                band.style.height = RowHeight;
                band.style.flexShrink = 0;
                band.EnableInClassList("unit-alternating", (rows.Count + index) % 2 == 0);
                emptyGrid.Insert(index, band);
            }
        }

        static Label AddHeader(VisualElement parent, string text)
        {
            var label = new Label(text);
            label.AddToClassList("unit-column");
            parent.Add(label);
            return label;
        }

        static VisualElement AddCell(VisualElement parent, string className)
        {
            var cell = new VisualElement();
            cell.AddToClassList("unit-cell");
            cell.AddToClassList(className);
            parent.Add(cell);
            return cell;
        }

        void SizeColumns()
        {
            if (heading.panel == null || rows.Count == 0 || table.contentViewport.layout.width <= 0) return;
            var measure = (Label)nameHeader;
            float Width(string s) => measure.MeasureTextSize(s, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined).x;
            float nameWidth = 61, symbolWidth = 78;
            foreach (var row in rows)
            {
                nameWidth = Mathf.Max(nameWidth, Width(row.definition.DisplayName) + 24);
                symbolWidth = Mathf.Max(symbolWidth, row.definition.SymbolAliases.Sum(s => Width(s) + 25) + 10);
            }
            float available = table.contentViewport.layout.width;
            nameWidth = Mathf.Min(nameWidth, available * .42f);
            symbolWidth = Mathf.Min(symbolWidth, available * .34f);
            nameHeader.style.width = Mathf.Round(nameWidth);
            symbolHeader.style.width = Mathf.Round(symbolWidth);
            nameGuide.style.left = Mathf.Round(nameWidth) - 1;
            symbolGuide.style.right = Mathf.Round(symbolWidth);
            foreach (var row in rows)
            {
                row.nameCell.style.width = nameHeader.style.width;
                row.symbolCell.style.width = symbolHeader.style.width;
            }
        }
        void SelectRow(int index)
        {
            if (current.selection == index) return;
            rows[current.selection].root.RemoveFromClassList("selected");
            current.selection = index;
            rows[index].root.AddToClassList("selected");
            RefreshSource();
        }

        void SetValue(int index, double value)
        {
            SelectRow(index);
            var first = rows[0].definition;
            double quantity = rows[index].definition.ConvertTo(value, first);
            if (!IsFinite(quantity) || rows.Any(r => !IsFinite(first.ConvertTo(quantity, r.definition))))
            {
                UpdateValues();
                return;
            }
            current.quantity = quantity;
            UpdateValues();
        }

        static bool IsFinite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);

        void ResetCategory()
        {
            current.quantity = 1;
            UpdateValues();
        }

        void UpdateValues()
        {
            for (int i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                double value = rows[0].definition.ConvertTo(current.quantity, row.definition);
                row.field.SetValueWithoutNotify(value.ToString(NumberFormat, CultureInfo.InvariantCulture));
                row.suffix.style.visibility = Visibility.Visible;
                PositionSuffix(row);
            }
        }

        static void PositionSuffix(UnitRow row)
        {
            if (row.suffix.panel == null) return;
            float width = row.suffix.MeasureTextSize(row.field.value,
                0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined).x;
            row.suffix.style.left = width + 7;
        }

        void RefreshSource()
        {
            source = UnitOverviewSource.Create(rows[current.selection].definition, rows.Select(row => row.definition));
            UpdateCode();
        }

        string CurrentCode() => componentCode ? source.Component : source.Body;

        void UpdateCode()
        {
            mode.text = componentCode ? "View Shortened Code" : "View Component Code";
            code.text = ExampleSource.Highlight(CurrentCode(), EditorGUIUtility.isProSkin);
            codeScroll.scrollOffset = Vector2.zero;
        }

    }
}
