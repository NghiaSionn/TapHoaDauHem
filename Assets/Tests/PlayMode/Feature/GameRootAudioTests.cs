using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TapHoa.Game.App;
using TapHoa.Game.Data;
using TapHoa.Game.View;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using TapHoa.Tests.PlayMode.App;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using UnityEngine.UI;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;

namespace TapHoa.Tests.PlayMode.Feature
{
    /// <summary>The sound in the real shop: the mixer, the voices, the mute switches and the background.</summary>
    /// <remarks>
    /// The test reads the audio sources, never the loudspeaker: a computer without a sound card has no clock for it.
    /// </remarks>
    public class GameRootAudioTests : GameRootTestBase
    {
        private const string ShopScene = "Shop";
        private const float Frame = 0.05f;
        private const float Silent = -80f;
        private const float Near = 0.05f;

        private static readonly string[] Keys = 
        {
            Settings.MusicKey, Settings.SoundKey, Settings.OldMusicKey, Settings.OldSoundKey,
        };

        // Owner in AudibleGame, event, fields of its argument, and what is heard. AC-AUD-16.
        private static readonly (string Owner, string Event, string Values, SoundId[] Sounds)[] Heard =
        {
            ("Shopkeeper", "Footstep", "", new SoundId[] { SoundId.ShopkeeperStep }),
            ("Shopkeeper", "Stopped", "", new SoundId[] { SoundId.ShopkeeperStop }),
            ("Rings", "Entered", "Kind=Counter", new SoundId[] { SoundId.RingEntered }),
            ("Rings", "Entered", "Kind=Counter,CausedByLock=True", new SoundId[] { }),
            ("Ordering", "CourierArriving", "LeaveAt=99999", new SoundId[] { SoundId.BikeArrives }),
            ("Ordering", "BoxLanded", "", new SoundId[] { SoundId.BoxLanded }),
            ("Ordering", "OrderPlaced", "", new SoundId[] { SoundId.Bought }),
            ("Carry", "BoxPickedUp", "", new SoundId[] { SoundId.BoxPickedUp }),
            ("Carry", "ItemFlew", "GoodId=good_candy", new SoundId[] { SoundId.ItemFlew, SoundId.MaterialCandy }),
            ("Carry", "BoxEmptied", "", new SoundId[] { SoundId.BoxEmptied }),
            ("Carry", "BoxDropped", "", new SoundId[] { SoundId.BoxLanded }),
            ("Carry", "ReturnRejected", "", new SoundId[] { SoundId.Rejected }),
            ("Shelves", "FullLanded", "", new SoundId[] { SoundId.ShelfFull }),
            ("Shelves", "Taken", "ShelfId=shelf_candy", new SoundId[] { SoundId.MaterialCandy }),
            ("Shelves", "GoodChanged", "", new SoundId[] { SoundId.ShelfChanged }),
            ("Unlocks", "PackOpened", "", new SoundId[] { SoundId.PackOpened, SoundId.PackOpened, SoundId.PackOpened }),
            ("Tiers", "Raised", "", new SoundId[] { SoundId.PackOpened, SoundId.PackOpened, SoundId.PackOpened }),
            ("Clock", "PhaseChanged", "From=Afternoon,To=Night", new SoundId[] { SoundId.LightsOn }),
            ("Clock", "PhaseChanged", "From=Night,To=Morning", new SoundId[] { SoundId.Rooster }),
            ("Clock", "PhaseChanged", "From=Night,To=Morning,Instant=True", new SoundId[] { }),
            ("Customers", "CustomerEntered", "", new SoundId[] { SoundId.CustomerEntered }),
            ("Customers", "Shrugged", "", new SoundId[] { SoundId.Shrug }),
            ("Customers", "HeartShown", "", new SoundId[] { SoundId.Heart }),
            ("Fallen", "Landed", "GoodId=good_candy", new SoundId[] { SoundId.MaterialCandy }),
            ("Fallen", "PickedUp", "GoodId=good_candy", new SoundId[] { SoundId.ItemFlew, SoundId.MaterialCandy }),
            ("Litter", "Dropped", "", new SoundId[] { SoundId.LitterDropped }),
            ("Thoughts", "Asked", "", new SoundId[] { SoundId.DecorLifted }),
            ("Litter", "Swept", "", new SoundId[] { SoundId.Swept }),
            ("EatIn", "SatDown", "", new SoundId[] { SoundId.Slurp }),
            ("EatIn", "Eaten", "Added=4", new SoundId[] { SoundId.Coin }),
            ("Call", "Started", "", new SoundId[] { SoundId.StreetCall }),
            ("Festivals", "Celebrated", "", new SoundId[] { SoundId.PackOpened, SoundId.PackOpened, SoundId.PackOpened }),
            ("Thief", "Entered", "", new SoundId[] { SoundId.ThiefCame }),
            ("Thief", "Caught", "Units=2", new SoundId[] { SoundId.ThiefCaught }),
            ("Thief", "Escaped", "", new SoundId[0]),
            ("Thief", "Escaped", "Units=2", new SoundId[] { SoundId.ThiefEscaped }),
            ("Checkout", "ItemScanned", "", new SoundId[] { SoundId.Scan }),
            ("Checkout", "ItemScanned", "IsBySign=True", new SoundId[0]),
            ("QrPay", "Scanned", "", new SoundId[] { SoundId.Press }),
            ("Checkout", "Paid", "IsBySign=True", new SoundId[] { SoundId.TingTing }),
            ("Checkout", "Paid", "Streak=1", new SoundId[] { SoundId.Paid, SoundId.TillCoins }),
            ("Wallet", "BalanceChanged", "Reason=Refund", new SoundId[] { SoundId.Coin }),
            ("Wallet", "BalanceChanged", "Reason=Sale", new SoundId[] { }),
            ("DecorSession", "Entered", "", new SoundId[] { SoundId.DecorateEntered }),
            ("DecorSession", "Exited", "", new SoundId[] { SoundId.DecorateExited }),
            ("DecorateMode", "ItemLifted", "", new SoundId[] { SoundId.DecorLifted }),
            ("DecorateMode", "DecorDropped", "", new SoundId[] { SoundId.DecorDropped }),
            ("DecorateMode", "DropRejected", "", new SoundId[] { SoundId.Rejected }),
            ("DecorateMode", "Rotated", "", new SoundId[] { SoundId.DecorRotated }),
            ("DecorateMode", "Rotated", "IsRejected=True", new SoundId[] { SoundId.Rejected }),
            ("DecorateMode", "DecorPutAway", "", new SoundId[] { SoundId.DecorPutAway }),
            ("DecorateMode", "DecorSold", "", new SoundId[] { SoundId.TillCoins }),
            ("Panel", "Opened", "", new SoundId[] { SoundId.PanelOpened }),
            ("Panel", "TabChanged", "", new SoundId[] { SoundId.TabChanged }),
            ("Panel", "CellPressed", "", new SoundId[] { SoundId.Press }),
            ("Panel", "Rejected", "", new SoundId[] { SoundId.Rejected }),
            ("Panel", "DecorReachedButton", "", new SoundId[] { SoundId.DecorArrived }),
            ("Gifts", "PageChanged", "", new SoundId[] { }),
            ("Gifts", "Rejected", "", new SoundId[] { SoundId.Rejected }),
            ("Errands", "Finished", "", new SoundId[] { SoundId.GuideStepDone }),
            ("Settings", "Changed", "", new SoundId[] { SoundId.Press }),
            ("SettingsScreen", "PageChanged", "", new SoundId[] { SoundId.TabChanged }),
            ("DecorShop", "DecorBought", "", new SoundId[] { SoundId.Bought }),
            ("Hud", "DecoratePressed", "", new SoundId[] { SoundId.Press }),
            ("Money", "Arrived", "", new SoundId[] { SoundId.Coin }),
            ("Notices", "Shown", "", new SoundId[] { SoundId.Notice }),
            ("Guide", "StepDone", "", new SoundId[] { SoundId.GuideStepDone }),
        };

