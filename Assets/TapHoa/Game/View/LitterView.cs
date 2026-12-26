using System;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using UnityEngine;

namespace TapHoa.Game.View
{
    /// <summary>
    /// What guests drop: it falls, lies there and jumps away under the broom. It only reads. Rules: design/gdd/litter.md.
    /// Main thread only.
    /// </summary>
    /// <example><code>litterView.LateTick(); // once per frame, after the customers</code></example>
    public sealed class LitterView : GameView
    {
        // Metres, and degrees for the whole way.
        private const float HandHeight = 0.6f;
        private const float BinHeight = 0.55f;
        private const float FallArc = 0.15f;
        private const float BinArc = 0.5f;
        private const float SweepHop = 0.22f;
        private const float Spin = 300f;

        // Bigger than life, like the heads: a real sweet paper is too small to see on a phone.
        private const float Size = 1.65f;

        [SerializeField, Tooltip("The kinds of litter. They lie on y = 0.")]
        private Mesh[] _kinds = Array.Empty<Mesh>();

        [SerializeField, Tooltip("The material of things that are there many times.")]
        private Material _material;

        private Litter _litter;
        private IGameClock _clock;
        private GameObject[] _objects = Array.Empty<GameObject>();
        private MeshFilter[] _filters = Array.Empty<MeshFilter>();
        private Transform[] _places = Array.Empty<Transform>();

        /// <summary>False when a field is empty.</summary>
        public bool HasAllParts =>
            _material != null && _kinds.Length > 0 && Array.TrueForAll(_kinds, kind => kind != null);

        /// <summary>Connects the view and makes its pieces.</summary>
        public void Bind(Litter litter, IGameClock clock)
        {
            _litter = litter;
            _clock = clock;
            int count = litter.Pieces.Count;
            _objects = new GameObject[count];
            _filters = new MeshFilter[count];
            _places = new Transform[count];
            for (int i = 0; i < count; i++)
            {
                _objects[i] = new GameObject("Litter " + i, typeof(MeshFilter), typeof(MeshRenderer));
                _places[i] = _objects[i].transform;
                _places[i].SetParent(transform, false);
                _filters[i] = _objects[i].GetComponent<MeshFilter>();
                _objects[i].GetComponent<MeshRenderer>().sharedMaterial = _material;
                _objects[i].SetActive(false);
            }
        }

        /// <inheritdoc/>
        public override void Unbind() => _litter = null;

        /// <summary>Puts every piece at its place. Allocates nothing.</summary>
        public void LateTick()
        {
            for (int i = 0; i < _objects.Length; i++) Show(_litter.Pieces[i], i);
        }

        private void Show(LitterPiece piece, int index)
        {
            bool isThere = piece.State != LitterState.None;
            if (!isThere)
            {
                UiParts.Show(_objects[index], false);
                return;
            }

            Mesh kind = _kinds[piece.Kind % _kinds.Length];
            if (!ReferenceEquals(_filters[index].sharedMesh, kind)) _filters[index].sharedMesh = kind;

            float progress = piece.Motion.Progress(_clock.GameTime);
            Vector3 place = FloorSpace.ToUnity(piece.Place);
            float turn = piece.Turn;
            float size = 1f;
            switch (piece.State)
            {
                case LitterState.Falling:
                    place = Fly(piece, place, FallArc, progress);
                    turn += Spin * (progress - 1f);
                    break;
                case LitterState.ToBin:
                    place = Fly(piece, place + Vector3.up * BinHeight, BinArc, progress);
                    turn += Spin * progress;
                    size = 1f - 0.5f * progress;
                    break;
                case LitterState.Swept:
                    place.y = SweepHop * Mathf.Sin(progress * Mathf.PI);
                    turn += Spin * progress;
                    size = 1f - progress * progress;
                    break;
            }

            _places[index].SetPositionAndRotation(place, Quaternion.Euler(0f, turn, 0f));
            _places[index].localScale = Vector3.one * (Size * size);
            UiParts.Show(_objects[index], true);
        }

        private static Vector3 Fly(LitterPiece piece, Vector3 to, float arc, float progress)
        {
            Vector3 place = Vector3.Lerp(FloorSpace.ToUnity(piece.From, HandHeight), to, progress);
            float height = Mathf.Lerp(HandHeight, to.y, progress * progress);
            place.y = height + arc * 4f * progress * (1f - progress);
            return place;
        }
    }
}
