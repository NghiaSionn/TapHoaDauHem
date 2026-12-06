// PROTOTYPE - NOT FOR PRODUCTION
// Question: Is walking a shopkeeper around, ordering stock any time, carrying boxes to shelves and serving at the counter, with no day-end break, more engaging than tapping, while staying calm?
// Date: 2026-12-07
using System.Collections.Generic;
using UnityEngine;

namespace TapHoa.Prototype.Carry
{
    /// <summary>A bouncy blob customer (copied from prototype 1): picks goods from shelves, queues at the counter, waits patiently.</summary>
    public class Customer : MonoBehaviour
    {
        enum State { ToShelf, Picking, Shrug, ToQueue, Queued, Happy, Leaving }

        CarryGame _game;
        State _state;
        Transform _visual;
        Vector3 _target;
        Shelf _shelf;
        int _wants;
        float _timer;
        float _phase;
        float _hop;
        bool _pastDoor;
        readonly List<int> _carried = new List<int>();
        readonly List<Transform> _carriedViews = new List<Transform>();

        /// <summary>True once the blob is standing in the queue, ready to pay.</summary>
        public bool ReadyToPay => _state == State.Queued && FlatDistance(transform.position, _target) < 0.05f;

        public void Init(CarryGame game, Color color, int wants)
        {
            _game = game;
            _wants = wants;
            _phase = Random.value * 10f;

            // no collider: customers never block the shopkeeper
            var body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(transform, false);
            body.GetComponent<Renderer>().sharedMaterial = CarryGame.Mat(color);
            _visual = body.transform;

            var eyeMat = CarryGame.Mat(new Color(0.16f, 0.12f, 0.12f));
            for (int side = -1; side <= 1; side += 2)
            {
                var eye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(eye.GetComponent<Collider>());
                eye.transform.SetParent(_visual, false);
                eye.transform.localScale = new Vector3(0.14f, 0.18f, 0.1f);
                eye.transform.localPosition = new Vector3(0.17f * side, 0.1f, 0.45f);
                eye.GetComponent<Renderer>().sharedMaterial = eyeMat;
            }

            GoToNextShelf(false);
        }

        void Update()
        {
            _timer += Time.deltaTime;
            bool moving = false;

            switch (_state)
            {
                case State.ToShelf:
                    moving = MoveTo(_target);
                    if (!moving) ArriveAtShelf();
                    break;
                case State.Picking:
                    Face(Vector3.forward);
                    if (_timer > _game.pickSeconds) GoToNextShelf(true);
                    break;
                case State.Shrug:
                    if (_timer > 0.9f) AfterShrug();
                    break;
                case State.ToQueue:
                    moving = MoveTo(_target);
                    if (!moving) _state = State.Queued;
                    break;
                case State.Queued:
                    moving = MoveTo(_target);
                    if (!moving) Face(Vector3.back);
                    break;
                case State.Happy:
                    if (_timer > 0.7f)
                    {
                        _state = State.Leaving;
                        _target = _game.DoorPos;
                        _timer = 0f;
                    }
                    break;
                case State.Leaving:
                    moving = MoveTo(_target);
                    if (!moving)
                    {
                        if (!_pastDoor)
                        {
                            _pastDoor = true;
                            _target = _game.ExitPos;
                        }
                        else
                        {
                            _game.RemoveCustomer(this);
                            Destroy(gameObject);
                        }
                    }
                    break;
            }

            Animate(moving);
        }

        /// <summary>Called by the game when the queue shifts.</summary>
        public void SetQueueSpot(Vector3 spot)
        {
            _target = spot;
        }

        /// <summary>Pays for everything carried and returns the total. The blob then hops away happily.</summary>
        public int Pay()
        {
            int total = 0;
            foreach (int g in _carried) total += CarryGame.GoodPrices[g];
            foreach (var v in _carriedViews) if (v != null) Destroy(v.gameObject);
            _carriedViews.Clear();
            _state = State.Happy;
            _timer = 0f;
            return total;
        }