        private readonly Dictionary<string, int> _originalSwitches = new Dictionary<string, int>();
        private int _originalFrameRate;
        private Action _step;

        [SetUp]
        public void SetUp()
        {
            _originalFrameRate = Application.targetFrameRate;
            _originalSwitches.Clear();
            foreach (string key in Keys)
            {
                if (PlayerPrefs.HasKey(key)) _originalSwitches[key] = PlayerPrefs.GetInt(key);
                PlayerPrefs.DeleteKey(key);
            }
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (SceneManager.GetSceneByName(ShopScene).isLoaded) yield return SceneManager.UnloadSceneAsync(ShopScene);
            Application.targetFrameRate = _originalFrameRate;
            foreach (string key in Keys) PlayerPrefs.DeleteKey(key);
            foreach (KeyValuePair<string, int> pair in _originalSwitches) PlayerPrefs.SetInt(pair.Key, pair.Value);
            PlayerPrefs.Save();
        }

        // AC-AUD-10 and rule 1: the alley and the music come in, the shop is there at once.
        [UnityTest]
        public IEnumerator NewShop_TheAlleyAndTheMusicComeInInOneAndAHalfSeconds()
        {
            yield return LoadShop();
            _step();
            Assert.AreEqual(0f, Level("SfxVolume"), Near);
            Assert.AreEqual(-4f, Level("UiVolume"), Near);
            Assert.Less(Level("AlleyVolume"), -30f);
            Assert.Less(Level("MusicVolume"), -30f);

            Run(1.6f);
            Assert.AreEqual(-14f, Level("AlleyVolume"), Near);
            Assert.AreEqual(-18f, Level("MusicVolume"), Near);
        }

