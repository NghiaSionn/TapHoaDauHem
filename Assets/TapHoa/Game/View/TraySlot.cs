using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TapHoa.Game.View
{
    /// <summary>The parts of one slot of the tray. <see cref="DecorUiView"/> moves them. Main thread only.</summary>
    public sealed class TraySlot : MonoBehaviour
    {
        [SerializeField, Tooltip("Picture of the item.")]
        private Image _icon;

        [SerializeField, Tooltip("Holds the number, hidden for a single piece.")]
        private GameObject _badge;

        [SerializeField, Tooltip("How many pieces wait here.")]
        private TMP_Text _count;

        [SerializeField, Tooltip("Around the slot that takes the dragged piece.")]
        private GameObject _ring;

        /// <summary>True when no part is missing.</summary>
        public bool HasAllParts => _icon != null && _badge != null && _count != null && _ring != null;

        /// <summary>Picture of the item.</summary>
        public Image Icon => _icon;

        /// <summary>Holds the number.</summary>
        public GameObject Badge => _badge;

        /// <summary>How many pieces wait here.</summary>
        public TMP_Text Count => _count;

        /// <summary>Around the slot that takes the dragged piece.</summary>
        public GameObject Ring => _ring;
    }
}
