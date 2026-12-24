using System;

namespace TapHoa.Logic.Core
{
    /// <summary>
    /// The shelves section of the save file. The field names are the names in the file: never change them.
    /// </summary>
    [Serializable]
    internal sealed class ShelfSaveData
    {
        // No initializer: JSON without v must read as 0 and be rejected.
        public int v;

        // Every shelf together, the oldest of each shelf first.
        public LotSaveData[] lots;

        // What each shelf sells. Missing in files from before version 0.2 of the game.
        public ShelfTypeSaveData[] types;
    }

    [Serializable]
    internal sealed class ShelfTypeSaveData
    {
        public string shelf;
        public string good;
    }

    // A class and not a struct: only a class keeps the initial value of a number that is missing in the file.
    [Serializable]
    internal sealed class LotSaveData
    {
        public const int Missing = int.MinValue;

        public string shelf;
        public string good;
        public int count = Missing;
        public int cost = Missing;
    }
}
