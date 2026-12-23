using System;
using TapHoa.Logic.Foundation;

namespace TapHoa.Tests.EditMode.Fakes
{
    /// <summary>An <see cref="ISaveService"/> that saves nothing.</summary>
    /// <example><code>var saves = new FakeSaveService { IsLoaded = true };</code></example>
    public sealed class FakeSaveService : ISaveService
    {
        /// <inheritdoc/>
        public bool IsLoaded { get; set; }

        /// <inheritdoc/>
        public LoadOutcome Outcome => LoadOutcome.NewGame;

        /// <inheritdoc/>
        public DateTime LastSaveUtc => default;

        /// <inheritdoc/>
        public event Action Loaded { add { } remove { } }

        /// <inheritdoc/>
        public void Register(ISaveSection section) { }

        /// <inheritdoc/>
        public void RequestSave(SaveReason reason) { }
    }
}
