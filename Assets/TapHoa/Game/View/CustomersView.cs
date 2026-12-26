using System.Collections.Generic;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using UnityEngine;

namespace TapHoa.Game.View
{
    /// <summary>
    /// Every customer on the screen, with the units in the hands, the paper bag and the heart. It only reads, and moves
    /// by the game time, so everybody stands still while the clock does. Rules: design/gdd/customers.md, Visual/Audio
    /// Requirements. Main thread only.
    /// </summary>
    /// <example><code>
    /// view.Bind(customers, shelfViews, clock, cameraRig, tuning);
    /// view.LateTick(); // every LateUpdate, before the checkout
    /// </code></example>
    public sealed class CustomersView : GameView
    {
        /// <summary>A unit lies on its side, so its middle is this far from its origin. Metres.</summary>
        public const float UnitHalfLength = 0.13f;

        // No tuning asset allows more customers at once.
        private const int ModelCount = 10;
        private const int MostInHand = BasketTuning.MostRoom;

        // Seconds, metres and degrees. How each kind of person walks is in the model.
        private const float BounceFadeTime = 0.12f;
        private const float UnitStep = 0.17f;

        // In a basket the units stand in two rows, a little crooked. Metres and degrees.
        private const int BasketRow = 3;
        private const float BasketUnitSize = 0.8f;
        private const float BasketFloor = 0.03f;
        private const float BasketStepX = 0.13f;
        private const float BasketStepZ = 0.12f;
        private const float BasketLean = 9f;
        private const float BasketDepth = 0.05f;
        private const float TakeTime = 0.15f;
        private const float CarryAngle = 65f;
        private const float ArmTime = 0.12f;

        private const float ShrugRise = 0.09f;
        private const float ShrugTilt = 14f;
        private const float ShrugArms = 35f;
        private const float ShrugEdge = 0.25f;

        // A trick that is broken off ends in this time.
        private const float TrickStopTime = 0.15f;

        // Degrees per second.
        private const float SpinSpeed = 100f;

        private const float WaveAngle = 155f;
        private const float WaveSwing = 20f;
        private const float WaveCount = 2f;

        private const float JumpHeight = 0.28f;
        private const float JumpSquash = 0.14f;

        // Somebody who sits: the top of a stool, how high the hop goes, and the legs to the front. design/gdd/eat-in.md
        private const float SeatHeight = 0.47f;
        private const float HopHeight = 0.22f;
        private const float SitLegs = 78f;
        private const float BiteAngle = 34f;
        private const float BiteSpeed = 5.5f;

        // design/gdd/customers.md: 0.8 seconds.
        private const float HeartTime = 0.8f;
        private const float HeartWidth = 0.36f;
        private const float HeartStart = 1.55f;
        private const float HeartRise = 0.55f;
        private const float HeartGrowShare = 0.25f;
        private const float HeartFadeShare = 0.6f;

        // A body that gets lower gets a little wider.
        private const float Widening = 0.5f;

        [SerializeField, Tooltip("One customer, switched off. Its origin is on the floor, it looks along +z.")]
        private CustomerModel _template;

        private ICustomersRead _customers;
        private IGameClock _clock;
        private ICameraRig _camera;
        private ITuned<CustomerTuning> _tuning;
        private ITrickRead _tricks;
        private Figure[] _figures = System.Array.Empty<Figure>();

        /// <summary>Whether every part is set. The check before a build reads it.</summary>
        public bool HasAllParts =>
            _template != null && _template.HasAllParts && _template.ShirtCount == CustomerInfo.ShirtCount;

        /// <summary>Whether there are clothes for this guest. The check before a build reads it.</summary>
        /// <example><code>bool isDressed = view.HasGuest("reg_co_ba");</code></example>
        public bool HasGuest(string guestId) => _template != null && _template.HasGuest(guestId);

        /// <summary>Whether there is a thing for this funny guest. The check before a build reads it.</summary>
        /// <example><code>bool isReady = view.HasThing("fun_chicken");</code></example>
        public bool HasThing(string guestId) => _template != null && _template.HasThing(guestId);

