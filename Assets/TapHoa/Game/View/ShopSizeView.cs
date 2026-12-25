using System;
using UnityEngine;

namespace TapHoa.Game.View
{
    /// <summary>
    /// Shows the walls, the floor and the houses of the small or of the big shop. The size never changes while the scene
    /// runs. Rules: design/gdd/shop-tier.md. Main thread only.
    /// </summary>
    /// <example><code>shopSizeView.Bind(isBig: false);</code></example>
    public sealed class ShopSizeView : GameView
    {
        [SerializeField, Tooltip("Only in the small shop.")]
        private GameObject[] _small = Array.Empty<GameObject>();

        [SerializeField, Tooltip("Only in the big shop, also its shelves.")]
        private GameObject[] _big = Array.Empty<GameObject>();

        /// <summary>True when the scene sets everything. The scene check asks.</summary>
        public bool HasAllParts => _small.Length > 0 && _big.Length > 0
            && Array.TrueForAll(_small, part => part != null) && Array.TrueForAll(_big, part => part != null);

        /// <summary>Shows one of the two.</summary>
        /// <param name="isBig">The big shop.</param>
        public void Bind(bool isBig)
        {
            foreach (GameObject part in _small) part.SetActive(!isBig);
            foreach (GameObject part in _big) part.SetActive(isBig);
        }

        /// <inheritdoc/>
        public override void Unbind()
        {
        }
    }
}
