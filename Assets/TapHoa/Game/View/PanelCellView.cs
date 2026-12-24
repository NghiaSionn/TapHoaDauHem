using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TapHoa.Game.View
{
    /// <summary>
    /// The parts of one cell of the computer panel, and its touches. <see cref="PanelView"/> fills it. A drag that scrolls
    /// the list is no tap. Main thread only.
    /// </summary>
    [RequireComponent(typeof(PressSquash))]
    public sealed class PanelCellView : MonoBehaviour, IPointerDownHandler, IPointerClickHandler
    {
        [SerializeField, Tooltip("Moves when the cell is refused.")]
        private RectTransform _body;

        [SerializeField, Tooltip("Picture of the item.")]
        private Image _icon;

        [SerializeField, Tooltip("Name of the item.")]
        private TMP_Text _name;

        [SerializeField, Tooltip("Price of a box or a piece.")]
        private TMP_Text _price;

        [SerializeField, Tooltip("Units in a box, or pieces that the player has.")]
        private TMP_Text _count;

        [SerializeField, Tooltip("Under the cell. Gone when it cannot be bought.")]
        private GameObject _shadow;

        [SerializeField, Tooltip("Around the bar.")]
        private GameObject _bar;

        [SerializeField, Tooltip("The part of the price that the player has. Its left edge is the pivot.")]
        private RectTransform _barFill;

        [SerializeField, Tooltip("Says that goods must be bought first, or that the player has too much decor.")]
        private Image _reason;

        [SerializeField, Tooltip("Size of a piece on the floor.")]
        private Image _footprint;

        /// <summary>True when no part is missing.</summary>
        public bool HasAllParts => _body != null && _icon != null && _name != null && _price != null && _count != null
            && _shadow != null && _bar != null && _barFill != null && _reason != null && _footprint != null;

        /// <summary>Called when a finger comes down on the cell.</summary>
        public Action Pressed { get; set; }

        /// <summary>Called when the finger goes up on the same cell without scrolling.</summary>
        public Action Tapped { get; set; }

        /// <summary>Moves when the cell is refused.</summary>
        public RectTransform Body => _body;

        /// <summary>Picture of the item.</summary>
        public Image Icon => _icon;

        /// <summary>Name of the item.</summary>
        public TMP_Text Name => _name;

        /// <summary>Price of a box or a piece.</summary>
        public TMP_Text Price => _price;

        /// <summary>Units in a box, or pieces that the player has.</summary>
        public TMP_Text Count => _count;

        /// <summary>Under the cell.</summary>
        public GameObject Shadow => _shadow;

        /// <summary>Around the bar.</summary>
        public GameObject Bar => _bar;

        /// <summary>The filled part of the bar.</summary>
        public RectTransform BarFill => _barFill;

        /// <summary>The small picture for a reason.</summary>
        public Image Reason => _reason;

        /// <summary>Size of a piece on the floor.</summary>
        public Image Footprint => _footprint;

        /// <summary>Gives way under a finger.</summary>
        public PressSquash Squash => GetComponent<PressSquash>();

        /// <inheritdoc/>
        public void OnPointerDown(PointerEventData eventData) => Pressed?.Invoke();

        /// <inheritdoc/>
        public void OnPointerClick(PointerEventData eventData)
        {
            if (!TouchSurface.IsCancelled(eventData)) Tapped?.Invoke();
        }
    }
}
