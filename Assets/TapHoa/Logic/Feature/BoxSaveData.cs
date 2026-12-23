using System;

namespace TapHoa.Logic.Feature
{
    // The field names in this file are the names in the save file: never change them. Classes and not structs: only a
    // class keeps the initial value of a number that is missing in the file.

    /// <summary>The orders section of the save file.</summary>
    [Serializable]
    internal sealed class OrdersSaveData
    {
        // No initializer: JSON without v must read as 0 and be rejected.
        public int v;
        public int next_order;
        public OrderSaveData[] orders;
        public DoorBoxSaveData[] boxes;
    }

    /// <summary>The carry section of the save file.</summary>
    [Serializable]
    internal sealed class CarrySaveData
    {
        public int v;

        // From the lowest to the highest.
        public BoxSaveData[] boxes;
    }

    [Serializable]
    internal class BoxSaveData
    {
        public const int Missing = int.MinValue;

        public string good;
        public int count = Missing;
        public int cost = Missing;
        public bool opened;

        public void Copy(BoxData box)
        {
            good = box.GoodId;
            count = box.Count;
            cost = box.UnitCost;
            opened = box.Opened;
        }
    }

    [Serializable]
    internal sealed class OrderSaveData : BoxSaveData
    {
        public int id;
        public double arrive_at;
    }

    [Serializable]
    internal sealed class DoorBoxSaveData : BoxSaveData
    {
        public int slot = Missing;
    }
}
