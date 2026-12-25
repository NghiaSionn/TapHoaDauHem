using System;
using System.Collections.Generic;
using System.Numerics;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Presentation
{
    /// <summary>What a "+N" does right now.</summary>
    public enum PlusStage : byte
    {
        /// <summary>Not on the screen yet: another one appeared a moment ago, or too many are on their way.</summary>
        Waiting,

        /// <summary>Stands over the customer.</summary>
        Standing,

        /// <summary>Flies to the money pill.</summary>
        Flying,
    }

    /// <summary>A "+N" that has not reached the money pill.</summary>
    public readonly struct PlusN
    {
        /// <summary>Tells the numbers apart. Never used twice.</summary>
        public readonly int Number;

        /// <summary>What the customer paid. This is the number on the screen.</summary>
        public readonly int Total;

        /// <summary>What went into the wallet: less than <see cref="Total"/> when the wallet is full.</summary>
        public readonly int Credited;

        /// <summary>Where the customer stood.</summary>
        public readonly Vector2 Place;

        /// <summary>What it does.</summary>
        public readonly PlusStage Stage;

        /// <summary>When the stage began, in real time.</summary>
        public readonly double Since;

        /// <summary>True for what a guest gave on top.</summary>
        public readonly bool IsTip;

        internal PlusN(
            int number, int total, int credited, Vector2 place, PlusStage stage, double since, bool isTip)
        {
            IsTip = isTip;
            Number = number;
            Total = total;
            Credited = credited;
            Place = place;
            Stage = stage;
            Since = since;
        }

        internal PlusN To(PlusStage stage, double since) => 
            new PlusN(Number, Total, Credited, Place, stage, since, IsTip);
    }

    /// <summary>
    /// The number in the money pill. It waits for the "+N" that are on their way, and is never more than the player
    /// has. Rules: design/gdd/camera-hud.md, H2 and H3; ADR-0012, section 3. Main thread only.
    /// </summary>
    /// <example><code>
    /// checkout.Paid += paid => display.Add(paid.Total, paid.Added, paid.Position);
    /// display.Tick(wallet.Balance, realTime.RealTime); // once per frame, after the rules
    /// </code></example>
    public sealed class MoneyDisplay
    {
        /// <summary>How many can be on the screen at the same time.</summary>
        public const int MostActive = 6;

        private readonly List<PlusN> _all = new List<PlusN>(16);
        private readonly ITuned<HudTuning> _tuning;

        private int _nextNumber = 1;
        private double _lastStart = double.NegativeInfinity;
        private int _from;
        private int _target;
        private double _countStart = double.NegativeInfinity;

        /// <summary>Creates the display. It shows 0 until <see cref="Reset"/>.</summary>
        public MoneyDisplay(ITuned<HudTuning> tuning) => _tuning = tuning;

        /// <summary>The number to show, in thousands of dong.</summary>
        public int Shown { get; private set; }

        /// <summary>When the pill last hopped, in real time.</summary>
        public double BouncedAt { get; private set; } = double.NegativeInfinity;

        /// <summary>When the pill last shrank, in real time.</summary>
        public double ShrankAt { get; private set; } = double.NegativeInfinity;

        /// <summary>The "+N" that have not arrived, the oldest first.</summary>
        public IReadOnlyList<PlusN> Active => _all;

        /// <summary>A "+N" has reached the pill.</summary>
        public event Action Arrived;

        /// <summary>Shows a number at once and forgets every "+N". For a game that was just loaded.</summary>
        public void Reset(int balance)
        {
            _all.Clear();
            _lastStart = double.NegativeInfinity;
            _countStart = double.NegativeInfinity;
            Shown = _from = _target = balance;
        }

        /// <summary>A customer has paid.</summary>
        /// <param name="total">What the customer paid.</param>
        /// <param name="credited">What went into the wallet.</param>
        /// <param name="place">Where the customer stands.</param>
        /// <returns>The number of the "+N".</returns>
        public int Add(int total, int credited, Vector2 place, bool isTip = false)
        {
            _all.Add(new PlusN(_nextNumber, total, credited, place, PlusStage.Waiting, 0d, isTip));
            return _nextNumber++;
        }

        /// <summary>Moves everything on. Call it once per frame, after every payment and purchase.</summary>
        public void Tick(int balance, double realTime)
        {
            HudTuning tuning = _tuning.Value;
            int arrived = MoveOn(tuning, realTime);

            int waiting = 0;
            foreach (PlusN plus in _all) waiting += plus.Credited;
            Aim(Math.Max(0, balance - waiting), realTime);
            Shown = Count(tuning.CountTime, realTime);

            if (arrived > 0) BouncedAt = realTime;
            for (; arrived > 0; arrived--) Arrived?.Invoke();
        }

        private int MoveOn(HudTuning tuning, double realTime)
        {
            int arrived = 0;
            for (int i = 0; i < _all.Count; i++)
            {
                PlusN plus = _all[i];
                if (plus.Stage == PlusStage.Waiting)
                {
                    if (i >= MostActive || realTime - _lastStart < tuning.PlusGap) break;

                    _lastStart = realTime;
                    plus = plus.To(PlusStage.Standing, realTime);
                }

                if (plus.Stage == PlusStage.Standing && realTime - plus.Since >= tuning.StandTime)
                {
                    plus = plus.To(PlusStage.Flying, plus.Since + tuning.StandTime);
                }

                _all[i] = plus;
                if (plus.Stage != PlusStage.Flying || realTime - plus.Since < tuning.FlyTime) continue;

                _all.RemoveAt(i--);
                arrived++;
            }

            return arrived;
        }

        private void Aim(int target, double realTime)
        {
            if (target == _target) return;

            if (target > _target)
            {
                _from = Shown;
                _countStart = realTime;
                BouncedAt = realTime;
            }
            else
            {
                _from = target;
                ShrankAt = realTime;
            }

            _target = target;
        }

        // Fast at first, slower near the end. The formula money_countup of the GDD.
        private int Count(float countTime, double realTime)
        {
            double passed = realTime - _countStart;
            if (passed >= countTime || _from >= _target) return _target;

            double left = 1d - Math.Max(passed, 0d) / countTime;
            return _from + (int)Math.Floor((_target - (double)_from) * (1d - left * left * left));
        }
    }
}
