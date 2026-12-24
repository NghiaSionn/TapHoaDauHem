using System.Collections.Generic;
using TapHoa.Game.Data;
using UnityEngine;

namespace TapHoa.Game.View
{
    /// <summary>
    /// The model of one unit of some goods, switched off in the scene and copied to every place that shows it. Its origin
    /// is where the unit stands. Since version 0.2 any shelf can sell any goods, so the model belongs to the goods and not
    /// to a shelf. Main thread only.
    /// </summary>
    /// <example><code>GoodModel model = GoodModel.Find(models, "good_noodle");</code></example>
    public sealed class GoodModel : MonoBehaviour
    {
        [SerializeField, Tooltip("The goods that look like this.")]
        private GoodAsset _good;

        [SerializeField, Tooltip("The sign of a shelf that sells them, in the colour of their tape.")]
        private Material _signMaterial;

        /// <summary>The goods that look like this.</summary>
        public GoodAsset Good => _good;

        /// <summary>For the sign of a shelf that sells these goods.</summary>
        public Material SignMaterial => _signMaterial;

        /// <summary>The model of these goods, or null.</summary>
        public static GoodModel Find(IReadOnlyList<GoodModel> models, string goodId)
        {
            for (int i = 0; i < models.Count; i++)
            {
                if (models[i]._good != null && models[i]._good.ToSource().Id == goodId) return models[i];
            }

            return null;
        }
    }
}