        /// <summary>Connects the view and makes every model.</summary>
        /// <param name="tricks">What the funny guest does.</param>
        /// <param name="goods">The model of one unit of each kind.</param>
        public void Bind(
            ICustomersRead customers, ITrickRead tricks, IReadOnlyList<GoodModel> goods, IGameClock clock,
            ICameraRig cameraRig, ITuned<CustomerTuning> tuning)
        {
            _customers = customers;
            _tricks = tricks;
            _clock = clock;
            _camera = cameraRig;
            _tuning = tuning;
            _template.gameObject.SetActive(false);

            // The first call allocates once. Better now than when the first funny guest comes in.
            TrickMath.At(default, 0f);
            _figures = new Figure[ModelCount];
            for (int i = 0; i < _figures.Length; i++) _figures[i] = new Figure(Instantiate(_template, transform), i, goods);
        }

        /// <inheritdoc/>
        public override void Unbind() => _customers = null;

        /// <summary>Moves every customer. Call it once per frame, after the rules.</summary>
        public void LateTick()
        {
            foreach (Figure figure in _figures) figure.IsUsed = false;

            // No foreach: over an interface it allocates.
            IReadOnlyList<CustomerInfo> all = _customers.All;
            for (int i = 0; i < all.Count; i++)
            {
                Figure figure = FindFigure(all[i].Id);
                if (figure != null) figure.IsUsed = true;
            }

            for (int i = 0; i < all.Count; i++)
            {
                Figure figure = FindFigure(all[i].Id) ?? Begin(all[i]);
                if (figure != null) Draw(figure, all[i]);
            }

            foreach (Figure figure in _figures)
            {
                if (!figure.IsUsed) figure.CustomerId = 0;
                GameObject model = figure.Object;
                if (model.activeSelf != figure.IsUsed) model.SetActive(figure.IsUsed);
            }
        }

        /// <summary>Returns where the lowest unit and the opening of the bag of a customer are, as drawn last.</summary>
        /// <example><code>if (view.TryGetHands(id, out Vector3 hands, out Vector3 bag)) Hop(hands, bag);</code></example>
        public bool TryGetHands(int customerId, out Vector3 hands, out Vector3 bag)
        {
            Figure figure = FindFigure(customerId);
            hands = figure == null ? default : figure.Model.Hands.position;
            bag = figure == null ? default : figure.Model.Bag.transform.position;
            return figure != null;
        }

        private Figure FindFigure(int customerId)
        {
            foreach (Figure figure in _figures)
            {
                if (figure.CustomerId == customerId) return figure;
            }

            return null;
        }

        private Figure Begin(CustomerInfo customer)
        {
            foreach (Figure figure in _figures)
            {
                if (figure.IsUsed) continue;

                figure.IsUsed = true;
                figure.CustomerId = customer.Id;
                figure.Bounce = figure.LeftCarry = figure.RightCarry = 0f;
                if (customer.GuestId != null && figure.Model.HasGuest(customer.GuestId))
                {
                    figure.Model.SetGuest(customer.GuestId);
                }
                else
                {
                    figure.Model.SetShirt(customer.ShirtIndex);
                    figure.Model.SetPerson(customer.Id);
                }

                // After the clothes, for each funny guest is always the same person.
                figure.Model.SetThing(customer.GuestId);

                return figure;
            }

            return null;
        }

