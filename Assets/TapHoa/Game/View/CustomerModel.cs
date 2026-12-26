using System;
using TapHoa.Logic.Presentation;
using UnityEngine;

namespace TapHoa.Game.View
{
    /// <summary>What the face of somebody shows.</summary>
    /// <example><code>model.SetFace(FaceMood.Happy);</code></example>
    public enum FaceMood : byte
    {
        /// <summary>The eyes are open.</summary>
        Open,

        /// <summary>The eyes are closed for a moment.</summary>
        Blink,

        /// <summary>Laughing eyes and an open mouth.</summary>
        Happy,
    }

    /// <summary>
    /// The parts of one customer: loose pieces that code moves (ADR-0010). It only holds the parts,
    /// <see cref="CustomersView"/> moves them. Main thread only.
    /// </summary>
    /// <example><code>model.SetShirt(customer.ShirtIndex);</code></example>
    public sealed class CustomerModel : MonoBehaviour
    {
        // The figure, two arms and two legs.
        private const int PartCount = 5;

        // No common divisor with the number of kinds, so all of them come, and not in the order of the list.
        private const int KindStep = 7;

        [SerializeField, Tooltip("Everything that moves with a step. Its origin is on the floor.")]
        private Transform _body;

        [SerializeField, Tooltip("Under the body.")]
        private Transform _head;

        [SerializeField, Tooltip("Under the body, with its origin at the shoulder.")]
        private Transform _leftArm;

        [SerializeField, Tooltip("Under the body, with its origin at the shoulder.")]
        private Transform _rightArm;

        [SerializeField, Tooltip("Under the body, with its origin at the hip.")]
        private Transform _leftLeg;

        [SerializeField, Tooltip("Under the body, with its origin at the hip.")]
        private Transform _rightLeg;

        [SerializeField, Tooltip("Under the body: the lowest unit lies here.")]
        private Transform _hands;

        [SerializeField, Tooltip("Under the body: the paper bag. Its origin is its opening.")]
        private GameObject _bag;

        [SerializeField, Tooltip("Beside the body.")]
        private SpriteRenderer _heart;

        [SerializeField, Tooltip("Get the colour of the shirt: the figure, the left and right arm, the left and right leg.")]
        private Renderer[] _shirtParts = Array.Empty<Renderer>();

        [SerializeField, Tooltip("One for each shirt, in the order of the art bible.")]
        private Material[] _shirts = Array.Empty<Material>();

        [SerializeField, Tooltip("Under the head: the head of whoever it is.")]
        private MeshFilter _headShape;

        [SerializeField, Tooltip("Under the hands: a bowl for whoever eats here. Switched off. May be empty.")]
        private GameObject _bowl;

        [SerializeField, Tooltip("Under the hands: a shopping basket. Switched off. May be empty.")]
        private GameObject _basket;

        [SerializeField, Tooltip("The kinds of ordinary customers. May be empty.")]
        private PersonLook[] _people = Array.Empty<PersonLook>();

        [SerializeField, Tooltip("Under the head of the guest: turns slowly. For guests who have such a thing.")]
        private Transform _spinner;

        [SerializeField, Tooltip("The material of every guest.")]
        private Material _guestMaterial;

        [SerializeField, Tooltip("One for each guest.")]
        private PersonLook[] _guests = Array.Empty<PersonLook>();

        [SerializeField, Tooltip("Under the head: the big thing of a funny guest who wears it there.")]
        private MeshFilter _headThing;

        [SerializeField, Tooltip("Under the body: the big thing of a funny guest who carries it there.")]
        private MeshFilter _bodyThing;

        [SerializeField, Tooltip("One for each funny guest. They wear an ordinary shirt.")]
        private FunnyLook[] _funnyLooks = Array.Empty<FunnyLook>();

        // In the order of the shirt parts.
        private MeshFilter[] _filters;
        private PersonLook _look;
        private FaceMood _face;

        // Kept, for Unity may throw away the object behind .gameObject and .transform, and then asking allocates again.
        private GameObject _spinnerObject;
        private GameObject _headThingObject;
        private GameObject _bodyThingObject;
        private Transform _headThingPlace;
        private Transform _bodyThingPlace;