        // AC-AUD-06 and AC-AUD-18, with the real buttons.
        [UnityTest]
        public IEnumerator MusicSwitch_Off_StaysOffInTheNextGameAndTheSoundsStay()
        {
            yield return LoadShop();
            Run(1.6f);
            OpenPanel();
            Assert.IsFalse(Off("_musicOff").activeSelf);
            Press("_musicButton");
            Run(0.4f);
            Assert.IsTrue(Off("_musicOff").activeSelf);
            Assert.IsFalse(Off("_soundOff").activeSelf);
            Assert.AreEqual(Silent, Level("MusicVolume"), Near);
            Assert.AreEqual(-17f, Level("AlleyVolume"), Near);

            yield return SceneManager.UnloadSceneAsync(ShopScene);
            yield return LoadShop();
            Run(1.6f);
            Assert.AreEqual(Silent, Level("MusicVolume"), Near);
            Assert.AreEqual(0f, Level("SfxVolume"), Near);
            Assert.AreEqual(-14f, Level("AlleyVolume"), Near);
        }

        // Edge Cases: a muted group takes no voice.
        [UnityTest]
        public IEnumerator SoundSwitch_Off_NothingButTheMusicPlays()
        {
            yield return LoadShop();
            Press("_soundButton");
            Run(0.5f);
            ClearVoices();
            Money().Add(5, MoneyReason.Refund);
            Assert.IsEmpty(Playing());
            Assert.AreEqual(Silent, Level("SfxVolume"), Near);
            Assert.AreEqual(Silent, Level("UiVolume"), Near);
            Assert.AreEqual(Silent, Level("AlleyVolume"), Near);

            Press("_soundButton");
            Run(0.5f);
            Money().Add(5, MoneyReason.Refund);
            CollectionAssert.AreEqual(new[] { SoundId.Coin }, Playing());
            Assert.AreEqual(0f, Level("SfxVolume"), Near);
        }

        // AC-AUD-08 and AC-AUD-22: loading is silent, and so is the money that a customer brings.
        [UnityTest]
        public IEnumerator SavedShop_Loaded_MakesNoSoundOfItsOwn()
        {
            yield return LoadShop();
            Money().Add(500, MoneyReason.Sale);
            Assert.AreEqual(OrderResult.Ok, Read<Ordering>("_ordering").TryOrder("good_candy"));
            CollectionAssert.AreEquivalent(new[] { SoundId.Bought, SoundId.GuideStepDone }, Playing());
            Read<SaveService>("_saveService").SaveNowBlocking();
            yield return SceneManager.UnloadSceneAsync(ShopScene);

            yield return LoadShop();
            Assert.Greater(Money().Balance, 400);
            Assert.IsEmpty(Playing());
        }

