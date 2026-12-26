using System.Collections.Generic;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using UnityEngine;

namespace TapHoa.Game.Data
{
    /// <summary>Numbers of the shopping baskets. design/gdd/baskets.md, Tuning Knobs.</summary>
    /// <example><code>BasketTuning numbers = basketTuningAsset.Read();</code></example>
    [CreateAssetMenu(menuName = "TapHoa/Basket Tuning")]
    public sealed class BasketTuningAsset : TuningAsset<BasketTuning>
    {
        [SerializeField, Tooltip("The decor that is a stack of baskets.")]
        private string _stackDecor = "decor_basket_stack";

        [SerializeField, Range(1, 20), Tooltip("So many guests can have a basket of one stack at the same time.")]
        private int _perStack = 2;

        [SerializeField, Range(0f, 1f), Tooltip("How likely a guest takes a free basket.")]
        private float _chance = 0.6f;

        [SerializeField, Range(0f, 10f), Tooltip("How long a guest stands at the stack. Seconds of play.")]
        private float _takeTime = 0.5f;

        [SerializeField, Range(1, BasketTuning.MostRoom), Tooltip("With a basket a guest wants 1 up to so many units more.")]
        private int _extraWants = 3;

        [SerializeField, Range(3, BasketTuning.MostRoom), Tooltip("The most units in a basket.")]
        private int _room = 6;

        /// <inheritdoc/>
        public override void Check(List<DataProblem> problems) => BasketTuning.Check(Read(), name, problems);

        /// <inheritdoc/>
        public override BasketTuning Read() =>
            new BasketTuning(_stackDecor, _perStack, _chance, _takeTime, _extraWants, _room);
    }
}
