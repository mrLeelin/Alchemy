using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine.UIElements;

namespace Alchemy.Editor.Elements
{
    public sealed class MethodButton : VisualElement
    {
        const string ButtonLabelText = "Invoke";

        public MethodButton(object target, MethodInfo methodInfo)
        {
            var parameters = methodInfo.GetParameters();

            // Create parameterless button
            if (parameters.Length == 0)
            {
                button = new Button(() => methodInfo.Invoke(target, null))
                {
                    text = methodInfo.Name
                };
                Add(button);
                ApplyAppearance(target, methodInfo);
                return;
            }

            var parameterObjects = new object[parameters.Length];

            var box = new HelpBox();
            Add(box);

            string parameterSignature = string.Join("_", parameters.Select(p => p.ParameterType.Name));
            string configKey = $"{(target?.GetType() ?? methodInfo.DeclaringType).FullName}_{methodInfo.Name}_{parameterSignature}_MethodButton";
            bool.TryParse(EditorUserSettings.GetConfigValue(configKey), out bool savedFoldoutValue);

            foldout = new Foldout()
            {
                text = methodInfo.Name,
                value = savedFoldoutValue,
                style = {
                    flexGrow = 1f
                }
            };
            foldout.RegisterValueChangedCallback(x =>
            {
                // ChangeEvent<bool> bubbles up from bool parameters and nested foldouts,
                // and saving those would overwrite this foldout's own state.
                if (x.target != foldout) return;
                EditorUserSettings.SetConfigValue(configKey, x.newValue.ToString());
            });
            InternalAPIHelper.SetAcceptClicksIfDisabled(
                InternalAPIHelper.GetClickable(foldout.Q<Toggle>()), true
            );

            button = new Button(() => methodInfo.Invoke(target, parameterObjects))
            {
                text = ButtonLabelText,
                style = {
                    position = Position.Absolute,
                    right = 1f,
                    top = 1.5f,
                    width = 100f
                }
            };

            box.Add(new VisualElement() { style = { width = 12f } });
            box.Add(foldout);
            box.Add(button);

            for (int i = 0; i < parameters.Length; i++)
            {
                var index = i;
                var parameter = parameters[index];
                parameterObjects[index] = parameter.HasDefaultValue
                    ? parameter.DefaultValue
                    : TypeHelper.CreateDefaultInstance(parameter.ParameterType);
                var element = new GenericField(parameterObjects[index], parameter.ParameterType, ObjectNames.NicifyVariableName(parameter.Name));
                element.OnValueChanged += x => parameterObjects[index] = x;
                element.style.paddingRight = 4f;
                foldout.Add(element);
            }
            ApplyAppearance(target, methodInfo);
        }

        void ApplyAppearance(object target, MethodInfo method)
        {
            var settings = method.GetCustomAttribute<Inspector.ButtonAttribute>();
            if (settings == null) return;
            if (settings.ButtonHeight > 0) button.style.height = settings.ButtonHeight;
            if (!string.IsNullOrEmpty(settings.Icon))
            {
                var image = EditorGUIUtility.IconContent(settings.Icon).image;
                if (image != null)
                {
                    var icon = new Image { image = image, pickingMode = PickingMode.Ignore };
                    icon.style.width = icon.style.height = 16;
                    icon.style.position = Position.Absolute;
                    icon.style.left = 4;
                    button.Add(icon);
                    button.style.paddingLeft = 20;
                }
            }
            if (settings.Name == null) return;
            if (settings.Name.StartsWith("$") && target != null)
            {
                var read = ReflectionHelper.GetNamedValueGetter(target.GetType(), settings.Name.Substring(1));
                if (read != null)
                {
                    void Refresh() => SetLabelText(read(target)?.ToString() ?? string.Empty);
                    Refresh();
                    schedule.Execute(Refresh).Every(150);
                    return;
                }
            }
            SetLabelText(settings.Name);
        }

        readonly Foldout foldout;
        readonly Button button;

        [System.Obsolete("Use SetLabelText instead.")]
        public void SetLableText(string labelText) => SetLabelText(labelText);

        public void SetLabelText(string labelText)
        {
            var foldout = this.Q<Foldout>();
            if (foldout != null)
            {
                foldout.text = labelText;
            }
            else
            {
                this.Q<Button>().text = labelText;
            }
        }
    }
}
