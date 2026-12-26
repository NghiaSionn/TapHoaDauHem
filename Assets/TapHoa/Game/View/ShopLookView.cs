using System;
using TapHoa.Logic.Feature;
using TMPro;
using UnityEngine;

namespace TapHoa.Game.View
{
    /// <summary>
    /// The floor, the paint and the two signs of the shop. It changes which material a part uses, and never a material.
    /// Rules: design/gdd/shop-look.md. Main thread only.
    /// </summary>
    /// <example><code>shopLookView.Bind(look);</code></example>
    public sealed class ShopLookView : GameView
    {
        [SerializeField, Tooltip("One for each floor and each paint.")]
        private Coat[] _coats = Array.Empty<Coat>();

        [SerializeField, Tooltip("The floors of the small and of the big shop.")]
        private Renderer[] _floors = Array.Empty<Renderer>();

        [SerializeField, Tooltip("The walls of the small and of the big shop.")]
        private Renderer[] _walls = Array.Empty<Renderer>();

        [SerializeField, Tooltip("The parts of the house that fade.")]
        private Renderer[] _fronts = Array.Empty<Renderer>();

        [SerializeField, Tooltip("The name inside and the name over the street.")]
        private TMP_Text[] _signs = Array.Empty<TMP_Text>();

        private IShopLook _look;

        /// <summary>False when a field is empty.</summary>
        public bool HasAllParts => _coats.Length > 0 && Array.TrueForAll(_coats, coat => coat.Main != null)
            && _floors.Length > 0 && Array.TrueForAll(_floors, part => part != null)
            && _walls.Length > 0 && Array.TrueForAll(_walls, part => part != null)
            && _fronts.Length > 0 && Array.TrueForAll(_fronts, part => part != null)
            && _signs.Length > 0 && Array.TrueForAll(_signs, sign => sign != null);

        /// <summary>Connects the view and shows the shop as it is.</summary>
        public void Bind(IShopLook look)
        {
            _look = look;
            _look.Changed += Draw;
            Draw();
        }

        /// <inheritdoc/>
        public override void Unbind()
        {
            if (_look == null) return;

            _look.Changed -= Draw;
            _look = null;
        }

        private void Draw()
        {
            Coat floor = Find(_look.Floor);
            Coat wall = Find(_look.Wall);
            foreach (Renderer part in _floors) part.sharedMaterial = floor.Main;
            foreach (Renderer part in _walls) part.sharedMaterial = wall.Main;
            foreach (Renderer part in _fronts) part.sharedMaterial = wall.House;
            foreach (TMP_Text sign in _signs) sign.text = _look.Name;
        }

        private Coat Find(string id)
        {
            int index = Array.FindIndex(_coats, coat => coat.Id == id);
            if (index < 0) throw new InvalidOperationException($"No material for {id}");

            return _coats[index];
        }

        [Serializable]
        private struct Coat
        {
            [Tooltip("As in the look tuning.")]
            public string Id;

            [Tooltip("For the floor or the walls.")]
            public Material Main;

            [Tooltip("For the parts that fade. Empty for a floor.")]
            public Material House;
        }
    }
}
