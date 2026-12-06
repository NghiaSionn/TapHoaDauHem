// PROTOTYPE - NOT FOR PRODUCTION
// Question: Is walking a shopkeeper around, ordering stock any time, carrying boxes to shelves and serving at the counter, with no day-end break, more engaging than tapping, while staying calm?
// Date: 2026-12-07
using System.Collections;
using UnityEngine;

namespace TapHoa.Prototype.Carry
{
    /// <summary>A cardboard delivery box of one good. It drops in at the door and gets lower as items leave it.</summary>
    public class Box : MonoBehaviour
    {
        public int Good { get; private set; }
        public int Count { get; private set; }
        public bool Landed { get; private set; }

        /// <summary>Current visual height, used to stack boxes on the player's head.</summary>
        public float Height => 0.36f * _fill + 0.04f;

        int _full;
        float _fill = 1f;
        Transform _view;

        public void Init(int good, int count)
        {
            Good = good;
            Count = count;
            _full = count;

            _view = new GameObject("View").transform;
            _view.SetParent(transform, false);

            var card = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(card.GetComponent<Collider>());
            card.transform.SetParent(_view, false);
            card.transform.localScale = new Vector3(0.46f, 1f, 0.46f);
            card.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            card.GetComponent<Renderer>().sharedMaterial = CarryGame.Mat(new Color(0.80f, 0.64f, 0.44f));

            // a band in the good's colour: which shelf it goes to, no text needed
            var band = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(band.GetComponent<Collider>());
            band.transform.SetParent(_view, false);
            band.transform.localScale = new Vector3(0.475f, 0.35f, 0.475f);
            band.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            band.GetComponent<Renderer>().sharedMaterial = CarryGame.Mat(CarryGame.GoodColors[good]);

            ApplyFill();
        }

        /// <summary>Drops the box from above onto its spot with a small bounce and a thud.</summary>
        public IEnumerator DropIn(Vector3 ground, SoftSfx sfx)
        {
            Vector3 start = ground + Vector3.up * 4f;
            float d = 0.45f;
            for (float e = 0f; e < d; e += Time.deltaTime)
            {
                float k = e / d;
                transform.position = Vector3.Lerp(start, ground, k * k);
                yield return null;
            }
            transform.position = ground;
            sfx.Thud();
            for (float e = 0f; e < 0.18f; e += Time.deltaTime)
            {
                float k = e / 0.18f;
                float squash = 1f - Mathf.Sin(k * Mathf.PI) * 0.25f;
                transform.localScale = new Vector3(1f / squash, squash, 1f / squash);
                yield return null;
            }
            transform.localScale = Vector3.one;
            Landed = true;
        }

        public void TakeOne()
        {
            Count--;
            _fill = Mathf.Max(0.25f, Count / (float)_full);
            ApplyFill();
        }

        void ApplyFill()
        {
            _view.localScale = new Vector3(1f, 0.36f * _fill, 1f);
        }
    }
}
