using UnityEngine;

namespace TapHoa.Game.View
{
    /// <summary>
    /// Base class of every view. A view shows state and sends commands; it holds no game rules.
    /// It subscribes with named methods in its own Bind, which must not rely on Awake: a view that is
    /// switched off has not run it. Rules: ADR-0001, Key Interfaces. Main thread only.
    /// </summary>
    /// <example><code>
    /// public sealed class MoneyView : GameView
    /// {
    ///     private Wallet _wallet;
    ///
    ///     public void Bind(Wallet wallet)
    ///     {
    ///         _wallet = wallet;
    ///         _wallet.Changed += OnWalletChanged;
    ///     }
    ///
    ///     public override void Unbind()
    ///     {
    ///         if (_wallet != null) _wallet.Changed -= OnWalletChanged;
    ///     }
    /// }
    /// </code></example>
    public abstract class GameView : MonoBehaviour
    {
        /// <summary>
        /// Cancels every subscription. Must be safe to call again, before Bind, and after Unity has destroyed
        /// this view, so it must not touch Unity components.
        /// </summary>
        /// <example><code>view.Unbind();</code></example>
        public abstract void Unbind();

        /// <summary>Calls <see cref="Unbind"/>. An override must call the base method.</summary>
        protected virtual void OnDestroy() => Unbind();
    }
}
