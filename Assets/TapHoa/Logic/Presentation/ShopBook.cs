using System;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Presentation
{
    /// <summary>What the book of the shop shows.</summary>
    public enum BookPage : byte
    {
        /// <summary>There is no book.</summary>
        Closed,

        /// <summary>The level, the people and the old packaging.</summary>
        Open,

        /// <summary>Somebody knocks at the door. A tap opens it at once.</summary>
        Knocking,

        /// <summary>The door is open. A tap goes on.</summary>
        Met,
    }

    /// <summary>
    /// The book of the shop, behind the level at the top: who helps, who knocks, and the packaging of long ago. The shop
    /// goes on behind it. Rules: design/gdd/helpers.md and design/gdd/shop-level.md. Main thread only.
    /// </summary>
    /// <example><code>if (book.Page == BookPage.Met) Show(book.Person);</code></example>
    public sealed class ShopBook : IOverlayScreen
    {
        private const float CalmTime = 0.3f;

        private readonly IHelpers _helpers;
        private readonly IOldPackaging _old;
        private readonly IRealTime _time;
        private readonly ITuned<HelperTuning> _tuning;
        private readonly IUiComfort _comfort;

        private double _knockedAt;
        private bool _hasNews;

        /// <summary>Takes what is in the book.</summary>
        public ShopBook(
            IHelpers helpers, IOldPackaging old, IDecorSession decor, IRealTime time, ITuned<HelperTuning> tuning,
            IUiComfort comfort)
        {
            _helpers = helpers ?? throw new ArgumentNullException(nameof(helpers));
            _old = old ?? throw new ArgumentNullException(nameof(old));
            _time = time ?? throw new ArgumentNullException(nameof(time));
            _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            _comfort = comfort ?? throw new ArgumentNullException(nameof(comfort));
            if (decor == null) throw new ArgumentNullException(nameof(decor));

            decor.Entered += Close;
            _helpers.Met += _ => _hasNews |= !IsOpen;
            _old.BoxOpened += _ => _hasNews |= !IsOpen;
        }

        /// <summary>What the book shows now.</summary>
        public BookPage Page { get; private set; }

        /// <inheritdoc/>
        public bool IsOpen => Page != BookPage.Closed;

        /// <summary>Who stands at the door. Only for Knocking and Met.</summary>
        public HelperDef Person { get; private set; }

        /// <summary>True while something waits that the player has not seen, or a knock is free.</summary>
        public bool HasNews => _hasNews || _helpers.NextPrice == 0 && _helpers.CanKnock() == KnockAnswer.Ok;

        /// <summary>How far the scene at the door is, 0 to 1.</summary>
        public float Progress => Page != BookPage.Knocking
            ? 0f
            : new TimedMotion(_knockedAt, KnockTime).Progress(_time.RealTime);

        /// <summary>When nobody could come. For the shake of the button. Real time.</summary>
        public double RejectedAt { get; private set; } = double.NegativeInfinity;

        /// <inheritdoc/>
        public event Action OpenChanged;

        /// <summary>Raised after every change of <see cref="Page"/>.</summary>
        public event Action<BookPage> PageChanged;

        /// <summary>Raised when nobody could come.</summary>
        public event Action<KnockAnswer> Rejected;

        /// <summary>The player tapped the level.</summary>
        public void Open()
        {
            if (IsOpen) return;

            _hasNews = false;
            Turn(BookPage.Open);
        }

        /// <summary>The player pushed the button of the door.</summary>
        public void Knock()
        {
            if (Page != BookPage.Open) return;

            // Who comes is saved before the scene begins.
            KnockAnswer answer = _helpers.TryKnock(out HelperDef person);
            if (answer != KnockAnswer.Ok)
            {
                RejectedAt = _time.RealTime;
                Rejected?.Invoke(answer);
                return;
            }

            Person = person;
            _knockedAt = _time.RealTime;
            Turn(BookPage.Knocking);
        }

        /// <summary>The player tapped a face: this one works now, or rests.</summary>
        public void TapPerson(string id)
        {
            if (Page == BookPage.Open) _helpers.SetOnShift(_helpers.OnShift?.Id == id ? null : id);
        }

        /// <summary>The player tapped an old packaging.</summary>
        public void TapPackaging(string goodId)
        {
            if (Page == BookPage.Open) _old.Toggle(goodId);
        }

        /// <summary>The player wants to see who it is, or has seen it.</summary>
        public void GoOn()
        {
            if (Page == BookPage.Knocking) Turn(BookPage.Met);
            else if (Page == BookPage.Met) Turn(BookPage.Open);
        }

        /// <summary>Closes the book. Somebody at the door has come already.</summary>
        public void Close()
        {
            if (IsOpen) Turn(BookPage.Closed);
        }

        /// <summary>Call once per frame.</summary>
        public void Tick()
        {
            if (Page == BookPage.Knocking && Progress >= 1f) Turn(BookPage.Met);
        }

        // Without moving pictures there is only a short wait, so the button does not seem broken.
        private float KnockTime =>
            _comfort.IsCalm ? Math.Min(CalmTime, _tuning.Value.KnockTime) : _tuning.Value.KnockTime;

        private void Turn(BookPage page)
        {
            bool wasOpen = IsOpen;
            Page = page;
            PageChanged?.Invoke(page);
            if (wasOpen != IsOpen) OpenChanged?.Invoke();
        }
    }
}