        /// <summary>Whether every part is set. The check before a build reads it.</summary>
        public bool HasAllParts =>
            _body != null && _head != null && _leftArm != null && _rightArm != null && _hands != null && _bag != null
            && _heart != null && _shirtParts.Length > 0 && Array.TrueForAll(_shirtParts, part => part != null)
            && Array.TrueForAll(_shirts, shirt => shirt != null) && (_people.Length == 0 && _guests.Length == 0 || HasAllLooks)
            && (_funnyLooks.Length == 0 || _headThing != null && _bodyThing != null
                && Array.TrueForAll(_funnyLooks, look => look.IsComplete));

        private bool HasAllLooks =>
            _headShape != null && _spinner != null && _guestMaterial != null && _shirtParts.Length == PartCount
            && _leftLeg != null && _rightLeg != null && _people.Length > 0
            && Array.TrueForAll(_people, look => look.IsComplete)
            && Array.TrueForAll(_guests, look => look.IsComplete)
            && Array.TrueForAll(_funnyLooks, look => look.Person >= 0 && look.Person < _people.Length);

        /// <summary>Whether there are clothes for this guest.</summary>
        /// <example><code>if (!model.HasGuest("reg_co_ba")) Report();</code></example>
        public bool HasGuest(string guestId) => GuestAt(guestId) >= 0;

        /// <summary>Whether there is a thing for this funny guest.</summary>
        /// <example><code>if (!model.HasThing("fun_chicken")) Report();</code></example>
        public bool HasThing(string guestId) => ThingAt(guestId) >= 0;

        /// <summary>Number of guests the model has clothes for.</summary>
        public int GuestCount => _guests.Length;

        /// <summary>Turns slowly while a guest who has it is there. May be null in a model without guests.</summary>
        public Transform Spinner => _spinner;

        /// <summary>Number of funny guests the model has a thing for.</summary>
        public int ThingCount => _funnyLooks.Length;

        /// <summary>The big thing of a funny guest, or null.</summary>
        public Transform Thing { get; private set; }

        /// <summary>How far the thing lifts the feet from the floor. Metres.</summary>
        public float Rise { get; private set; }

        /// <summary>Number of kinds of ordinary customers.</summary>
        public int PersonCount => _people.Length;

        /// <summary>How this person walks.</summary>
        public GaitStyle Walk { get; private set; }

        /// <summary>Height as a part of a grown-up: a child is smaller.</summary>
        public float Size { get; private set; } = 1f;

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

        /// <summary>The leg at local -x. May be null in a model without people.</summary>
        public Transform LeftLeg => _leftLeg;

        /// <summary>The leg at local +x. May be null in a model without people.</summary>
        public Transform RightLeg => _rightLeg;

        /// <summary>The lowest unit lies here.</summary>
        public Transform Hands => _hands;

        /// <summary>The bowl in the hands. Null for people who never eat.</summary>
        public GameObject Bowl => _bowl;

        /// <summary>For a guest who took a shopping basket. May be null.</summary>
        public GameObject Basket => _basket;

        /// <summary>The paper bag. Its origin is its opening.</summary>
        public GameObject Bag => _bag;

        /// <summary>The heart.</summary>
        public SpriteRenderer Heart => _heart;

        /// <summary>Puts on a shirt. A number without a shirt changes nothing.</summary>
        public void SetShirt(int index)
        {
            if (index < 0 || index >= _shirts.Length) return;

            for (int i = 0; i < _shirtParts.Length; i++) _shirtParts[i].sharedMaterial = _shirts[index];
        }

        /// <summary>
        /// Becomes one kind of ordinary customer. Any number from 0 up gives one, so the customers can be counted through.
        /// </summary>
        /// <example><code>model.SetPerson(customer.Id);</code></example>
        public void SetPerson(int number)
        {
            if (_people.Length > 0) Wear(_people[(number % _people.Length * KindStep) % _people.Length]);
        }

        /// <summary>Changes the face. The same one again costs nothing.</summary>
        /// <example><code>model.SetFace(FaceMood.Blink);</code></example>
        public void SetFace(FaceMood face)
        {
            if (face == _face || _look.Head == null) return;

            _face = face;
            _headShape.sharedMesh = face == FaceMood.Blink ? _look.HeadBlink
                : face == FaceMood.Happy ? _look.HeadHappy : _look.Head;
        }

        /// <summary>Gives a funny guest the big thing. Without one for this guest, or for null, it is taken away.</summary>
        /// <example><code>model.SetThing(customer.GuestId);</code></example>
        public void SetThing(string guestId) => SetThing(ThingAt(guestId));