        private void Draw(Figure figure, CustomerInfo customer)
        {
            CustomerModel model = figure.Model;
            figure.Place.SetPositionAndRotation(
                FloorSpace.ToUnity(customer.Position), Quaternion.Euler(0f, customer.FacingDegrees, 0f));
            figure.Place.localScale = Vector3.one * (customer.Height * model.Size);

            figure.Bounce = Mathf.MoveTowards(
                figure.Bounce, customer.IsMoving ? 1f : 0f, _clock.GameDelta / BounceFadeTime);
            GaitPose gait = GaitMath.At(model.Walk, customer.StepPhase, figure.Bounce);
            float height = gait.Height;
            float tall = gait.Tall;
            float act = ActProgress(customer);
            if (customer.Act == CustomerAct.Happy)
            {
                height += Mathf.Sin(Mathf.PI * act) * JumpHeight;
                tall -= Mathf.Cos(2f * Mathf.PI * act) * JumpSquash * (1f - act);
            }

            float sits = SitShare(customer);
            if (sits > 0f)
            {
                float hip = model.LeftLeg == null ? 0f : model.LeftLeg.localPosition.y;
                height += sits * (SeatHeight / figure.Place.localScale.y - hip) + Mathf.Sin(Mathf.PI * sits) * HopHeight;
            }

            TrickPose pose = PoseOf(customer);
            tall *= pose.Tall;
            float wide = 1f + (1f - tall) * Widening;

            // Around a point on the floor, also for somebody on stilts.
            Quaternion lean = Quaternion.Euler(pose.Forward + gait.Forward, pose.Turn, pose.Side - gait.Side);
            model.Body.localPosition =
                lean * new Vector3(0f, model.Rise * tall, 0f) + new Vector3(0f, height + pose.Height, 0f);
            model.Body.localRotation = lean;
            model.Body.localScale = new Vector3(wide, tall, wide);

            if (model.Thing != null)
            {
                model.Thing.localRotation = Quaternion.Euler(0f, pose.ThingTurn, pose.ThingSide);
                model.Thing.localScale = new Vector3(pose.ThingWide, 1f, pose.ThingWide);
            }

            if (customer.GuestId != null && model.Spinner != null)
            {
                model.Spinner.localRotation = Quaternion.Euler(0f, 0f, (float)(_clock.GameTime * SpinSpeed % 360d));
            }

            if (model.LeftLeg != null)
            {
                // On stilts the legs stay where they are.
                float leg = model.Rise > 0f ? 0f : gait.LeftLeg;
                float seated = sits * SitLegs;
                model.LeftLeg.localRotation = Quaternion.Euler(-leg - seated, 0f, 0f);
                model.RightLeg.localRotation = Quaternion.Euler(leg - seated, 0f, 0f);
            }

            DrawFace(figure, customer);
            DrawArms(figure, customer, act, gait.LeftArm, sits);
            DrawUnits(figure, customer);
            DrawHeart(figure, customer);
        }

        private TrickPose PoseOf(CustomerInfo customer)
        {
            if (_tricks.CustomerId != customer.Id) return TrickPose.Standing;

            double now = _clock.GameTime;
            return TrickMath.At(
                _tricks.Trick, (float)((now - _tricks.StartedAt) / _tricks.Seconds),
                1f - (float)((now - _tricks.StoppedAt) / TrickStopTime));
        }

        private void DrawFace(Figure figure, CustomerInfo customer)
        {
            bool isGlad = customer.Act == CustomerAct.Happy || customer.Act == CustomerAct.Wave
                || !new TimedMotion(customer.HeartShownAt, HeartTime).IsDone(_clock.GameTime);
            figure.Model.SetFace(
                isGlad ? FaceMood.Happy
                : GaitMath.IsBlinking(_clock.GameTime, customer.Id) ? FaceMood.Blink : FaceMood.Open);
        }

