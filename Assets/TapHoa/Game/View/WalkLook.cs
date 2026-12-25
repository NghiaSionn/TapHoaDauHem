using System;
using TapHoa.Logic.Presentation;
using UnityEngine;

namespace TapHoa.Game.View
{
    /// <summary>The numbers of <see cref="GaitStyle"/> as the Inspector shows them. Metres and degrees.</summary>
    /// <example><code>GaitStyle style = look.Walk.ToStyle();</code></example>
    [Serializable]
    public struct WalkLook
    {
        [Tooltip("Steps for each step of the rules.")]
        public float Rate;

        [Tooltip("How high the body goes between two steps.")]
        public float Hop;

        [Tooltip("How much taller the body gets between two steps, as a part of its height.")]
        public float Tall;

        [Tooltip("How far a leg goes to the front and to the back.")]
        public float Legs;

        [Tooltip("The same for an arm.")]
        public float Arms;

        [Tooltip("How far the body leans over the foot it stands on.")]
        public float Sway;

        [Tooltip("How far the body bends to the front.")]
        public float Bend;

        /// <summary>The same numbers for <see cref="GaitMath"/>.</summary>
        public GaitStyle ToStyle() => new GaitStyle(Rate, Hop, Tall, Legs, Arms, Sway, Bend);
    }
}
