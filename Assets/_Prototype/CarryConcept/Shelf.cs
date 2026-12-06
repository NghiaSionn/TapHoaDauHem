// PROTOTYPE - NOT FOR PRODUCTION
// Question: Is walking a shopkeeper around, ordering stock any time, carrying boxes to shelves and serving at the counter, with no day-end break, more engaging than tapping, while staying calm?
// Date: 2026-12-07
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TapHoa.Prototype.Carry
{
    /// <summary>One shelf holding one kind of good, shown as up to 6 items in a 3x2 grid.</summary>
    public class Shelf : MonoBehaviour
    {
        public int GoodIndex { get; private set; }
        public int Capacity { get; private set; }
        public int Count => _items.Count;
        public bool IsFull => Count >= Capacity;
        public Vector3 PickPoint { get; private set; }

        readonly List<Transform> _items = new List<Transform>();

        public void Init(int goodIndex, int capacity, Color bodyColor)
        {
            GoodIndex = goodIndex;
            Capacity = capacity;
            PickPoint = transform.position + new Vector3(0f, 0f, -0.75f);

            var col = gameObject.AddComponent<BoxCollider>();
            col.size = new Vector3(1.3f, 1.4f, 0.9f);
            col.center = new Vector3(0f, 0.7f, -0.1f);

            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(transform, false);
            body.transform.localScale = new Vector3(1.2f, 1.25f, 0.4f);
            body.transform.localPosition = new Vector3(0f, 0.625f, 0.05f);
            body.GetComponent<Renderer>().sharedMaterial = CarryGame.Mat(bodyColor);

            // two planks the goods sit on
            for (int row = 0; row < 2; row++)
            {
                var plank = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(plank.GetComponent<Collider>());
                plank.transform.SetParent(transform, false);
                plank.transform.localScale = new Vector3(1.2f, 0.05f, 0.32f);
                plank.transform.localPosition = new Vector3(0f, 0.18f + row * 0.47f, -0.3f);
                plank.GetComponent<Renderer>().sharedMaterial = CarryGame.Mat(bodyColor * 0.85f);
            }

            // a coloured tag so each shelf reads at a glance
            var tag = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(tag.GetComponent<Collider>());
            tag.transform.SetParent(transform, false);
            tag.transform.localScale = new Vector3(0.7f, 0.16f, 0.05f);
            tag.transform.localPosition = new Vector3(0f, 1.38f, -0.16f);
            tag.GetComponent<Renderer>().sharedMaterial = CarryGame.Mat(CarryGame.GoodColors[goodIndex]);
        }

        Vector3 SlotPos(int i)
        {
            int col = i % 3, row = i / 3;
            return new Vector3(-0.38f + col * 0.38f, 0.21f + row * 0.47f, -0.3f);
        }

        public bool AddItem()
        {
            if (IsFull) return false;
            var item = CarryGame.MakeGoodView(GoodIndex, 1f);
            item.SetParent(transform, false);
            Vector3 pos = SlotPos(Count);
            pos.y += item.localScale.y * CarryGame.GoodHalfHeightFactor(GoodIndex);
            item.localPosition = pos;
            _items.Add(item);
            StartCoroutine(PopIn(item));
            return true;
        }

        public bool TakeItem()
        {
            if (Count == 0) return false;
            var item = _items[_items.Count - 1];
            _items.RemoveAt(_items.Count - 1);
            StartCoroutine(ShrinkAway(item));
            return true;
        }

        public void FillInstant()
        {
            while (!IsFull) AddItem();
        }

        static IEnumerator PopIn(Transform t)
        {
            Vector3 target = t.localScale;
            float d = 0.2f;
            for (float e = 0f; e < d; e += Time.deltaTime)
            {
                float k = e / d;
                float s = k < 0.7f ? Mathf.Lerp(0f, 1.18f, k / 0.7f) : Mathf.Lerp(1.18f, 1f, (k - 0.7f) / 0.3f);
                if (t == null) yield break;
                t.localScale = target * s;
                yield return null;
            }
            if (t != null) t.localScale = target;
        }

        static IEnumerator ShrinkAway(Transform t)
        {
            Vector3 start = t.localScale;
            float d = 0.12f;
            for (float e = 0f; e < d; e += Time.deltaTime)
            {
                if (t == null) yield break;
                t.localScale = start * (1f - e / d);
                yield return null;
            }
            if (t != null) Destroy(t.gameObject);
        }
    }
}
