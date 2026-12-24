using System;
using System.Collections.Generic;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Presentation
{
    /// <summary>
    /// Turns a call into a variant, a pitch and a volume. Rules: design/gdd/asmr-audio.md, rules 6 and 9.
    /// </summary>
    /// <remarks>
    /// Every sound is played lower by the random spread, so there is room to go up. A note of the scale keeps its
    /// pitch, or it would leave the scale.
    /// </remarks>
    /// <example><code>SoundPick pick = picker.Pick(new SoundCall(SoundId.ShopkeeperStep));</code></example>
    public sealed class SoundPicker
    {
        private readonly IReadOnlyList<SoundDef> _defs;
        private readonly IRandom _random;
        private readonly ITuned<AudioTuning> _tuning;

        // At each SoundId, 1 more than the last variant. 0 before the first time.
        private readonly int[] _last;

        /// <summary>Creates the picker. <paramref name="defs"/> has the sound of each <see cref="SoundId"/>.</summary>
        public SoundPicker(IReadOnlyList<SoundDef> defs, IRandom random, ITuned<AudioTuning> tuning)
        {
            _defs = defs;
            _random = random;
            _tuning = tuning;
            _last = new int[defs.Count];
        }

        /// <summary>Chooses how to play the call. The same variant never comes twice in a row.</summary>
        public SoundPick Pick(in SoundCall call)
        {
            SoundDef def = _defs[(int)call.Id];
            AudioTuning tuning = _tuning.Value;
            float pitch = def.IsPitched
                ? PentatonicPitch.Ratio(call.ScaleStep)
                : 1f + Spread() * tuning.PitchSpread;
            float level = def.GainDb + call.ExtraDb + (Spread() - 1f) * tuning.VolumeSpreadDb;
            return new SoundPick(PickVariant((int)call.Id, def.ClipLengths.Count), pitch, Decibels.ToGain(level));
        }

        private int PickVariant(int id, int count)
        {
            int last = _last[id] - 1;
            int variant = 0;
            if (count > 1)
            {
                // One place less, and everything from the last one on moves up by one.
                variant = _random.Range(0, last < 0 ? count : count - 1);
                if (last >= 0 && variant >= last) variant++;
            }

            _last[id] = variant + 1;
            return variant;
        }

        private float Spread() => 2f * _random.Next01() - 1f;
    }

    /// <summary>Between a level in dB and a factor for the volume.</summary>
    /// <example><code>float half = Decibels.ToGain(-6f);</code></example>
    public static class Decibels
    {
        /// <summary>The level that stands for silence.</summary>
        public const float Silence = -80f;

        /// <summary>1 at 0 dB and never more.</summary>
        public static float ToGain(float level) =>
            level <= Silence ? 0f : Math.Min(MathF.Pow(10f, level / 20f), 1f);

        /// <summary><see cref="Silence"/> at 0.</summary>
        public static float FromGain(float gain) => gain <= 0f ? Silence : Math.Max(20f * MathF.Log10(gain), Silence);
    }
}
