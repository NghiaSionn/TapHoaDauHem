using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text;

namespace TapHoa.Logic.Foundation
{
    /// <summary>
    /// Loads the game, and decides when to save it. Only GameRoot calls the methods that are not in
    /// <see cref="ISaveService"/>. Rules: design/gdd/save-load.md; ADR-0004. Main thread only.
    /// </summary>
    /// <example><code>
    /// saveService.Register(wallet);
    /// saveService.Load();
    /// saveService.FinishLoading();
    /// // each frame
    /// saveService.Tick(realDelta);
    /// saveService.Flush();
    /// </code></example>
    public sealed class SaveService : ISaveService
    {
        /// <summary>
        /// The longest wait for a running write: before a save on the way out, before a reload, and when the scene
        /// closes. Android may kill an app that holds its main thread much longer (ADR-0004, sections 6 and 7).
        /// </summary>
        public const int MaxWaitMilliseconds = 1000;

        private const int BytesPerKilobyte = 1024;

        // In the name of a file that the player gave up.
        private const string GivenUpReason = "old";

        private readonly ISaveStorage _storage;
        private readonly SaveFormat _format;
        private readonly IWallClock _wallClock;
        private readonly ITuned<SaveTuning> _tuning;
        private readonly IGameClock _clock;
        private readonly IWallet _wallet;
        private readonly IWalletLoad _walletLoad;
        private readonly ILog _log;
        private readonly bool _isDevelopmentBuild;

        private readonly List<ISaveSection> _sections = new List<ISaveSection>();
        private readonly Stopwatch _stopwatch = new Stopwatch();

        private bool _hasLoadBegun;
        private bool _canSave;

        private bool _isRequested;
        private SaveReason _reason;

        // Seconds since the last save began or failed. Stands still while decorating, unless the last one failed.
        private float _sinceSave;

        // Seconds since the last write ended.
        private float _sinceWrite = float.PositiveInfinity;

        private bool _isWriting;
        private bool _hasLastWriteFailed;

        // About the save being written.
        private DateTime _capturedAt;
        private SaveReason _capturedReason;
        private int _capturedBytes;
        private double _captureMilliseconds;

        /// <summary>Listens to the wallet from now on. Reads no file.</summary>
        /// <param name="storage">The files.</param>
        /// <param name="format">The outside of a file.</param>
        /// <param name="wallClock">Gives the time written into a file.</param>
        /// <param name="tuning">When to save, and the limits to warn about.</param>
        /// <param name="clock">Tells whether the player is decorating.</param>
        /// <param name="wallet">Gets the refund after a load. Spending from it asks for a save.</param>
        /// <param name="walletLoad">The same wallet, to correct its decor total after a load.</param>
        /// <param name="log">Gets every problem.</param>
        /// <param name="isDevelopmentBuild">Also log each save and warn about slow or big ones.</param>
        public SaveService(
            ISaveStorage storage,
            SaveFormat format,
            IWallClock wallClock,
            ITuned<SaveTuning> tuning,
            IGameClock clock,
            IWallet wallet,
            IWalletLoad walletLoad,
            ILog log,
            bool isDevelopmentBuild)
        {
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            _format = format ?? throw new ArgumentNullException(nameof(format));
            _wallClock = wallClock ?? throw new ArgumentNullException(nameof(wallClock));
            _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _walletLoad = walletLoad ?? throw new ArgumentNullException(nameof(walletLoad));
            _log = log ?? throw new ArgumentNullException(nameof(log));
            _isDevelopmentBuild = isDevelopmentBuild;

            _wallet.BalanceChanged += OnBalanceChanged;
        }

        /// <inheritdoc/>
        public bool IsLoaded { get; private set; }

        /// <inheritdoc/>
        public LoadOutcome Outcome { get; private set; }

        /// <inheritdoc/>
        public DateTime LastSaveUtc { get; private set; }

