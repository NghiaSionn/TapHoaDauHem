using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TapHoa.Game.View
{
    /// <summary>Makes a button smaller while a finger is on it. Rules: ADR-0012, section 2. Main thread only.</summary>
    /// <example><code>squash.IsSoft = canBuy; // a dim cell stays as it is</code></example>
    public sealed class PressSquash : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private const float PressedScale = 0.9f;

        // What takes the touches. It stays as big as before, or a quick tap on the edge would miss when it ends.
        private Graphic[] _targets;

        /// <summary>False for a button that does not give way.</summary>
        public bool IsSoft { get; set; } = true;

        /// <inheritdoc/>
        public void OnPointerDown(PointerEventData eventData)
        {
            if (IsSoft) SetScale(PressedScale);
        }

        /// <inheritdoc/>
        public void OnPointerUp(PointerEventData eventData) => SetScale(1f);

        /// <inheritdoc/>
        public void OnPointerExit(PointerEventData eventData) => SetScale(1f);

        private void OnDisable() => SetScale(1f);

        private void SetScale(float scale)
        {
            UiParts.Scale(transform, scale);
            _targets ??= Array.FindAll(GetComponentsInChildren<Graphic>(true), graphic => graphic.raycastTarget);
            foreach (Graphic target in _targets)
            {
                Vector2 lost = target.rectTransform.rect.size * ((1f / scale - 1f) / 2f);
                target.raycastPadding = new Vector4(-lost.x, -lost.y, -lost.x, -lost.y);
            }
        }
    }
}
