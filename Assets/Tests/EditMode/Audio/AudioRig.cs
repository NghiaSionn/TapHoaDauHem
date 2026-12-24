using System.Collections.Generic;
using System.Linq;
using TapHoa.Game.Data;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using TapHoa.Tests.EditMode.Fakes;
using UnityEngine;

namespace TapHoa.Tests.EditMode.Audio
{
    /// <summary>Numbers and calls for the tests of the sound rules.</summary>
    /// <example><code>var run = new StockRun(AudioRig.Tuning());</code></example>
    internal static class AudioRig
    {
        /// <summary>The numbers of the GDD, which are the defaults of the asset.</summary>
        public static FakeTuned<AudioTuning> Tuning() => Tuned<AudioTuningAsset, AudioTuning>();

        /// <summary>The defaults of any tuning asset.</summary>
        public static FakeTuned<T> Tuned<TAsset, T>() where TAsset : TuningAsset<T> where T : class
        {
            var asset = ScriptableObject.CreateInstance<TAsset>();
            T value = asset.Read();
            Object.DestroyImmediate(asset);
            return new FakeTuned<T>(value);
        }

        /// <summary>A sound that is as simple as possible.</summary>
        public static SoundDef Def(bool isPitched, int variants, float gainDb = 0f) => new SoundDef(
            SoundGroup.Sfx, SoundPriority.Sfx, isPitched, gainDb, 4, Enumerable.Repeat(0.2f, variants).ToArray());

        /// <summary>Name, step, change and delay of each call.</summary>
        public static string Text(IEnumerable<SoundCall> calls) => string.Join(", ", calls.Select(call =>
            $"{call.Id}:{call.ScaleStep}:{call.ExtraDb}:{call.Delay.ToString(System.Globalization.CultureInfo.InvariantCulture)}"));
    }
}
