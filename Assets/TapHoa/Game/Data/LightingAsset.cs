using System;
using System.Collections.Generic;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using UnityEngine;
using NVector3 = System.Numerics.Vector3;

namespace TapHoa.Game.Data
{
    /// <summary>
    /// The light of the shop at each hour, edited in the Inspector. Rules: design/art/art-bible.md, section 2. Main thread
    /// only.
    /// </summary>
    /// <example><code>LightingTuning light = lightingAsset.Read();</code></example>
    [CreateAssetMenu(menuName = "TapHoa/Lighting")]
    public sealed class LightingAsset : TuningAsset<LightingTuning>
    {
        [SerializeField, Tooltip("From dawn to the early afternoon.")]
        private Mood _morning = new Mood(0xFFEBCC, 1.4f, 54f, -50f, 0.55f, 0xA8ABC2, 0x756157, 0xCFE3E6, 0f, 0.3f);

        [SerializeField, Tooltip("The golden hour.")]
        private Mood _afternoon = new Mood(0xFFC98A, 1.35f, 46f, -58f, 0.7f, 0xB2A3B8, 0x86687A, 0xF6C9A0, 0f, 1f);

        [SerializeField, Tooltip("Moonlight, and the lamp of the shop.")]
        private Mood _night = new Mood(0x8C9CC8, 0.45f, 52f, -50f, 0.45f, 0x4C5880, 0x38334C, 0x2F3A5C, 1f, 0f);

        [SerializeField, Tooltip("The decorate mode, at every hour.")]
        private Mood _display = new Mood(0xFFF0DC, 1.3f, 54f, -50f, 0.4f, 0xBABCC8, 0x8C7C74, 0xDCE8DC, 0f, 0.3f);

        [SerializeField, Tooltip("The lamp and lit windows.")]
        private Color _lampColour = new Color32(0xFF, 0xB8, 0x66, 0xFF);

        [SerializeField, Range(0f, 8f), Tooltip("How bright the lamp is at night.")]
        private float _lampIntensity = 1.8f;

        [SerializeField, Range(1f, 30f), Tooltip("How far the lamp shines. Metres.")]
        private float _lampRange = 8f;

        /// <inheritdoc/>
        public override void Check(List<DataProblem> problems) => LightingTuning.Check(Read(), name, problems);

        /// <inheritdoc/>
        public override LightingTuning Read() => new LightingTuning(
            _morning.Read(), _afternoon.Read(), _night.Read(), _display.Read(), ToVector(_lampColour), _lampIntensity,
            _lampRange);

        private static NVector3 ToVector(Color colour) => new NVector3(colour.r, colour.g, colour.b);

        [Serializable]
        private sealed class Mood
        {
            [SerializeField, Tooltip("Colour of the sun or the moon.")]
            private Color _sun;

            [SerializeField, Range(0f, 4f)]
            private float _sunIntensity;

            [SerializeField, Range(10f, 90f), Tooltip("Height of the sun. Degrees.")]
            private float _sunPitch;

            [SerializeField, Range(-180f, 180f), Tooltip("Where the sun shines to. Degrees.")]
            private float _sunYaw;

            [SerializeField, Range(0f, 1f), Tooltip("How dark the shadows are.")]
            private float _shadow;

            [SerializeField, Tooltip("Light on sides that look up.")]
            private Color _ambientAbove;

            [SerializeField, Tooltip("Light on sides that look down.")]
            private Color _ambientBelow;

            [SerializeField, Tooltip("Colour behind everything.")]
            private Color _sky;

            [SerializeField, Range(0f, 1f), Tooltip("The lamp and the windows. 1 is the full night.")]
            private float _lamp;

            [SerializeField, Range(0f, 1f), Tooltip("How clear the painted sun and the shadows of the wires are.")]
            private float _painted;

            public Mood(
                int sun, float sunIntensity, float sunPitch, float sunYaw, float shadow, int ambientAbove,
                int ambientBelow, int sky, float lamp, float painted)
            {
                _sun = Hex(sun);
                _sunIntensity = sunIntensity;
                _sunPitch = sunPitch;
                _sunYaw = sunYaw;
                _shadow = shadow;
                _ambientAbove = Hex(ambientAbove);
                _ambientBelow = Hex(ambientBelow);
                _sky = Hex(sky);
                _lamp = lamp;
                _painted = painted;
            }

            public LightingState Read() => new LightingState(
                ToVector(_sun), _sunIntensity, _sunPitch, _sunYaw, _shadow, ToVector(_ambientAbove),
                ToVector(_ambientBelow), ToVector(_sky), _lamp, _painted);

            private static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 0xFF);
        }
    }
}
