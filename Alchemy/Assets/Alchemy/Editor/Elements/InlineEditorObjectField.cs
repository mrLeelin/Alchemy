using System;
using Alchemy.Inspector;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.Assertions;
using UnityEngine.UIElements;

namespace Alchemy.Editor.Elements
{
    /// <summary>
    /// Visual Element that draws the ObjectField of the InlineEditor attribute
    /// </summary>
    public sealed class InlineEditorObjectField : BindableElement
    {
        public InlineEditorObjectField(SerializedProperty property, Type type)
        {
            Assert.IsTrue(property.propertyType == SerializedPropertyType.ObjectReference);
            boundProperty = property;
            settings = property.GetAttribute<InlineEditorAttribute>() ?? new InlineEditorAttribute();

            style.minHeight = EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;

            foldout = new Foldout()
            {
                text = ObjectNames.NicifyVariableName(property.displayName)
            };
            var toggle = foldout.Q<Toggle>();
            var clickable = InternalAPIHelper.GetClickable(toggle);
            InternalAPIHelper.SetAcceptClicksIfDisabled(clickable, true);

            foldout.BindProperty(property);
            if (settings.Expanded) foldout.value = true;

            inspectorContainer = new VisualElement();

            field = new ObjectField()
            {
                label = ObjectNames.NicifyVariableName(property.displayName),
                objectType = type,
                allowSceneObjects = !property.GetFieldInfo().HasCustomAttribute<AssetsOnlyAttribute>(),
                value = property.objectReferenceValue
            };
            field.style.position = Position.Absolute;
            field.style.width = Length.Percent(100f);
            GUIHelper.ScheduleAdjustLabelWidth(field);

            RegisterCallback<AttachToPanelEvent>(OnAttachToPanel);
            RegisterCallback<DetachFromPanelEvent>(OnDetachFromPanel);

            OnPropertyChanged(property);
            field.RegisterValueChangedCallback(x =>
            {
                property.objectReferenceValue = x.newValue;
                property.serializedObject.ApplyModifiedProperties();
                OnPropertyChanged(property);
            });

            Add(foldout);
            Add(field);
        }

        readonly SerializedProperty boundProperty;
        readonly InlineEditorAttribute settings;
        readonly Foldout foldout;
        readonly VisualElement inspectorContainer;
        readonly ObjectField field;
        SerializedObject inlineSerializedObject;
        bool isNull;

        public bool IsObjectNull => isNull;

        public string Label
        {
            get
            {
                if (isNull) return field.Q<Label>().text;
                else return foldout.text;
            }
            set
            {
                if (isNull) field.Q<Label>().text = value;
                else foldout.text = value;
            }
        }

        void OnPropertyChanged(SerializedProperty property)
        {
            isNull = property.objectReferenceValue == null;

            field.Q<Label>().text = isNull ? ObjectNames.NicifyVariableName(property.displayName) : string.Empty;
            field.pickingMode = PickingMode.Ignore;

            var objectField = field.Q<ObjectField>();
            objectField.pickingMode = PickingMode.Ignore;

            var label = objectField.Q<Label>();
            label.pickingMode = PickingMode.Ignore;

            Build(property);
        }

        void OnAttachToPanel(AttachToPanelEvent _)
        {
            if (inlineSerializedObject != null) return;
            Build(boundProperty);
        }

        // DetachFromPanelEvent reaches this element before its children, so drop the
        // inline inspector here. The next attach builds a new one.
        void OnDetachFromPanel(DetachFromPanelEvent _) => DisposeInlineSerializedObject();

        void Build(SerializedProperty property)
        {
            var reference = property.objectReferenceValue;
            if (reference != null && inlineSerializedObject != null && inlineSerializedObject.targetObject == reference)
                return;

            DisposeInlineSerializedObject();

            var toggle = foldout.Q<Toggle>();

            isNull = reference == null;
            bool hideField = settings.ObjectFieldMode == InlineEditorObjectFieldModes.CompletelyHidden ||
                settings.ObjectFieldMode == InlineEditorObjectFieldModes.Hidden && !isNull;
            field.style.display = hideField ? DisplayStyle.None : DisplayStyle.Flex;
            toggle.style.display = isNull || hideField ? DisplayStyle.None : DisplayStyle.Flex;
            foldout.style.display = hideField ? DisplayStyle.None : DisplayStyle.Flex;
            if (settings.ObjectFieldMode == InlineEditorObjectFieldModes.Boxed)
            {
                var border = new UnityEngine.Color(.45f, .45f, .45f, .5f);
                style.borderLeftColor = style.borderRightColor = style.borderBottomColor = style.borderTopColor = border;
                style.borderLeftWidth = style.borderRightWidth = style.borderBottomWidth = style.borderTopWidth = 1;
            }
            if (!isNull)
            {
                foldout.Add(new VisualElement() { style = { height = EditorGUIUtility.standardVerticalSpacing } });
                var so = new SerializedObject(reference);
                inlineSerializedObject = so;
                if (settings.DrawHeader) inspectorContainer.Add(new Label(reference.name + " (" + reference.GetType().Name + ")"));
                if (settings.DrawGUI)
                {
                    InspectorHelper.BuildElements(so, inspectorContainer, so.targetObject, name => so.FindProperty(name));
                    inspectorContainer.Bind(so);
                }
                if (settings.DrawPreview)
                {
                    var preview = new Image { scaleMode = UnityEngine.ScaleMode.ScaleToFit };
                    preview.style.height = Math.Max(16, settings.PreviewHeight);
                    inspectorContainer.Add(preview);
                    preview.schedule.Execute(() =>
                    {
                        if (reference) preview.image = AssetPreview.GetAssetPreview(reference) ?? AssetPreview.GetMiniThumbnail(reference);
                    }).Every(100).Until(() => !reference || !AssetPreview.IsLoadingAssetPreview(reference.GetInstanceID()));
                }
                // Hidden object selectors must still draw their data even if Unity restores a collapsed foldout binding.
                if (hideField) Add(inspectorContainer);
                else foldout.Add(inspectorContainer);
            }
        }

        void DisposeInlineSerializedObject()
        {
            if (inlineSerializedObject == null) return;

            // Unbind and remove children before Dispose. Parent detach is delivered
            // first; child detach callbacks must still see a live SerializedObject.
            inspectorContainer.Unbind();
            inspectorContainer.Clear();
            inspectorContainer.RemoveFromHierarchy();
            foldout.Clear();
            inlineSerializedObject.Dispose();
            inlineSerializedObject = null;
        }
    }
}
