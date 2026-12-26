using System.Collections.Generic;
using UnityEngine;

namespace TapHoa.Game.View
{
    /// <summary>
    /// A place that shows one unit of any goods, away from the shelf. One object is enough for every kind of goods: it
    /// takes over the mesh of the kind it shows. Main thread only.
    /// </summary>
    /// <example><code>
    /// var unit = new UnitModel("Unit", hands, goodModels);
    /// unit.Show("good_noodle");
    /// unit.Show(null);
    /// </code></example>
    public sealed class UnitModel
    {
        private readonly string[] _goodIds;
        private readonly GoodModel[] _models;
        private readonly Material[] _materials;
        private readonly GameObject _object;
        private readonly MeshFilter _filter;
        private readonly MeshRenderer _renderer;
        private int _shown = -1;
        private Mesh _shownMesh;

        /// <summary>Makes the object at once, so that nothing is made while the player walks.</summary>
        public UnitModel(string name, Transform parent, IReadOnlyList<GoodModel> goods)
        {
            Root = new GameObject(name).transform;
            Root.SetParent(parent, false);
            _object = new GameObject("Goods", typeof(MeshFilter), typeof(MeshRenderer));
            _object.transform.SetParent(Root, false);
            _object.SetActive(false);
            _filter = _object.GetComponent<MeshFilter>();
            _renderer = _object.GetComponent<MeshRenderer>();
            _goodIds = new string[goods.Count];
            _models = new GoodModel[goods.Count];
            _materials = new Material[goods.Count];
            for (int i = 0; i < goods.Count; i++)
            {
                _goodIds[i] = goods[i].Good.ToSource().Id;
                var source = goods[i].GetComponentInChildren<MeshRenderer>(true);
                if (source == null) continue;

                _models[i] = goods[i];
                if (goods[i].Mesh == null) goods[i].SetOld(false);
                _materials[i] = source.sharedMaterial;
                _renderer.shadowCastingMode = source.shadowCastingMode;
                _renderer.lightProbeUsage = source.lightProbeUsage;
                _renderer.reflectionProbeUsage = source.reflectionProbeUsage;
            }
        }

        /// <summary>Move, turn and scale this. A unit stands on it.</summary>
        public Transform Root { get; }

        /// <summary>Shows one unit of these goods. Null, or goods without a model, shows nothing.</summary>
        public void Show(string goodId)
        {
            int wanted = -1;
            for (int i = 0; i < _goodIds.Length; i++)
            {
                if (goodId != null && _goodIds[i] == goodId) wanted = i;
            }

            Mesh mesh = wanted >= 0 && !ReferenceEquals(_models[wanted], null) ? _models[wanted].Mesh : null;
            if (wanted == _shown && ReferenceEquals(mesh, _shownMesh)) return;

            _shown = wanted;
            _shownMesh = mesh;
            bool isShown = mesh != null;
            if (isShown)
            {
                _filter.sharedMesh = mesh;
                _renderer.sharedMaterial = _materials[wanted];
            }

            if (_object.activeSelf != isShown) _object.SetActive(isShown);
        }
    }
}
