using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using UnityEngine;

namespace TapHoa.Game.View
{
    /// <summary>
    /// One helper at work: the clothes, the face and the arms. Its owner says where it stands and what it does. Rules:
    /// design/gdd/helpers.md. Main thread only.
    /// </summary>
    /// <example><code>
    /// figure.Wear(person, habit, clock.GameTime);
    /// figure.Draw(HelperMotion.Scan(now), clock.GameDelta, now);
    /// </code></example>
    internal sealed class HelperFigure
    {
        // Seconds and degrees per second.
        private const float PopTime = 0.35f;
        private const float ArmSpeed = 360f;
        private const float GladTime = 1.2f;

        private readonly CustomerModel _model;
        private readonly GameObject _object;
        private readonly Vector3 _leftShoulder;
        private readonly Vector3 _rightShoulder;

        private HelperDef _person;
        private HelperPose _pose;
        private TimedMotion _pop;
        private double _gladUntil;
        private float _size = 1f;

        /// <summary>Takes a model of its own, with empty hands.</summary>
        public HelperFigure(CustomerModel model)
        {
            _model = model;
            _object = model.gameObject;
            Place = model.transform;
            _leftShoulder = model.LeftArm.localPosition;
            _rightShoulder = model.RightArm.localPosition;
            model.SetThing(null);
            model.Bag.SetActive(false);
            model.Heart.gameObject.SetActive(false);
            UiParts.Show(_object, false);
        }

        /// <summary>The feet.</summary>
        public Transform Place { get; }

        /// <summary>Whether somebody is there.</summary>
        public bool IsThere => _person != null;

        /// <summary>What this one does without work.</summary>
        public HelperHabit Habit { get; private set; }

        /// <summary>Becomes this person, or nobody for null. The same one again changes nothing.</summary>
        public void Wear(HelperDef person, HelperHabit habit, double now)
        {
            if (person == _person) return;

            _person = person;
            Habit = habit;
            UiParts.Show(_object, person != null);
            if (person == null) return;

            _model.SetGuest(person.Id);
            _size = _model.Size;
            _pop = new TimedMotion(now, PopTime);
            SmileAt(now);
        }

        /// <summary>Is glad for a moment.</summary>
        public void SmileAt(double now) => _gladUntil = now + GladTime;

        /// <summary>Moves on towards this pose. From a habit to the work and back there is no jump.</summary>
        public void Draw(in HelperPose wanted, float delta, double now)
        {
            float step = ArmSpeed * delta;
            _pose.LeftArm = Mathf.MoveTowards(_pose.LeftArm, wanted.LeftArm, step);
            _pose.RightArm = Mathf.MoveTowards(_pose.RightArm, wanted.RightArm, step);
            _pose.Turn = Mathf.MoveTowards(_pose.Turn, wanted.Turn, step);
            _pose.Lean = Mathf.MoveTowards(_pose.Lean, wanted.Lean, step);
            _pose.Nod = Mathf.MoveTowards(_pose.Nod, wanted.Nod, step);
            _pose.Height = wanted.Height;

            _model.Body.localPosition = new Vector3(0f, _pose.Height, 0f);
            _model.Body.localRotation = Quaternion.Euler(0f, _pose.Turn, _pose.Lean);
            _model.Head.localRotation = Quaternion.Euler(_pose.Nod, 0f, 0f);
            _model.LeftArm.localPosition = _leftShoulder;
            _model.RightArm.localPosition = _rightShoulder;
            _model.LeftArm.localRotation = Quaternion.Euler(-_pose.LeftArm, 0f, 0f);
            _model.RightArm.localRotation = Quaternion.Euler(-_pose.RightArm, 0f, 0f);
            _model.SetFace(
                now < _gladUntil ? FaceMood.Happy : GaitMath.IsBlinking(now, 1) ? FaceMood.Blink : FaceMood.Open);
            Place.localScale = Vector3.one * (_size * Ease.OutBack(_pop.Progress(now)));
        }

        /// <summary>The same with a step: the legs move, and the body goes up and down.</summary>
        /// <param name="stepPhase">Counts the steps.</param>
        /// <param name="strength">0 while standing, 1 while walking.</param>
        public void Draw(HelperPose wanted, float stepPhase, float strength, bool hasFullHands, float delta, double now)
        {
            GaitPose gait = GaitMath.At(_model.Walk, stepPhase, strength);
            wanted.Height += gait.Height;
            if (!hasFullHands)
            {
                wanted.LeftArm += gait.LeftArm;
                wanted.RightArm -= gait.LeftArm;
            }

            Draw(wanted, delta, now);
            _model.Body.localRotation *= Quaternion.Euler(gait.Forward, 0f, -gait.Side);
            _model.LeftLeg.localRotation = Quaternion.Euler(-gait.LeftLeg, 0f, 0f);
            _model.RightLeg.localRotation = Quaternion.Euler(gait.LeftLeg, 0f, 0f);
        }
    }
}