        /// <summary>True when the game came from a save file, so <see cref="LastSaveUtc"/> tells the absence.</summary>
        public bool HasLoadedFile => Outcome == LoadOutcome.LoadedMain || Outcome == LoadOutcome.LoadedBackup;

        /// <summary>True when a save was asked for and has not begun, for example because a write still ran.</summary>
        public bool HasPendingSave => _isRequested;

        /// <inheritdoc/>
        public event Action Loaded;

        /// <inheritdoc/>
        public void Register(ISaveSection section)
        {
            if (_hasLoadBegun)
            {
                throw new InvalidOperationException($"Section {section.Key} was registered after loading began");
            }

            if (_sections.Any(s => s.Key == section.Key))
            {
                _log.Error($"Save: section {section.Key} is already registered, the new one is refused");
                return;
            }

            _sections.Add(section);
        }

        /// <inheritdoc/>
        public void RequestSave(SaveReason reason)
        {
            if (!IsLoaded || !_canSave)
            {
                return;
            }

            _isRequested = true;
            _reason = reason;
        }

        /// <summary>
        /// Gives every section its data, then pays the refund for goods and decor that are gone. Call it once,
        /// after the last <see cref="Register"/>.
        /// </summary>
        /// <example><code>saveService.Load();</code></example>
        public void Load()
        {
            _hasLoadBegun = true;
            _stopwatch.Restart();
            _sections.Sort(CompareLoadOrder);

            var loader = new SaveLoader(_storage, _format, _log);
            loader.Load(_sections);
            Outcome = loader.Outcome;
            _canSave = loader.CanSave;

            if (HasLoadedFile)
            {
                LastSaveUtc = loader.SavedAt;
                PayRefund(loader.Report);
            }

            if (_isDevelopmentBuild)
            {
                _log.Info($"Load: {Outcome}, {Format(_stopwatch.Elapsed.TotalMilliseconds)} ms");
            }
        }

        /// <summary>Lets saving begin and raises <see cref="Loaded"/>. Call it once, after the views are bound.</summary>
        /// <example><code>saveService.FinishLoading();</code></example>
        public void FinishLoading()
        {
            if (!_hasLoadBegun)
            {
                throw new InvalidOperationException("Load comes first: saving now would replace a good file");
            }

            IsLoaded = true;
            Loaded?.Invoke();
        }

        /// <summary>Takes the result of a finished write and counts the time to the next autosave.</summary>
        /// <param name="realDelta">Real seconds of this frame.</param>
        /// <example><code>saveService.Tick(realTime.RealDelta);</code></example>
        public void Tick(float realDelta)
        {
            _sinceWrite += realDelta;
            TakeResult();

            if (_hasLastWriteFailed || !_clock.HasPause(PauseReason.Decor))
            {
                _sinceSave += realDelta;
            }

            if (_sinceSave >= _tuning.Value.AutosaveInterval)
            {
                RequestSave(SaveReason.Autosave);
            }
        }

        /// <summary>
        /// Starts the save that was asked for, if it may begin now. Call it at the end of the frame, when every
        /// rule has run.
        /// </summary>
        /// <example><code>saveService.Flush();</code></example>
        public void Flush()
        {
            if (!_isRequested || _isWriting || _sinceWrite < _tuning.Value.MinSaveGap)
            {
                return;
            }

            string text = Capture();
            _storage.BeginReplaceMain(text);
            _isWriting = true;
        }

        /// <summary>
        /// Saves before it returns, for an app that may be closed at any moment. Waits up to one second for a
        /// write that is still running; if that is not enough, the save is left for later.
        /// </summary>
        /// <example><code>saveService.SaveNowBlocking();</code></example>
        public void SaveNowBlocking()
        {
            RequestSave(SaveReason.Background);
            if (!_isRequested)
            {
                return;
            }

            if (_isWriting)
            {
                if (!_storage.WaitUntilIdle(MaxWaitMilliseconds))
                {
                    _log.Warning("Save: the last write still runs, so this save has to wait");
                    return;
                }

                TakeResult();
            }

            string text = Capture();
            FinishWrite(_storage.ReplaceMainNow(text));
        }

