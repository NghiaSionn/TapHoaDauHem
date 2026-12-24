using System.Collections.Generic;
using UnityEngine;

namespace TapHoa.Game.View
{
    /// <summary>
    /// A place that shows one unit of any goods, away from the shelf: a copy of the unit of each shelf, of which at most
    /// one is switched on. Main thread only.
    /// </summary>
    /// <example><code>
    /// var unit = new UnitModel("Unit", hands, shelfViews);
    /// unit.Show("good_noodle");
    /// unit.Show(null);
    /// </code></example>
    public sealed class UnitModel
    {
        private readonly string[] _goodIds;
        private readonly GameObject[] _models;
        private int _shown = -1;

        /// <summary>Makes every copy at once, so that nothing is made while the player walks.</summary>
        public UnitModel(string name, Transform parent, IReadOnlyList<ShelfView> shelves)
        {
            Root = new GameObject(name).transform;
            Root.SetParent(parent, false);
            _goodIds = new string[shelves.Count];
            _models = new GameObject[shelves.Count];
            for (int i = 0; i < shelves.Count; i++)
            {
                _goodIds[i] = shelves[i].ReadDef().GoodId;
                Transform model = Object.Instantiate(shelves[i].ItemTemplate, Root);
                model.localPosition = Vector3.zero;
                model.gameObject.SetActive(false);
                _models[i] = model.gameObject;
            }
        }

        /// <summary>Move, turn and scale this. A unit stands on it.</summary>
        public Transform Root { get; }

        /// <summary>Shows one unit of these goods. Null, or goods without a shelf, shows nothing.</summary>
        public void Show(string goodId)
        {
            int wanted = -1;
            for (int i = 0; i < _goodIds.Length; i++)
            {
                if (goodId != null && _goodIds[i] == goodId) wanted = i;
            }

            if (wanted == _shown) return;

            if (_shown >= 0) _models[_shown].SetActive(false);
            if (wanted >= 0) _models[wanted].SetActive(true);
            _shown = wanted;
        }
    }
}
