using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using TapHoa.Game.App;
using TapHoa.Logic.Feature;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TapHoa.Tests.PlayMode.App
{
    /// <summary>
    /// Base class of every test that starts a GameRoot. Each test gets an empty save folder of its own, so it
    /// starts as a new shop and never touches the developer's save files.
    /// </summary>
    /// <example><code>public class GameRootOrderTests : GameRootTestBase</code></example>
    public abstract class GameRootTestBase
    {
        private const string OrdinaryDay = "2027-05-10";

        /// <summary>The save folder of this test. Not there until a GameRoot creates it.</summary>
        protected string SaveFolder { get; private set; }

        [SetUp]
        public void UseOwnSaveFolder()
        {
            SaveFolder = Path.Combine(Application.temporaryCachePath, "SaveTests", Guid.NewGuid().ToString("N"));
            SessionState.SetString(GameRoot.SaveFolderKey, SaveFolder);
            SessionState.SetString(GameRoot.CalendarDayKey, OrdinaryDay);
        }

        [TearDown]
        public void DeleteOwnSaveFolder()
        {
            // A game that outlives the test would find the developer's folder.
            foreach (GameRoot root in Object.FindObjectsByType<GameRoot>(FindObjectsInactive.Include))
            {
                Object.DestroyImmediate(root.gameObject);
            }

            SessionState.EraseString(GameRoot.SaveFolderKey);
            SessionState.EraseString(GameRoot.CalendarDayKey);
            if (Directory.Exists(SaveFolder))
            {
                Directory.Delete(SaveFolder, true);
            }
        }

        /// <summary>
        /// Fails when something with a life of its own still listens to an event. Rules may listen to each other for
        /// good: they are made together and nothing else holds them.
        /// </summary>
        protected static void AssertNoViewListens(object owner, string eventName)
        {
            var handlers = (Delegate)owner.GetType()
                .GetField(eventName, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(owner);
            foreach (Delegate handler in handlers?.GetInvocationList() ?? Array.Empty<Delegate>())
            {
                Assert.AreEqual(owner.GetType().Assembly, handler.Method.DeclaringType.Assembly, eventName);
            }
        }

        /// <summary>Nobody comes from now on, for tests that count units or memory. Call it after the first frame.</summary>
        protected static void KeepCustomersAway(GameRoot root)
        {
            object customers = typeof(GameRoot).GetField("_customers", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(root);
            typeof(Customers).GetField("_nextSpawnAt", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(customers, double.MaxValue);
        }

        /// <summary>No neighbour asks for anything from now on: the pill of a new favour makes text.</summary>
        protected static void KeepFavoursAway(GameRoot root)
        {
            object errands = typeof(GameRoot).GetField("_errands", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(root);
            typeof(Errands).GetField("_nextAt", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(errands, double.MaxValue);
        }
    }
}
