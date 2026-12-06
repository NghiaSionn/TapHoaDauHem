// PROTOTYPE - NOT FOR PRODUCTION
// Question: Is walking a shopkeeper around, ordering stock any time, carrying boxes to shelves and serving at the counter, with no day-end break, more engaging than tapping, while staying calm?
// Date: 2026-12-07
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TapHoa.Prototype.Carry
{
    /// <summary>The shopkeeper: walks with the joystick or WASD, picks up boxes by walking over them, and stocks a shelf by standing in front of it.</summary>
    public class Player : MonoBehaviour
    {
        public float speed = 3.6f;
        public int capacity = 2;
        public float stockInterval = 0.11f;
        public float reach = 1.1f;

        /// <summary>Joystick direction from the game, -1..1 on each axis.</summary>
        public Vector2 MoveInput;

        public readonly List<Box> Carried = new List<Box>();
        public bool IsMoving { get; private set; }

        CarryGame _game;
        CharacterController _cc;
        Transform _visual;
        float _stockTimer;
        float _bob;

        public void Init(CarryGame game, Color body)
        {
            _game = game;
            _cc = gameObject.AddComponent<CharacterController>();
            _cc.center = new Vector3(0f, 0.45f, 0f);
            _cc.height = 0.9f;
            _cc.radius = 0.3f;
            _cc.stepOffset = 0.05f;
            _cc.slopeLimit = 30f;

            var root = new GameObject("Visual").transform;
            root.SetParent(transform, false);
            _visual = root;

            var bodyGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.Destroy(bodyGo.GetComponent<Collider>());
            bodyGo.transform.SetParent(_visual, false);
            bodyGo.transform.localScale = new Vector3(0.66f, 0.62f, 0.66f);
            bodyGo.transform.localPosition = new Vector3(0f, 0.31f, 0f);
            bodyGo.GetComponent<Renderer>().sharedMaterial = CarryGame.Mat(body);

            // a blue apron so the shopkeeper reads differently from customers
            var apron = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.Destroy(apron.GetComponent<Collider>());
            apron.transform.SetParent(_visual, false);
            apron.transform.localScale = new Vector3(0.42f, 0.3f, 0.06f);
            apron.transform.localPosition = new Vector3(0f, 0.22f, 0.3f);
            apron.GetComponent<Renderer>().sharedMaterial = CarryGame.Mat(new Color(0.30f, 0.50f, 0.80f));

            var eyeMat = CarryGame.Mat(new Color(0.16f, 0.12f, 0.12f));
            for (int side = -1; side <= 1; side += 2)
            {
                var eye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.Destroy(eye.GetComponent<Collider>());
                eye.transform.SetParent(_visual, false);
                eye.transform.localScale = new Vector3(0.09f, 0.12f, 0.06f);
                eye.transform.localPosition = new Vector3(0.11f * side, 0.42f, 0.3f);
                eye.GetComponent<Renderer>().sharedMaterial = eyeMat;
            }
        }

        void Update()
        {
            Vector2 input = MoveInput + KeyboardInput();
            if (input.sqrMagnitude > 1f) input.Normalize();
            Vector3 dir = new Vector3(input.x, 0f, input.y);
            IsMoving = dir.sqrMagnitude > 0.01f;

            // gravity keeps the shopkeeper on the floor, so pushing into the counter can't lift them onto it
            _cc.Move((dir * speed + Vector3.down * 4f) * Time.deltaTime);
            if (IsMoving)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 14f * Time.deltaTime);
            if (transform.position.y > 0.05f)
            {
                _cc.enabled = false;
                var p = transform.position;
                transform.position = new Vector3(p.x, 0f, p.z);
                _cc.enabled = true;
            }

            PickUpBoxes();
            StockShelf();
            Animate();
        }

        static Vector2 KeyboardInput()
        {
            var k = Keyboard.current;
            if (k == null) return Vector2.zero;
            Vector2 v = Vector2.zero;
            if (k.aKey.isPressed || k.leftArrowKey.isPressed) v.x -= 1f;
            if (k.dKey.isPressed || k.rightArrowKey.isPressed) v.x += 1f;
            if (k.sKey.isPressed || k.downArrowKey.isPressed) v.y -= 1f;
            if (k.wKey.isPressed || k.upArrowKey.isPressed) v.y += 1f;
            return v;
        }

        void PickUpBoxes()
        {
            if (Carried.Count >= capacity) return;
            var ground = _game.GroundBoxes;
            for (int i = ground.Count - 1; i >= 0 && Carried.Count < capacity; i--)
            {
                var b = ground[i];
                if (!b.Landed || CarryGame.Flat(b.transform.position, transform.position) > 0.8f) continue;
                ground.RemoveAt(i);
                Carried.Add(b);
                b.transform.SetParent(transform, true);
                _game.Sfx.Click();
                _game.OnBoxPicked();
            }
        }

        void StockShelf()
        {
            if (Carried.Count == 0) return;
            _stockTimer -= Time.deltaTime;
            if (_stockTimer > 0f) return;

            foreach (var shelf in _game.Shelves)
            {
                if (shelf.IsFull || CarryGame.Flat(shelf.PickPoint, transform.position) > reach) continue;
                var box = Carried.Find(b => b.Good == shelf.GoodIndex && b.Count > 0);
                if (box == null) continue;

                box.TakeOne();
                shelf.AddItem();
                _game.Sfx.Pop();
                _stockTimer = stockInterval;

                if (box.Count == 0)
                {
                    Carried.Remove(box);
                    Object.Destroy(box.gameObject);
                    _game.Sfx.Click();
                    _game.OnBoxEmptied();
                }
                return;
            }
        }

        void Animate()
        {
            float t = Time.time * (IsMoving ? 11f : 2.5f);
            float hop = IsMoving ? Mathf.Abs(Mathf.Sin(t)) * 0.1f : (Mathf.Sin(t) * 0.5f + 0.5f) * 0.02f;
            float squash = IsMoving ? 1f - Mathf.Abs(Mathf.Cos(t)) * 0.08f : 1f + Mathf.Sin(t) * 0.03f;
            _visual.localPosition = new Vector3(0f, hop, 0f);
            _visual.localScale = new Vector3(1f / Mathf.Sqrt(squash), squash, 1f / Mathf.Sqrt(squash));

            // boxes stacked on the head, with a little lag sway while walking
            _bob = Mathf.Lerp(_bob, IsMoving ? Mathf.Sin(t * 0.5f) * 4f : 0f, 8f * Time.deltaTime);
            float y = 0.68f + hop;
            for (int i = 0; i < Carried.Count; i++)
            {
                var b = Carried[i].transform;
                b.localPosition = Vector3.Lerp(b.localPosition, new Vector3(0f, y, 0f), 18f * Time.deltaTime);
                b.localRotation = Quaternion.Slerp(b.localRotation, Quaternion.Euler(_bob * (i + 1), 0f, 0f), 18f * Time.deltaTime);
                y += Carried[i].Height;
            }
        }
    }
}