        // swing: the left arm to the front, the right one to the back.
        private void DrawArms(Figure figure, CustomerInfo customer, float act, float swing, float sits)
        {
            CustomerModel model = figure.Model;
            float shrug = customer.Act == CustomerAct.Shrug ? Hold(act) : 0f;
            float wave = customer.Act == CustomerAct.Wave ? Hold(act) : 0f;
            float waveSwing = Mathf.Sin(2f * Mathf.PI * WaveCount * act) * WaveSwing;
            model.Head.localRotation = Quaternion.Euler(0f, 0f, ShrugTilt * shrug);

            // Both arms hold the units. The right one holds the bag.
            float turn = _clock.GameDelta * CarryAngle / ArmTime;
            bool hasUnits = customer.Hand.Count > 0 || customer.HasBasket || customer.Act == CustomerAct.Eat;
            figure.LeftCarry = Mathf.MoveTowards(figure.LeftCarry, hasUnits ? CarryAngle : 0f, turn);
            figure.RightCarry = Mathf.MoveTowards(
                figure.RightCarry, hasUnits || customer.BagCount > 0 ? CarryAngle : 0f, turn);
            float spread = ShrugArms * shrug;

            // Up to the mouth, a moment there, and down.
            float bite = sits * BiteAngle * Mathf.Max(0f, Mathf.Sin((float)(_clock.GameTime % 60d) * BiteSpeed));
            Vector3 rise = new Vector3(0f, ShrugRise * shrug, 0f);
            model.LeftArm.localPosition = figure.LeftShoulder + rise;
            model.RightArm.localPosition = figure.RightShoulder + rise;
            model.LeftArm.localRotation = Quaternion.Euler(
                -figure.LeftCarry - swing * (1f - figure.LeftCarry / CarryAngle), 0f, -spread);
            model.RightArm.localRotation = Quaternion.Euler(
                -bite - Mathf.Lerp(figure.RightCarry - swing * (1f - figure.RightCarry / CarryAngle), 0f, wave), 0f,
                spread + wave * (WaveAngle + waveSwing));
        }

        private void DrawUnits(Figure figure, CustomerInfo customer)
        {
            int count = customer.Hand.Count;
            bool eats = customer.Act == CustomerAct.Eat;
            bool hasBowl = eats && customer.HasBowl && figure.Model.Bowl != null;
            if (figure.Model.Bowl != null) UiParts.Show(figure.Model.Bowl, hasBowl);
            if (figure.Model.Basket != null) UiParts.Show(figure.Model.Basket, customer.HasBasket);
            figure.PutUnits(customer.HasBasket);
            for (int i = 0; i < figure.Units.Length; i++)
            {
                UnitModel unit = figure.Units[i];
                unit.Show(i < count ? customer.Hand[i].GoodId : i == 0 && eats && !hasBowl ? customer.FoodId : null);

                // The newest one grows while it shrinks on the shelf.
                float size = i == count - 1 ? new TimedMotion(customer.LastTakenAt, TakeTime).Progress(_clock.GameTime) : 1f;
                unit.Root.localScale = Vector3.one * (customer.HasBasket ? size * BasketUnitSize : size);
            }

            bool hasBag = customer.BagCount > 0 && !eats;
            if (figure.Model.Bag.activeSelf != hasBag) figure.Model.Bag.SetActive(hasBag);
        }

        // Flat, towards the camera.
        private void DrawHeart(Figure figure, CustomerInfo customer)
        {
            SpriteRenderer heart = figure.Model.Heart;
            var motion = new TimedMotion(customer.HeartShownAt, HeartTime);
            bool isShown = !motion.IsDone(_clock.GameTime) && figure.HeartSprite != null;
            if (figure.HeartObject.activeSelf != isShown) figure.HeartObject.SetActive(isShown);
            if (!isShown) return;

            float progress = motion.Progress(_clock.GameTime);
            float grown = Mathf.Clamp01(progress / HeartGrowShare);
            float size = grown * (1f + 0.25f * Mathf.Sin(Mathf.PI * grown));
            float faded = Mathf.Clamp01((progress - HeartFadeShare) / (1f - HeartFadeShare));
            CameraPose pose = _camera.Pose;
            figure.HeartPlace.SetPositionAndRotation(
                figure.Place.position + Vector3.up * (HeartStart + HeartRise * progress),
                Quaternion.Euler(pose.PitchDegrees, pose.YawDegrees, 0f));
            figure.HeartPlace.localScale =
                Vector3.one * (size * HeartWidth / figure.HeartSprite.bounds.size.x / figure.Place.localScale.x);
            heart.color = new Color(1f, 1f, 1f, 1f - faded);
        }

        // 0 standing, 1 on the stool.
        private float SitShare(CustomerInfo customer)
        {
            if (customer.Act != CustomerAct.Eat) return 0f;

            float sat = (float)(_clock.GameTime - customer.ActStartedAt);
            return Mathf.Clamp01(Mathf.Min(sat, customer.EatTime - sat) / Customers.HopTime);
        }

