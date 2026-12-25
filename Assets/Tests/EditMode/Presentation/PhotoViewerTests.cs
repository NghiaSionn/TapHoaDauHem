using System.Collections.Generic;
using NUnit.Framework;
using TapHoa.Logic.Presentation;
using TapHoa.Tests.EditMode.Fakes;

namespace TapHoa.Tests.EditMode.Presentation
{
    /// <summary>Shop photo story 003: the small photo in the corner, and the screen with the photos.</summary>
    public class PhotoViewerTests
    {
        private FakePhotoStorage _storage;
        private PanelRig _rig;
        private FakeShare _share;
        private PhotoAlbum _album;
        private PhotoViewer _viewer;

        [SetUp]
        public void SetUp()
        {
            _storage = new FakePhotoStorage();
            _rig = new PanelRig();
            _share = new FakeShare();
        }

        [Test]
        public void Tick_NewPhoto_IsInTheCornerFor6Seconds()
        {
            Create(photos: 0);
            Tick();
            Assert.IsFalse(_viewer.IsThumbShown);

            Add(1);
            Tick();
            Assert.IsTrue(_viewer.IsThumbShown);
            Tick(5.9);
            Assert.IsTrue(_viewer.IsThumbShown);
            Tick(0.2);
            Assert.IsFalse(_viewer.IsThumbShown);
        }

        // AC-PHO-06
        [Test]
        public void Tick_PanelIsOpen_WaitsAndThenStaysTheWholeTime()
        {
            Create(photos: 0);
            _rig.Open();
            Add(1);
            Tick(20);
            Assert.IsFalse(_viewer.IsThumbShown);

            _rig.Walk(toComputer: false);
            Tick(1);
            Tick();
            Assert.IsTrue(_viewer.IsThumbShown);
            Tick(5.9);
            Assert.IsTrue(_viewer.IsThumbShown);
        }

        [Test]
        public void Tick_DecoratingStartsMeanwhile_ComesBackForTheWholeTime()
        {
            Create(photos: 0);
            Add(1);
            Tick();
            Tick(5);
            _rig.Decor.Enter();
            Tick(30);
            Assert.IsFalse(_viewer.IsThumbShown);

            _rig.Decor.Exit();
            Tick();
            Tick(5.9);
            Assert.IsTrue(_viewer.IsThumbShown);
        }

        // AC-PHO-11
        [Test]
        public void ShowOlder_ThreePhotos_StopsAtTheOldest()
        {
            Create(photos: 3);
            _viewer.OpenNewest();
            Assert.AreEqual((3, true, false), (_viewer.Current.Day, _viewer.HasOlder, _viewer.HasNewer));

            _viewer.ShowOlder();
            Assert.AreEqual((2, true, true), (_viewer.Current.Day, _viewer.HasOlder, _viewer.HasNewer));
            _viewer.ShowOlder();
            _viewer.ShowOlder();
            Assert.AreEqual((1, false, true), (_viewer.Current.Day, _viewer.HasOlder, _viewer.HasNewer));
            _viewer.ShowNewer();
            Assert.AreEqual(2, _viewer.Current.Day);
        }

        [Test]
        public void OpenNewest_NoPhoto_StaysClosed()
        {
            Create(photos: 0);
            _viewer.OpenNewest();
            Assert.IsFalse(_viewer.IsOpen);
        }

        [Test]
        public void OpenNewest_FromTheCorner_TakesTheSmallPhotoAway()
        {
            Create(photos: 0);
            Add(1);
            Tick();
            int changes = 0;
            _viewer.OpenChanged += () => changes++;

            _viewer.OpenNewest();
            Tick();
            Assert.IsFalse(_viewer.IsThumbShown);
            _viewer.Close();
            _viewer.Close();
            Tick();

            Assert.IsFalse(_viewer.IsThumbShown);
            Assert.AreEqual(2, changes);
        }

        [Test]
        public void ShowNewer_PhotoOnTheScreenWasDeleted_GoesToTheOldestLeft()
        {
            Create(photos: 7);
            _viewer.OpenNewest();
            for (int i = 0; i < 6; i++) _viewer.ShowOlder();
            Add(8);

            Assert.AreEqual(1, _viewer.Current.Day);
            Assert.IsFalse(_viewer.HasOlder);
            _viewer.ShowNewer();
            Assert.AreEqual(2, _viewer.Current.Day);
        }

        [Test]
        public void SkipBroken_GoesToTheNextOlderAndClosesAfterTheLast()
        {
            Create(photos: 2);
            _viewer.OpenNewest();

            _viewer.SkipBroken(_viewer.Current);
            Assert.AreEqual(1, _viewer.Current.Day);
            _viewer.SkipBroken(_viewer.Current);

            Assert.IsFalse(_viewer.IsOpen);
            Assert.IsFalse(_viewer.HasPhotos);
        }

        [Test]
        public void Share_TwoQuickTaps_SharesOnce()
        {
            Create(photos: 1);
            _viewer.Share();
            _viewer.OpenNewest();
            _viewer.Share();
            _viewer.Share();
            Assert.AreEqual(1, _share.Names.Count);

            _rig.Time.RealTime += 1.1;
            _viewer.Share();
            Assert.AreEqual(2, _share.Names.Count);
            Assert.AreEqual(_viewer.Current.Name, _share.Names[1]);
        }

        [Test]
        public void Share_Fails_SaysSoAndStaysOpen()
        {
            Create(photos: 1);
            _share.IsBroken = true;
            int failed = 0;
            _viewer.ShareFailed += () => failed++;
            _viewer.OpenNewest();
            _viewer.Share();

            Assert.AreEqual(1, failed);
            Assert.IsTrue(_viewer.IsOpen);
        }

        [Test]
        public void Share_DeviceCannot_DoesNothing()
        {
            _share.IsSupported = false;
            Create(photos: 1);
            _viewer.OpenNewest();
            _viewer.Share();

            Assert.IsFalse(_viewer.CanShare);
            Assert.IsEmpty(_share.Names);
        }

        private void Create(int photos)
        {
            var tuning = new FakeTuned<PhotoTuning>(PhotoSamples.Numbers());
            for (int i = 1; i <= photos; i++) _storage.Files.Add(new PhotoFile(i, i).Name, new byte[1]);
            _album = new PhotoAlbum(_storage, new FakeWallClock(), tuning, _rig.Log);
            _viewer = new PhotoViewer(_album, _rig.Panel, _rig.Decor, _share, _rig.Time, tuning);
        }

        private void Add(int day)
        {
            Assert.IsTrue(_album.TryAdd(day, () => new byte[1]));
            _album.Tick();
        }

        private void Tick(double seconds = 1.0 / 30)
        {
            _rig.Tick(seconds);
            _viewer.Tick();
        }

        private sealed class FakeShare : IPhotoShare
        {
            public List<string> Names { get; } = new List<string>();

            public bool IsBroken { get; set; }

            public bool IsSupported { get; set; } = true;

            public bool TryShare(string name, byte[] picture)
            {
                Names.Add(name);
                return !IsBroken;
            }
        }
    }
}
