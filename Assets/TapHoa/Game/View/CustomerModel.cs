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

        [SerializeField, Tooltip("Under the head: shown for a guest instead of the hair.")]
        private MeshFilter _guestHead;

        [SerializeField, Tooltip("Under the head of the guest: turns slowly. For guests who have such a thing.")]
        private Transform _spinner;

        [SerializeField, Tooltip("The material of every guest.")]
        private Material _guestMaterial;

        [SerializeField, Tooltip("One for each guest.")]
        private GuestLook[] _guests = Array.Empty<GuestLook>();

        // The shapes of an ordinary customer, in the order of the shirt parts.
        private MeshFilter[] _filters;
        private Mesh[] _ownMeshes;

        /// <summary>Whether every part is set. The check before a build reads it.</summary>
        public bool HasAllParts =>
            _body != null && _head != null && _leftArm != null && _rightArm != null && _hands != null && _bag != null
            && _heart != null && _shirtParts.Length > 0 && Array.TrueForAll(_shirtParts, part => part != null)
            && Array.TrueForAll(_shirts, shirt => shirt != null) && Array.TrueForAll(_hairs, hair => hair != null)
            && (_guests.Length == 0 || HasAllGuestParts);

        // A guest wears three meshes on the parts of the shirt: the figure, the left and the right arm.
        private bool HasAllGuestParts =>
            _guestHead != null && _spinner != null && _guestMaterial != null && _shirtParts.Length == 3
            && Array.TrueForAll(_guests, look => look.IsComplete);

        /// <summary>Whether there are clothes for this guest.</summary>
        /// <example><code>if (!model.HasGuest("reg_co_ba")) Report();</code></example>
        public bool HasGuest(string guestId) => Array.Exists(_guests, look => look.Id == guestId);

        /// <summary>Number of guests the model has clothes for.</summary>
        public int GuestCount => _guests.Length;

        /// <summary>Turns slowly while a guest who has it is there. May be null in a model without guests.</summary>
        public Transform Spinner => _spinner;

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

            for (int i = 0; i < _shirtParts.Length; i++) _shirtParts[i].sharedMaterial = _shirts[index];
            if (_guests.Length == 0) return;

            FindMeshes();
            for (int i = 0; i < _filters.Length; i++) _filters[i].sharedMesh = _ownMeshes[i];
            _guestHead.gameObject.SetActive(false);
        }

        /// <summary>Puts on the clothes of a guest. For one without clothes nothing changes.</summary>
        /// <example><code>model.SetGuest(customer.GuestId);</code></example>
        public void SetGuest(string guestId)
        {
            int index = Array.FindIndex(_guests, look => look.Id == guestId);
            if (index >= 0) SetGuest(index);
        }

        /// <summary>The same, by the place in the list.</summary>
        internal void SetGuest(int index)
        {
            FindMeshes();
            GuestLook look = _guests[index];
            _filters[0].sharedMesh = look.Figure;
            _filters[1].sharedMesh = look.LeftArm;
            _filters[2].sharedMesh = look.RightArm;
            foreach (Renderer part in _shirtParts) part.sharedMaterial = _guestMaterial;
            foreach (GameObject hair in _hairs) hair.SetActive(false);
            _guestHead.sharedMesh = look.Head;
            _guestHead.gameObject.SetActive(true);
            _spinner.gameObject.SetActive(look.HasSpinner);
        }

        /// <summary>
        /// Shows one kind of hair. Any number from 0 up gives one, so the customers can be counted through.
        /// </summary>
        /// <example><code>model.SetHair(customer.Id);</code></example>
        public void SetHair(int number)
        {
            for (int i = 0; i < _hairs.Length; i++) _hairs[i].SetActive(i == number % _hairs.Length);
        }

        private void FindMeshes()
        {
            if (_filters != null) return;

            _filters = Array.ConvertAll(_shirtParts, part => part.GetComponent<MeshFilter>());
            _ownMeshes = Array.ConvertAll(_filters, filter => filter.sharedMesh);
        }

        [Serializable]
        private struct GuestLook
        {
            [Tooltip("Such as reg_co_ba.")]
            public string Id;

            public Mesh Figure;
            public Mesh LeftArm;
            public Mesh RightArm;
            public Mesh Head;

            [Tooltip("Shows the part that turns.")]
            public bool HasSpinner;

            public bool IsComplete =>
                !string.IsNullOrEmpty(Id) && Figure != null && LeftArm != null && RightArm != null && Head != null;
        }
    }
}
