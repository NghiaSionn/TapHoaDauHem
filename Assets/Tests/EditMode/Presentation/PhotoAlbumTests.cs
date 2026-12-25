using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using TapHoa.Tests.EditMode.Fakes;

namespace TapHoa.Tests.EditMode.Presentation
{
    /// <summary>Shop photo story 001: the names of the files and which photos stay.</summary>
    public class PhotoAlbumTests
    {
        private FakePhotoStorage _storage;
        private FakeWallClock _clock;
        private FakeLog _log;
        private List<PhotoFile> _added;

        [SetUp]
        public void SetUp()
        {
            _storage = new FakePhotoStorage();
            _clock = new FakeWallClock();
            _log = new FakeLog();
            _added = new List<PhotoFile>();
        }

        [Test]
        public void Name_ReadBack_IsTheSamePhoto()
        {
            var photo = new PhotoFile(1798200000000, 12);

            Assert.AreEqual("photo_1798200000000_12.jpg", photo.Name);
            Assert.IsTrue(PhotoFile.TryParse(photo.Name, out PhotoFile read));
            Assert.AreEqual(photo, read);
            Assert.AreEqual(12, read.Day);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("photo_.jpg")]
        [TestCase("photo_1.jpg")]
        [TestCase("photo_1_2_3.jpg")]
        [TestCase("photo_01_2.jpg")]
        [TestCase("photo_1_-2.jpg")]
        [TestCase("photo_1_ 2.jpg")]
        [TestCase("photo_1_2.JPG")]
        [TestCase("photo_1_2.jpg.tmp")]
        [TestCase("photo_99999999999999999999_2.jpg")]
        [TestCase("ghi_chu.txt")]
        public void TryParse_NotWrittenByTheGame_IsNoPhoto(string name) =>
            Assert.IsFalse(PhotoFile.TryParse(name, out _));

        // AC-PHO-03
        [Test]
        public void TryAdd_EighthPhoto_DeletesTheOldestAndNothingElse()
        {
            _storage.Files.Add("ghi_chu.txt", new byte[1]);
            foreach (int i in new[] { 3, 1, 7, 2, 5, 4, 6 }) _storage.Files.Add(new PhotoFile(i, i).Name, new byte[1]);
            PhotoAlbum album = Create();

            Assert.AreEqual("1 2 3 4 5 6 7", Days(album));
            Add(album, 8);

            Assert.AreEqual("2 3 4 5 6 7 8", Days(album));
            Assert.AreEqual(8, _storage.Files.Count);
            Assert.IsTrue(_storage.Files.ContainsKey("ghi_chu.txt"));
            Assert.IsFalse(_storage.Files.ContainsKey("photo_1_1.jpg"));
            Assert.AreEqual(8, _added.Single().Day);
        }

        // AC-PHO-04
        [Test]
        public void TryAdd_WriteFails_LogsOnceAndTheNextOneWorks()
        {
            PhotoAlbum album = Create();
            _storage.Problem = "disk full";

            Add(album, 1);

            Assert.IsEmpty(album.Photos);
            Assert.IsEmpty(_added);
            Assert.AreEqual(1, _log.Errors.Count);
            StringAssert.Contains("disk full", _log.Errors[0]);

            _storage.Problem = null;
            Add(album, 2);
            Assert.AreEqual("2", Days(album));
            Assert.AreEqual(1, _log.Errors.Count);
        }

        [Test]
        public void TryAdd_OneIsStillWriting_IsRefused()
        {
            PhotoAlbum album = Create();
            _storage.IsSlow = true;

            Assert.IsTrue(album.TryAdd(1, () => new byte[1]));
            Assert.IsFalse(album.TryAdd(2, () => new byte[1]));
            album.Tick();
            Assert.IsEmpty(album.Photos);

            _storage.IsSlow = false;
            album.Tick();
            Assert.AreEqual("1", Days(album));
        }

        [Test]
        public void TryAdd_ClockWentBack_IsStillTheNewest()
        {
            PhotoAlbum album = Create();
            Add(album, 1);
            _clock.UtcNow = _clock.UtcNow.AddDays(-3);
            Add(album, 2);

            Assert.AreEqual("1 2", Days(album));
            Assert.AreEqual(album.Photos[0].Taken + 1, album.Photos[1].Taken);
            Assert.AreEqual("1 2", Days(Create()));
        }

        [Test]
        public void TryRead_Broken_LeavesTheListButKeepsTheFile()
        {
            _storage.Files.Add("photo_1_1.jpg", null);
            _storage.Files.Add("photo_2_2.jpg", new byte[1]);
            PhotoAlbum album = Create();

            Assert.IsFalse(album.TryRead(album.Photos[0], out _));

            Assert.AreEqual("2", Days(album));
            Assert.IsTrue(_storage.Files.ContainsKey("photo_1_1.jpg"));
        }

        [Test]
        public void Check_NumbersOfTheDesign_AreFine()
        {
            var problems = new List<DataProblem>();
            PhotoTuning.Check(PhotoSamples.Numbers(), "test", problems);
            Assert.IsEmpty(problems);

            PhotoTuning.Check(new PhotoTuning(2, 60, 70f, 12f), "test", problems);
            Assert.AreEqual(4, problems.Count(p => p.Severity == Severity.Warning));

            problems.Clear();
            PhotoTuning.Check(new PhotoTuning(0, 101, 20f, 0f), "test", problems);
            Assert.AreEqual(4, problems.Count(p => p.Severity == Severity.Error));
        }

        private PhotoAlbum Create()
        {
            var album = new PhotoAlbum(_storage, _clock, new FakeTuned<PhotoTuning>(PhotoSamples.Numbers()), _log);
            album.Added += _added.Add;
            return album;
        }

        private static void Add(PhotoAlbum album, int day)
        {
            Assert.IsTrue(album.TryAdd(day, () => new[] { (byte)day }));
            album.Tick();
        }

        private static string Days(PhotoAlbum album) => string.Join(" ", album.Photos.Select(photo => photo.Day));
    }
}
