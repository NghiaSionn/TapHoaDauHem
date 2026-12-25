using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TapHoa.Game.App;
using TapHoa.Game.View;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.PlayMode.App;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TapHoa.Tests.PlayMode.Feature
{
    // design/gdd/falling-goods.md in the real shop: at every shelf the units lie on the floor, not in it.
    public sealed class GameRootFallenGoodsTests : GameRootTestBase
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

        // Away from every shelf, ring and box.
        private static readonly System.Numerics.Vector2 Away = new System.Numerics.Vector2(1.6f, -2.6f);

        [UnityTearDown]
        public IEnumerator CloseShop()
        {
            if (SceneManager.GetSceneByName("Shop").isLoaded) yield return SceneManager.UnloadSceneAsync("Shop");
        }

        // AC-FALL-09
        [UnityTest]
        public IEnumerator Drop_EveryShelf_UnitsLieOnTheFloorAndGoBack()
        {
            yield return SceneManager.LoadSceneAsync("Shop", LoadSceneMode.Additive);
            yield return null;
            var root = Object.FindAnyObjectByType<GameRoot>();
            var shelves = Read<Shelves>(root, "_shelves");
            var fallen = Read<FallenGoods>(root, "_fallenGoods");
            var clock = Read<GameClock>(root, "_clock");
            var keeper = Read<Shopkeeper>(root, "_shopkeeper");
            var view = Object.FindAnyObjectByType<FallenGoodsView>();
            MethodInfo drop = typeof(FallenGoods).GetMethod("Drop", Hidden);

            foreach (ShelfInfo shelf in shelves.All)
            {
                int before = shelf.OnShelf + shelf.Held;
                typeof(Shopkeeper).GetProperty("Position").SetValue(keeper, Away);
                drop.Invoke(fallen, new object[] { shelf });
                Assert.AreEqual(3, fallen.Units.Count(unit => unit.State == FallState.Falling), shelf.Id);
                Pass(clock, fallen, 1.3f);
                yield return null;

                FallenUnit[] lying = fallen.Units.Where(unit => unit.State == FallState.Lying).ToArray();
                Assert.AreEqual(3, lying.Length, shelf.Id);
                Renderer[] shown = view.GetComponentsInChildren<Renderer>().Where(part => part.enabled).ToArray();
                Assert.GreaterOrEqual(shown.Length, 3, shelf.Id);
                foreach (Renderer part in shown)
                {
                    Assert.That(part.bounds.min.y, Is.InRange(-0.01f, 0.12f), $"{shelf.Id} {part.name}");
                    Assert.Less(part.bounds.max.y, 0.5f, $"{shelf.Id} {part.name}");
                }

                foreach (FallenUnit unit in lying)
                {
                    typeof(Shopkeeper).GetProperty("Position").SetValue(keeper, unit.Place);
                    Pass(clock, fallen, 0.5f);
                }

                yield return null;
                Assert.IsTrue(fallen.Units.All(unit => unit.State == FallState.None), shelf.Id);
                Assert.IsEmpty(view.GetComponentsInChildren<Renderer>(), shelf.Id);
                Assert.AreEqual(before, shelf.OnShelf + shelf.Held, shelf.Id);
            }
        }

        private static void Pass(GameClock clock, FallenGoods fallen, float seconds)
        {
            for (float time = 0f; time < seconds; time += 0.05f)
            {
                clock.Tick(0.05f);
                fallen.Tick();
            }
        }

        private static T Read<T>(object owner, string field) =>
            (T)owner.GetType().GetField(field, Hidden).GetValue(owner);
    }
}
