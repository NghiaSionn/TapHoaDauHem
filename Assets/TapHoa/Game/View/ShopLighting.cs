using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using UnityEngine;
using UnityEngine.Rendering;
using NVector3 = System.Numerics.Vector3;

namespace TapHoa.Game.View
{
    /// <summary>
    /// Shows the light of the hour: the sun, the light without a direction, the colour of the sky, the lamp of the shop
    /// and the lit windows. The only view that changes the light of the world. Main thread only. Rules:
    /// design/gdd/day-night-clock.md, rules 9 to 13. Built as in ADR-0007, section 5.
    /// </summary>
    /// <example><code>_shopLighting.Bind(dayLight, tuning); _shopLighting.LateTick();</code></example>
    public sealed class ShopLighting : GameView
    {
        private static readonly int LampPositionId = Shader.PropertyToID("_TapHoaLampPosition");
        private static readonly int LampLengthId = Shader.PropertyToID("_TapHoaLampLength");
        private static readonly int LampColourId = Shader.PropertyToID("_TapHoaLampColor");
        private static readonly int GlowId = Shader.PropertyToID("_TapHoaGlow");
        private static readonly int PaintedId = Shader.PropertyToID("_TapHoaPainted");

        [SerializeField, Tooltip("The only light of the scene.")]
        private Light _sun;

        [SerializeField, Tooltip("Where the lamp of the shop hangs.")]
        private Transform _lamp;

        [SerializeField, Tooltip("The last lamp of the row, to the left. Only there in the big shop.")]
        private Transform _farLamp;

        [SerializeField, Tooltip("Every camera that shows the sky.")]
        private Camera[] _cameras = new Camera[0];

        [SerializeField, Tooltip("The sun on the floor and the shadows of the wires, painted. Off at night.")]
        private Renderer _painted;

        private DayLight _light;
        private ITuned<LightingTuning> _tuning;

        /// <summary>True when every slot in the Inspector is filled.</summary>
        /// <example><code>if (!view.HasAllParts) Report(view);</code></example>
        public bool HasAllParts
        {
            get
            {
                if (_sun == null || _lamp == null || _farLamp == null || _painted == null || _cameras.Length == 0)
                {
                    return false;
                }

                foreach (Camera camera in _cameras)
                {
                    if (camera == null) return false;
                }

                return true;
            }
        }

        /// <summary>Gives the view what it shows. Call it once, before the first <see cref="LateTick"/>.</summary>
        /// <example><code>view.Bind(dayLight, GetTuned&lt;LightingTuning&gt;());</code></example>
        public void Bind(DayLight light, ITuned<LightingTuning> tuning)
        {
            _light = light;
            _tuning = tuning;
        }

        /// <inheritdoc/>
        public override void Unbind()
        {
            _light = null;

            // Numbers of shaders outlive the shop, also between two plays in the editor.
            Shader.SetGlobalColor(LampColourId, Color.black);
            Shader.SetGlobalVector(GlowId, Vector4.zero);
            Shader.SetGlobalVector(PaintedId, Vector4.zero);
        }

        /// <summary>Shows the light when it changed. Call it once in each frame, before the photo of the day.</summary>
        /// <example><code>view.LateTick();</code></example>
        public void LateTick()
        {
            _light.LateTick();
            if (_light.IsChanged) Show(_light.Current);
        }

        private void Show(LightingState light)
        {
            _sun.color = ToColour(light.Sun);
            _sun.intensity = light.SunIntensity;
            _sun.shadowStrength = light.Shadow;
            _sun.transform.rotation = Quaternion.Euler(light.SunPitch, light.SunYaw, 0f);

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = ToColour(light.AmbientAbove);
            RenderSettings.ambientEquatorColor = ToColour((light.AmbientAbove + light.AmbientBelow) * 0.5f);
            RenderSettings.ambientGroundColor = ToColour(light.AmbientBelow);

            Color sky = ToColour(light.Sky);
            foreach (Camera camera in _cameras) camera.backgroundColor = sky;

            LightingTuning tuning = _tuning.Value;
            Vector3 lamp = _lamp.position;
            Shader.SetGlobalVector(
                LampPositionId, new Vector4(lamp.x, lamp.y, lamp.z, 1f / (tuning.LampRange * tuning.LampRange)));
            Shader.SetGlobalFloat(
                LampLengthId, _farLamp.gameObject.activeInHierarchy ? lamp.x - _farLamp.position.x : 0f);

            // Shaders count in linear light, and these numbers do not go through a component that knows.
            Color amber = ToColour(tuning.LampColour).linear;
            Shader.SetGlobalVector(LampColourId, amber * (tuning.LampIntensity * light.Lamp));
            Shader.SetGlobalVector(GlowId, new Vector4(amber.r, amber.g, amber.b, light.Lamp));

            Color sun = _sun.color.linear;
            Shader.SetGlobalVector(PaintedId, new Vector4(sun.r, sun.g, sun.b, light.Painted));
            _painted.enabled = light.Painted > 0f;
        }

        private static Color ToColour(NVector3 colour) => new Color(colour.X, colour.Y, colour.Z);
    }
}
