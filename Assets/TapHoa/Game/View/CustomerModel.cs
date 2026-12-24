using System;
using UnityEngine;

namespace TapHoa.Game.View
{
    /// <summary>
    /// The parts of one customer: simple shapes until the real character exists (ADR-0010). It only holds the parts,
    /// <see cref="CustomersView"/> moves them. Main thread only.
    /// </summary>
    /// <example><code>model.SetShirt(customer.ShirtIndex);</code></example>
    public sealed class CustomerModel : MonoBehaviour
    {
        [SerializeField, Tooltip("Everything that moves with a step. Its origin is on the floor.")]
        private Transform _body;

        [SerializeField, Tooltip("Under the body.")]
        private Transform _head;

        [SerializeField, Tooltip("Under the body, with its origin at the shoulder.")]
        private Transform _leftArm;

        [SerializeField, Tooltip("Under the body, with its origin at the shoulder.")]
        private Transform _rightArm;

        [SerializeField, Tooltip("Under the body: the lowest unit lies here.")]
        private Transform _hands;

        [SerializeField, Tooltip("Under the body: the paper bag. Its origin is its opening.")]
        private GameObject _bag;

        [SerializeField, Tooltip("Beside the body.")]
        private SpriteRenderer _heart;

        [SerializeField, Tooltip("Get the colour of the shirt.")]
        private Renderer[] _shirtParts = Array.Empty<Renderer>();

        [SerializeField, Tooltip("One for each shirt, in the order of the art bible.")]
        private Material[] _shirts = Array.Empty<Material>();

        [SerializeField, Tooltip("Under the head: one of them is shown. May be empty.")]
        private GameObject[] _hairs = Array.Empty<GameObject>();

        /// <summary>Whether every part is set. The check before a build reads it.</summary>
        public bool HasAllParts =>
            _body != null && _head != null && _leftArm != null && _rightArm != null && _hands != null && _bag != null
            && _heart != null && _shirtParts.Length > 0 && Array.TrueForAll(_shirtParts, part => part != null)
            && Array.TrueForAll(_shirts, shirt => shirt != null) && Array.TrueForAll(_hairs, hair => hair != null);

        /// <summary>Number of shirts the model has.</summary>
        public int ShirtCount => _shirts.Length;

        /// <summary>Everything that moves with a step.</summary>
        public Transform Body => _body;

        /// <summary>The head.</summary>
        public Transform Head => _head;

        /// <summary>The arm at local -x.</summary>
        public Transform LeftArm => _leftArm;

        /// <summary>The arm at local +x.</summary>
        public Transform RightArm => _rightArm;

        /// <summary>The lowest unit lies here.</summary>
        public Transform Hands => _hands;

        /// <summary>The paper bag. Its origin is its opening.</summary>
        public GameObject Bag => _bag;

        /// <summary>The heart.</summary>
        public SpriteRenderer Heart => _heart;

        /// <summary>Puts on a shirt. A number without a shirt changes nothing.</summary>
        public void SetShirt(int index)
        {
            if (index < 0 || index >= _shirts.Length) return;

            foreach (Renderer part in _shirtParts) part.sharedMaterial = _shirts[index];
        }

        /// <summary>
        /// Shows one kind of hair. Any number from 0 up gives one, so the customers can be counted through.
        /// </summary>
        /// <example><code>model.SetHair(customer.Id);</code></example>
        public void SetHair(int number)
        {
            for (int i = 0; i < _hairs.Length; i++) _hairs[i].SetActive(i == number % _hairs.Length);
        }
    }
}
