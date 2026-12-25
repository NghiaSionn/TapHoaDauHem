using System;
using TapHoa.Logic.Feature;
using UnityEngine;

namespace TapHoa.Game.Data
{
    /// <summary>
    /// Who the funny guests are, what each one does, and everything they say, in Vietnamese. The IDs are in the save
    /// file: never change them. Rules: design/gdd/funny-customers.md. Main thread only.
    /// </summary>
    /// <example><code>FunnyGuest[] guests = funnyGuestsAsset.Read();</code></example>
    [CreateAssetMenu(menuName = "TapHoa/Funny Guests")]
    public sealed class FunnyGuestsAsset : ScriptableObject
    {
        [SerializeField, Tooltip("The first one is the first funny guest of a new shop.")]
        private Guest[] _guests = Array.Empty<Guest>();

        /// <summary>Copies the guests. Nothing is checked here.</summary>
        public FunnyGuest[] Read() => Array.ConvertAll(
            _guests, guest => new FunnyGuest(
                new SpecialGuest(guest.Id, guest.Height, guest.Above), guest.Trick, (string[])guest.Lines.Clone()));

        [Serializable]
        private struct Guest
        {
            [Tooltip("Begins with fun_.")]
            public string Id;

            [Range(0.5f, 1f), Tooltip("As a part of the full height.")]
            public float Height;

            [Range(0f, 2f), Tooltip("What stands out over the head. The bubble goes over it. Metres.")]
            public float Above;

            public Trick Trick;

            [Tooltip("At the door, waiting, leaving. Then the same three for every second visit. At most 32 letters each.")]
            public string[] Lines;
        }
    }
}
