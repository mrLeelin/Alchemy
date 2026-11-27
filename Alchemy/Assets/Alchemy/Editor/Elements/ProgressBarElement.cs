using System;
using System.Globalization;
using System.Linq;
using System.Reflection;
using Alchemy.Inspector;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Alchemy.Editor.Elements
{
    internal sealed class ProgressBarElement : BaseField<double>, IValueDropdownLabel
    {
        readonly ValueDropdownBinding valueBinding;
        readonly ProgressBarAttribute settings;
        readonly VisualElement track, fill;
        readonly Label caption, filledCaption;
        readonly Func<object, object, object> minimum, maximum, foreground, background, captionGetter;
        double segmentCount;
        int pointer = -1, undoGroup;
        static readonly Color DefaultBackground = new Color(.16f, .16f, .16f);

        internal static bool IsRequested(MemberInfo member)
        {
            if (member == null || !member.IsDefined(typeof(ProgressBarAttribute), true)) return false;
            Type type = member is FieldInfo field ? field.FieldType : (member as PropertyInfo)?.PropertyType;
            return IsNumber(type);
        }

        static bool IsNumber(Type type) => type != null && !type.IsEnum &&
            Type.GetTypeCode(type) >= TypeCode.SByte && Type.GetTypeCode(type) <= TypeCode.Decimal;

        internal ProgressBarElement(ValueDropdownBinding binding, ProgressBarAttribute settings, string label)
            : this(binding, settings, label, new VisualElement()) { }

        ProgressBarElement(ValueDropdownBinding binding, ProgressBarAttribute settings, string label, VisualElement track)
            : base(label, track)
        {
            this.track = track;
            this.settings = settings;
            valueBinding = binding;
            var ownerType = binding.Owner(0)?.GetType() ?? binding.Member.DeclaringType;
            minimum = Getter(ownerType, settings.MinGetter);
            maximum = Getter(ownerType, settings.MaxGetter);
            foreground = Getter(ownerType, settings.ColorGetter, allowColor: true);
            background = Getter(ownerType, settings.BackgroundColorGetter, allowColor: true);
            captionGetter = Getter(ownerType, settings.CustomValueStringGetter);

            track.name = "progress-bar-track";
            track.focusable = true;
            track.style.height = Math.Max(1, settings.Height);
            track.style.alignSelf = Align.Center;
            track.style.flexGrow = 1;
            track.style.overflow = Overflow.Hidden;
            track.style.paddingLeft = track.style.paddingRight = 0;
            track.style.minHeight = 0;
            track.style.borderBottomWidth = track.style.borderLeftWidth = track.style.borderRightWidth = track.style.borderTopWidth = 1;
            Color border = EditorGUIUtility.isProSkin ? new Color(.12f, .12f, .12f) : new Color(.45f, .45f, .45f);
            track.style.borderBottomColor = track.style.borderLeftColor = track.style.borderRightColor = track.style.borderTopColor = border;
            fill = new VisualElement { name = "progress-bar-fill", pickingMode = PickingMode.Ignore };
            fill.style.position = Position.Absolute;
            fill.style.left = fill.style.top = fill.style.bottom = 0;
            fill.style.overflow = Overflow.Hidden;
            caption = CreateCaption("progress-bar-value");
            filledCaption = CreateCaption("progress-bar-filled-value");
            track.Add(caption);
            track.Add(fill);
            fill.Add(filledCaption);
            if (settings.Segmented)
            {
                var dividers = new VisualElement { pickingMode = PickingMode.Ignore };
                dividers.StretchToParentSize();
                dividers.generateVisualContent += DrawDividers;
                track.Add(dividers);
            }
            track.RegisterCallback<GeometryChangedEvent>(_ => filledCaption.style.width = Mathf.Max(0, track.contentRect.width));
            track.RegisterCallback<PointerDownEvent>(OnPointerDown);
            track.RegisterCallback<PointerMoveEvent>(evt =>
            {
                if (pointer == evt.pointerId) SetFromPosition(evt.localPosition.x);
            });
            track.RegisterCallback<PointerUpEvent>(evt =>
            {
                if (pointer == evt.pointerId) track.ReleasePointer(evt.pointerId);
            });
            track.RegisterCallback<PointerCaptureOutEvent>(evt =>
            {
                if (pointer != evt.pointerId) return;
                pointer = -1;
                Undo.CollapseUndoOperations(undoGroup);
            });
            if (binding.Member.IsDefined(typeof(HideLabelAttribute), true)) this.label = string.Empty;
            else
            {
                var width = binding.Member.GetCustomAttribute<LabelWidthAttribute>();
                labelElement.style.minWidth = 0;
                if (width != null) labelElement.style.width = width.Width;
                else RegisterCallback<GeometryChangedEvent>(evt =>
                    labelElement.style.width = Mathf.Clamp(evt.newRect.width * .37f - 2, 0, 220));
            }
            binding.Changed += Refresh;
            binding.Track(this);
            RegisterCallback<AttachToPanelEvent>(_ => Refresh());
            if (binding.SerializedObject == null || minimum != null || maximum != null || foreground != null || background != null || captionGetter != null)
                schedule.Execute(Refresh).Every(150);
            Refresh();
        }

        string IValueDropdownLabel.Label { get => label; set => label = value; }

        Label CreateCaption(string elementName)
        {
            var result = new Label { name = elementName, pickingMode = PickingMode.Ignore };
            result.StretchToParentSize();
            var style = result.style;
            style.marginLeft = style.marginRight = style.marginTop = style.marginBottom = 0;
            style.paddingLeft = style.paddingRight = 2;
            style.paddingTop = style.paddingBottom = 0;
            style.fontSize = 10;
            style.unityTextAlign = settings.ValueLabelAlignment switch
            {
                TextAlignment.Left => TextAnchor.MiddleLeft,
                TextAlignment.Right => TextAnchor.MiddleRight,
                _ => TextAnchor.MiddleCenter
            };
            return result;
        }

        // Each segment is one unit. Limit divider geometry to the number of visibly distinct tiles.
        void DrawDividers(MeshGenerationContext context)
        {
            Rect rect = context.visualElement.contentRect;
            int count = (int)Math.Min(Math.Min(segmentCount, rect.width / 2), 8192);
            if (count < 2 || rect.height <= 0) return;
            var mesh = context.Allocate((count - 1) * 4, (count - 1) * 6);
            Color32 color = EditorGUIUtility.isProSkin ? new Color(.10f, .10f, .10f) : new Color(.42f, .42f, .42f);
            void VertexAt(float x, float y) => mesh.SetNextVertex(new Vertex { position = new Vector3(x, y, Vertex.nearZ), tint = color });
            for (int i = 1; i < count; i++)
            {
                float x = Mathf.Round(rect.width * i / count);
                VertexAt(x - 1, 0); VertexAt(x, 0); VertexAt(x, rect.height); VertexAt(x - 1, rect.height);
                ushort first = (ushort)((i - 1) * 4);
                mesh.SetNextIndex(first); mesh.SetNextIndex((ushort)(first + 1)); mesh.SetNextIndex((ushort)(first + 2));
                mesh.SetNextIndex(first); mesh.SetNextIndex((ushort)(first + 2)); mesh.SetNextIndex((ushort)(first + 3));
            }
        }

        void OnPointerDown(PointerDownEvent evt)
        {
            if (evt.button != 0 || pointer >= 0 || !track.enabledInHierarchy) return;
            pointer = evt.pointerId;
            Undo.IncrementCurrentGroup();
            undoGroup = Undo.GetCurrentGroup();
            track.CapturePointer(pointer);
            SetFromPosition(evt.localPosition.x);
            evt.StopPropagation();
        }

        void SetFromPosition(float x)
        {
            Rect bounds = track.contentRect;
            if (bounds.width > 0) SetFraction((x - bounds.xMin) / bounds.width);
        }

        void Range(object owner, object raw, out double min, out double max)
        {
            double Bound(Func<object, object, object> provider, double constant)
            {
                if (provider == null) return constant;
                var result = provider(owner, raw);
                if (!IsNumber(result?.GetType())) throw new InvalidOperationException("Progress bar bounds must be numeric.");
                return Convert.ToDouble(result, CultureInfo.InvariantCulture);
            }
            min = Bound(minimum, settings.Min);
            max = Bound(maximum, settings.Max);
            if (!Finite(min) || !Finite(max) || min > max) throw new InvalidOperationException("Progress bar bounds must be finite and ordered.");
        }

        static bool Finite(double number) => !(double.IsNaN(number) || double.IsInfinity(number));
        static double ClampFraction(double n) => Math.Max(0, Math.Min(1, n));

        internal void SetFraction(double fraction)
        {
            if (!enabledInHierarchy || !track.enabledSelf || !Finite(fraction) || !valueBinding.CanWrite) return;
            valueBinding.Flush();
            fraction = ClampFraction(fraction);
            var values = new object[valueBinding.TargetCount];
            bool changed = false;
            try
            {
                for (int i = 0; i < values.Length; i++)
                {
                    object current = valueBinding.Read(i);
                    Range(valueBinding.Owner(i), current, out var min, out var max);
                    if (min == max) return;
                    double number = fraction == 0 ? min : fraction == 1 ? max : min * (1 - fraction) + max * fraction;
                    values[i] = ConvertValue(number, valueBinding.ValueType);
                    changed |= !Equals(values[i], current);
                }
            }
            catch (Exception exception) { ShowError(exception); return; }
            if (changed) valueBinding.Set(-1, values);
        }

        static object ConvertValue(double number, Type type)
        {
            if (type == typeof(double)) return number;
            if (type == typeof(float)) return (float)Math.Max(-float.MaxValue, Math.Min(float.MaxValue, number));
            if (type == typeof(decimal)) return number >= (double)decimal.MaxValue ? decimal.MaxValue :
                number <= (double)decimal.MinValue ? decimal.MinValue : (decimal)number;
            // Int64.MaxValue and UInt64.MaxValue round upwards when represented as doubles.
            object min = type.GetField("MinValue").GetRawConstantValue();
            object max = type.GetField("MaxValue").GetRawConstantValue();
            if (number <= Convert.ToDouble(min)) return min;
            if (number >= Convert.ToDouble(max)) return max;
            return Convert.ChangeType(Math.Round(number, MidpointRounding.AwayFromZero), type, CultureInfo.InvariantCulture);
        }

        internal void Refresh()
        {
            try
            {
                object owner = valueBinding.Owner(0), raw = valueBinding.Read(0);
                double number = Convert.ToDouble(raw, CultureInfo.InvariantCulture);
                SetValueWithoutNotify(number);
                Range(owner, raw, out var min, out var max);
                double span = max - min;
                double fraction = span == 0 || !Finite(number) ? 0 : Finite(span) ? (number - min) / span :
                    (number / 2 - min / 2) / (max / 2 - min / 2);
                bool mixed = valueBinding.IsMixed(-1);
                track.SetEnabled(valueBinding.CanWrite && min < max);
                fill.style.width = Length.Percent(mixed ? 0 : (float)(100 * ClampFraction(fraction)));
                Color fg = foreground == null ? settings.Color : (Color)foreground(owner, raw);
                Color bg = background == null ? DefaultBackground : (Color)background(owner, raw);
                fill.style.backgroundColor = fg;
                track.style.backgroundColor = bg;
                caption.style.color = LabelColor(bg);
                filledCaption.style.color = LabelColor(fg);
                bool show = settings.DrawValueLabelHasValue ? settings.DrawValueLabel : !settings.Segmented || captionGetter != null;
                string display = !show ? "" : mixed ? "—" : captionGetter != null ? (string)captionGetter(owner, raw) :
                    min == 0 ? Format(raw) + " / " + Format(max) : Format(raw);
                caption.text = filledCaption.text = display;
                if (settings.Segmented && segmentCount != Math.Ceiling(span))
                {
                    segmentCount = Math.Ceiling(span);
                    track[track.childCount - 1].MarkDirtyRepaint();
                }
                track.tooltip = null;
            }
            catch (Exception exception) { ShowError(exception); }
        }

        static string Format(object value) => string.Format(CultureInfo.InvariantCulture, "{0:0.###}", value);
        static Color LabelColor(Color color) => color.grayscale > .40f ? Color.black : Color.white;

        void ShowError(Exception exception)
        {
            caption.text = filledCaption.text = "!";
            track.tooltip = exception.GetBaseException().Message;
            track.SetEnabled(false);
        }

        Func<object, object, object> Getter(Type type, string source, bool allowColor = false)
        {
            if (string.IsNullOrEmpty(source)) return null;
            string name = source.TrimStart('$');
            var getter = ReflectionHelper.GetNamedValueGetter(type, name);
            if (getter != null) return (owner, _) => getter(owner);
            var method = ReflectionHelper.GetAllMethodsIncludingBaseNonPublic(type).FirstOrDefault(m =>
                m.Name == name && !m.ContainsGenericParameters && m.GetParameters().Length == 1 &&
                m.GetParameters()[0].ParameterType == valueBinding.ValueType && m.ReturnType != typeof(void));
            if (method != null) return (owner, current) => method.Invoke(owner, new[] { current });
            if (allowColor && ColorUtility.TryParseHtmlString(source, out var color)) return (_, __) => color;
            return (_, __) => throw new InvalidOperationException($"Cannot resolve '{source}' on {type.Name} for this progress bar.");
        }
    }
}
