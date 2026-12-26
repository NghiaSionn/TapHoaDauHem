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

        [SerializeField, Tooltip("The packaging of long ago. Empty when there is none.")]
        private Mesh _oldMesh;

        [SerializeField, Tooltip("Its picture, for the book of the shop.")]
        private Sprite _oldIcon;

        private Mesh _newMesh;

        /// <summary>The goods that look like this.</summary>
        public GoodAsset Good => _good;

        /// <summary>For the sign of a shelf that sells these goods.</summary>
        public Material SignMaterial => _signMaterial;

        /// <summary>Whether there is a packaging of long ago.</summary>
        public bool HasOldPackaging => _oldMesh != null && _oldIcon != null;

        /// <summary>The picture of the packaging of long ago, or null.</summary>
        public Sprite OldIcon => _oldIcon;

        /// <summary>How one unit looks now. Null for a model without a mesh.</summary>
        public Mesh Mesh { get; private set; }

        /// <summary>Changes the packaging. The places that show the goods look at <see cref="Mesh"/>.</summary>
        /// <example><code>model.SetOld(oldPackaging.IsOn("good_noodle"));</code></example>
        public void SetOld(bool isOld)
        {
            if (_newMesh == null)
            {
                var filter = GetComponentInChildren<MeshFilter>(true);
                if (filter != null) _newMesh = filter.sharedMesh;
            }

            Mesh = isOld && _oldMesh != null ? _oldMesh : _newMesh;
        }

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