        public int ItemCount => _carried.Count;

        void GoToNextShelf(bool preferSameShelf)
        {
            if (_wants <= 0)
            {
                GoQueueOrLeave();
                return;
            }
            Shelf next = preferSameShelf && _shelf != null && _shelf.Count > 0 && Random.value < 0.5f
                ? _shelf
                : _game.RandomShelf();
            WalkToShelf(next);
        }

        void WalkToShelf(Shelf s)
        {
            _shelf = s;
            _target = s.PickPoint + new Vector3(Random.Range(-0.25f, 0.25f), 0f, 0f);
            _state = State.ToShelf;
            _timer = 0f;
        }

        void ArriveAtShelf()
        {
            if (_shelf.TakeItem())
            {
                _carried.Add(_shelf.GoodIndex);
                AddCarriedView(_shelf.GoodIndex);
                _wants--;
                _game.Sfx.Pop();
                _state = State.Picking;
            }
            else
            {
                _state = State.Shrug; // empty shelf: a little shrug, never a penalty
            }
            _timer = 0f;
        }

        void AfterShrug()
        {
            Shelf other = _game.RandomStockedShelf();
            if (other != null && Random.value < 0.7f) WalkToShelf(other);
            else GoQueueOrLeave();
        }

        void GoQueueOrLeave()
        {
            _timer = 0f;
            if (_carried.Count > 0)
            {
                _state = State.ToQueue;
                _game.JoinQueue(this);
            }
            else
            {
                _state = State.Happy; // nothing to buy today, leaves cheerfully
            }
        }

        void AddCarriedView(int good)
        {
            var v = CarryGame.MakeGoodView(good, 0.7f);
            v.SetParent(transform, false);
            _carriedViews.Add(v);
        }

        bool MoveTo(Vector3 target)
        {
            Vector3 p = transform.position;
            Vector3 flatTarget = new Vector3(target.x, p.y, target.z);
            Vector3 d = flatTarget - p;
            if (d.magnitude < 0.02f)
            {
                transform.position = flatTarget;
                return false;
            }
            transform.position = Vector3.MoveTowards(p, flatTarget, _game.walkSpeed * Time.deltaTime);
            Face(d);
            return true;
        }

        void Face(Vector3 dir)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 1e-4f) return;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 10f * Time.deltaTime);
        }

        void Animate(bool moving)
        {
            float t = Time.time * (moving ? 9f : 2.5f) + _phase;
            float squash;
            if (_state == State.Happy)
            {
                _hop = Mathf.Abs(Mathf.Sin(_timer * 13f)) * 0.35f;
                squash = 1f + Mathf.Sin(_timer * 26f) * 0.08f;
            }
            else if (moving)
            {
                _hop = Mathf.Abs(Mathf.Sin(t)) * 0.16f;
                squash = 1f - Mathf.Abs(Mathf.Cos(t)) * 0.12f;
            }
            else
            {
                _hop = (Mathf.Sin(t) * 0.5f + 0.5f) * 0.025f;
                squash = 1f + Mathf.Sin(t) * 0.035f;
            }

            _visual.localRotation = _state == State.Shrug
                ? Quaternion.Euler(0f, 0f, Mathf.Sin(_timer * 16f) * 9f)
                : Quaternion.identity;

            float w = 0.62f / Mathf.Sqrt(squash);
            _visual.localScale = new Vector3(w, 0.56f * squash, w);
            _visual.localPosition = new Vector3(0f, 0.28f * squash + _hop, 0f);

            float top = 0.56f * squash + _hop + 0.02f;
            for (int i = 0; i < _carriedViews.Count; i++)
            {
                var v = _carriedViews[i];
                v.localPosition = new Vector3(0f, top + 0.12f + i * 0.2f, 0f);
            }
        }

        static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }
    }
}
