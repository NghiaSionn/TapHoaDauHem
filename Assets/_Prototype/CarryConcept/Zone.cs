// PROTOTYPE - NOT FOR PRODUCTION
// Question: Is walking a shopkeeper around, ordering stock any time, carrying boxes to shelves and serving at the counter, with no day-end break, more engaging than tapping, while staying calm?
// Date: 2026-12-07
using UnityEngine;

namespace TapHoa.Prototype.Carry
{
    /// <summary>A flat disc on the floor. Stand on it to use it; the inner disc grows to show progress.</summary>
    public class Zone : MonoBehaviour
    {
        public float Radius { get; private set; }

        Transform _ring, _fill;
        float _pulse;

        public void Init(float radius, Color ring, Color fill)
        {
            Radius = radius;
            _ring = Disc("Ring", radius * 2f, 0.012f, ring);
            _fill = Disc("Fill", radius * 2f, 0.02f, fill);
            SetFill(0f);
        }

        Transform Disc(string name, float size, float y, Color c)
        {
            var d = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            d.name = name;
            Destroy(d.GetComponent<Collider>());
            d.transform.SetParent(transform, false);
            d.transform.localScale = new Vector3(size, 0.005f, size);
            d.transform.localPosition = new Vector3(0f, y, 0f);
            d.GetComponent<Renderer>().sharedMaterial = CarryGame.Mat(c);
            return d.transform;
        }

        public bool Contains(Vector3 p) => CarryGame.Flat(p, transform.position) < Radius;

        /// <summary>0 shows only the ring, 1 fills the disc.</summary>
        public void SetFill(float k)
        {
            float s = Radius * 2f * Mathf.Clamp01(k) * 0.92f;
            _fill.localScale = new Vector3(s, 0.005f, s);
            _fill.gameObject.SetActive(k > 0.001f);
        }

        /// <summary>A gentle breathing scale while the player stands on it.</summary>
        public void Highlight(bool on)
        {
            _pulse = Mathf.Lerp(_pulse, on ? 1f : 0f, 10f * Time.deltaTime);
            float s = 1f + _pulse * (0.06f + Mathf.Sin(Time.time * 6f) * 0.03f);
            _ring.localScale = new Vector3(Radius * 2f * s, 0.005f, Radius * 2f * s);
        }
    }
}
