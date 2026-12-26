using System;
using System.Collections.Generic;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using UnityEngine;

namespace TapHoa.Game.Data
{
    /// <summary>
    /// Every floor and every paint of the shop, edited in the Inspector. Rules: design/gdd/shop-look.md. Main thread only.
    /// </summary>
    /// <example><code>LookTuning looks = lookTuningAsset.Read();</code></example>
    [CreateAssetMenu(menuName = "TapHoa/Look Tuning")]
    public sealed class LookTuningAsset : TuningAsset<LookTuning>
    {
        // The IDs are written in save files: never change them.
        [SerializeField, Tooltip("In the order of the screen. The first of each kind is the one of a new shop.")]
        private Line[] _looks =
        {
            new Line("floor_red", LookKind.Floor, 0), new Line("floor_blue", LookKind.Floor, 180),
            new Line("floor_clay", LookKind.Floor, 220), new Line("floor_stone", LookKind.Floor, 280),
            new Line("floor_wood", LookKind.Floor, 350),
            new Line("wall_moss", LookKind.Wall, 0), new Line("wall_blue", LookKind.Wall, 120),
            new Line("wall_hoian", LookKind.Wall, 160), new Line("wall_pink", LookKind.Wall, 200),
            new Line("wall_jade", LookKind.Wall, 240),
        };

        /// <inheritdoc/>
        public override void Check(List<DataProblem> problems) => LookTuning.Check(Read(), name, problems);

        /// <inheritdoc/>
        public override LookTuning Read() =>
            new LookTuning(Array.ConvertAll(_looks, line => new LookItem(line.Id, line.Kind, line.Price)));

        [Serializable]
        private struct Line
        {
            [Tooltip("Written in save files: never change it.")]
            public string Id;

            [Tooltip("What it changes.")]
            public LookKind Kind;

            [Tooltip("In thousands. Paid once.")]
            public int Price;

            public Line(string id, LookKind kind, int price)
            {
                Id = id;
                Kind = kind;
                Price = price;
            }
        }
    }
}
