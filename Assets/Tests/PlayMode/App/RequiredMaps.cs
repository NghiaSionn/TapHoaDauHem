using System.Collections.Generic;
using TapHoa.Game.Data;
using UnityEngine;

namespace TapHoa.Tests.PlayMode.App
{
    /// <summary>The map assets that every GameRoot needs. A new asset is the map of tier 1.</summary>
    /// <example><code>SetField(root, "_mapAssets", RequiredMaps.Create(_created));</code></example>
    internal static class RequiredMaps
    {
        /// <summary>Creates the asset and adds it to <paramref name="created"/>, for the test to destroy.</summary>
        public static ShopMapAsset[] Create(List<Object> created)
        {
            var asset = ScriptableObject.CreateInstance<ShopMapAsset>();
            created.Add(asset);
            return new[] { asset };
        }
    }
}
