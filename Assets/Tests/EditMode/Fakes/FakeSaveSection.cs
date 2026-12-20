using System;
using TapHoa.Logic.Foundation;

namespace TapHoa.Tests.EditMode.Fakes
{
    /// <summary>The smallest complete <see cref="ISaveSection"/>: it saves one number from 0 to 100.</summary>
    /// <example><code>var section = new FakeSaveSection(new JsonUtilityJson()) { Number = 42 };</code></example>
    public sealed class FakeSaveSection : ISaveSection
    {
        private const int Version = 1;
        private const int MinNumber = 0;
        private const int MaxNumber = 100;

        private readonly IJson _json;

        public FakeSaveSection(IJson json)
        {
            _json = json ?? throw new ArgumentNullException(nameof(json));
        }

        /// <summary>The state this section saves.</summary>
        public int Number { get; set; }

        /// <inheritdoc/>
        public string Key => "fake";

        /// <inheritdoc/>
        public int LoadOrder => 0;

        /// <inheritdoc/>
        public bool CanRestoreFromBackup => false;

        /// <inheritdoc/>
        public string Capture() => _json.Write(new SaveData { v = Version, number = Number });

        /// <inheritdoc/>
        public bool TryRestore(string json, LoadReport report)
        {
            // Check everything first. State changes only after the last check.
            if (!_json.TryRead(json, out SaveData data)) return false;
            if (data.v != Version) return false;
            if (data.number < MinNumber || data.number > MaxNumber) return false;

            Number = data.number;
            return true;
        }

        /// <inheritdoc/>
        public void SetNewGame() => Number = MinNumber;

        /// <inheritdoc/>
        public void SetDamaged() => Number = MinNumber;

        [Serializable]
        private sealed class SaveData
        {
            // No initializer: JSON without v must read as 0 and be rejected. Only Capture sets it.
            public int v;

            // A missing field keeps this value and fails the range check, instead of reading as a valid 0.
            public int number = int.MinValue;
        }
    }
}
