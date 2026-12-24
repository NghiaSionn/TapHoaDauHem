using System;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Presentation
{
    /// <summary>One of the two channels of a background: the alley or the music.</summary>
    /// <example><code>if (channel.StartCount != shown) Restart(channel);</code></example>
    public struct LayerChannel
    {
        /// <summary>False when the channel is silent and may stop.</summary>
        public bool IsOn { get; internal set; }

        /// <summary>The part of the day whose clip it plays.</summary>
        public DayPhase Phase { get; internal set; }

        /// <summary>When its clip starts, from the beginning. A time of <see cref="IAudioClock"/>.</summary>
        public double StartsAt { get; internal set; }

        /// <summary>The volume, 0 to 1.</summary>
        public float Gain { get; internal set; }

        /// <summary>Goes up each time the clip must start again.</summary>
        public int StartCount { get; internal set; }
    }

    /// <summary>
    /// Decides what the two channels of one background play, and how loud. Rules: design/gdd/asmr-audio.md, rules 11
    /// and 13, and crossfade_gain.
    /// </summary>
    /// <remarks>
    /// A new piece starts on a bar of the old one, so their beats agree. Until then the old one keeps its full volume.
    /// </remarks>
    /// <example>
    /// <code>
    /// music.TurnTo(DayPhase.Night, audioClock.DspTime);
    /// music.Tick(blend, audioClock.DspTime);
    /// </code>
    /// </example>
    public sealed class LayerPlan
    {
        /// <summary>Unity needs this long to open a clip that it streams. Seconds.</summary>
        public const double Lead = 0.2;

        private const int PhaseCount = 3;

        private readonly LayerChannel[] _channels = new LayerChannel[2];

        // The channel of the phase that is now. The other one fades out, if it is on.
        private int _new;

        /// <summary>One of the two channels, 0 or 1.</summary>
        public ref readonly LayerChannel this[int channel] => ref _channels[channel];

        /// <summary>
        /// Starts again from the state of the clock: one clip, or two at the same moment during a turn of the day.
        /// </summary>
        /// <param name="blend">0 to 1, how far the turn to <paramref name="phase"/> has gone.</param>
        public void Rebuild(DayPhase phase, float blend, double now)
        {
            Stop();
            if (blend < 1f) Start(1 - _new, Before(phase), now + Lead);
            Start(_new, phase, now + Lead);
            Tick(blend, now + Lead);
        }

        /// <summary>
        /// Lets the clip of the next phase come in. With a <paramref name="barLength"/> above 0 it waits for a bar of
        /// the clip that plays.
        /// </summary>
        public void TurnTo(DayPhase phase, double now, double barLength = 0.0)
        {
            LayerChannel old = _channels[_new];
            double startsAt = old.IsOn && barLength > 0.0
                ? MusicBars.NextBar(old.StartsAt, barLength, now, Lead)
                : now + Lead;

            // The channel of the turn before this one may still be on. The oldest clip gives way.
            _new = 1 - _new;
            Start(_new, phase, startsAt);
        }

        /// <summary>Sets both volumes. <paramref name="blend"/> goes from 0 to 1 while the day turns.</summary>
        public void Tick(float blend, double now)
        {
            ref LayerChannel next = ref _channels[_new];
            ref LayerChannel old = ref _channels[1 - _new];
            CrossFade.Gains(blend, out float oldGain, out float newGain);

            // It gets its volume while it is still silent, or its first beat would be too soft.
            next.Gain = old.IsOn ? newGain : 1f;
            if (now < next.StartsAt) oldGain = 1f;
            old.Gain = oldGain;
            if (blend >= 1f && now >= next.StartsAt) old.IsOn = false;
        }

        /// <summary>Stops both channels.</summary>
        public void Stop()
        {
            _channels[0].IsOn = false;
            _channels[1].IsOn = false;
        }

        private void Start(int index, DayPhase phase, double at)
        {
            ref LayerChannel channel = ref _channels[index];
            channel.IsOn = true;
            channel.Phase = phase;
            channel.StartsAt = at;
            channel.StartCount++;
        }

        private static DayPhase Before(DayPhase phase) => (DayPhase)(((int)phase + PhaseCount - 1) % PhaseCount);
    }

    /// <summary>Finds the bars of a piece of music.</summary>
    /// <example><code>double at = MusicBars.NextBar(startedAt, 3.2, now, 0.2);</code></example>
    public static class MusicBars
    {
        // Less than one sample. Rounding must not skip a bar that is exactly there.
        private const double Rounding = 1e-6;

        /// <summary>
        /// The first bar of a piece that started at <paramref name="startedAt"/>, at least <paramref name="lead"/>
        /// seconds from now.
        /// </summary>
        public static double NextBar(double startedAt, double barLength, double now, double lead)
        {
            double bars = Math.Ceiling((now + lead - startedAt - Rounding) / barLength);
            return startedAt + Math.Max(bars, 0.0) * barLength;
        }
    }

    /// <summary>A crossfade that keeps the power the same, so the middle is not softer.</summary>
    /// <example><code>CrossFade.Gains(0.5f, out float oldGain, out float newGain);</code></example>
    public static class CrossFade
    {
        /// <summary>The volume of the old and the new layer. Their squares add up to 1.</summary>
        public static void Gains(float w, out float oldGain, out float newGain)
        {
            w = Math.Min(Math.Max(w, 0f), 1f);
            oldGain = w >= 1f ? 0f : MathF.Cos(w * MathF.PI / 2f);
            newGain = MathF.Sin(w * MathF.PI / 2f);
        }
    }
}
