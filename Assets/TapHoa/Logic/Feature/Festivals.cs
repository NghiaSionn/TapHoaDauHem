using System;
using System.Globalization;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>The first look into the shop on a festival day.</summary>
    /// <example><code>festivals.Celebrated += day => notices.Show(day.Festival);</code></example>
    public readonly struct CelebratedInfo
    {
        /// <summary>Which festival.</summary>
        public readonly Festival Festival;

        /// <summary>The money in the red envelope, in thousands of đồng.</summary>
        public readonly int Gift;

        /// <summary>What the wallet had room for.</summary>
        public readonly int Added;

        /// <summary>One day of a festival.</summary>
        public CelebratedInfo(Festival festival, int gift, int added)
        {
            Festival = festival;
            Gift = gift;
            Added = added;
        }
    }

    /// <summary>What other systems ask about the festivals.</summary>
    /// <example><code>float pull = festivals.PullOf("good_mooncake");</code></example>
    public interface IFestivals
    {
        /// <summary>The festival of today in Vietnam.</summary>
        Festival Today { get; }

        /// <summary>So many times more likely a guest goes to a shelf with these goods today.</summary>
        float PullOf(string goodId);
    }

    /// <summary>
    /// Follows the real calendar: at Tết and at the full moon festival the alley is dressed, and each day brings one red
    /// envelope. design/gdd/festivals.md. Main thread only.
    /// </summary>
    /// <example><code>var festivals = new Festivals(wallClock, wallet, saves, tuning, json);</code></example>
    public sealed class Festivals : IFestivals, ILaterSaveSection
    {
        private const int Version = 1;

        // Vietnam, wherever the phone is: the calendar of the festivals is made for it.
        private static readonly TimeSpan VietnamTime = TimeSpan.FromHours(7);

        private readonly IWallClock _wallClock;
        private readonly IWallet _wallet;
        private readonly ISaveService _saves;
        private readonly ITuned<FestivalTuning> _tuning;
        private readonly IJson _json;
        private DateTime _day;
        private DateTime _lastGift;

        /// <summary>Knows the festival of today at once.</summary>
        public Festivals(
            IWallClock wallClock, IWallet wallet, ISaveService saves, ITuned<FestivalTuning> tuning, IJson json)
        {
            _wallClock = wallClock ?? throw new ArgumentNullException(nameof(wallClock));
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _saves = saves ?? throw new ArgumentNullException(nameof(saves));
            _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            _json = json ?? throw new ArgumentNullException(nameof(json));
            LookAtTheCalendar();
        }

        /// <summary>Once on each day of a festival.</summary>
        public event Action<CelebratedInfo> Celebrated;

        /// <inheritdoc/>
        public Festival Today { get; private set; }

        /// <inheritdoc/>
        public string Key => "festivals";

        /// <inheritdoc/>
        public int LoadOrder => 103;

        /// <inheritdoc/>
        public bool CanRestoreFromBackup => true;

        /// <inheritdoc/>
        public float PullOf(string goodId) => _tuning.Value.IsGoodOf(Today, goodId) ? _tuning.Value.Pull : 1f;

        /// <summary>Call once for each frame.</summary>
        public void Tick()
        {
            LookAtTheCalendar();

            // Only a later day than the last one: turning the clock of the phone back brings nothing.
            if (Today == Festival.None || !_saves.IsLoaded || _day <= _lastGift) return;

            _lastGift = _day;
            int gift = _tuning.Value.Gift;
            int added = gift > 0 ? _wallet.Add(gift, MoneyReason.Festival) : 0;
            _saves.RequestSave(SaveReason.MoneySpent);
            Celebrated?.Invoke(new CelebratedInfo(Today, gift, added));
        }

        /// <inheritdoc/>
        public string Capture() => _json.Write(new FestivalSaveData
        {
            v = Version, gift = _lastGift.ToString(FestivalTuning.DateFormat, CultureInfo.InvariantCulture),
        });

        /// <inheritdoc/>
        public bool TryRestore(string json, LoadReport report)
        {
            if (!_json.TryRead(json, out FestivalSaveData data) || data.v != Version) return false;

            return DateTime.TryParseExact(
                data.gift, FestivalTuning.DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out _lastGift);
        }

        /// <inheritdoc/>
        public void SetNewGame() => _lastGift = default;

        /// <inheritdoc/>
        public void SetDamaged() => SetNewGame();

        private void LookAtTheCalendar()
        {
            DateTime day = (_wallClock.UtcNow + VietnamTime).Date;
            if (day == _day) return;

            _day = day;
            Today = _tuning.Value.At(day);
        }

        // The field names are the names in the save file: never change them.
        [Serializable]
        private sealed class FestivalSaveData
        {
            // No initializer: JSON without v must read as 0 and be rejected.
            public int v;
            public string gift;
        }
    }
}
