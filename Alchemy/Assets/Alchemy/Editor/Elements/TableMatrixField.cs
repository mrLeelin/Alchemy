using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Alchemy.Inspector;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Alchemy.Editor.Elements
{
    internal sealed class TableMatrixField : VisualElement
    {
        readonly object owner;
        readonly Type cellType;
        readonly Func<Array> read;
        readonly Action<Array> write;
        readonly Action beforeWrite, afterWrite;
        readonly TableMatrixAttribute settings;
        readonly MethodInfo cellMethod;
        readonly MethodInfo labelMethod;
        readonly Dictionary<int, float> columnWidths = new();
        readonly IMGUIContainer view;
        readonly string label;
        Vector2 scroll;
        int dragAxis = -1, dragIndex, dragControl;
        int resizingColumn = -1;
        float resizeStart, previousWidth;

        internal static bool TryCreate(object owner, MemberInfo member, Action beforeWrite, Action afterWrite, out VisualElement result)
        {
            result = null;
            var settings = member.GetCustomAttribute<TableMatrixAttribute>();
            if (settings == null) return false;
            Type type;
            Func<Array> read;
            Action<Array> write = null;
            if (member is FieldInfo field)
            {
                type = field.FieldType; read = () => field.GetValue(owner) as Array;
                if (!field.IsInitOnly) write = a => field.SetValue(owner, a);
            }
            else if (member is PropertyInfo prop && prop.CanRead && prop.GetIndexParameters().Length == 0)
            {
                type = prop.PropertyType; read = () => prop.GetValue(owner) as Array;
                if (prop.CanWrite) write = a => prop.SetValue(owner, a);
            }
            else return false;
            if (!type.IsArray || type.GetArrayRank() != 2) return false;
            result = new TableMatrixField(owner, member, type.GetElementType(), read, write, beforeWrite, afterWrite, settings);
            return true;
        }

        TableMatrixField(object owner, MemberInfo member, Type cellType, Func<Array> read, Action<Array> write,
            Action beforeWrite, Action afterWrite, TableMatrixAttribute settings)
        {
            this.owner = owner; this.cellType = cellType; this.read = read; this.write = write;
            this.beforeWrite = beforeWrite; this.afterWrite = afterWrite; this.settings = settings;
            label = ObjectNames.NicifyVariableName(member.Name);
            if (!string.IsNullOrEmpty(settings.DrawElementMethod))
                cellMethod = ReflectionHelper.GetAllMethodsIncludingBaseNonPublic(owner?.GetType() ?? member.DeclaringType)
                    .FirstOrDefault(m => m.Name == settings.DrawElementMethod && m.ReturnType == cellType &&
                        m.GetParameters().Select(p => p.ParameterType).SequenceEqual(new[] { typeof(Rect), cellType }));
            if (!string.IsNullOrEmpty(settings.Labels))
                labelMethod = ReflectionHelper.GetAllMethodsIncludingBaseNonPublic(owner?.GetType() ?? member.DeclaringType)
                    .FirstOrDefault(m => m.Name == settings.Labels && m.ReturnType == typeof(ValueTuple<string, LabelDirection>) &&
                        m.GetParameters().Select(p => p.ParameterType).SequenceEqual(new[] { cellType.MakeArrayType(2), typeof(TableAxis), typeof(int) }));
            view = new IMGUIContainer(Draw);
            Add(view);
            RegisterCallback<AttachToPanelEvent>(_ => Undo.undoRedoPerformed += Repaint);
            RegisterCallback<DetachFromPanelEvent>(_ => Undo.undoRedoPerformed -= Repaint);
        }

        void Repaint() => view.MarkDirtyRepaint();

        void Draw()
        {
            var array = read();
            if (array == null)
            {
                if (write != null && !settings.IsReadOnly && GUILayout.Button("Create " + label))
                    Commit(Array.CreateInstance(cellType, 1, 1));
                return;
            }
            if (!string.IsNullOrEmpty(settings.DrawElementMethod) && cellMethod == null)
            {
                EditorGUILayout.HelpBox($"Expected {cellType.Name} {settings.DrawElementMethod}(Rect, {cellType.Name}).", MessageType.Error);
                return;
            }
            if (!string.IsNullOrEmpty(settings.Labels) && labelMethod == null)
            {
                EditorGUILayout.HelpBox($"Expected (string, LabelDirection) {settings.Labels}({cellType.Name}[,], TableAxis, int).", MessageType.Error);
                return;
            }
            int horizontal = settings.Transpose ? 1 : 0, vertical = 1 - horizontal;
            int columns = array.GetLength(horizontal), rows = array.GetLength(vertical);
            bool canResize = !settings.IsReadOnly && write != null;
            bool canEdit = write != null || ReferenceEquals(array, read());
            GUILayout.Label(settings.HorizontalTitle ?? label, EditorStyles.centeredGreyMiniLabel);
            if (!string.IsNullOrEmpty(settings.VerticalTitle)) GUILayout.Label(settings.VerticalTitle, EditorStyles.miniBoldLabel);
            if (columns == 0 || rows == 0)
            {
                if (canResize && GUILayout.Button($"Add {(columns == 0 ? "column" : "row")} ({columns} × {rows})"))
                    Commit(ChangeAxis(array, columns == 0 ? horizontal : vertical, 0, 1));
                return;
            }
            float gutter = settings.HideRowIndices ? 0 : 28;
            float indent = settings.RespectIndentLevel ? EditorGUI.indentLevel * 15 : 0;
            float available = layout.width;
            if (!(available > gutter)) available = 320;
            float width = Math.Max(40, (available - gutter - 18) / columns);
            var offsets = new float[columns + 1];
            for (int x = 0; x < columns; x++)
                offsets[x + 1] = offsets[x] + (columnWidths.TryGetValue(x, out var custom) ? custom : width);
            float height = settings.SquareCells ? width : Math.Max(16, settings.RowHeight);
            float header = settings.HideColumnIndices ? 0 : EditorGUIUtility.singleLineHeight + 2;
            float totalHeight = header + rows * height;
            float viewportHeight = Math.Min(450, totalHeight + 19);
            using (var viewport = new EditorGUILayout.ScrollViewScope(scroll, GUILayout.Height(viewportHeight)))
            {
                scroll = viewport.scrollPosition;
                var rect = GUILayoutUtility.GetRect(indent + gutter + offsets[columns], totalHeight, GUILayout.ExpandWidth(false));
                rect.xMin += indent;
                if (header > 0)
                    for (int x = 0; x < columns; x++)
                    {
                        var head = new Rect(rect.x + gutter + offsets[x], rect.y, offsets[x + 1] - offsets[x], header);
                        if (settings.ResizableColumns) ResizeColumn(head, x);
                        AxisHeader(head, array, horizontal, x, canResize);
                    }
                for (int y = 0; y < rows; y++)
                {
                    float top = rect.y + header + y * height;
                    if (gutter > 0) AxisHeader(new Rect(rect.x, top, gutter, height), array, vertical, y, canResize);
                    // Keep repaint work proportional to visible cells in large matrices.
                    if (top - rect.y + height < scroll.y || top - rect.y > scroll.y + viewportHeight) continue;
                    for (int x = 0; x < columns; x++)
                    {
                        if (gutter + offsets[x + 1] < scroll.x || gutter + offsets[x] > scroll.x + available) continue;
                        var cell = new Rect(rect.x + gutter + offsets[x], top, offsets[x + 1] - offsets[x], height);
                        int a = settings.Transpose ? y : x, b = settings.Transpose ? x : y;
                        using (new EditorGUI.DisabledScope(!canEdit))
                        {
                            EditorGUI.BeginChangeCheck();
                            var old = array.GetValue(a, b);
                            var value = DrawCell(cell, old);
                            if (EditorGUI.EndChangeCheck() || !Equals(old, value))
                            {
                                if (canEdit && !Equals(old, value))
                                {
                                    var changed = (Array)array.Clone();
                                    changed.SetValue(value, a, b);
                                    Commit(changed);
                                    array = changed;
                                }
                            }
                        }
                    }
                }
                if (Event.current.rawType == EventType.MouseUp && dragAxis != -1)
                {
                    float relativeX = Event.current.mousePosition.x - rect.x - gutter;
                    int target = dragAxis == horizontal ? Array.FindLastIndex(offsets, offset => offset <= relativeX) :
                        Mathf.FloorToInt((Event.current.mousePosition.y - rect.y - header) / height);
                    target = Mathf.Clamp(target, 0, array.GetLength(dragAxis) - 1);
                    if (target != dragIndex) Commit(ChangeAxis(array, dragAxis, dragIndex, 0, target));
                    if (GUIUtility.hotControl == dragControl) GUIUtility.hotControl = 0;
                    dragAxis = -1;
                    Event.current.Use();
                }
            }
        }

        object DrawCell(Rect rect, object old)
        {
            GUI.Box(rect, GUIContent.none);
            rect = new Rect(rect.x + 1, rect.y + 1, Math.Max(1, rect.width - 2), Math.Max(1, rect.height - 2));
            if (cellMethod != null) return cellMethod.Invoke(cellMethod.IsStatic ? null : owner, new[] { (object)rect, old });
            if (typeof(Object).IsAssignableFrom(cellType))
            {
                if (rect.height >= 32 && Event.current.type == EventType.Repaint && old is Object asset)
                {
                    var preview = AssetPreview.GetAssetPreview(asset) ?? AssetPreview.GetMiniThumbnail(asset);
                    if (preview) GUI.DrawTexture(rect, preview, ScaleMode.ScaleToFit);
                }
                if (rect.height >= 32) { rect.y = rect.yMax - 16; rect.height = 16; }
                return EditorGUI.ObjectField(rect, (Object)old, cellType, owner is Component);
            }
            if (cellType == typeof(bool)) return EditorGUI.Toggle(rect, (bool)old);
            if (cellType == typeof(int)) return EditorGUI.IntField(rect, (int)old);
            if (cellType == typeof(float)) return EditorGUI.FloatField(rect, (float)old);
            if (cellType == typeof(double)) return EditorGUI.DoubleField(rect, (double)old);
            if (cellType == typeof(string)) return EditorGUI.TextField(rect, (string)old ?? "");
            if (cellType == typeof(Color)) return EditorGUI.ColorField(rect, (Color)old);
            if (cellType.IsEnum) return EditorGUI.EnumPopup(rect, (Enum)old);
            EditorGUI.LabelField(rect, new GUIContent(old?.ToString() ?? "Null", "Supply DrawElementMethod to edit this element type."));
            return old;
        }

        void ResizeColumn(Rect header, int column)
        {
            var handle = new Rect(header.xMax - 4, header.y, 4, header.height);
            EditorGUIUtility.AddCursorRect(handle, MouseCursor.ResizeHorizontal);
            var evt = Event.current;
            int id = GUIUtility.GetControlID(FocusType.Passive);
            switch (evt.GetTypeForControl(id))
            {
                case EventType.MouseDown when evt.button == 0 && handle.Contains(evt.mousePosition):
                    GUIUtility.hotControl = id; resizingColumn = column;
                    resizeStart = evt.mousePosition.x; previousWidth = header.width; evt.Use(); break;
                case EventType.MouseDrag when GUIUtility.hotControl == id && resizingColumn == column:
                    columnWidths[column] = Math.Max(18, previousWidth + evt.mousePosition.x - resizeStart);
                    evt.Use(); Repaint(); break;
                case EventType.MouseUp when GUIUtility.hotControl == id:
                    GUIUtility.hotControl = 0; resizingColumn = -1; evt.Use(); break;
            }
        }

        void AxisHeader(Rect rect, Array array, int axis, int index, bool canResize)
        {
            var text = labelMethod == null ? (index.ToString(), LabelDirection.LeftToRight) :
                ((string, LabelDirection))labelMethod.Invoke(labelMethod.IsStatic ? null : owner, new object[] { array, (TableAxis)axis, index });
            GUI.Box(rect, GUIContent.none, EditorStyles.toolbarButton);
            var matrix = GUI.matrix;
            if (text.Item2 != LabelDirection.LeftToRight)
            {
                GUIUtility.RotateAroundPivot(text.Item2 == LabelDirection.TopToBottom ? 90 : -90, rect.center);
                var center = rect.center;
                var rotated = new Rect(0, 0, rect.height, rect.width) { center = center };
                GUI.Label(rotated, text.Item1, EditorStyles.centeredGreyMiniLabel);
                GUI.matrix = matrix;
            }
            else GUI.Label(rect, text.Item1, EditorStyles.centeredGreyMiniLabel);
            if (!canResize) return;
            Event evt = Event.current;
            int id = GUIUtility.GetControlID(FocusType.Passive);
            if (!rect.Contains(evt.mousePosition)) return;
            if (evt.type == EventType.MouseDown && evt.button == 0)
            {
                GUIUtility.hotControl = dragControl = id; dragAxis = axis; dragIndex = index; evt.Use();
            }
            else if (evt.type == EventType.ContextClick)
            {
                var menu = new GenericMenu();
                void Change(int position, int delta)
                {
                    var current = read();
                    if (current != null && position >= 0 && position < current.GetLength(axis) + (delta > 0 ? 1 : 0))
                        Commit(ChangeAxis(current, axis, position, delta));
                }
                menu.AddItem(new GUIContent("Insert before"), false, () => Change(index, 1));
                menu.AddItem(new GUIContent("Insert after"), false, () => Change(index + 1, 1));
                menu.AddItem(new GUIContent("Remove"), false, () => Change(index, -1));
                menu.ShowAsContext(); evt.Use();
            }
        }

        internal static Array ChangeAxis(Array source, int axis, int index, int delta, int destination = 0)
        {
            int w = source.GetLength(0), h = source.GetLength(1);
            var result = Array.CreateInstance(source.GetType().GetElementType(), w + (axis == 0 ? delta : 0), h + (axis == 1 ? delta : 0));
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = axis == 0 ? x : y;
                    if (delta < 0 && i == index) continue;
                    int mapped = i;
                    if (delta != 0 && i >= index) mapped += delta;
                    if (delta == 0)
                    {
                        if (i == index) mapped = destination;
                        else if (i > index && i <= destination) mapped--;
                        else if (i < index && i >= destination) mapped++;
                    }
                    result.SetValue(source.GetValue(x, y), axis == 0 ? mapped : x, axis == 1 ? mapped : y);
                }
            return result;
        }

        void Commit(Array replacement)
        {
            beforeWrite?.Invoke();
            if (owner is Object obj) Undo.RegisterCompleteObjectUndo(obj, "Edit " + label);
            if (write != null) write(replacement);
            else Array.Copy(replacement, read(), replacement.Length);
            if (owner is Object changed)
            {
                EditorUtility.SetDirty(changed);
                if (PrefabUtility.IsPartOfPrefabInstance(changed)) PrefabUtility.RecordPrefabInstancePropertyModifications(changed);
            }
            afterWrite?.Invoke();
            Repaint();
        }
    }
}