        /// <summary>
        /// Puts every save file away, so the next start is a new shop. Returns false when one cannot be moved: then the
        /// shop goes on and is saved again. After true nothing is saved any more.
        /// </summary>
        /// <example><code>if (saveService.TryGiveUp()) ReloadScene();</code></example>
        public bool TryGiveUp()
        {
            if (!_storage.WaitUntilIdle(MaxWaitMilliseconds)) return false;

            TakeResult();
            foreach (SaveFile file in new[] { SaveFile.Temp, SaveFile.Main, SaveFile.Backup })
            {
                if (_storage.SetAside(file, GivenUpReason)) continue;

                // The main file may be away already.
                RequestSave(SaveReason.Background);
                return false;
            }

            _canSave = false;
            _isRequested = false;
            return true;
        }

        private static int CompareLoadOrder(ISaveSection a, ISaveSection b)
        {
            int byOrder = a.LoadOrder.CompareTo(b.LoadOrder);
            return byOrder != 0 ? byOrder : string.CompareOrdinal(a.Key, b.Key);
        }

        private static string Format(double number) => number.ToString("F2", CultureInfo.InvariantCulture);

        private void OnBalanceChanged(MoneyChange change)
        {
            if (change.Delta < 0)
            {
                RequestSave(SaveReason.MoneySpent);
            }
        }

        // design/gdd/save-load.md, refund_total. When the total in the file is unknown, the loaded decor is all
        // there is to go by.
        private void PayRefund(LoadReport report)
        {
            int spent = _walletLoad.TryGetSavedDecorSpent(out int saved) ? saved : report.LoadedDecorValue;
            int refund = report.Refund + Math.Max(0, spent - report.LoadedDecorValue);
            if (refund > 0)
            {
                _log.Info($"Load: refund {refund}");
                _wallet.Add(refund, MoneyReason.Refund);
            }

            _walletLoad.SetDecorSpent(report.KeptDecorValue);
        }

        private string Capture()
        {
            _isRequested = false;
            _sinceSave = 0f;
            _capturedAt = _wallClock.UtcNow;
            _capturedReason = _reason;

            _stopwatch.Restart();
            string text = _format.Write(_capturedAt, _sections);
            _captureMilliseconds = _stopwatch.Elapsed.TotalMilliseconds;
            _capturedBytes = _isDevelopmentBuild ? Encoding.UTF8.GetByteCount(text) : 0;
            return text;
        }

        private void TakeResult()
        {
            if (_isWriting && _storage.TryTakeResult(out bool succeeded))
            {
                _isWriting = false;
                FinishWrite(succeeded);
            }
        }

        private void FinishWrite(bool succeeded)
        {
            _sinceWrite = 0f;
            _hasLastWriteFailed = !succeeded;
            if (succeeded)
            {
                LastSaveUtc = _capturedAt;
            }
            else
            {
                // The next try is a whole interval away, also while decorating.
                _sinceSave = 0f;
            }

            if (_isDevelopmentBuild)
            {
                Report(succeeded);
            }
        }

        private void Report(bool succeeded)
        {
            double writeMilliseconds = _storage.LastWriteTime.TotalMilliseconds;
            string text = $"Save: {_capturedReason}, {(succeeded ? "done" : "failed")}, {_capturedBytes} bytes, " +
                $"capture {Format(_captureMilliseconds)} ms, write {Format(writeMilliseconds)} ms";

            SaveTuning limits = _tuning.Value;
            bool isOver = _capturedBytes > limits.MaxFileKilobytes * BytesPerKilobyte
                || _captureMilliseconds > limits.MaxCaptureMilliseconds
                || _captureMilliseconds + writeMilliseconds > limits.MaxSaveMilliseconds;
            if (isOver)
            {
                _log.Warning(text + ", over the limit");
            }
            else
            {
                _log.Info(text);
            }
        }
    }
}
