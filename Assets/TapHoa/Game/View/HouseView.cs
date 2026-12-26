using System;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using TMPro;
using UnityEngine;

namespace TapHoa.Game.View
{
    /// <summary>
    /// Lets the roof and the wall to the street fade while the shopkeeper is in the shop. The shader TapHoa/House does
    /// the drawing. Main thread only. Rules: design/gdd/shop-layout.md, core rule 2.
    /// </summary>
    /// <example><code>_houseView.Bind(layout, shopkeeper, decorateMode, realTime); _houseView.LateTick();</code></example>
    public sealed class HouseView : GameView
    {
        private static readonly int HouseId = Shader.PropertyToID("_TapHoaHouse");

        [SerializeField, Tooltip("The roofs with the walls to the street, one for each size of the shop.")]
        private Renderer[] _fronts = Array.Empty<Renderer>();

        [SerializeField, Tooltip("The name over the street. It shrinks away with the roof.")]
        private TMP_Text _sign;

        [SerializeField, Tooltip("The house stays whole this long at the start. Seconds.")]
        private float _firstLook = 0.9f;

        [SerializeField, Tooltip("The roof comes or goes in this time. Seconds.")]
        private float _fadeTime = 0.45f;

        private IShopkeeper _shopkeeper;
        private IDecorateMode _mode;
        private IRealTime _time;
        private HouseFade _fade;
        private float _shown = -1f;
        private Vector3 _signSize;
        private Transform _signPlace;
        private GameObject _signObject;

        /// <summary>True when every slot in the Inspector is filled.</summary>
        /// <example><code>if (!view.HasAllParts) Report(view);</code></example>
        public bool HasAllParts => _sign != null && _fronts.Length > 0
            && Array.TrueForAll(_fronts, front => front != null);

        /// <summary>Gives the view what it follows. Call it once, after the map is there.</summary>
        /// <example><code>view.Bind(layout, shopkeeper, decorateMode, realTime);</code></example>
        public void Bind(IShopLayoutRead layout, IShopkeeper shopkeeper, IDecorateMode mode, IRealTime time)
        {
            _shopkeeper = shopkeeper;
            _mode = mode;
            _time = time;
            _fade = new HouseFade(layout.Anchors.Door.Y, _firstLook, _fadeTime);
            _signPlace = _sign.transform;
            _signObject = _sign.gameObject;
            _signSize = _signPlace.localScale;
            Show(_fade.Shown);
        }

        /// <inheritdoc/>
        public override void Unbind()
        {
            if (_fade != null && _sign != null) _sign.transform.localScale = _signSize;
            _fade = null;

            // Numbers of shaders outlive the shop, also between two plays in the editor.
            Shader.SetGlobalFloat(HouseId, 1f);
        }

        /// <summary>Shows how much of the house is there. Call it once in each frame.</summary>
        /// <example><code>view.LateTick();</code></example>
        public void LateTick()
        {
            _fade.Tick(_shopkeeper.Position.Y, _mode.IsActive, _time.RealDelta);
            if (_fade.Shown != _shown) Show(_fade.Shown);
        }

        private void Show(float shown)
        {
            _shown = shown;
            float soft = shown * shown * (3f - 2f * shown);
            Shader.SetGlobalFloat(HouseId, soft);
            UiParts.Show(_signObject, soft > 0f);

            // Not its alpha: that builds the letters again in every frame, and that allocates.
            _signPlace.localScale = _signSize * soft;
        }
    }
}
