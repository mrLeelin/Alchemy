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
    internal static class InspectorTextPresentation
    {
        internal static bool IsRequested(MemberInfo member) =>
            member?.IsDefined(typeof(DisplayAsStringAttribute), true) == true ||
            member?.IsDefined(typeof(MultiLinePropertyAttribute), true) == true &&
            (member is FieldInfo f ? f.FieldType : (member as PropertyInfo)?.PropertyType) == typeof(string);

        internal static VisualElement Draw(ValueDropdownBinding binding, string name)
        {
            Action refresh;
            VisualElement result;
            if (binding.Member.GetCustomAttribute<DisplayAsStringAttribute>() is { } stringStyle)
            {
                var display = new Label { enableRichText = stringStyle.EnableRichText };
                display.style.whiteSpace = stringStyle.Overflow ? WhiteSpace.Normal : WhiteSpace.NoWrap;
                display.style.overflow = Overflow.Hidden;
                if (stringStyle.FontSize > 0) display.style.fontSize = stringStyle.FontSize;
                display.style.unityTextAlign = stringStyle.Alignment == TextAlignment.Center ? TextAnchor.MiddleCenter :
                    stringStyle.Alignment == TextAlignment.Right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
                var row = new VisualElement();
                row.style.flexDirection = FlexDirection.Row;
                if (!binding.Member.IsDefined(typeof(HideLabelAttribute), true))
                {
                    var label = new Label(name);
                    label.style.minWidth = 120;
                    row.Add(label);
                }
                display.style.flexGrow = 1;
                display.style.flexShrink = 1;
                row.Add(display);
                result = row;
                refresh = () =>
                {
                    object value = binding.Read(0);
                    try { display.text = binding.IsMixed(-1) ? "—" : value is IFormattable f ? f.ToString(stringStyle.Format, CultureInfo.CurrentCulture) : value?.ToString() ?? "Null"; }
                    catch (FormatException ex) { display.text = ex.Message; }
                };
            }
            else
            {
                var field = new TextField(binding.Member.IsDefined(typeof(HideLabelAttribute), true) ? "" : name) { multiline = true };
                field.style.minHeight = EditorGUIUtility.singleLineHeight * Math.Max(1, binding.Member.GetCustomAttribute<MultiLinePropertyAttribute>().Lines);
                field.SetEnabled(binding.CanWrite);
                field.RegisterValueChangedCallback(evt =>
                {
                    if (!binding.CanWrite) return;
                    binding.Flush();
                    binding.Set(-1, Enumerable.Repeat((object)evt.newValue, binding.TargetCount).ToArray());
                });
                result = field;
                refresh = () => { field.SetValueWithoutNotify(binding.Read(0) as string ?? ""); field.showMixedValue = binding.IsMixed(-1); };
            }
            binding.Changed += refresh;
            binding.Track(result);
            if (binding.SerializedObject == null) result.schedule.Execute(refresh).Every(200);
            refresh();
            return result;
        }
    }
}