        private float ActProgress(CustomerInfo customer)
        {
            CustomerTuning tuning = _tuning.Value;
            float duration = customer.Act == CustomerAct.Shrug ? tuning.ShrugTime
                : customer.Act == CustomerAct.Wave ? tuning.WaveTime : tuning.HappyTime;
            return new TimedMotion(customer.ActStartedAt, duration).Progress(_clock.GameTime);
        }

        // Up, stays there, and down again.
        private static float Hold(float progress) => Mathf.SmoothStep(
            0f, 1f, Mathf.Clamp01(Mathf.Min(progress, 1f - progress) / ShrugEdge));

        private sealed class Figure
        {
            public readonly CustomerModel Model;

            // Kept, for Unity may throw away the object behind .gameObject and .transform, and then asking allocates
            // again.
            public readonly GameObject Object;
            public readonly Transform Place;
            public readonly GameObject HeartObject;
            public readonly Transform HeartPlace;
            public readonly Sprite HeartSprite;
            public readonly UnitModel[] Units = new UnitModel[MostInHand];
            public readonly Vector3 LeftShoulder;
            public readonly Vector3 RightShoulder;

            // 0 for nobody.
            public int CustomerId;
            public bool IsUsed;

            // 0 standing, 1 walking.
            public float Bounce;

            // How far the arms are lifted. Degrees.
            public float LeftCarry;
            public float RightCarry;

            private bool _isInBasket;

            public Figure(CustomerModel model, int number, IReadOnlyList<GoodModel> goods)
            {
                Model = model;
                Object = model.gameObject;
                Place = model.transform;
                HeartObject = model.Heart.gameObject;
                HeartPlace = model.Heart.transform;
                HeartSprite = model.Heart.sprite;
                model.name = "Customer " + number;
                LeftShoulder = model.LeftArm.localPosition;
                RightShoulder = model.RightArm.localPosition;
                for (int i = 0; i < Units.Length; i++)
                {
                    Units[i] = new UnitModel("Unit " + i, model.Hands, goods);
                    PutUnit(i, false);
                }

                // Unity allocates for each part the first time a script asks for it, and that must not happen while the
                // player walks.
                for (int i = 0; i < model.GuestCount; i++) model.SetGuest(i);
                for (int i = 0; i < model.ShirtCount; i++) model.SetShirt(i);
                for (int i = model.ThingCount - 1; i >= -1; i--) model.SetThing(i);
                for (int i = 0; i < model.PersonCount; i++) WarmFaces(model, i);
                model.Heart.color = Color.white;
                model.Heart.transform.localScale = Vector3.one * (HeartSprite != null ? 1f : 0f);
                model.Body.localPosition = Vector3.zero;
                model.Head.localRotation = Quaternion.identity;
                model.Bag.transform.gameObject.SetActive(false);
                model.gameObject.SetActive(false);
            }

            /// <summary>One on the other in the arms, or beside each other in a basket.</summary>
            public void PutUnits(bool inBasket)
            {
                if (_isInBasket == inBasket) return;

                _isInBasket = inBasket;
                for (int i = 0; i < Units.Length; i++) PutUnit(i, inBasket);
            }

            private void PutUnit(int index, bool inBasket)
            {
                if (!inBasket)
                {
                    Units[index].Root.localRotation = Quaternion.Euler(0f, 0f, 90f);
                    Units[index].Root.localPosition = new Vector3(UnitHalfLength, UnitStep * (index + 0.5f), 0f);
                    return;
                }

                int column = index % BasketRow - 1;
                int row = index / BasketRow * 2 - 1;
                Units[index].Root.localRotation = Quaternion.Euler(row * BasketLean, column * BasketLean, -column * BasketLean);
                Units[index].Root.localPosition =
                    new Vector3(column * BasketStepX, BasketFloor, BasketStepZ * (row * 0.5f) + BasketDepth);
            }

            private static void WarmFaces(CustomerModel model, int person)
            {
                model.SetPerson(person);
                model.SetFace(FaceMood.Blink);
                model.SetFace(FaceMood.Happy);
            }
        }
    }
}
