using System;
using Alchemy.Inspector;
using UnityEngine.UIElements;

namespace Alchemy.Editor
{
    /// <summary>
    /// Base class for implementing Alchemy group attribute drawing process.
    /// </summary>
    public abstract class AlchemyGroupDrawer
    {
        /// <summary>
        /// Create a visual element that will be the root of the group.
        /// </summary>
        /// <param name="label">Label text</param>
        public abstract VisualElement CreateRootElement(string label);

        internal virtual VisualElement CreateRootElement(string label, object target, Func<object> getCurrentTarget) => CreateRootElement(label);

        internal virtual VisualElement CreateBoundRoot(string label, object target, Func<object> getCurrentTarget,
            UnityEditor.SerializedObject serialized, Func<string, UnityEditor.SerializedProperty> findProperty, Action commitReflected = null)
            => CreateRootElement(label, target, getCurrentTarget);

        /// <summary>
        /// Returns the corresponding visual element when the root visual element differs depending on the attribute value.
        /// </summary>
        /// <param name="attribute">Target attribute</param>
        public virtual VisualElement GetGroupElement(Attribute attribute) => null;

        // A group can be declared on several members. Options apply only to their exact group path.
        internal virtual void RegisterDeclaration(PropertyGroupAttribute declaration) { }

        /// <summary>
        /// ID used to identify the group.
        /// </summary>
        public string UniqueId => uniqueId;

        string uniqueId;

        internal void SetUniqueId(string id)
        {
            this.uniqueId = id;
        }
    }
}
