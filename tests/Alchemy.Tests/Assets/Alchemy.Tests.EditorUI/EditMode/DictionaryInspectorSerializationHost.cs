#if ALCHEMY_SUPPORT_SERIALIZATION
using System;
using System.Collections.Generic;
using Alchemy.Inspector;
using Alchemy.Serialization;
using UnityEngine;

namespace Alchemy.Tests.EditorUI.EditMode
{
    [AlchemySerialize]
    public partial class DictionaryInspectorSerializationHost : ScriptableObject
    {
        [NonSerialized, AlchemySerializeField, DictionaryDrawerSettings]
        public Dictionary<string, int> counts = new();
    }
}
#endif
