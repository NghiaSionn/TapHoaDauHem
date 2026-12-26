using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TapHoa.EditorTools;
using TapHoa.Game.Data;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using UnityEditor;
using UnityEngine;

namespace TapHoa.Tests.EditMode.Audio
{
    /// <summary>The sound bank, the files and the numbers of the game, and what their check finds.</summary>
    public class SoundBankTests
    {
        private const string BankPath = "Assets/TapHoa/Data/SoundBank.asset";

        // Rule 18, plus a little for the rounding of the file.
        private const float MostPeakDb = -12f;

        private SoundBankAsset _bank;

        [SetUp]
        public void SetUp()
        {
            _bank = Object.Instantiate(AssetDatabase.LoadAssetAtPath<SoundBankAsset>(BankPath));
            _bank.name = "bank";
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_bank);

        // AC-AUD-14 too.
        [Test]
        public void Check_SoundsOfTheGame_HaveNoProblems()
        {
            var problems = new List<DataProblem>();
            SoundCheck.Run(DataCheck.ProjectFolder, problems);

            Assert.IsEmpty(problems.Select(problem => problem.Source + ": " + problem.Message));
        }

        [Test]
        public void Read_NumbersOfTheGame_AreThoseOfTheGddWithoutProblems()
        {
            var asset = AssetDatabase.LoadAssetAtPath<AudioTuningAsset>("Assets/TapHoa/Data/AudioTuning.asset");
            var problems = new List<DataProblem>();
            asset.Check(problems);
            AudioTuning tuning = asset.Read();

            Assert.IsEmpty(problems);
            CollectionAssert.AreEqual(
                new[]
                {
                    0f, -4f, -14f, -18f, -3f, -6f, -3f, 1.5f, 0.5f, 0.3f, 0.2f, 0.5f, 12f, 30f, 0.6f, 0.3f, 0.03f, 1.5f,
                    24f,
                },
                new[]
                {
                    tuning.SfxDb, tuning.UiDb, tuning.AlleyDb, tuning.MusicDb, tuning.PanelAlleyDb, tuning.DecorAlleyDb,
                    tuning.DecorMusicDb, tuning.LoadFade, tuning.ReturnFade, tuning.SwitchFade, tuning.PanelFade,
                    tuning.RunGap, tuning.GapMin, tuning.GapMax, tuning.AlleyPan, tuning.ShopPan, tuning.PitchSpread,
                    tuning.VolumeSpreadDb, tuning.MaxVoices,
                });
        }

        // Rules 13 and 18.
        [Test]
        public void Files_OfTheGame_AreImportedForTheirUse()
        {
            string[] paths = AssetDatabase.FindAssets("t:AudioClip", new[] { SoundImporter.Folder })
                .Select(AssetDatabase.GUIDToAssetPath).ToArray();
            Assert.IsNotEmpty(paths);
            foreach (string path in paths)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                bool isShort = path.StartsWith(SoundImporter.SfxFolder);
                Assert.AreEqual(
                    isShort ? AudioClipLoadType.DecompressOnLoad : AudioClipLoadType.Streaming, clip.loadType, path);
                Assert.AreEqual(44100, clip.frequency, path);
                if (isShort) Assert.LessOrEqual(PeakDb(path), MostPeakDb, path);
                else Assert.That(clip.length, Is.InRange(59.9f, 90f), path);
            }
        }

        // The numbers of the rules: 5 sounds of a kind, and so on.
        [TestCase(SoundId.ShopkeeperStep, 4, SoundGroup.Sfx, SoundPriority.Sfx, false)]
        [TestCase(SoundId.CustomerStep, 4, SoundGroup.Sfx, SoundPriority.CustomerStep, false)]
        [TestCase(SoundId.RingEntered, 1, SoundGroup.Ui, SoundPriority.Ui, false)]
        [TestCase(SoundId.BoxLanded, 3, SoundGroup.Sfx, SoundPriority.Sfx, false)]
        [TestCase(SoundId.ItemFlew, 1, SoundGroup.Sfx, SoundPriority.Sfx, true)]
        [TestCase(SoundId.ShelfFull, 1, SoundGroup.Sfx, SoundPriority.Sfx, true)]
        [TestCase(SoundId.Rooster, 1, SoundGroup.Alley, SoundPriority.AlleyOneShot, false)]
        [TestCase(SoundId.Heart, 1, SoundGroup.Sfx, SoundPriority.Sfx, true)]
        [TestCase(SoundId.Scan, 1, SoundGroup.Sfx, SoundPriority.Sfx, true)]
        [TestCase(SoundId.Paid, 1, SoundGroup.Sfx, SoundPriority.Sfx, true)]
        [TestCase(SoundId.TillCoins, 3, SoundGroup.Sfx, SoundPriority.Sfx, false)]
        [TestCase(SoundId.Coin, 3, SoundGroup.Ui, SoundPriority.Ui, false)]
        [TestCase(SoundId.DecorateEntered, 1, SoundGroup.Ui, SoundPriority.Ui, false)]
        [TestCase(SoundId.DecorateExited, 1, SoundGroup.Ui, SoundPriority.Ui, false)]
        [TestCase(SoundId.Press, 1, SoundGroup.Ui, SoundPriority.Ui, false)]
        [TestCase(SoundId.Bought, 1, SoundGroup.Ui, SoundPriority.Ui, true)]
        [TestCase(SoundId.GuideStepDone, 1, SoundGroup.Ui, SoundPriority.Ui, true)]
        [TestCase(SoundId.Notice, 1, SoundGroup.Ui, SoundPriority.Ui, true)]
        public void Bank_OfTheGame_FollowsTheTableOfTheGdd(
            SoundId id, int variants, SoundGroup group, SoundPriority priority, bool isPitched)
        {
            SoundDef def = _bank.CreateDefs()[(int)id];

            Assert.AreEqual(variants, def.ClipLengths.Count);
            Assert.AreEqual(group, def.Group);
            Assert.AreEqual(priority, def.Priority);
            Assert.AreEqual(isPitched, def.IsPitched);
            Assert.AreEqual(4, def.MaxCopies);
        }

