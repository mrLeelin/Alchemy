using System;
using System.Collections.Generic;
using System.Linq;
using Alchemy.Editor.Elements;
using Alchemy.Inspector;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Alchemy.Editor.Drawers
{
    internal static class InspectorGroupStyle
    {
        static StyleSheet styleSheet;

        internal static void Apply(VisualElement root)
        {
            if (styleSheet == null)
            {
                string path = AssetDatabase.GUIDToAssetPath("11a0970d5fa047ff817aad4ce7248e6c");
                styleSheet = AssetDatabase.LoadAssetAtPath<StyleSheet>(path);
            }
            if (styleSheet != null) root.styleSheets.Add(styleSheet);
            root.AddToClassList("alchemy-inspector-group");
            root.AddToClassList(EditorGUIUtility.isProSkin ? "alchemy-inspector-group--dark" : "alchemy-inspector-group--light");
        }
    }

    [CustomGroupDrawer(typeof(GroupAttribute))]
    public sealed class GroupDrawer : AlchemyGroupDrawer
    {
        public override VisualElement CreateRootElement(string label)
        {
            return new Box()
            {
                style = {
                    width = Length.Percent(100f),
                    marginTop = 3f,
                    paddingBottom = 2f,
                    paddingRight = 1f,
                    paddingLeft = 1f,
                }
            };
        }
    }

    [CustomGroupDrawer(typeof(ButtonGroupAttribute))]
    public sealed class ButtonGroupDrawer : AlchemyGroupDrawer
    {
        public override VisualElement CreateRootElement(string label) =>
            new VisualElement { style = { flexDirection = FlexDirection.Row } };
    }

    [CustomGroupDrawer(typeof(TitleGroupAttribute))]
    public sealed class TitleGroupDrawer : AlchemyGroupDrawer
    {
        public override VisualElement CreateRootElement(string label)
        {
            var root = new VisualElement();
            var title = new Label(label);
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            title.style.borderBottomWidth = 1;
            title.style.borderBottomColor = new Color(0.5f, 0.5f, 0.5f, 0.45f);
            title.style.marginTop = 10;
            title.style.marginBottom = 3;
            root.Add(title);
            return root;
        }
    }

    [CustomGroupDrawer(typeof(VerticalGroupAttribute))]
    public sealed class VerticalGroupDrawer : AlchemyGroupDrawer
    {
        public override VisualElement CreateRootElement(string label) =>
            new VisualElement { style = { width = Length.Percent(100), minWidth = 0 } };
    }

    [CustomGroupDrawer(typeof(BoxGroupAttribute))]
    public sealed class BoxGroupDrawer : AlchemyGroupDrawer
    {
        bool showLabel = true;
        bool centerLabel;
        string labelOverride;

        internal override void RegisterDeclaration(PropertyGroupAttribute declaration)
        {
            if (declaration is not BoxGroupAttribute box) return;
            showLabel &= box.ShowLabel;
            centerLabel |= box.CenterLabel;
            labelOverride ??= box.LabelText;
        }

        public override VisualElement CreateRootElement(string label) => CreateRootElement(label, null, null);

        internal override VisualElement CreateRootElement(string label, object target, Func<object> getCurrentTarget)
        {
            var root = new VisualElement();
            InspectorGroupStyle.Apply(root);
            root.AddToClassList("alchemy-inspector-box-group");
            string title = labelOverride ?? label;
            if (showLabel && !string.IsNullOrEmpty(title))
            {
                var header = new Label(title);
                header.AddToClassList("alchemy-inspector-group__header");
                if (centerLabel) header.style.unityTextAlign = TextAnchor.MiddleCenter;
                root.Add(header);
                if (target != null && title.StartsWith("$", StringComparison.Ordinal))
                    BindTitle(header, title, getCurrentTarget ?? (() => target), target.GetType());
            }
            return root;
        }

        internal static void BindTitle(Label header, string expression, Func<object> getCurrentTarget, Type targetType)
        {
            string name = expression.Substring(1);
            var getter = ReflectionHelper.GetNamedValueGetter(targetType, name);
            if (getter == null)
            {
                header.tooltip = $"Cannot read group title '{name}' on {targetType.Name}.";
                return;
            }

            void RefreshTitle()
            {
                try
                {
                    var owner = getCurrentTarget();
                    var value = owner == null ? null : getter(owner);
                    header.text = value == null || value is UnityEngine.Object obj && obj == null ? "Null" : value.ToString();
                    header.tooltip = null;
                }
                catch (Exception exception)
                {
                    header.text = expression;
                    header.tooltip = exception.GetBaseException().Message;
                }
            }

            RefreshTitle();
            // Property- and method-based titles can change independently of serialized fields.
            header.schedule.Execute(RefreshTitle).Every(150);
        }
    }

    [CustomGroupDrawer(typeof(TabGroupAttribute))]
    public sealed class TabGroupDrawer : AlchemyGroupDrawer
    {
        VisualElement rootElement;
        readonly Dictionary<string, VisualElement> tabElements = new();

        string[] keyArrayCache = new string[0];
        int tabIndex;
        int prevTabIndex;

        sealed class TabItem
        {
            public string name;
            public VisualElement element;
        }

        public override VisualElement CreateRootElement(string label)
        {
            var configKey = UniqueId + "_TabGroup";
            int.TryParse(EditorUserSettings.GetConfigValue(configKey), out tabIndex);
            prevTabIndex = tabIndex;

            rootElement = new HelpBox()
            {
                style = {
                    flexDirection = FlexDirection.Column,
                    width = Length.Percent(100f),
                    marginTop = 3f,
                    paddingBottom = 3f,
                    paddingRight = 3f,
                    paddingLeft = 3f,
                }
            };
            rootElement.Q<Label>()?.RemoveFromHierarchy();

            var tabGUIElement = new IMGUIContainer(() =>
            {
                var rect = EditorGUILayout.GetControlRect();
                rect.xMin -= 3.7f;
                rect.xMax += 3.7f;
                rect.yMin -= 3.7f;
                rect.yMax -= 1f;
                tabIndex = GUI.Toolbar(rect, tabIndex, keyArrayCache);
                if (tabIndex != prevTabIndex)
                {
                    EditorUserSettings.SetConfigValue(configKey, tabIndex.ToString());
                    prevTabIndex = tabIndex;
                }

                foreach (var kv in tabElements)
                {
                    kv.Value.style.display = keyArrayCache[tabIndex] == kv.Key ? DisplayStyle.Flex : DisplayStyle.None;
                }
            })
            {
                style = {
                    width = Length.Percent(100f),
                    marginLeft = 0f,
                    marginRight = 0f,
                    marginTop = 0f
                }
            };
            rootElement.Add(tabGUIElement);

            return rootElement;
        }

        public override VisualElement GetGroupElement(Attribute attribute)
        {
            var tabGroupAttribute = (TabGroupAttribute)attribute;

            var tabName = tabGroupAttribute.TabName;
            if (!tabElements.TryGetValue(tabName, out var element))
            {
                element = new VisualElement()
                {
                    style = {
                        width = Length.Percent(100f)
                    }
                };
                rootElement.Add(element);
                tabElements.Add(tabName, element);

                keyArrayCache = tabElements.Keys.ToArray();
            }

            return element;
        }
    }

    [CustomGroupDrawer(typeof(FoldoutGroupAttribute))]
    public sealed class FoldoutGroupDrawer : AlchemyGroupDrawer
    {
        bool? initialExpanded;

        internal override VisualElement CreateRootElement(string label, object target, Func<object> getCurrentTarget)
        {
            var root = CreateRootElement(label);
            if (target != null && label.StartsWith("$", StringComparison.Ordinal))
                BoxGroupDrawer.BindTitle(root.Q<Toggle>().Q<Label>(), label, getCurrentTarget ?? (() => target), target.GetType());
            return root;
        }

        internal override void RegisterDeclaration(PropertyGroupAttribute declaration)
        {
            if (declaration is FoldoutGroupAttribute foldout && foldout.HasDefinedExpanded)
                initialExpanded ??= foldout.Expanded;
        }

        public override VisualElement CreateRootElement(string label)
        {
            var configKey = UniqueId + "_FoldoutGroup";
            var foldout = new Foldout { text = label };
            bool expanded = bool.TryParse(EditorUserSettings.GetConfigValue(configKey), out var saved)
                ? saved
                : initialExpanded ?? AlchemySettings.GetOrCreateSettings().ExpandFoldoutGroupsByDefault;
            foldout.SetValueWithoutNotify(expanded);
            InspectorGroupStyle.Apply(foldout);
            foldout.Q<Toggle>().AddToClassList("alchemy-inspector-group__header");
            foldout.contentContainer.AddToClassList("alchemy-inspector-group__content");

            foldout.RegisterValueChangedCallback(x =>
            {
                // ChangeEvent<bool> bubbles up from bool fields and nested foldouts in the group,
                // and saving those would overwrite this foldout's own state.
                if (x.target != foldout) return;
                EditorUserSettings.SetConfigValue(configKey, x.newValue.ToString());
            });

            return foldout;
        }
    }

    [CustomGroupDrawer(typeof(HorizontalGroupAttribute))]
    public sealed class HorizontalGroupDrawer : AlchemyGroupDrawer
    {
        public override VisualElement CreateRootElement(string label)
        {
            var root = new VisualElement()
            {
                style = {
                    width = Length.Percent(100f),
                    flexDirection = FlexDirection.Row
                }
            };

            static void AdjustLabel(PropertyField element, VisualElement inspector, int childCount)
            {
                if (element.childCount == 0) return;
                if (element.Q<Foldout>() != null) return;

                var field = element[0];
                field.RemoveFromClassList("unity-base-field__aligned");

                var labelElement = field.Q<Label>();
                if (labelElement != null)
                {
                    labelElement.style.minWidth = 0f;
                    labelElement.style.width = GUIHelper.CalculateLabelWidth(element, inspector) * 0.8f / childCount;
                }
            }

            root.schedule.Execute(() =>
            {
                if (root.childCount <= 1) return;

                var visualTree = root.panel.visualTree;

                foreach (var field in root.Query<PropertyField>().Build())
                {
                    AdjustLabel(field, visualTree, root.childCount);
                }
                foreach (var field in root.Query<GenericField>().Children<PropertyField>().Build())
                {
                    AdjustLabel(field, visualTree, root.childCount);
                }
            });

            return root;
        }
    }
    [CustomGroupDrawer(typeof(InlineGroupAttribute))]
    public sealed class InlineGroupDrawer : AlchemyGroupDrawer
    {
        public override VisualElement CreateRootElement(string label)
        {
            return new VisualElement();
        }
    }
}