        // AC-AUD-08: a bell, the coins of the till and one coin when the number arrives. The money itself is silent.
        [UnityTest]
        public IEnumerator Sale_HasABellTheCoinsAndOneCoinAtTheEnd()
        {
            yield return LoadShop();
            Run(0.5f);
            RaisePaid(15, Money().Add(15, MoneyReason.Sale));
            CollectionAssert.AreEquivalent(
                new[] { SoundId.Paid, SoundId.TillCoins, SoundId.GuideStepDone }, Playing());

            ClearVoices();
            Run(2f);
            Assert.AreEqual(1, Playing().Count(id => id == SoundId.Coin));
        }

        // AC-AUD-10 and rule 16.
        [UnityTest]
        public IEnumerator Background_StopsEveryVoiceAtOnceAndComesBackSoftly()
        {
            yield return LoadShop();
            Run(1.6f);
            Money().Add(5, MoneyReason.Refund);
            Assert.IsNotEmpty(Playing());
            Assert.IsTrue(Voices().Any(source => source.isPlaying));

            Method(Root(), "EnterBackground")();
            Assert.IsTrue(AudioListener.pause);
            Assert.IsEmpty(Playing());

            // The rules put things away on the way out, which must not wait for the way back.
            Hear("Shopkeeper", "Stopped", "");
            Assert.IsEmpty(Playing());

            Method(Root(), "LeaveBackground")();
            Assert.AreEqual(Silent, Level("MusicVolume"), Near, "No loud first frame");
            Assert.IsFalse(AudioListener.pause);
            Assert.IsFalse(Voices().Any(source => source.isPlaying), "Nothing old goes on");
            _step();
            Assert.Less(Level("MusicVolume"), -25f);
            Assert.AreEqual(0f, Level("SfxVolume"), Near);
            Run(0.6f);
            Assert.AreEqual(-18f, Level("MusicVolume"), Near);
        }

        // Rule 14 and AC-AUD-25, with the real panel.
        [UnityTest]
        public IEnumerator Panel_Open_LowersTheAlley()
        {
            yield return LoadShop();
            Run(1.6f);
            OpenPanel();
            Assert.AreEqual(-17f, Level("AlleyVolume"), Near);
            Assert.AreEqual(-18f, Level("MusicVolume"), Near);
            CollectionAssert.AreEquivalent(new[] { SoundId.RingEntered, SoundId.PanelOpened }, Playing());
        }

        // Rule 14 in the real shop.
        [UnityTest]
        public IEnumerator Decorating_LowersTheAlleyAndTheMusicAndBringsThemBack()
        {
            yield return LoadShop();
            Run(1.6f);
            Assert.IsTrue(Read<DecorateMode>("_decorateMode").TryEnter());
            Run(0.6f);
            Assert.AreEqual(-20f, Level("AlleyVolume"), Near);
            Assert.AreEqual(-21f, Level("MusicVolume"), Near);
            Read<DecorateMode>("_decorateMode").Exit();
            Run(1f);
            Assert.AreEqual(-14f, Level("AlleyVolume"), Near);
            Assert.AreEqual(-18f, Level("MusicVolume"), Near);
        }

        // AC-AUD-16: every event of the game reaches its sound, at once and not in the next frame.
        [UnityTest]
        public IEnumerator Events_OfTheGame_AreHeardInTheirOwnFrame()
        {
            yield return LoadShop();
            _step();
            foreach ((string owner, string eventName, string values, SoundId[] sounds) in Heard)
            {
                ClearVoices();
                Hear(owner, eventName, values);
                CollectionAssert.AreEquivalent(sounds, Playing(), $"{owner}.{eventName} {values}");
            }
        }

