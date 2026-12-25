using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TapHoa.EditorTools;
using TapHoa.Game.Data;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Fakes;
using UnityEditor;
using UnityEngine;

namespace TapHoa.Tests.EditMode.Layout
{
    /// <summary>AC-2 of shop-layout story 001: the map file of the game.</summary>
    public class TierMapAssetTests
    {
        private const string AssetPath = "Assets/TapHoa/Data/map_tier1.asset";
        private const string TempFolderName = "TierMapAssetTestsTemp";
        private const string TempFolder = "Assets/" + TempFolderName;

        [TearDown]
        public void TearDown() => AssetDatabase.DeleteAsset(TempFolder);

        [Test]
        public void Asset_OfTheGame_HasTheCellsAndPointsOfTheGdd()
        {
            ShopMap map = MapSamples.Build(LoadAsset().ToSource());

            CellKind[] kinds = Enumerable.Range(0, map.Width * map.Depth)
                .Select(i => map.KindAt(new Cell(i % map.Width, i / map.Width))).ToArray();
            Assert.AreEqual(55, kinds.Count(kind => kind == CellKind.Floor));
            Assert.AreEqual(12, kinds.Count(kind => kind == CellKind.Alley));
            Assert.AreEqual(49, kinds.Count(kind => kind == CellKind.Aisle));
            Assert.AreEqual(16, kinds.Count(kind => kind == CellKind.Blocked));
            Assert.AreEqual(44, kinds.Count(kind => kind == CellKind.Outside));
            Assert.AreEqual(4, map.Anchors.QueueSpots.Count);
        }

        [Test]
        public void Asset_OfTheGame_IsTheSameAsTheSample() => AssertSame(MapSamples.StreetTier1(), LoadAsset().ToSource());

        [Test]
        public void Asset_OfTheBigShop_IsTheSameAsTheSample() => AssertSame(
            MapSamples.StreetTier2(),
            AssetDatabase.LoadAssetAtPath<ShopMapAsset>("Assets/TapHoa/Data/map_tier2.asset").ToSource());

        private static void AssertSame(ShopMapSource expected, ShopMapSource actual)
        {
            Assert.AreEqual(expected.Id, actual.Id);
            Assert.AreEqual(expected.Width, actual.Width);
            Assert.AreEqual(expected.Shift, actual.Shift);
            CollectionAssert.AreEqual(expected.Rows, actual.Rows);
            Assert.AreEqual(expected.Origin, actual.Origin);
            Assert.AreEqual(expected.AlleyPoint, actual.AlleyPoint);
            Assert.AreEqual(expected.Door, actual.Door);
            Assert.AreEqual(expected.DoorFacingDegrees, actual.DoorFacingDegrees);
            CollectionAssert.AreEqual(expected.QueueSpots, actual.QueueSpots);
            Assert.AreEqual(expected.CounterSpot, actual.CounterSpot);
            Assert.AreEqual(expected.CounterFacingDegrees, actual.CounterFacingDegrees);
            Assert.AreEqual(expected.CameraFrame, actual.CameraFrame);
        }

        [Test]
        public void DataCheck_DataOfTheGame_FindsNothing() =>
            Assert.IsEmpty(DataCheck.Run(DataCheck.ProjectFolder, DataCheck.ReadShippedIds()));

        [Test]
        public void DataCheck_MapWithAWrongNameAndADoorAtTheWall_ReportsBoth()
        {
            AssetDatabase.CreateFolder("Assets", TempFolderName);
            var map = ScriptableObject.CreateInstance<ShopMapAsset>();
            AssetDatabase.CreateAsset(map, TempFolder + "/other_name.asset");
            AssetDatabase.CreateAsset(
                ScriptableObject.CreateInstance<SharedTuningAsset>(), TempFolder + "/SharedTuning.asset");
            var serialized = new SerializedObject(map);
            serialized.FindProperty("_door").vector2Value = new Vector2(5.3f, -1.05f);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            List<DataProblem> problems = DataCheck.Run(TempFolder, string.Empty);

            Assert.IsTrue(problems.Any(p => p.Severity == Severity.Error && p.Source == "other_name"));
            Assert.IsTrue(problems.Any(p => p.Severity == Severity.Warning && p.Message.Contains("the door")));
        }

        [Test]
        public void DataCheck_BrokenMap_ReportsTheRule()
        {
            AssetDatabase.CreateFolder("Assets", TempFolderName);
            var map = ScriptableObject.CreateInstance<ShopMapAsset>();
            AssetDatabase.CreateAsset(map, TempFolder + "/map_tier1.asset");
            var serialized = new SerializedObject(map);
            serialized.FindProperty("_depth").intValue = 10;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            List<DataProblem> problems = DataCheck.Run(TempFolder, string.Empty);

            Assert.AreEqual(1, problems.Count(p => p.Source == "map_tier1" && p.Severity == Severity.Error));
        }

        private static ShopMapAsset LoadAsset()
        {
            var asset = AssetDatabase.LoadAssetAtPath<ShopMapAsset>(AssetPath);
            Assert.IsNotNull(asset);
            return asset;
        }
    }
}
