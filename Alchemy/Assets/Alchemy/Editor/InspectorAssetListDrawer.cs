using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Alchemy.Inspector;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Alchemy.Editor.Drawers
{
    [CustomAttributeDrawer(typeof(AssetListAttribute))]
    internal sealed class InspectorAssetListDrawer : InspectorAssetPickerDrawer { }

    [CustomAttributeDrawer(typeof(AssetSelectorAttribute))]
    internal sealed class InspectorAssetSelectorDrawer : InspectorAssetPickerDrawer { }

    internal abstract class InspectorAssetPickerDrawer : AlchemyAttributeDrawer
    {
        Type type;
        AssetListAttribute list;
        AssetSelectorAttribute selector;
        bool collection;
        Button choose;

        public override void OnCreateElement()
        {
            if (SerializedProperty == null || MemberInfo is not FieldInfo field) return;
            list = Attribute as AssetListAttribute;
            selector = Attribute as AssetSelectorAttribute;
            type = field.FieldType;
            collection = SerializedProperty.isArray && SerializedProperty.propertyType != SerializedPropertyType.String;
            if (collection) type = type.IsArray ? type.GetElementType() : type.IsGenericType ? type.GetGenericArguments()[0] : null;
            if (type == null || !typeof(Object).IsAssignableFrom(type)) return;

            var tools = new VisualElement();
            tools.style.flexDirection = FlexDirection.Row;
            tools.style.justifyContent = Justify.FlexEnd;
            choose = new Button(ShowMenu) { text = collection ? "Choose assets" : "Select asset" };
            tools.Add(choose);
            if (list != null && !collection)
            {
                tools.Add(new Button(() => Step(-1)) { text = "◀" });
                tools.Add(new Button(() => Step(1)) { text = "▶" });
            }
            if (list != null && collection)
                tools.Add(new Button(Synchronize) { text = "Populate matching assets" });

            // Adding/removing collection members must not overwrite differing arrays on a multi-selection.
            tools.SetEnabled(!collection || !SerializedObject.isEditingMultipleObjects);
            TargetElement.Add(tools);
            if (collection && list?.AutoPopulate == true && !SerializedObject.isEditingMultipleObjects)
            {
                tools.RegisterCallback<AttachToPanelEvent>(_ => { EditorApplication.projectChanged += Synchronize; tools.schedule.Execute(Synchronize); });
                tools.RegisterCallback<DetachFromPanelEvent>(_ => EditorApplication.projectChanged -= Synchronize);
            }
        }

        IEnumerable<Object> Candidates()
        {
            string[] folders = selector?.SearchInFolders;
            if (!string.IsNullOrWhiteSpace(list?.Path)) folders = new[] { list.Path };
            if (folders != null && folders.Length > 0)
            {
                folders = folders.Select(path => path.Trim().TrimEnd('/')).Select(path =>
                    path.StartsWith("Assets", StringComparison.Ordinal) || path.StartsWith("Packages/", StringComparison.Ordinal) ? path : "Assets/" + path)
                    .Where(AssetDatabase.IsValidFolder).Distinct().ToArray();
                if (folders.Length == 0) yield break;
            }
            bool component = typeof(Component).IsAssignableFrom(type);
            string filter = (component ? "t:Prefab" : type == typeof(Object) ? "" : "t:" + type.Name) + " " + selector?.Filter;
            var guids = folders?.Length > 0 ? AssetDatabase.FindAssets(filter.Trim(), folders) : AssetDatabase.FindAssets(filter.Trim());
            var tags = Split(list?.Tags);
            var layers = Split(list?.LayerNames);
            MethodInfo method = string.IsNullOrEmpty(list?.CustomFilterMethod) ? null :
                ReflectionHelper.GetAllMethodsIncludingBaseNonPublic(Target.GetType()).FirstOrDefault(m =>
                    m.Name == list.CustomFilterMethod && m.ReturnType == typeof(bool) && m.GetParameters().Length == 1 &&
                    m.GetParameters()[0].ParameterType.IsAssignableFrom(type));
            if (!string.IsNullOrEmpty(list?.CustomFilterMethod) && method == null) yield break;
            foreach (string guid in guids.Distinct())
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetDatabase.IsValidFolder(path)) continue;
                var asset = component ? AssetDatabase.LoadAssetAtPath<GameObject>(path)?.GetComponent(type) : AssetDatabase.LoadAssetAtPath(path, type);
                if (asset == null || (!string.IsNullOrEmpty(list?.AssetNamePrefix) && !asset.name.StartsWith(list.AssetNamePrefix, StringComparison.OrdinalIgnoreCase))) continue;
                GameObject go = asset is Component c ? c.gameObject : asset as GameObject;
                if (tags.Length != 0 && (!go || !tags.Contains(go.tag))) continue;
                if (layers.Length != 0 && (!go || !layers.Contains(LayerMask.LayerToName(go.layer)))) continue;
                if (method != null && !(bool)method.Invoke(method.IsStatic ? null : Target, new object[] { asset })) continue;
                yield return asset;
            }
        }

        static string[] Split(string value) => (value ?? "").Split(new[] { ',', ';', '|' }, StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim()).ToArray();

        void Step(int direction)
        {
            var matches = Candidates().ToList();
            if (matches.Count == 0) return;
            int i = matches.IndexOf(SerializedProperty.objectReferenceValue);
            Assign(matches[i < 0 ? direction < 0 ? matches.Count - 1 : 0 : (i + direction + matches.Count) % matches.Count]);
        }

        void Synchronize()
        {
            if (SerializedObject.targetObject == null || !collection || SerializedObject.isEditingMultipleObjects) return;
            var matches = Candidates().ToList();
            var p = SerializedProperty;
            if (p.arraySize == matches.Count && matches.Select((obj, i) => p.GetArrayElementAtIndex(i).objectReferenceValue == obj).All(equal => equal)) return;
            p.arraySize = matches.Count;
            for (int i = 0; i < matches.Count; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = matches[i];
            SerializedObject.ApplyModifiedProperties();
        }

        void ShowMenu()
        {
            var menu = new GenericMenu();
            if (!collection) menu.AddItem(new GUIContent("None"), SerializedProperty.objectReferenceValue == null, () => Assign(null));
            foreach (var asset in Candidates())
            {
                bool selected = collection ? Index(asset) >= 0 : SerializedProperty.objectReferenceValue == asset;
                string name = selector?.FlattenTreeView == true ? asset.name : AssetDatabase.GetAssetPath(asset);
                menu.AddItem(new GUIContent(name), selected, () => Assign(asset));
            }
            if (menu.GetItemCount() == 0) menu.AddDisabledItem(new GUIContent("No matching assets"));
            menu.DropDown(choose.worldBound);
        }

        int Index(Object asset)
        {
            for (int i = 0; i < SerializedProperty.arraySize; i++)
                if (SerializedProperty.GetArrayElementAtIndex(i).objectReferenceValue == asset) return i;
            return -1;
        }

        void Assign(Object asset)
        {
            if (SerializedObject.targetObject == null) return;
            var p = SerializedProperty;
            if (!collection) p.objectReferenceValue = asset;
            else
            {
                if (SerializedObject.isEditingMultipleObjects) return;
                int i = Index(asset);
                if (i < 0 || selector?.IsUniqueList == false)
                {
                    int insert = p.arraySize++;
                    p.GetArrayElementAtIndex(insert).objectReferenceValue = asset;
                }
                else
                {
                    p.GetArrayElementAtIndex(i).objectReferenceValue = null;
                    p.DeleteArrayElementAtIndex(i);
                }
            }
            SerializedObject.ApplyModifiedProperties();
        }
    }
}
