using System;

namespace TapHoa.Logic.Foundation
{
    /// <summary>What the game started from.</summary>
    public enum LoadOutcome
    {
        /// <summary>There was no save file.</summary>
        NewGame,

        /// <summary>The newest save was loaded.</summary>
        LoadedMain,

        /// <summary>The newest save was gone, so the one before it was loaded.</summary>
        LoadedBackup,

        /// <summary>There were save files, but none could be read. A new shop.</summary>
        BothFilesBroken,

        /// <summary>The save came from a newer version of the game. A new shop.</summary>
        NewerVersion,
    }

    /// <summary>Why the game saves. Only for the log.</summary>
    public enum SaveReason
    {
        /// <summary>The time between saves is up.</summary>
        Autosave,

        /// <summary>The balance went down.</summary>
        MoneySpent,

        /// <summary>A piece of decor was placed, moved or taken.</summary>
        DecorEdit,

        /// <summary>The player left decorating.</summary>
        DecorExit,

        /// <summary>The app goes to the background or closes.</summary>
        Background,
    }

    /// <summary>
    /// Saving, as the other systems see it. Only GameRoot loads and writes.
    /// Rules: design/gdd/save-load.md; ADR-0004. Main thread only.
    /// </summary>
    /// <example><code>
    /// save.Register(this);                      // while the game is put together
    /// save.RequestSave(SaveReason.DecorEdit);   // written at the end of a frame, soon
    /// </code></example>
    public interface ISaveService
    {
        /// <summary>True once loading is over. Nothing is saved before that.</summary>
        bool IsLoaded { get; }

        /// <summary>What the game started from. Set before <see cref="Loaded"/>.</summary>
        LoadOutcome Outcome { get; }

        /// <summary>When the main file was last saved, also by an earlier run. MinValue for a new shop.</summary>
        DateTime LastSaveUtc { get; }

        /// <summary>Raised once, when every section has its data.</summary>
        event Action Loaded;

        /// <summary>
        /// Adds a system's part of the save file. A key that is already taken is refused with an error in the log.
        /// Throws once loading has begun.
        /// </summary>
        void Register(ISaveSection section);

        /// <summary>
        /// Asks for a save. Requests close together become one save with the newest state. Ignored while loading.
        /// </summary>
        void RequestSave(SaveReason reason);
    }
}