        // What no event tells: steps of customers, the courier who drives away, single sounds of the alley.
        [UnityTest]
        public IEnumerator SomeTimeInTheShop_HasStepsTheBikeAndTheAlley()
        {
            yield return LoadShop();
            typeof(Customers).GetField("_nextSpawnAt", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(Read<Customers>("_customers"), 0.0);
            Assert.AreEqual(OrderResult.Ok, Read<Ordering>("_ordering").TryOrder("good_candy"));
            var heard = new HashSet<SoundId>();

            // The longest gap of the alley, 30 seconds, and a little more.
            for (int i = 0; i < 640; i++)
            {
                ClearVoices();
                _step();
                heard.UnionWith(Playing());
            }

            CollectionAssert.IsSubsetOf(
                new[]
                {
                    SoundId.CustomerEntered, SoundId.CustomerStep, SoundId.BikeArrives, SoundId.BoxLanded,
                    SoundId.BikeLeaves,
                }, heard);
            Assert.IsTrue(heard.Contains(SoundId.AlleyBread) || heard.Contains(SoundId.AlleyBike));
        }

        // Rules 1, 2 and 12 on the real sources.
        [UnityTest]
        public IEnumerator AlleyAndMusic_PlayThePhaseOfTheDayAndTurnWithIt()
        {
            yield return LoadShop();
            _step();
            var bank = Field<SoundBankAsset>(Audio(), "_bank");
            var layers = new[]
            {
                ("_alley", bank.AlleyLoops, SoundGroup.Alley), ("_music", bank.Music, SoundGroup.Music),
            };
            foreach ((string layer, IReadOnlyList<AudioClip> clips, SoundGroup group) in layers)
            {
                AudioSource source = Layer(layer).Single(each => each.isPlaying);
                Assert.AreEqual(clips[(int)DayPhase.Morning], source.clip);
                Assert.IsTrue(source.loop);
                Assert.Greater(source.volume, 0.9f);
                Assert.AreEqual(bank.GetGroup(group), source.outputAudioMixerGroup);
            }

            Hear("Clock", "PhaseChanged", "From=Morning,To=Afternoon");
            _step();
            foreach ((string layer, IReadOnlyList<AudioClip> clips, _) in layers)
            {
                CollectionAssert.AreEquivalent(
                    new[] { clips[(int)DayPhase.Morning], clips[(int)DayPhase.Afternoon] },
                    Layer(layer).Where(each => each.isPlaying).Select(each => each.clip));
            }
        }

        // Two sources for the alley, two for the music, and the voices of the tuning.
        [UnityTest]
        public IEnumerator Sources_AreCountedAndNeverMore()
        {
            yield return LoadShop();
            int count = Audio().GetComponents<AudioSource>().Length;
            Assert.AreEqual(24 + 4, count);
            for (int i = 0; i < 60; i++) Money().Add(1, MoneyReason.Refund);
            Assert.AreEqual(count, Audio().GetComponents<AudioSource>().Length);
            Assert.AreEqual(4, Playing().Count());
            Assert.IsTrue(Audio().GetComponents<AudioSource>().All(source => source.outputAudioMixerGroup != null
                || source.clip == null));
            Assert.AreEqual(1, Object.FindObjectsByType<AudioListener>().Length);
        }

        // ADR-0001.
        [UnityTest]
        public IEnumerator Frame_WithSounds_AllocatesNothing()
        {
            yield return LoadShop();
            Run(2f);
            GameAudio audio = Audio();
            IWallet money = Money();
            audio.LateTick(Frame);
            money.Add(1, MoneyReason.Refund);
            TestDelegate frame = () => audio.LateTick(Frame);
            Assert.That(frame, Is.Not.AllocatingGCMemory());
            var refund = new MoneyChange(1, 2, MoneyReason.Refund);
            var hear = (Action<MoneyChange>)Delegate.CreateDelegate(
                typeof(Action<MoneyChange>), audio,
                typeof(GameAudio).GetMethod("OnBalanceChanged", BindingFlags.Instance | BindingFlags.NonPublic));
            TestDelegate sound = () => hear(refund);
            Assert.That(sound, Is.Not.AllocatingGCMemory());
        }

        private void Press(string field) => Field<Button>(Read<SettingsView>("_settingsView"), field).onClick.Invoke();

        private static GameObject Off(string field) => Field<GameObject>(Read<SettingsView>("_settingsView"), field);

        private void OpenPanel()
        {
            typeof(Shopkeeper).GetProperty("Position").SetValue(
                Read<Shopkeeper>("_shopkeeper"), Object.FindObjectsByType<SpotMarker>(FindObjectsInactive.Include)
                    .Single(marker => marker.name.Contains("omputer")).Center);
            for (int i = 0; i < 40 && !Read<ComputerPanel>("_panel").IsOpen; i++) _step();
            Run(0.5f);
            Assert.AreEqual(PanelState.Open, Read<ComputerPanel>("_panel").State);
        }

        // What has a voice now, in the order of the voices. The sources are asked by the table, so it works without a
        // sound card.
        private static IEnumerable<SoundId> Playing()
        {
            VoiceTable table = Table();
            return Enumerable.Range(0, table.Count).Select(table.Get).Where(id => id != SoundId.None).ToArray();
        }

        // As if the last unit of a customer went over the scanner.
        private static void RaisePaid(int total, int added)
        {
            object paid = typeof(PaidInfo).GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic).Single()
                .Invoke(new object[] { total, added, 1, System.Numerics.Vector2.Zero, 1, 0, false });
            Field<Delegate>(Read<Checkout>("_checkout"), "Paid").DynamicInvoke(paid);
        }

