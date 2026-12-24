using System.Collections.Generic;
using NUnit.Framework;
using TapHoa.Game.View;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Fakes;
using UnityEditor;
using UnityEngine;
using Vector2 = System.Numerics.Vector2;

namespace TapHoa.Tests.EditMode.Control
{
    /// <summary>AC-1 of shopkeeper-control story 007: the model never changes where the shopkeeper is.</summary>
    public class ShopkeeperViewPositionTests
    {
        private const int Frames = 150;

        [Test]
        public void Walk_WithAndWithoutTheModel_GivesTheSamePositions()
        {
            List<Vector2> without = Walk(null);
            var model = new GameObject("Shopkeeper").AddComponent<ShopkeeperView>();
            var body = new GameObject("Body").transform;
            body.SetParent(model.transform, false);
            var serialized = new SerializedObject(model);
            var bubble = new GameObject("No Shelf", typeof(SpriteRenderer));
            bubble.transform.SetParent(model.transform, false);
            serialized.FindProperty("_body").objectReferenceValue = body;
            serialized.FindProperty("_noShelf").objectReferenceValue = bubble.GetComponent<SpriteRenderer>();
            serialized.ApplyModifiedPropertiesWithoutUndo();
            try
            {
                CollectionAssert.AreEqual(without, Walk(model));
                Assert.AreNotEqual(Vector3.zero, model.transform.position);
            }
            finally
            {
                Object.DestroyImmediate(model.gameObject);
            }
        }

        // Around the counter in five seconds, with two stops.
        private static List<Vector2> Walk(ShopkeeperView model)
        {
            var rig = new ControlRig(MapSamples.Tier1());
            var time = new FrameTime();
            if (model != null)
            {
                model.Bind(
                    rig.Shopkeeper, new FakeCarryStack(), rig.Tuning, time, new FakeShelfSwap(), null, null, null);
            }


            var positions = new List<Vector2>();
            for (int i = 0; i < Frames; i++)
            {
                Vector2 direction = i < 60 ? Vector2.UnitX : i < 100 ? Vector2.UnitY : new Vector2(-1f, 1f);
                if (i % 50 < 40) rig.Steer(direction, 1f);
                else rig.Release();

                rig.Shopkeeper.Tick(ControlRig.Frame);
                time.RealTime += ControlRig.Frame;
                if (model != null) model.LateTick();
                positions.Add(rig.Shopkeeper.Position);
            }

            if (model != null) model.Unbind();
            return positions;
        }

        private sealed class FrameTime : IRealTime
        {
            public float RealDelta => ControlRig.Frame;

            public double RealTime { get; set; }
        }
    }
}
