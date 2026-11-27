using UnityEngine.UIElements;

namespace Alchemy.Inspector
{
    public sealed class HideInNonPrefabsAttribute : HideInAttribute
    {
        public HideInNonPrefabsAttribute() : base(PrefabKind.NonPrefabInstance) { }
    }

    public sealed class HideInPrefabAssetsAttribute : HideInAttribute
    {
        public HideInPrefabAssetsAttribute() : base(PrefabKind.PrefabAsset) { }
    }

    public sealed class HideInPrefabInstancesAttribute : HideInAttribute
    {
        public HideInPrefabInstancesAttribute() : base(PrefabKind.PrefabInstance) { }
    }

    public sealed class HideInPrefabsAttribute : HideInAttribute
    {
        public HideInPrefabsAttribute() : base(PrefabKind.PrefabInstance | PrefabKind.PrefabAsset) { }
    }

    public sealed class DisableInNonPrefabsAttribute : DisableInAttribute
    {
        public DisableInNonPrefabsAttribute() : base(PrefabKind.NonPrefabInstance) { }
    }

    public sealed class DisableInPrefabAssetsAttribute : DisableInAttribute
    {
        public DisableInPrefabAssetsAttribute() : base(PrefabKind.PrefabAsset) { }
    }

    public sealed class DisableInPrefabInstancesAttribute : DisableInAttribute
    {
        public DisableInPrefabInstancesAttribute() : base(PrefabKind.PrefabInstance) { }
    }

    public sealed class DisableInPrefabsAttribute : DisableInAttribute
    {
        public DisableInPrefabsAttribute() : base(PrefabKind.PrefabInstance | PrefabKind.PrefabAsset) { }
    }
    public sealed class RequiredInPrefabAssetsAttribute : RequiredInAttribute
    {
        public RequiredInPrefabAssetsAttribute(string errorMessage = null, HelpBoxMessageType messageType = HelpBoxMessageType.Error)
            : base(PrefabKind.PrefabAsset, errorMessage) => MessageType = messageType;

        public RequiredInPrefabAssetsAttribute(HelpBoxMessageType messageType) : this(null, messageType) { }
    }

    public sealed class RequiredInPrefabInstancesAttribute : RequiredInAttribute
    {
        public RequiredInPrefabInstancesAttribute(string errorMessage = null, HelpBoxMessageType messageType = HelpBoxMessageType.Error)
            : base(PrefabKind.PrefabInstance, errorMessage) => MessageType = messageType;

        public RequiredInPrefabInstancesAttribute(HelpBoxMessageType messageType) : this(null, messageType) { }
    }
}