        /// <summary>The same, by the place in the list. -1 for nothing.</summary>
        internal void SetThing(int index)
        {
            Thing = null;
            Rise = 0f;
            if (_funnyLooks.Length == 0) return;

            FindThings();
            FunnyLook look = index < 0 ? default : _funnyLooks[index];
            _headThingObject.SetActive(index >= 0 && look.IsOnHead);
            _bodyThingObject.SetActive(index >= 0 && !look.IsOnHead);
            if (index < 0) return;

            (look.IsOnHead ? _headThing : _bodyThing).sharedMesh = look.Mesh;
            Thing = look.IsOnHead ? _headThingPlace : _bodyThingPlace;
            Thing.localPosition = look.Place;
            Rise = look.Rise;
            if (look.Person < _people.Length) Wear(_people[look.Person]);
        }

        /// <summary>Puts on the clothes of a guest. For one without clothes nothing changes.</summary>
        /// <example><code>model.SetGuest(customer.GuestId);</code></example>
        public void SetGuest(string guestId)
        {
            int index = GuestAt(guestId);
            if (index >= 0) SetGuest(index);
        }

        /// <summary>The same, by the place in the list.</summary>
        internal void SetGuest(int index)
        {
            foreach (Renderer part in _shirtParts) part.sharedMaterial = _guestMaterial;
            Wear(_guests[index]);
        }

        private void Wear(in PersonLook look)
        {
            FindMeshes();
            _look = look;
            _face = FaceMood.Open;
            _filters[0].sharedMesh = look.Figure;
            _filters[1].sharedMesh = look.LeftArm;
            _filters[2].sharedMesh = look.RightArm;
            _filters[3].sharedMesh = _filters[4].sharedMesh = look.Leg;
            _headShape.sharedMesh = look.Head;
            _spinnerObject.SetActive(look.HasSpinner);
            Walk = look.Walk.ToStyle();
            Size = look.Size;
        }

        private void FindMeshes()
        {
            if (_filters != null) return;

            _filters = Array.ConvertAll(_shirtParts, part => part.GetComponent<MeshFilter>());
            _spinnerObject = _spinner.gameObject;
        }

        private void FindThings()
        {
            if (_headThingObject != null) return;

            _headThingObject = _headThing.gameObject;
            _bodyThingObject = _bodyThing.gameObject;
            _headThingPlace = _headThing.transform;
            _bodyThingPlace = _bodyThing.transform;
        }

        // Loops, for Array.FindIndex allocates for the ID, and this runs for each customer who comes.
        private int GuestAt(string guestId)
        {
            for (int i = 0; i < _guests.Length; i++)
            {
                if (_guests[i].Id == guestId) return i;
            }

            return -1;
        }

        private int ThingAt(string guestId)
        {
            for (int i = 0; i < _funnyLooks.Length; i++)
            {
                if (_funnyLooks[i].Id == guestId) return i;
            }

            return -1;
        }

        [Serializable]
        private struct FunnyLook
        {
            [Tooltip("Such as fun_chicken.")]
            public string Id;

            [Tooltip("The thing turns, leans and gets narrow around its origin.")]
            public Mesh Mesh;

            [Tooltip("Moves with the head, not with the body.")]
            public bool IsOnHead;

            [Tooltip("The origin of the thing, from the head or from the feet.")]
            public Vector3 Place;

            [Tooltip("How far it lifts the feet from the floor.")]
            public float Rise;

            [Tooltip("Who carries it: the place in the list of ordinary customers.")]
            public int Person;

            public bool IsComplete => !string.IsNullOrEmpty(Id) && Mesh != null;
        }

        [Serializable]
        private struct PersonLook
        {
            [Tooltip("Such as reg_co_ba. An ordinary customer has a name only for the reader.")]
            public string Id;

            public Mesh Figure;
            public Mesh LeftArm;
            public Mesh RightArm;

            [Tooltip("Serves both sides.")]
            public Mesh Leg;

            public Mesh Head;
            public Mesh HeadBlink;
            public Mesh HeadHappy;

            [Tooltip("Height as a part of a grown-up.")]
            public float Size;

            public WalkLook Walk;

            [Tooltip("Shows the part that turns.")]
            public bool HasSpinner;

            public bool IsComplete =>
                !string.IsNullOrEmpty(Id) && Figure != null && LeftArm != null && RightArm != null && Leg != null
                && Head != null && HeadBlink != null && HeadHappy != null && Size > 0f && Walk.Rate > 0f;
        }
    }
}
