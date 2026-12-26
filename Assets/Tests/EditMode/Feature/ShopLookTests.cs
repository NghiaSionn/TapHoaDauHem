using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TapHoa.EditorTools;
using TapHoa.Game.Data;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Fakes;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace TapHoa.Tests.EditMode.Feature
{
    /// <summary>The floor, the paint and the name of the shop. design/gdd/shop-look.md.</summary>
    public class ShopLookTests : IMoneyRecovery
    {
        private const string Red = "floor_red", Wood = "floor_wood", Moss = "wall_moss", Pink = "wall_pink";
        private const int WoodPrice = 350, PinkPrice = 200;

        private static readonly IJson Json = new TapHoa.Game.App.JsonUtilityJson();

        private FakeSaveService _saves;
        private Wallet _wallet;
        private ShopLook _look;
        private bool _wouldStrand;
        private int _changes;

        [SetUp]
        public void SetUp()
        {
            _wouldStrand = false;
            _saves = new FakeSaveService { IsLoaded = true };
            _look = Create(1000);
        }

        // AC-LOOK-01 and 03
        [Test]
        public void Tap_NewThenBack_PaysOnce()
        {
            Assert.AreEqual(LookResult.Bought, _look.Tap(Wood));
            Assert.AreEqual((Wood, Moss, 1000 - WoodPrice), (_look.Floor, _look.Wall, _wallet.Balance));
            Assert.AreEqual(LookResult.InUse, _look.Tap(Wood));
            Assert.AreEqual(LookResult.Changed, _look.Tap(Red));
            Assert.AreEqual(LookResult.Changed, _look.Tap(Wood));

            Assert.AreEqual((Wood, 1000 - WoodPrice, 3), (_look.Floor, _wallet.Balance, _changes));
            CollectionAssert.AreEqual(
                new[] { SaveReason.MoneySpent, SaveReason.DecorEdit, SaveReason.DecorEdit }, _saves.Requests);
        }

        // AC-LOOK-02
        [TestCase(PinkPrice - 1, false)]
        [TestCase(1000, true)]
        public void Tap_TooPoorOrWouldStrand_ChangesNothing(int money, bool wouldStrand)
        {
            _look = Create(money);
            _wouldStrand = wouldStrand;

            Assert.AreEqual(LookResult.NotEnoughMoney, _look.Tap(Pink));

            Assert.AreEqual((Moss, money, false, 0), (_look.Wall, _wallet.Balance, _look.IsOwned(Pink), _changes));
        }

        [Test]
        public void Tap_UnknownOrLoading_IsRefused()
        {
            Assert.AreEqual(LookResult.Refused, _look.Tap("floor_gold"));
            _saves.IsLoaded = false;
            Assert.AreEqual(LookResult.Refused, _look.Tap(Wood));
            Assert.IsFalse(_look.TryRename("TIỆM"));
            Assert.AreEqual(1000, _wallet.Balance);
        }

        // AC-LOOK-04
        [TestCase("  tiệm  cô ba ", "TIỆM CÔ BA")]
        [TestCase("quán_<b>số</b>* 1!", "QUÁNBSỐB 1")]
        [TestCase("Ti\u00EA\u0323m", "TIỆM")]
        [TestCase("A\uD83D\uDE00B", "AB")]
        [TestCase("\uD83D", "")]
        [TestCase("tạp hóa đầu hẻm số một", "TẠP HÓA ĐẦU HẺM")]
        [TestCase("12345678901234567", "1234567890123456")]
        [TestCase(" \n\t", "")]
        [TestCase(null, "")]
        public void Clean_AnyText_KeepsWhatTheSignCanShow(string text, string expected)
        {
            Assert.AreEqual(expected, ShopName.Clean(text));
        }

        [Test]
        public void TryRename_NothingReadable_KeepsTheOldName()
        {
            Assert.IsTrue(_look.TryRename("tiệm bà tư"));
            Assert.IsFalse(_look.TryRename("***"));
            Assert.IsTrue(_look.TryRename("Tiệm Bà Tư"));

            Assert.AreEqual(("TIỆM BÀ TƯ", 1), (_look.Name, _changes));
        }

        // AC-LOOK-05
        [Test]
        public void TryRestore_WhatWasSaved_IsTheSameShop()
        {
            _look.Tap(Wood);
            _look.Tap(Pink);
            _look.Tap(Red);
            _look.TryRename("tiệm bà tư");
            string json = _look.Capture();

            ShopLook again = Create(0);
            Assert.IsTrue(again.TryRestore(json, null));

            Assert.AreEqual((Red, Pink, "TIỆM BÀ TƯ"), (again.Floor, again.Wall, again.Name));
            Assert.AreEqual(LookResult.Changed, again.Tap(Wood));
            Assert.AreEqual(json, _look.Capture());
        }

        [Test]
        public void TryRestore_LookThatIsGoneOrNotPaid_IsTheFirstOneAndTheRestStays()
        {
            const string Saved = "{\"v\":1,\"floor\":\"floor_gold\",\"wall\":\"wall_pink\",\"name\":\"*\","
                + "\"owned\":[\"floor_gold\",\"floor_wood\"]}";

            Assert.IsTrue(_look.TryRestore(Saved, null));

            Assert.AreEqual((Red, Moss, ShopName.Default), (_look.Floor, _look.Wall, _look.Name));
            Assert.IsTrue(_look.IsOwned(Wood));
            StringAssert.Contains("floor_gold", _look.Capture());
        }

        [TestCase("{}")]
        [TestCase("no json")]
        public void TryRestore_Damaged_IsFalseAndChangesNothing(string json)
        {
            _look.Tap(Wood);

            Assert.IsFalse(_look.TryRestore(json, null));
            Assert.AreEqual(Wood, _look.Floor);
        }

        // AC-LOOK-04: rule 5.
        [Test]
        public void Allowed_EveryLetter_IsInTheFont()
        {
            var problems = new List<DataProblem>();
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontCheck.FontPath);

            FontCheck.CheckText(font, "sign", ShopName.Allowed, problems);

            Assert.IsEmpty(problems.Select(problem => problem.Message));
            Assert.AreEqual(ShopName.Default, ShopName.Clean(ShopName.Default));
        }

        [Test]
        public void Check_BadLists_AreErrors()
        {
            var problems = new List<DataProblem>();
            LookTuning.Check(new LookTuning(new[]
            {
                new LookItem("a", LookKind.Floor, 5), new LookItem("a", LookKind.Floor, 0), new LookItem("b", LookKind.Floor, 9999),
            }), "Looks", problems);

            Assert.AreEqual(4, problems.Count(problem => problem.Severity == Severity.Error));
            Assert.AreEqual(1, problems.Count(problem => problem.Severity == Severity.Warning));
        }

        bool IMoneyRecovery.CanBuyDecor(int price) => !_wouldStrand;

        void IMoneyRecovery.ApplySafetyNet() { }

        private ShopLook Create(int money)
        {
            _wallet = new Wallet(new FakeLog(), new FakeTuned<MoneyTuning>(new MoneyTuning(money)), Json);
            _wallet.SetNewGame();
            var asset = ScriptableObject.CreateInstance<LookTuningAsset>();
            LookTuning numbers = asset.Read();
            Object.DestroyImmediate(asset);
            var look = new ShopLook(_wallet, this, _saves, new FakeTuned<LookTuning>(numbers), Json);
            _changes = 0;
            look.Changed += () => _changes++;
            return look;
        }
    }
}
