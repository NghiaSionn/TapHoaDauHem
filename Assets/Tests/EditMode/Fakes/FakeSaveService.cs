using System;
using System.Collections.Generic;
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

        /// <summary>Every request for a save, oldest first.</summary>
        public List<SaveReason> Requests { get; } = new List<SaveReason>();

        /// <inheritdoc/>
        public DateTime LastSaveUtc => default;

        /// <inheritdoc/>
        public event Action Loaded { add { } remove { } }

        /// <inheritdoc/>
        public void Register(ISaveSection section) { }

        /// <inheritdoc/>
        public void RequestSave(SaveReason reason) => Requests.Add(reason);
    }
}
