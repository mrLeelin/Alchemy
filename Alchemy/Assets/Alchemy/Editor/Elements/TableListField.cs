using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Alchemy.Inspector;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Alchemy.Editor.Elements
{
    internal sealed class TableListField : VisualElement, IValueDropdownLabel
    {
        sealed class Column
        {
            public string Name;
            public TableColumnWidthAttribute Width;
            public readonly List<MemberInfo> Members = new();
        }

        readonly SerializedObject owner;
        readonly string path;
        readonly Type elementType;
        readonly TableListAttribute settings;
        readonly List<Column> columns = new();
        readonly Dictionary<string, float> widths = new();
        readonly IMGUIContainer view;
        string label;
        int page;
        bool ordinaryList;
        Vector2 scroll;
        string resizing;
        float dragStart, originalWidth;

        internal TableListField(SerializedProperty list, Type type, TableListAttribute settings)
        {
            owner = list.serializedObject;
            path = list.propertyPath;
            label = list.displayName;
            elementType = type.IsArray ? type.GetElementType() : type.GetGenericArguments()[0];
            this.settings = settings;
            view = new IMGUIContainer(Draw);
            Add(view);
            this.TrackSerializedObjectValue(owner, _ => view.MarkDirtyRepaint());
        }

        string IValueDropdownLabel.Label { get => label; set { label = value; view.MarkDirtyRepaint(); } }

        void GetColumns(SerializedProperty row)
        {
            columns.Clear();
            if (row.propertyType == SerializedPropertyType.Generic || row.propertyType == SerializedPropertyType.ManagedReference)
            {
                var child = row.Copy();
                using var end = row.GetEndProperty();
                if (child.NextVisible(true))
                {
                    do
                    {
                        if (SerializedProperty.EqualContents(child, end) || child.depth != row.depth + 1) break;
                        var field = ReflectionHelper.GetField(elementType, child.name, includingBaseNonPublic: true);
                        if (field != null && !field.IsDefined(typeof(HideInTablesAttribute), true)) AddColumn(field, child.displayName);
                    }
                    while (child.NextVisible(false));
                }
                child.Dispose();
                foreach (var method in elementType.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                    if (method.IsDefined(typeof(ButtonAttribute), true) && !method.IsDefined(typeof(HideInTablesAttribute), true) &&
                        !method.ContainsGenericParameters && method.GetParameters().Length == 0 && !elementType.IsValueType)
                        AddColumn(method, ObjectNames.NicifyVariableName(method.Name));
            }
            else AddColumn(null, "Value");
        }

        void AddColumn(MemberInfo member, string title)
        {
            string name = member?.GetCustomAttribute<VerticalGroupAttribute>()?.GroupPath ?? member?.GetCustomAttribute<LabelTextAttribute>()?.Text ?? title;
            var column = columns.FirstOrDefault(c => c.Name == name);
            if (column == null) { column = new Column { Name = name }; columns.Add(column); }
            column.Width ??= member?.GetCustomAttribute<TableColumnWidthAttribute>();
            column.Members.Add(member);
        }

        void Draw()
        {
            if (!owner.targetObject) return;
            owner.UpdateIfRequiredOrScript();
            using var list = owner.FindProperty(path);
            if (list == null || !list.isArray) return;
            bool structuralEdits = !settings.IsReadOnly && !owner.isEditingMultipleObjects;
            int size = list.arraySize;
            int remove = -1;
            bool append = false;
            if (!settings.HideToolbar)
            {
                using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
                {
                    if (settings.AlwaysExpanded) GUILayout.Label(label, GUILayout.ExpandWidth(true));
                    else list.isExpanded = EditorGUILayout.Foldout(list.isExpanded, label, true);
                    GUILayout.Label(size + " items", EditorStyles.miniLabel, GUILayout.ExpandWidth(false));
                    ordinaryList = GUILayout.Toggle(ordinaryList, new GUIContent("≡", "Switch between table and rows"), EditorStyles.toolbarButton, GUILayout.Width(22));
                    if (structuralEdits) append = GUILayout.Button("+", EditorStyles.toolbarButton, GUILayout.Width(22));
                }
            }
            if (settings.AlwaysExpanded || settings.HideToolbar || list.isExpanded)
            {
                int pageSize = settings.ShowPaging ? Math.Max(1, settings.NumberOfItemsPerPage) : Math.Max(1, size);
                int pages = size == 0 ? 1 : 1 + (size - 1) / pageSize;
                page = Mathf.Clamp(page, 0, pages - 1);
                if (settings.ShowPaging && pages > 1)
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        using (new EditorGUI.DisabledScope(page == 0)) if (GUILayout.Button("‹", GUILayout.Width(24))) page--;
                        GUILayout.Label((page + 1) + " / " + pages, EditorStyles.centeredGreyMiniLabel);
                        using (new EditorGUI.DisabledScope(page + 1 >= pages)) if (GUILayout.Button("›", GUILayout.Width(24))) page++;
                    }
                }
                int start = page * pageSize, stop = start + Math.Min(pageSize, size - start);
                if (start < stop)
                {
                    GetColumns(list.GetArrayElementAtIndex(start));
                    using (var viewport = new EditorGUILayout.ScrollViewScope(scroll,
                        GUILayout.MinHeight(settings.DrawScrollView ? Mathf.Max(0, settings.MinScrollViewHeight) : 0),
                        GUILayout.MaxHeight(settings.DrawScrollView ? Mathf.Max(24, settings.MaxScrollViewHeight) : float.MaxValue),
                        GUILayout.ExpandHeight(false)))
                    {
                        scroll = viewport.scrollPosition;
                        if (!ordinaryList) DrawLine(null, -1, structuralEdits, ref remove);
                        for (int i = start; i < stop; i++)
                        {
                            var row = list.GetArrayElementAtIndex(i);
                            if (ordinaryList) EditorGUILayout.PropertyField(row, true);
                            else DrawLine(row, i, structuralEdits, ref remove);
                        }
                    }
                }
            }
            if (append) list.arraySize++;
            if (remove >= 0)
            {
                int previous = list.arraySize;
                list.DeleteArrayElementAtIndex(remove);
                if (previous == list.arraySize) list.DeleteArrayElementAtIndex(remove);
            }
            owner.ApplyModifiedProperties();
        }

        void DrawLine(SerializedProperty row, int index, bool structuralEdits, ref int remove)
        {
            float pad = Mathf.Clamp(settings.CellPadding, 0, 12);
            float h = EditorGUIUtility.singleLineHeight;
            if (row != null)
                foreach (var column in columns)
                    h = Math.Max(h, column.Members.Sum(m => CellHeight(row, m)));
            float reserved = (settings.ShowIndexLabels ? 32 : 0) + (structuralEdits ? 24 : 0);
            float fixedWidth = columns.Where(c => c.Width != null || widths.ContainsKey(c.Name)).Sum(c => ColumnWidth(c, 0));
            int flexible = columns.Count(c => c.Width == null && !widths.ContainsKey(c.Name));
            float minWidth = Math.Max(12, settings.DefaultMinColumnWidth);
            Rect rect = GUILayoutUtility.GetRect(reserved + fixedWidth + minWidth * flexible, h + pad * 2, GUILayout.ExpandWidth(true));
            GUI.Box(rect, GUIContent.none, EditorStyles.helpBox);
            float x = rect.x;
            float remaining = Math.Max(minWidth, (rect.width - reserved - fixedWidth) / Math.Max(1, flexible));
            if (settings.ShowIndexLabels)
            {
                GUI.Label(new Rect(x, rect.y, 32, rect.height), index < 0 ? "#" : index.ToString(), EditorStyles.centeredGreyMiniLabel);
                x += 32;
            }
            foreach (var column in columns)
            {
                float width = ColumnWidth(column, remaining);
                var cell = new Rect(x + pad, rect.y + pad, Math.Max(1, width - pad * 2), h);
                if (row == null)
                {
                    GUI.Label(cell, column.Name, EditorStyles.miniBoldLabel);
                    if (column.Width?.Resizable != false) ResizeHandle(new Rect(x + width - 4, rect.y, 8, rect.height), column.Name, width);
                }
                else
                {
                    foreach (var member in column.Members)
                    {
                        cell.height = CellHeight(row, member);
                        if (member is MethodInfo method)
                        {
                            using (new EditorGUI.DisabledScope(owner.isEditingMultipleObjects))
                                if (GUI.Button(cell, ObjectNames.NicifyVariableName(method.Name)))
                                {
                                    owner.ApplyModifiedProperties();
                                    Undo.RegisterCompleteObjectUndo(owner.targetObject, method.Name);
                                    method.Invoke(row.GetValue<object>(), null);
                                    EditorUtility.SetDirty(owner.targetObject);
                                    if (PrefabUtility.IsPartOfPrefabInstance(owner.targetObject)) PrefabUtility.RecordPrefabInstancePropertyModifications(owner.targetObject);
                                    owner.Update();
                                }
                        }
                        else
                        {
                            var property = member == null ? row : row.FindPropertyRelative(member.Name);
                            if (property != null) EditorGUI.PropertyField(cell, property, GUIContent.none, true);
                        }
                        cell.y += cell.height;
                    }
                }
                x += width;
            }
            if (structuralEdits && index >= 0 && GUI.Button(new Rect(x, rect.y + pad, 22, EditorGUIUtility.singleLineHeight), "×"))
                remove = index;
        }

        static float CellHeight(SerializedProperty row, MemberInfo member)
        {
            if (member is MethodInfo) return EditorGUIUtility.singleLineHeight;
            var property = member == null ? row : row.FindPropertyRelative(member.Name);
            return property == null ? EditorGUIUtility.singleLineHeight : EditorGUI.GetPropertyHeight(property, GUIContent.none, true);
        }

        float ColumnWidth(Column col, float flexibleWidth) => widths.TryGetValue(col.Name, out float width) ? width :
            col.Width != null ? Math.Max(8, col.Width.Width) : flexibleWidth;

        void ResizeHandle(Rect handle, string column, float width)
        {
            EditorGUIUtility.AddCursorRect(handle, MouseCursor.ResizeHorizontal);
            Event evt = Event.current;
            int id = GUIUtility.GetControlID(FocusType.Passive);
            switch (evt.GetTypeForControl(id))
            {
                case EventType.MouseDown when evt.button == 0 && handle.Contains(evt.mousePosition):
                    resizing = column; originalWidth = width; dragStart = evt.mousePosition.x;
                    GUIUtility.hotControl = id; evt.Use(); break;
                case EventType.MouseDrag when GUIUtility.hotControl == id && resizing == column:
                    widths[column] = Math.Max(12, originalWidth + evt.mousePosition.x - dragStart);
                    view.MarkDirtyRepaint(); evt.Use(); break;
                case EventType.MouseUp when GUIUtility.hotControl == id:
                    resizing = null; GUIUtility.hotControl = 0; evt.Use(); break;
            }
        }
    }
}
