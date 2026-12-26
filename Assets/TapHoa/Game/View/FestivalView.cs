using TapHoa.Logic.Feature;
using UnityEngine;

namespace TapHoa.Game.View
{
    /// <summary>Hangs up what belongs to the festival of today: design/gdd/festivals.md. Main thread only.</summary>
    /// <example><code>festivalView.Bind(festivals);</code></example>
    public sealed class FestivalView : GameView
    {
        [SerializeField, Tooltip("Everything of Tết, switched off.")]
        private GameObject _tet;

        [SerializeField, Tooltip("Everything of the full moon festival, switched off.")]
        private GameObject _midAutumn;

        private IFestivals _festivals;

        /// <summary>False when a field is empty.</summary>
        public bool HasAllParts => _tet != null && _midAutumn != null;

        /// <summary>Shows the festival of <paramref name="festivals"/> from now on.</summary>
        public void Bind(IFestivals festivals)
        {
            _festivals = festivals;
            LateTick();
        }

        /// <inheritdoc/>
        public override void Unbind() => _festivals = null;

        /// <summary>Call once for each frame, after the rules. The day may change while the game is open.</summary>
        public void LateTick()
        {
            UiParts.Show(_tet, _festivals.Today == Festival.Tet);
            UiParts.Show(_midAutumn, _festivals.Today == Festival.MidAutumn);
        }
    }
}
