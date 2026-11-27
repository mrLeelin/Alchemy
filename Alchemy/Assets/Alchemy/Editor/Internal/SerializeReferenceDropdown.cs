using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Alchemy.Inspector;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;

namespace Alchemy.Editor
{
    internal sealed class SerializeReferenceDropdownItem : AdvancedDropdownItem
    {
        public readonly Type type;
        public SerializeReferenceDropdownItem(Type type, string name) : base(name)
        {
            this.type = type;
            if (type != null) icon = (Texture2D)EditorIcons.CsScriptIcon.image;
        }
    }

    internal sealed class SerializeReferenceDropdown : AdvancedDropdown
    {
        private static readonly float headerHeight = EditorGUIUtility.singleLineHeight * 2f;
        private static readonly int maxNamespaceNestCount = 16;
        private static readonly string nullDisplayName = "(Null)";

        private Type[] types;
        readonly TypeSelectorSettingsAttribute settings;
        static readonly Dictionary<Type, string> registeredPaths = TypeCache.GetTypesWithAttribute<TypeRegistryItemAttribute>()
            .ToDictionary(type => type, type => type.GetCustomAttribute<TypeRegistryItemAttribute>().Path);
        public event Action<SerializeReferenceDropdownItem> onItemSelected;

        public static void AddTo(AdvancedDropdownItem root, IEnumerable<Type> types)
        {
            var itemCount = 0;
            var nullItem = new SerializeReferenceDropdownItem(null, nullDisplayName)
            {
                id = itemCount++
            };
            root.AddChild(nullItem);

            var typeArray = types.OrderBy(x => x.FullName);

            var isSingleNamespace = true;
            var namespaces = new string[maxNamespaceNestCount];
            foreach (Type type in typeArray)
            {
                var splittedTypePath = GetSplittedTypePath(type);
                if (splittedTypePath.Length <= 1) continue;

                for (int i = 0; (splittedTypePath.Length - 1) > i; i++)
                {
                    var ns = namespaces[i];
                    if (ns == null)
                    {
                        namespaces[i] = splittedTypePath[i];
                    }
                    else if (ns != splittedTypePath[i])
                    {
                        isSingleNamespace = false;
                        break;
                    }
                }

                if (!isSingleNamespace)
                {
                    break;
                }
            }

            foreach (var type in typeArray)
            {
                var splittedTypePath = GetSplittedTypePath(type);
                if (splittedTypePath.Length == 0) continue;

                var parent = root;

                if (!isSingleNamespace)
                {
                    for (int i = 0; (splittedTypePath.Length - 1) > i; i++)
                    {
                        var foundItem = GetItem(parent, splittedTypePath[i]);
                        if (foundItem != null)
                        {
                            parent = foundItem;
                        }
                        else
                        {
                            var newItem = new AdvancedDropdownItem(splittedTypePath[i])
                            {
                                id = itemCount++,
                            };
                            parent.AddChild(newItem);
                            parent = newItem;
                        }
                    }
                }

                var item = new SerializeReferenceDropdownItem(type, ObjectNames.NicifyVariableName(splittedTypePath[^1]))
                {
                    id = itemCount++
                };
                parent.AddChild(item);
            }
        }

        static AdvancedDropdownItem GetItem(AdvancedDropdownItem parent, string name)
        {
#if UNITY_6000_5_OR_NEWER
            foreach (AdvancedDropdownItem item in parent.childList)
#else
            foreach (AdvancedDropdownItem item in parent.children)
#endif
            {
                if (item.name == name) return item;
            }
            return null;
        }

        public SerializeReferenceDropdown(IEnumerable<Type> types, int maxLineCount, AdvancedDropdownState state, TypeSelectorSettingsAttribute settings = null) : base(state)
        {
            this.settings = settings;
            SetTypes(types);
            minimumSize = new(minimumSize.x, EditorGUIUtility.singleLineHeight * maxLineCount + headerHeight);
        }

        public void SetTypes(IEnumerable<Type> types)
        {
            this.types = types.ToArray();
        }

        protected override AdvancedDropdownItem BuildRoot()
        {
            var root = new AdvancedDropdownItem("Select Type");
            if (settings == null && !types.Any(registeredPaths.ContainsKey)) AddTo(root, types);
            else AddConfigured(root);
            return root;
        }

        void AddConfigured(AdvancedDropdownItem root)
        {
            int id = 0;
            if (settings?.ShowNoneItem != false)
                root.AddChild(new SerializeReferenceDropdownItem(null, nullDisplayName) { id = id++ });
            foreach (var type in types.OrderBy(t => t.FullName))
            {
                bool registered = registeredPaths.TryGetValue(type, out string path) && !string.IsNullOrWhiteSpace(path);
                string category = settings?.PreferNamespaces == false ? type.Assembly.GetName().Name : type.Namespace;
                string[] parts = registered ? path.Split('/') : new[] { category, ObjectNames.NicifyVariableName(type.Name) };
                var parent = root;
                if (settings?.ShowCategories != false)
                {
                    for (int i = 0; i < parts.Length - 1; i++)
                    {
                        if (string.IsNullOrEmpty(parts[i])) continue;
                        var group = GetItem(parent, parts[i]);
                        if (group == null) { group = new AdvancedDropdownItem(parts[i]) { id = id++ }; parent.AddChild(group); }
                        parent = group;
                    }
                }
                parent.AddChild(new SerializeReferenceDropdownItem(type, parts[^1]) { id = id++ });
            }
        }

        internal static IEnumerable<Type> Filter(IEnumerable<Type> candidates, string methodName, object target)
        {
            if (string.IsNullOrEmpty(methodName)) return candidates;
            var filter = ReflectionHelper.GetAllMethodsIncludingBaseNonPublic(target.GetType()).FirstOrDefault(method =>
                method.Name == methodName && !method.ContainsGenericParameters && method.ReturnType == typeof(bool) &&
                method.GetParameters().Length == 1 && method.GetParameters()[0].ParameterType == typeof(Type));
            return filter == null ? Enumerable.Empty<Type>() : candidates.Where(type => (bool)filter.Invoke(target, new object[] { type }));
        }

        protected override void ItemSelected(AdvancedDropdownItem item)
        {
            base.ItemSelected(item);
            if (item is SerializeReferenceDropdownItem dropdownItem)
            {
                onItemSelected?.Invoke(dropdownItem);
            }
        }

        static string[] GetSplittedTypePath(Type type)
        {
            int splitIndex = type.FullName.LastIndexOf('.');
            if (splitIndex >= 0)
            {
                return new string[] { type.FullName[..splitIndex], type.FullName[(splitIndex + 1)..] };
            }
            else
            {
                return new string[] { type.Name };
            }
        }

    }
}
