using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Alchemy.Inspector;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Alchemy.Editor.Elements
{
    internal sealed class NumericControlElement : VisualElement, IValueDropdownLabel
    {
        readonly ValueDropdownBinding binding;
        readonly MinValueAttribute lower;
        readonly MaxValueAttribute upper;
        readonly PropertyRangeAttribute range;
        readonly MinMaxSliderAttribute interval;
        readonly WrapAttribute wrap;
        readonly UnitAttribute unit;
        readonly Dictionary<string, Func<object, object>> getters = new();
        readonly VisualElement control = new VisualElement();
        readonly Label labelElement;
        Label quantityLabel;
        readonly Type type;
        readonly Action<object> syncValue;
        readonly UnitDefinition storedUnit;
        UnitDefinition displayUnit;
        Slider singleSlider;
        MinMaxSlider pairSlider;
        FloatField lowField, highField;
        TextField quantity;
        HelpBox warning;
        bool updating;
        object lastUnitValue;
        static readonly Regex QuantityText = new Regex(@"^\s*([+-]?(?:\d+(?:\.\d*)?|\.\d+)(?:[Ee][+-]?\d+)?)\s*(.*?)\s*$");

        internal static bool IsRequested(MemberInfo member)
        {
            if (member == null || !member.IsDefined(typeof(NumericControlAttribute), true)) return false;
            Type t = member is FieldInfo f ? f.FieldType : (member as PropertyInfo)?.PropertyType;
            return t != null && !t.IsEnum && (t == typeof(Vector2) || t == typeof(Vector3) || t == typeof(Vector4) ||
                t == typeof(Vector2Int) || t == typeof(Vector3Int) ||
                Type.GetTypeCode(t) >= TypeCode.SByte && Type.GetTypeCode(t) <= TypeCode.Decimal);
        }

        internal NumericControlElement(ValueDropdownBinding binding, string label)
        {
            this.binding = binding;
            type = binding.ValueType;
            var member = binding.Member;
            lower = member.GetCustomAttribute<MinValueAttribute>();
            upper = member.GetCustomAttribute<MaxValueAttribute>();
            range = member.GetCustomAttribute<PropertyRangeAttribute>();
            interval = member.GetCustomAttribute<MinMaxSliderAttribute>();
            wrap = member.GetCustomAttribute<WrapAttribute>();
            unit = member.GetCustomAttribute<UnitAttribute>();
            var row = new VisualElement { style = { flexDirection = FlexDirection.Row, alignItems = Align.Center } };
            Add(row);
            labelElement = new Label(label);
            row.Add(labelElement);
            control.style.flexGrow = 1;
            control.style.flexBasis = 0;
            control.style.minWidth = 0;
            row.Add(control);
            if (member.IsDefined(typeof(HideLabelAttribute), true)) Label = "";
            else
            {
                var width = member.GetCustomAttribute<LabelWidthAttribute>();
                labelElement.style.minWidth = 0;
                if (width != null) labelElement.style.width = width.Width;
                else row.RegisterCallback<GeometryChangedEvent>(evt =>
                    labelElement.style.width = Mathf.Clamp(evt.newRect.width * .37f - 2, 0, 220));
            }
            bool scalar = !type.IsEnum && Type.GetTypeCode(type) >= TypeCode.SByte && Type.GetTypeCode(type) <= TypeCode.Decimal;
            if (interval != null && type == typeof(Vector2))
            {
                BuildInterval();
                syncValue = value =>
                {
                    Vector2 v = (Vector2)value;
                    pairSlider.SetValueWithoutNotify(v);
                    lowField?.SetValueWithoutNotify(v.x);
                    highField?.SetValueWithoutNotify(v.y);
                };
            }
            else if (unit != null && scalar)
            {
                storedUnit = UnitDefinition.Find(unit.Base, unit.BaseName);
                bool hasDisplay = unit.Display != Units.Unset || !string.IsNullOrEmpty(unit.DisplayName);
                displayUnit = hasDisplay ? UnitDefinition.Find(unit.Display, unit.DisplayName, storedUnit?.Dimension) : storedUnit;
                quantity = new TextField { isDelayed = true };
                quantity.isReadOnly = unit.DisplayAsString || !binding.CanWrite;
                quantity.RegisterValueChangedCallback(evt => CommitQuantity(evt.newValue));
                quantity.AddManipulator(new ContextualMenuManipulator(BuildUnitMenu));
                if (unit.DisplayAsString)
                {
                    quantityLabel = new Label();
                    quantityLabel.AddManipulator(new ContextualMenuManipulator(BuildUnitMenu));
                    control.Add(quantityLabel);
                }
                else control.Add(quantity);
                syncValue = value => SyncQuantity(value);
            }
            else if (range != null && scalar)
            {
                singleSlider = new Slider() { showInputField = true };
                singleSlider.RegisterValueChangedCallback(evt => Commit(evt.newValue));
                control.Add(singleSlider);
                syncValue = value => singleSlider.SetValueWithoutNotify((float)Convert.ToDouble(value));
            }
            else if (interval == null && range == null && unit == null)
            {
                if (type == typeof(Vector2)) syncValue = AddField(new Vector2Field());
                else if (type == typeof(Vector3)) syncValue = AddField(new Vector3Field());
                else if (type == typeof(Vector4)) syncValue = AddField(new Vector4Field());
                else if (type == typeof(Vector2Int)) syncValue = AddField(new Vector2IntField());
                else if (type == typeof(Vector3Int)) syncValue = AddField(new Vector3IntField());
                else if (scalar) syncValue = AddScalarField();
            }
            if (syncValue == null)
            {
                ShowWarning("The numeric attribute does not support " + type.Name + ".");
                return;
            }
            binding.Track(this);
            binding.Changed += Refresh;
            RegisterCallback<AttachToPanelEvent>(_ => Refresh());
            if (binding.SerializedObject == null || HasDynamicBounds) schedule.Execute(Refresh).Every(150);
            Refresh();
        }

        bool HasDynamicBounds => lower?.Expression != null || upper?.Expression != null || range?.MinGetter != null ||
            range?.MaxGetter != null || interval?.MinValueGetter != null || interval?.MaxValueGetter != null || interval?.MinMaxValueGetter != null;

        public string Label
        {
            get => labelElement.text;
            set { labelElement.text = value; labelElement.style.display = string.IsNullOrEmpty(value) ? DisplayStyle.None : DisplayStyle.Flex; }
        }

        Action<object> AddField<T>(BaseField<T> field)
        {
            field.RegisterValueChangedCallback(evt => Commit(evt.newValue, evt.previousValue));
            control.Add(field);
            return value => { field.showMixedValue = binding.IsMixed(-1); field.SetValueWithoutNotify((T)value); };
        }

        Action<object> AddScalarField()
        {
            // A delayed text field also preserves UInt64 and Decimal digits while a value is being typed.
            var field = new TextField { isDelayed = true };
            field.RegisterValueChangedCallback(evt =>
            {
                try { Commit(Convert.ChangeType(evt.newValue, type, CultureInfo.InvariantCulture)); }
                catch (Exception e) when (e is OverflowException || e is FormatException)
                { field.SetValueWithoutNotify(Format(binding.Read(0))); }
            });
            control.Add(field);
            return value => { field.showMixedValue = binding.IsMixed(-1); field.SetValueWithoutNotify(Format(value)); };
        }

        void BuildInterval()
        {
            control.style.flexDirection = FlexDirection.Row;
            pairSlider = new MinMaxSlider();
            pairSlider.style.flexGrow = 1;
            if (interval.ShowFields)
            {
                lowField = new FloatField { isDelayed = true, style = { width = 48 } };
                highField = new FloatField { isDelayed = true, style = { width = 48 } };
                lowField.RegisterValueChangedCallback(evt => CommitEndpoint(evt.newValue, true));
                highField.RegisterValueChangedCallback(evt => CommitEndpoint(evt.newValue, false));
                control.Add(lowField);
            }
            control.Add(pairSlider);
            if (highField != null) control.Add(highField);
            pairSlider.RegisterValueChangedCallback(evt => Commit(evt.newValue, evt.previousValue));
        }

        void CommitEndpoint(float value, bool low)
        {
            Vector2 old = (Vector2)binding.Read(0);
            var edited = old;
            if (low) edited.x = Mathf.Min(value, edited.y); else edited.y = Mathf.Max(value, edited.x);
            Commit(edited, old);
        }

        object Resolve(object owner, string name)
        {
            name = name.TrimStart('$');
            if (!getters.TryGetValue(name, out var getter))
            {
                getter = ReflectionHelper.GetNamedValueGetter(owner.GetType(), name);
                getters[name] = getter;
            }
            if (getter == null) throw new InvalidOperationException("Cannot resolve numeric bound '" + name + "'.");
            return getter(owner);
        }

        void Bounds(int target, out double min, out double max)
        {
            object owner = binding.Owner(target);
            if (interval?.MinMaxValueGetter != null)
            {
                if (!(Resolve(owner, interval.MinMaxValueGetter) is Vector2 pair))
                    throw new InvalidOperationException("The range provider must return Vector2.");
                min = pair.x; max = pair.y;
            }
            else
            {
                string lo = lower?.Expression ?? range?.MinGetter ?? interval?.MinValueGetter;
                string hi = upper?.Expression ?? range?.MaxGetter ?? interval?.MaxValueGetter;
                min = lo == null ? lower?.MinValue ?? range?.Min ?? interval?.MinValue ?? wrap?.Min ?? double.NegativeInfinity : Convert.ToDouble(Resolve(owner, lo));
                max = hi == null ? upper?.MaxValue ?? range?.Max ?? interval?.MaxValue ?? wrap?.Max ?? double.PositiveInfinity : Convert.ToDouble(Resolve(owner, hi));
            }
            if (double.IsNaN(min) || double.IsNaN(max) || min > max || wrap != null && (min >= max || double.IsInfinity(max - min)))
                throw new InvalidOperationException("The numeric bounds are invalid.");
        }

        public void Refresh()
        {
            updating = true;
            try
            {
                Bounds(0, out double min, out double max);
                if (unit != null && (storedUnit == null || displayUnit == null || storedUnit.Dimension != displayUnit.Dimension))
                    throw new InvalidOperationException("The base and display units must be recognized units of the same dimension.");
                if (singleSlider != null) { singleSlider.lowValue = (float)min; singleSlider.highValue = (float)max; singleSlider.showMixedValue = binding.IsMixed(-1); }
                if (pairSlider != null)
                {
                    if (min > pairSlider.highLimit) pairSlider.highLimit = (float)max;
                    pairSlider.lowLimit = (float)min; pairSlider.highLimit = (float)max;
                    pairSlider.showMixedValue = binding.IsMixed(-1);
                    if (lowField != null) lowField.showMixedValue = highField.showMixedValue = pairSlider.showMixedValue;
                }
                control.SetEnabled(binding.CanWrite || unit != null);
                syncValue(binding.Read(0));
                if (warning != null) warning.style.display = DisplayStyle.None;
            }
            catch (Exception error) { ShowWarning(error.GetBaseException().Message); }
            finally { updating = false; }
        }

        void ShowWarning(string text)
        {
            if (warning == null) { warning = new HelpBox(text, HelpBoxMessageType.Warning); Add(warning); }
            warning.text = text; warning.style.display = DisplayStyle.Flex;
            control.SetEnabled(false);
        }

        internal void Commit(object proposed, object previous = null)
        {
            if (updating || !enabledInHierarchy || !binding.CanWrite || unit?.DisplayAsString == true) return;
            binding.Flush();
            try
            {
                var values = new object[binding.TargetCount];
                bool changed = false;
                for (int i = 0; i < values.Length; i++)
                {
                    object current = binding.Read(i);
                    Bounds(i, out double min, out double max);
                    values[i] = Transform(proposed, current, previous, min, max);
                    changed |= !Equals(current, values[i]);
                }
                if (changed) binding.Set(-1, values);
                Refresh();
            }
            catch (Exception error) { ShowWarning(error.GetBaseException().Message); }
        }

        object Transform(object proposed, object current, object previous, double min, double max)
        {
            double Adjust(double number) => wrap != null ? Wrap(number, min, max) : Math.Max(min, Math.Min(max, number));
            float Axis(float n, float old, float original) => previous != null && n == old ? original : (float)Adjust(n);
            if (proposed is Vector2 v)
            {
                var prior = previous is Vector2 p ? p : v; var old = (Vector2)current;
                var value = new Vector2(Axis(v.x, prior.x, old.x), Axis(v.y, prior.y, old.y));
                if (interval != null)
                {
                    value.x = Mathf.Clamp(value.x, (float)min, (float)max);
                    value.y = Mathf.Clamp(value.y, value.x, (float)max);
                }
                return value;
            }
            if (proposed is Vector3 a)
            {
                var prior = previous is Vector3 p ? p : a; var old = (Vector3)current;
                return new Vector3(Axis(a.x, prior.x, old.x), Axis(a.y, prior.y, old.y), Axis(a.z, prior.z, old.z));
            }
            if (proposed is Vector4 b)
            {
                var prior = previous is Vector4 p ? p : b; var old = (Vector4)current;
                return new Vector4(Axis(b.x, prior.x, old.x), Axis(b.y, prior.y, old.y), Axis(b.z, prior.z, old.z), Axis(b.w, prior.w, old.w));
            }
            if (proposed is Vector2Int c)
            {
                var prior = previous is Vector2Int p ? p : c; var old = (Vector2Int)current;
                return new Vector2Int(AdjustedInt(c.x, prior.x, old.x), AdjustedInt(c.y, prior.y, old.y));
            }
            if (proposed is Vector3Int d)
            {
                var prior = previous is Vector3Int p ? p : d; var old = (Vector3Int)current;
                return new Vector3Int(AdjustedInt(d.x, prior.x, old.x), AdjustedInt(d.y, prior.y, old.y), AdjustedInt(d.z, prior.z, old.z));
            }
            int AdjustedInt(int n, int old, int original) => previous != null && n == old ? original : (int)Cast(Adjust(n), typeof(int));
            double incoming = Convert.ToDouble(proposed);
            if (proposed.GetType() == type && incoming >= min && incoming <= max) return proposed;
            return Cast(Adjust(incoming), type);
        }

        internal static double Wrap(double value, double min, double max)
        {
            if (value >= min && value <= max) return value;
            double width = max - min;
            double rest = (value - min) % width;
            return min + (rest < 0 ? rest + width : rest);
        }

        static object Cast(double n, Type type)
        {
            if (type == typeof(double)) return n;
            if (type == typeof(float)) return (float)Math.Max(-float.MaxValue, Math.Min(float.MaxValue, n));
            if (type == typeof(decimal)) return n >= (double)decimal.MaxValue ? decimal.MaxValue :
                n <= (double)decimal.MinValue ? decimal.MinValue : (decimal)n;
            object lo = type.GetField("MinValue").GetRawConstantValue();
            object hi = type.GetField("MaxValue").GetRawConstantValue();
            if (n <= Convert.ToDouble(lo)) return lo;
            if (n >= Convert.ToDouble(hi)) return hi;
            return Convert.ChangeType(n, type, CultureInfo.InvariantCulture);
        }

        static string Format(object value) => Convert.ToString(value, CultureInfo.InvariantCulture);

        void SyncQuantity(object value)
        {
            quantity.showMixedValue = binding.IsMixed(-1);
            if (Equals(value, lastUnitValue)) return;
            lastUnitValue = value;
            var number = storedUnit.ConvertTo(Convert.ToDouble(value), displayUnit);
            string text = number.ToString("G12", CultureInfo.InvariantCulture) + " " + displayUnit.Symbol;
            if (quantityLabel != null) quantityLabel.text = quantity.showMixedValue ? "—" : text;
            else quantity.SetValueWithoutNotify(text);
        }

        void CommitQuantity(string text)
        {
            if (updating || storedUnit == null) return;
            lastUnitValue = null;
            var match = QuantityText.Match(text);
            if (match.Success && double.TryParse(match.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double amount))
            {
                var entered = match.Groups[2].Length == 0 ? displayUnit : UnitDefinition.Find(Units.Unset, match.Groups[2].Value, storedUnit.Dimension);
                if (entered != null && !double.IsInfinity(amount)) { Commit(entered.ConvertTo(amount, storedUnit)); return; }
            }
            Refresh();
        }

        void BuildUnitMenu(ContextualMenuPopulateEvent evt)
        {
            if (storedUnit == null || unit.ForceDisplayUnit) return;
            foreach (var option in UnitDefinition.All.Where(u => u.Dimension == storedUnit.Dimension))
            {
                evt.menu.AppendAction(option.Unit + " (" + option.Symbol + ")", _ =>
                {
                    displayUnit = option; lastUnitValue = null; Refresh();
                }, _ => displayUnit == option ? DropdownMenuAction.Status.Checked : DropdownMenuAction.Status.Normal);
            }
        }
    }
}
