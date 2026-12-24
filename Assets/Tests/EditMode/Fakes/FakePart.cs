using System;
using System.Collections.Generic;
using TapHoa.Logic.Foundation;

namespace TapHoa.Tests.EditMode.Fakes
{
    /// <summary>
    /// A save section whose every property the test picks. Its JSON is the text "good:" and its state; anything
    /// else is damaged. Restoring "good:" also gives the report of <see cref="Reports"/>.
    /// </summary>
    /// <example><code>var layout = new FakePart("layout", 50) { CanRestoreFromBackup = true };</code></example>
    public class FakePart : ISaveSection
    {
        private const string Good = "good:";

        public FakePart(string key, int loadOrder = 0)
        {
            Key = key;
            LoadOrder = loadOrder;
        }

        public string Key { get; }

        public int LoadOrder { get; }

        public bool CanRestoreFromBackup { get; set; }

        /// <summary>What is saved.</summary>
        public string State { get; set; } = "";

        /// <summary>Put into the report for a state, also when the restore then fails.</summary>
        public Dictionary<string, Action<LoadReport>> Reports { get; } =
            new Dictionary<string, Action<LoadReport>>();

        /// <summary>Gets the key of each section that loads, when set.</summary>
        public List<string> Order { get; set; }

        /// <summary>Capture throws.</summary>
        public bool IsBroken { get; set; }

        public string Capture() =>
            IsBroken ? throw new InvalidOperationException("broken capture") : Good + State;

        public bool TryRestore(string json, LoadReport report)
        {
            Order?.Add(Key);
            if (Reports.TryGetValue(json, out Action<LoadReport> fill)) fill(report);
            if (!json.StartsWith(Good, StringComparison.Ordinal)) return false;
            State = json.Substring(Good.Length);
            return true;
        }

        public void SetNewGame() => State = "new";

        public void SetDamaged() => State = "damaged";
    }

    /// <summary>A <see cref="FakePart"/> that older files do not have.</summary>
    /// <example><code>var packs = new FakeLaterPart("unlocks", 15);</code></example>
    public sealed class FakeLaterPart : FakePart, ILaterSaveSection
    {
        public FakeLaterPart(string key, int loadOrder = 0)
            : base(key, loadOrder)
        {
        }
    }
}
