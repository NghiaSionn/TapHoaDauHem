using System;

namespace TapHoa.Logic.Foundation
{
    /// <summary>
    /// A part of the save file only for trying out saving on a phone: it remembers what the balance must be, so
    /// the player can see that both came from the same save. Only a development build registers it. Remove it once
    /// real systems change the money. Main thread only.
    /// </summary>
    /// <example><code>saveService.Register(new SaveTestSection(wallet, json));</code></example>
    public sealed class SaveTestSection : ISaveSection
    {
        private const int Version = 1;
        private const int Price = 1;
        private const int Gift = 50;
        private const int UnknownBalance = -1;

        // With the other sections and the outside of the file, just under the 20 KB of the GDD.
        private const int HeavyLength = 18 * 1024;

        private readonly IWallet _wallet;
        private readonly IJson _json;

        private int _expectedBalance = UnknownBalance;
        private string _filler = "";

        /// <summary>Changes nothing yet.</summary>
        public SaveTestSection(IWallet wallet, IJson json)
        {
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _json = json ?? throw new ArgumentNullException(nameof(json));
        }

        /// <summary>How many times <see cref="Buy"/> worked.</summary>
        public int Purchases { get; private set; }

        /// <summary>True when the balance is what this section remembers.</summary>
        public bool IsMatching => _wallet.Balance == _expectedBalance;

        /// <inheritdoc/>
        public string Key => "test";

        /// <summary>After every real section, the wallet above all.</summary>
        public int LoadOrder => 1000;

        /// <inheritdoc/>
        public bool CanRestoreFromBackup => false;

        /// <summary>Spends 1 and counts it. Does nothing without money.</summary>
        /// <example><code>commands.Run(section.Buy);</code></example>
        public void Buy()
        {
            if (_wallet.TrySpend(Price, MoneyReason.Restock))
            {
                Purchases++;
                _expectedBalance = _wallet.Balance;
            }
        }

        /// <summary>Adds 50.</summary>
        /// <example><code>commands.Run(section.AddMoney);</code></example>
        public void AddMoney()
        {
            _wallet.Add(Gift, MoneyReason.Sale);
            _expectedBalance = _wallet.Balance;
        }

        /// <summary>Makes every save from now on nearly as big as a save may be.</summary>
        /// <example><code>commands.Run(section.MakeHeavy);</code></example>
        public void MakeHeavy() => _filler = new string('x', HeavyLength);

        /// <inheritdoc/>
        public string Capture() => _json.Write(new SaveData
        {
            v = Version, purchases = Purchases, balance = _expectedBalance, filler = _filler,
        });

        /// <inheritdoc/>
        public bool TryRestore(string json, LoadReport report)
        {
            if (!_json.TryRead(json, out SaveData data) || data.v != Version)
            {
                return false;
            }

            Purchases = data.purchases;
            _expectedBalance = data.balance;
            _filler = data.filler;
            return true;
        }

        /// <inheritdoc/>
        public void SetNewGame()
        {
            Purchases = 0;
            _expectedBalance = _wallet.Balance;
            _filler = "";
        }

        /// <summary>Does not match any balance, so the damage shows on the screen.</summary>
        public void SetDamaged()
        {
            Purchases = 0;
            _expectedBalance = UnknownBalance;
            _filler = "";
        }

        [Serializable]
        private sealed class SaveData
        {
            public int v;
            public int purchases;
            public int balance = UnknownBalance;
            public string filler;
        }
    }
}
