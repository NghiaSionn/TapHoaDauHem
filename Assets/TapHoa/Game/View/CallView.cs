using System;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using UnityEngine;

namespace TapHoa.Game.View
{
    /// <summary>
    /// The notes over the loudspeaker: one waits when it can be switched on, all of them fly up while it calls.
    /// design/gdd/street-call.md. Main thread only.
    /// </summary>
    /// <example><code>callView.Bind(streetCall, clock, cameraRig);</code></example>
    public sealed class CallView : GameView
    {
        // Metres, seconds of play and degrees.
        private const float Start = 1.15f;
        private const float Rise = 0.8f;
        private const float RiseTime = 1.6f;
        private const float Spread = 0.22f;
        private const float WaitBob = 0.05f;
        private const float WaitSpeed = 2.5f;
        private const float Lean = 14f;
        private const float WaitSize = 0.8f;

        [SerializeField, Tooltip("The notes. Not children of the loudspeaker.")]
        private Transform[] _notes = Array.Empty<Transform>();

        private StreetCall _call;
        private IGameClock _clock;
        private ICameraRig _camera;
        private GameObject[] _objects;

        /// <summary>False when there is no note or a field is empty.</summary>
        public bool HasAllParts => _notes.Length > 0 && Array.TrueForAll(_notes, note => note != null);

        /// <summary>Shows the notes of <paramref name="call"/> from now on.</summary>
        public void Bind(StreetCall call, IGameClock clock, ICameraRig cameraRig)
        {
            _call = call;
            _clock = clock;
            _camera = cameraRig;
            _objects = Array.ConvertAll(_notes, note => note.gameObject);
            foreach (GameObject note in _objects) note.SetActive(false);
        }

        /// <inheritdoc/>
        public override void Unbind() => _call = null;

        /// <summary>Call once for each frame, after the rules.</summary>
        public void LateTick()
        {
            bool isShown = _call.IsCalling || _call.IsReady;
            double now = _clock.GameTime;
            float yaw = isShown ? _camera.Pose.YawDegrees : 0f;
            for (int i = 0; i < _notes.Length; i++)
            {
                bool isUsed = _call.IsCalling || i == 0 && _call.IsReady;
                UiParts.Show(_objects[i], isUsed);
                if (!isUsed) continue;

                Vector3 place = FloorSpace.ToUnity(_call.Place) + Vector3.up * Start;
                float swing = Mathf.Sin((float)(now % 60d) * WaitSpeed + i);
                float size = WaitSize;
                if (_call.IsCalling)
                {
                    double turns = now / RiseTime + (double)i / _notes.Length;
                    float progress = (float)(turns - Math.Floor(turns));
                    place += new Vector3((i - (_notes.Length - 1) * 0.5f) * Spread, Rise * progress, 0f);
                    size = Mathf.Sin(Mathf.PI * progress);
                }
                else
                {
                    place += Vector3.up * (WaitBob * swing);
                }

                _notes[i].SetPositionAndRotation(place, Quaternion.Euler(0f, yaw, Lean * swing));
                _notes[i].localScale = Vector3.one * size;
            }
        }
    }
}
