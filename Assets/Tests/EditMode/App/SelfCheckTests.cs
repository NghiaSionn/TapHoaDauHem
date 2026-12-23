using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TapHoa.Game.App;
using TapHoa.Logic.Foundation;

namespace TapHoa.Tests.EditMode.App
{
    /// <summary>AC-2 of app-shell story 010: each check is named and judged on its own.</summary>
    public class SelfCheckTests
    {
        private static readonly string[] StandardNames =
        {
            "Vector2 Add",
            "Vector2 Length",
            "Vector2 Dot",
            "Vector2 Normalize",
            "MathF Sqrt",
            "MathF Sin",
            "MathF Round",
            "JSON double",
            "JSON long",
            "JSON missing",
        };

        [Test]
        public void Run_StandardChecks_AllPass()
        {
            var check = new SelfCheck(new JsonUtilityJson());

            var results = check.Run();

            CollectionAssert.AreEqual(StandardNames, results.Select(r => r.Name));
            Assert.IsEmpty(FailedNames(check));
        }

        [Test]
        public void Run_WrongAndThrowingCheckAdded_FailsOnlyThoseAndRunsTheRest()
        {
            var check = new SelfCheck(new JsonUtilityJson());
            bool ranLast = false;
            check.Add("Wrong", () => false);
            check.Add("Throwing", () => throw new InvalidOperationException());
            check.Add("Last", () => ranLast = true);

            string[] failed = FailedNames(check);

            CollectionAssert.AreEqual(new[] { "Wrong", "Throwing" }, failed);
            Assert.IsTrue(ranLast);
        }

        [TestCase(typeof(double), "JSON double")]
        [TestCase(typeof(long), "JSON long")]
        public void Run_JsonNumberOffByOneBit_FailsOnlyThatCheck(Type type, string expected)
        {
            var check = new SelfCheck(new OneBitOffJson(type));

            string[] failed = FailedNames(check);

            CollectionAssert.AreEqual(new[] { expected }, failed);
        }

        private static string[] FailedNames(SelfCheck check) =>
            check.Run().Where(r => !r.Passed).Select(r => r.Name).ToArray();

        /// <summary>Reads correctly, then flips the lowest bit of every field of one type.</summary>
        private sealed class OneBitOffJson : IJson
        {
            private readonly IJson _json = new JsonUtilityJson();
            private readonly Type _type;

            public OneBitOffJson(Type type)
            {
                _type = type;
            }

            public string Write<T>(T value) => _json.Write(value);

            public bool TryRead<T>(string text, out T value)
            {
                bool read = _json.TryRead(text, out value);
                foreach (FieldInfo field in typeof(T).GetFields().Where(f => f.FieldType == _type))
                {
                    field.SetValue(value, FlipLowestBit(field.GetValue(value)));
                }

                return read;
            }

            private static object FlipLowestBit(object number) => number is double real
                ? BitConverter.Int64BitsToDouble(BitConverter.DoubleToInt64Bits(real) ^ 1)
                : (object)((long)number ^ 1);
        }
    }
}