        // Calls only what the sound hooked on the event, so no other part of the shop hears of things that never were.
        private static void Hear(string ownerName, string eventName, string values)
        {
            object owner = typeof(AudibleGame).GetProperty(ownerName).GetValue(Field<AudibleGame>(Audio(), "_game"));
            var all = Field<Delegate>(owner, eventName);
            Delegate[] mine = (all?.GetInvocationList() ?? Array.Empty<Delegate>())
                .Where(each => each.Method.DeclaringType.FullName.StartsWith(typeof(GameAudio).FullName)).ToArray();
            Assert.AreEqual(1, mine.Length, $"{ownerName}.{eventName}");
            mine[0].DynamicInvoke(mine[0].Method.GetParameters().Select(each => Make(each.ParameterType, values)).ToArray());
        }

        private static object Make(Type type, string values)
        {
            if (type == typeof(string)) return "";

            object made = Activator.CreateInstance(type, true);
            foreach (string pair in values.Split(',', StringSplitOptions.RemoveEmptyEntries))
            {
                string[] parts = pair.Split('=');
                FieldInfo field = type.GetField(parts[0]);
                field.SetValue(made, field.FieldType.IsEnum
                    ? Enum.Parse(field.FieldType, parts[1])
                    : Convert.ChangeType(parts[1], field.FieldType));
            }

            return made;
        }

        private static AudioSource[] Layer(string field) => Field<AudioSource[]>(Field<object>(Audio(), field), "_sources");

        private static AudioSource[] Voices() => Layer("_voices");

        private static void ClearVoices() => Table().Clear();

        private static VoiceTable Table()
        {
            object voices = Field<object>(Audio(), "_voices");
            return Field<VoiceTable>(voices, "_table");
        }

        private static float Level(string name)
        {
            var bank = Field<SoundBankAsset>(Audio(), "_bank");
            Assert.IsTrue(bank.Mixer.GetFloat(name, out float level), name + " is not exposed");
            return level;
        }

        private static GameAudio Audio() => Read<GameAudio>("_audio");

        private static IWallet Money() => (IWallet)typeof(GameRoot)
            .GetProperty("Wallet", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(Root());

        private void Run(float seconds)
        {
            for (int i = Mathf.RoundToInt(seconds / Frame); i > 0; i--) _step();
        }

        private IEnumerator LoadShop()
        {
            yield return SceneManager.LoadSceneAsync(ShopScene, LoadSceneMode.Additive);
            GameRoot root = GameObject.Find("GameRoot").GetComponent<GameRoot>();

            // The buttons of this view are for testing on a phone and are not in the game that players get.
            Object.FindAnyObjectByType<SaveTestView>()?.gameObject.SetActive(false);
            KeepCustomersAway(root);

            // From now on only the test moves the game.
            root.enabled = false;
            var time = Read<RealTimeCounter>("_realTime");
            Action tick = Method(root, "Tick"), views = Method(root, "UpdateViews");
            _step = () =>
            {
                time.Advance(Frame);
                tick();
                views();
            };
            yield return null;
        }

        private static GameRoot Root() => GameObject.Find("GameRoot").GetComponent<GameRoot>();

        private static T Field<T>(object owner, string field) => (T)owner.GetType()
            .GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(owner);

        private static T Read<T>(string field) => (T)typeof(GameRoot)
            .GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(Root());

        private static Action Method(GameRoot root, string name) => (Action)Delegate.CreateDelegate(
            typeof(Action), root,
            typeof(GameRoot).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic));
    }
}
