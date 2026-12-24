using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TapHoa.Game.View
{
    /// <summary>
    /// A button that does nothing when Android takes the touch away, for example for its own swipe from the edge.
    /// Rules: ADR-0006, section 2. Main thread only.
    /// </summary>
    /// <example><code>gameObject.AddComponent&lt;TouchButton&gt;().onClick.AddListener(OnExit);</code></example>
    public sealed class TouchButton : Button
    {
        /// <inheritdoc/>
        public override void OnPointerClick(PointerEventData eventData)
        {
            if (!TouchSurface.IsCancelled(eventData)) base.OnPointerClick(eventData);
        }
    }
}
