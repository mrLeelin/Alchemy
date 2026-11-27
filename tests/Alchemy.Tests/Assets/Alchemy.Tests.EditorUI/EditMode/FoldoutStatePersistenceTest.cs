using System;
using System.Collections;
using System.Reflection;
using Alchemy.Editor;
using Alchemy.Editor.Elements;
using Alchemy.Inspector;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Alchemy.Tests.EditorUI.EditMode
{
    /// <summary>
    /// Verifies that the saved open/close state of a [Button] foldout and a [FoldoutGroup]
    /// only follows the foldout itself, not the bool controls placed inside it.
    /// </summary>
    public class FoldoutStatePersistenceTest
    {
        [Serializable]
        class ButtonOptions
        {
            public int count;
        }

        class ButtonTarget
        {
            [Button]
            public void Run(ButtonOptions options) { }
        }

        class GroupTarget
        {
            [FoldoutGroup("Group")] public int first;
            [FoldoutGroup("Group", true)] public int second;
            [FoldoutGroup("Parent/Nested", Expanded = true)] public int nested;
            [BoxGroup("Box")] public int boxFirst;
            [BoxGroup("Box", CenterLabel = true, LabelText = "Display label")] public int boxSecond;
            [BoxGroup("LateParent/Child")] public int childFirst;
            [FoldoutGroup("LateParent", true)] public int parentSecond;
        }

        class TitleBase
        {
            protected string GetTitle() => "From method";
        }

        class BoxTitles : TitleBase
        {
            public string Title;
            public string ComputedTitle => Title + "!";

            [BoxGroup("$Title", centerLabel: true)] public int fromField;
            [BoxGroup("Computed", LabelText = "$ComputedTitle")] public int fromProperty;
            [BoxGroup("Method", LabelText = "$GetTitle")] public int fromMethod;
        }

        const string GroupName = "Group";

        static readonly MethodInfo RunMethod = typeof(ButtonTarget).GetMethod(nameof(ButtonTarget.Run));

        // Only used to reset the persisted state between tests; assertions go through a rebuilt element instead.
        static readonly string ButtonConfigKey =
            $"{typeof(ButtonTarget).FullName}_{nameof(ButtonTarget.Run)}_{nameof(ButtonOptions)}_MethodButton";
        static readonly string GroupConfigKey =
            $"AlchemyGroupId_{typeof(GroupTarget).FullName}_{GroupName}_FoldoutGroup";

        EditorWindow window;

        [SetUp]
        public void SetUp()
        {
            ClearSavedState();
            // Fails loudly if the keys above drift from the production keys and stale state leaks between runs.
            Assert.That(CreateButtonFoldout().value, Is.False);
            Assert.That(CreateGroupFoldout().value, Is.EqualTo(AlchemySettings.GetOrCreateSettings().ExpandFoldoutGroupsByDefault));
        }

        [TearDown]
        public void TearDown()
        {
            if (window != null) UnityEngine.Object.DestroyImmediate(window);
            ClearSavedState();
        }

        /// <summary>
        /// Opening and closing a nested foldout of a class-typed parameter must not collapse the saved [Button] foldout.
        /// </summary>
        [UnityTest]
        public IEnumerator MethodButton_NestedFoldoutChange_KeepsSavedFoldoutState()
        {
            Foldout foldout = ShowButtonFoldout();
            yield return null;
            foldout.value = true;
            yield return null;

            Foldout nestedFoldout = foldout.contentContainer.Q<Foldout>();
            Assert.That(nestedFoldout, Is.Not.Null);
            nestedFoldout.value = true;
            yield return null;
            nestedFoldout.value = false;
            yield return null;

            Assert.That(CreateButtonFoldout().value, Is.True);
        }

        /// <summary>
        /// Changing a bool control inside a [FoldoutGroup] must not be stored as the open/close state of the group.
        /// </summary>
        [UnityTest]
        public IEnumerator FoldoutGroup_ChildBoolChange_KeepsSavedFoldoutState()
        {
            Foldout foldout = CreateGroupFoldout();
            Toggle childToggle = new Toggle();
            foldout.Add(childToggle);
            window = EditModeEditorTestUtility.ShowInWindow(foldout);
            yield return null;
            foldout.value = true;
            yield return null;

            childToggle.value = true;
            yield return null;
            childToggle.value = false;
            yield return null;

            Assert.That(CreateGroupFoldout().value, Is.True);
        }

        [Test]
        public void FoldoutGroup_MergesExplicitInitialStateFromLaterDeclaration_AndHonorsSavedState()
        {
            var group = InspectorHelper.BuildInspectorNode(typeof(GroupTarget)).FindChild(GroupName);
            var foldout = (Foldout)group.Drawer.CreateRootElement(group.Name);
            Assert.That(foldout.value, Is.True);
            Assert.That(foldout.Q<Toggle>().ClassListContains("alchemy-inspector-group__header"), Is.True);

            EditorUserSettings.SetConfigValue(GroupConfigKey, bool.FalseString);
            Assert.That(((Foldout)group.Drawer.CreateRootElement(group.Name)).value, Is.False);
        }

        [Test]
        public void FoldoutGroup_NestedInitialStateDoesNotChangeParentDefault()
        {
            var parent = InspectorHelper.BuildInspectorNode(typeof(GroupTarget)).FindChild("Parent");
            var nested = parent.FindChild("Nested");
            var parentElement = (Foldout)parent.Drawer.CreateRootElement(parent.Name);
            var nestedElement = (Foldout)nested.Drawer.CreateRootElement(nested.Name);
            Assert.That(parentElement.value, Is.EqualTo(AlchemySettings.GetOrCreateSettings().ExpandFoldoutGroupsByDefault));
            Assert.That(nestedElement.value, Is.True);
        }

        [Test]
        public void FoldoutGroup_ExplicitParentAfterNestedMember_UsesItsOwnDrawer()
        {
            var parent = InspectorHelper.BuildInspectorNode(typeof(GroupTarget)).FindChild("LateParent");
            var parentElement = parent.Drawer.CreateRootElement(parent.Name);
            Assert.That(parentElement, Is.TypeOf<Foldout>());
            Assert.That(((Foldout)parentElement).value, Is.True);
            Assert.That(parent.FindChild("Child").Drawer, Is.TypeOf<Alchemy.Editor.Drawers.BoxGroupDrawer>());
        }

        [Test]
        public void BoxGroup_UsesLiteralHeaderAndAlignmentFromLaterDeclaration()
        {
            var group = InspectorHelper.BuildInspectorNode(typeof(GroupTarget)).FindChild("Box");
            var header = group.Drawer.CreateRootElement(group.Name).Q<Label>(className: "alchemy-inspector-group__header");
            Assert.That(header.text, Is.EqualTo("Display label"));
            Assert.That(header.style.unityTextAlign.value, Is.EqualTo(TextAnchor.MiddleCenter));

            var hidden = AlchemyEditorUtility.CreateGroupDrawer(new BoxGroupAttribute("Box", false), typeof(GroupTarget));
            Assert.That(hidden.CreateRootElement("Box").Q<Label>(), Is.Null);
        }

        [Test]
        public void BoxGroup_ResolvesFieldsPropertiesAndInheritedMethods()
        {
            var target = new BoxTitles { Title = "Current" };
            var root = InspectorHelper.BuildInspectorNode(typeof(BoxTitles));
            Label Header(string path)
            {
                var group = root.FindChild(path);
                return group.Drawer.CreateRootElement(group.Name, target, null).Q<Label>();
            }

            Assert.That(Header("$Title").text, Is.EqualTo("Current"));
            Assert.That(Header("$Title").style.unityTextAlign.value, Is.EqualTo(TextAnchor.MiddleCenter));
            Assert.That(Header("Computed").text, Is.EqualTo("Current!"));
            Assert.That(Header("Method").text, Is.EqualTo("From method"));
        }

        [UnityTest]
        public IEnumerator BoxGroup_UpdatesDynamicHeaderWhenOwnerChanges()
        {
            var current = new BoxTitles();
            var group = InspectorHelper.BuildInspectorNode(typeof(BoxTitles)).FindChild("$Title");
            var element = group.Drawer.CreateRootElement(group.Name, current, () => current);
            var header = element.Q<Label>();
            Assert.That(header.text, Is.EqualTo("Null"));
            window = EditModeEditorTestUtility.ShowInWindow(element);
            current = new BoxTitles { Title = "Changed" };
            double timeout = EditorApplication.timeSinceStartup + 3;
            while (header.text != "Changed" && EditorApplication.timeSinceStartup < timeout)
                yield return null;

            Assert.That(header.text, Is.EqualTo("Changed"));
        }

        Foldout ShowButtonFoldout()
        {
            MethodButton button = new MethodButton(new ButtonTarget(), RunMethod);
            window = EditModeEditorTestUtility.ShowInWindow(button);
            return button.Q<Foldout>();
        }

        // A freshly built element restores its state from the saved value, like re-selecting the object in the Inspector.
        static Foldout CreateButtonFoldout()
        {
            MethodButton button = new MethodButton(new ButtonTarget(), RunMethod);
            return button.Q<Foldout>();
        }

        static Foldout CreateGroupFoldout()
        {
            AlchemyGroupDrawer drawer = AlchemyEditorUtility.CreateGroupDrawer(new FoldoutGroupAttribute(GroupName), typeof(GroupTarget));
            return (Foldout)drawer.CreateRootElement(GroupName);
        }

        static void ClearSavedState()
        {
            EditorUserSettings.SetConfigValue(ButtonConfigKey, null);
            EditorUserSettings.SetConfigValue(GroupConfigKey, null);
        }
    }
}