        [Test]
        public void Check_EachMistake_IsNamed()
        {
            var mistakes = new (System.Action<SerializedObject> Break, string Message)[]
            {
                (bank => bank.FindProperty("_mixer").objectReferenceValue = null, "the mixer is not set"),
                (bank => bank.FindProperty("_groups").arraySize = 3, "there must be 4 groups of the mixer"),
                (bank => Line(bank, 0, "Clips").arraySize = 0, "ShopkeeperStep has no clip or an empty slot"),
                (bank => Line(bank, 0, "Clips").GetArrayElementAtIndex(1).objectReferenceValue = null,
                    "ShopkeeperStep has no clip or an empty slot"),
                (bank => Line(bank, 0, "GainDb").floatValue = 1f,
                    "ShopkeeperStep is above 0 dB, a file cannot play louder than it is"),
                (bank => Line(bank, 0, "MaxCopies").intValue = 0, "ShopkeeperStep must allow 1 copy or more"),
                (bank => Line(bank, 0, "Group").enumValueIndex = 3, "ShopkeeperStep is in the group of the music"),
                (bank => bank.FindProperty("_music").arraySize = 2, "music must be 3 clips"),
                (bank => bank.FindProperty("_alleyLoops").arraySize = 2, "alley loops must be 3 clips"),
                (bank => bank.FindProperty("_night").arraySize = 1, "Night needs 2 or more sounds of the alley"),
                (bank => bank.FindProperty("_morning").GetArrayElementAtIndex(0).intValue = (int)SoundId.Rooster,
                    "Rooster is only for dawn, but Morning has it"),
                (bank => bank.FindProperty("_morning").GetArrayElementAtIndex(0).intValue = (int)SoundId.Paid,
                    "Paid is no single sound of the alley, but Morning has it"),
                (bank => bank.FindProperty("_lines").arraySize--, "LitterDropped is there 0 times, not once"),
            };
            foreach ((System.Action<SerializedObject> breakBank, string message) in mistakes)
            {
                TearDown();
                SetUp();
                var serialized = new SerializedObject(_bank);
                breakBank(serialized);
                serialized.ApplyModifiedPropertiesWithoutUndo();
                var problems = new List<DataProblem>();
                _bank.Check(problems);

                CollectionAssert.Contains(problems.Select(problem => problem.Message), message);
            }
        }

        [Test]
        public void CheckBars_OtherTempo_NamesTheMusic()
        {
            var problems = new List<DataProblem>();
            _bank.CheckBars(80f, problems);
            Assert.IsEmpty(problems);
            _bank.CheckBars(77f, problems);

            Assert.AreEqual(3, problems.Count);
        }

        [Test]
        public void CheckFiles_NoLicenseOrWrongChannels_AreErrors()
        {
            var problems = new List<DataProblem>();
            SoundCheck.CheckFiles(
                new[]
                {
                    ("A/Audio/Sfx/good.wav", 1), ("A/Audio/Sfx/stereo.wav", 2), ("A/Audio/Sfx/od.wav", 1),
                    ("A/Audio/Loops/mono.ogg", 1), ("A/Audio/Loops/fine.ogg", 2),
                },
                "| File | From |\n| `good.wav` | me |\n| `stereo.wav` | me |\n| mono.ogg | me |\n| fine.ogg | me |",
                problems);

            CollectionAssert.AreEqual(
                new[]
                {
                    "mono.ogg: a background must be stereo", "od.wav: has no line in LICENSES.md",
                    "stereo.wav: a short sound must be mono",
                },
                problems.Select(problem => problem.Source + ": " + problem.Message));
        }

        private static SerializedProperty Line(SerializedObject bank, int index, string field) =>
            bank.FindProperty("_lines").GetArrayElementAtIndex(index).FindPropertyRelative(field);

        // Reads the 16 bit file itself, because Unity gives the samples only after compression.
        private static float PeakDb(string path)
        {
            byte[] bytes = System.IO.File.ReadAllBytes(path);
            int most = 1;
            for (int i = 44; i + 1 < bytes.Length; i += 2)
            {
                most = System.Math.Max(most, System.Math.Abs((int)System.BitConverter.ToInt16(bytes, i)));
            }

            return Decibels.FromGain(most / 32768f);
        }
    }
}
