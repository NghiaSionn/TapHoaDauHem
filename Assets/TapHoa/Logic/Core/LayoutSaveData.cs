using System;

namespace TapHoa.Logic.Core
{
    /// <summary>
    /// The layout section of the save file. The field names are the names in the file: never change them.
    /// They are short because 150 pieces must stay under 10 KB. A number that is missing reads as 0.
    /// </summary>
    [Serializable]
    internal sealed class LayoutSaveData
    {
        // No initializer: JSON without v must read as 0 and be rejected.
        public int v;

        public string map;
        public int width;
        public int depth;
        public int next_id;
        public PlacedSaveData[] placed;
        public TraySaveData[] tray;
    }

    [Serializable]
    internal sealed class PlacedSaveData
    {
        public int id;
        public string item;
        public int x;
        public int z;

        // Degrees.
        public int dir;

        public int paid;
        public int hearts;
    }

    [Serializable]
    internal sealed class TraySaveData
    {
        public string item;
        public int paid;
    }
}
