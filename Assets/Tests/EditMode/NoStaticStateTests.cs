using System;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using NUnit.Framework;

namespace TapHoa.Tests.EditMode
{
    /// <summary>
    /// ADR-0001: domain reload on Play is off, so static state would survive from one Play to the next.
    /// </summary>
    public class NoStaticStateTests
    {
        [TestCase("TapHoa.Logic")]
        [TestCase("TapHoa.Game")]
        public void Assembly_HasNoMutableStaticState(string assemblyName)
        {
            string[] violations = FindViolations(Assembly.Load(assemblyName));

            Assert.IsEmpty(violations, "Mutable static state: " + string.Join(", ", violations));
        }

        [Test]
        public void Scan_ViolationSamples_ReportsTypeAndMemberOfEach()
        {
            string sample = typeof(Violations).FullName;

            string[] found = FindViolationsInSample(sample);

            CollectionAssert.AreEquivalent(
                new[]
                {
                    sample + "._field",
                    sample + ".<Property>k__BackingField",
                    sample + ".FieldLikeEvent",
                    sample + ".AccessorEvent",
                    sample + "+Nested.Field",
                },
                found);
        }

        [Test]
        public void Scan_AllowedSamples_ReportsNothing()
        {
            // The compiler caches the lambda in a nested type. Without that type this test proves nothing.
            Assert.IsNotEmpty(typeof(Allowed).GetNestedTypes(BindingFlags.NonPublic));

            Assert.IsEmpty(FindViolationsInSample(typeof(Allowed).FullName));
        }

        private static string[] FindViolationsInSample(string sample) =>
            FindViolations(typeof(NoStaticStateTests).Assembly).Where(v => v.StartsWith(sample)).ToArray();

        /// <summary>
        /// Lists mutable static fields and static events as "Type.Member".
        /// An auto property with a setter shows up as its mutable backing field.
        /// </summary>
        private static string[] FindViolations(Assembly assembly)
        {
            const BindingFlags Statics =
                BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

            // Lambda caches sit in compiler generated types. Backing fields carry the same attribute,
            // but on the field, so only the type is checked.
            // Distinct: a field-like event and its hidden field have the same name.
            return assembly.GetTypes()
                .Where(t => !t.IsDefined(typeof(CompilerGeneratedAttribute), false))
                .SelectMany(t => t.GetFields(Statics)
                    .Where(f => !f.IsInitOnly && !f.IsLiteral)
                    .Concat<MemberInfo>(t.GetEvents(Statics))
                    .Select(m => t.FullName + "." + m.Name))
                .Distinct()
                .ToArray();
        }

        // Unused on purpose: the samples are only read by reflection.
#pragma warning disable 0067, 0169, 0649
        private static class Violations
        {
            private static int _field;

            public static int Property { get; private set; }

            public static event Action FieldLikeEvent;

            public static event Action AccessorEvent { add { } remove { } }

            public static class Nested
            {
                public static int Field;
            }
        }
#pragma warning restore 0067, 0169, 0649

        private static class Allowed
        {
            public const int Constant = 1;

            public static readonly int ReadOnlyField = 1;

            public static int GetOnlyProperty { get; } = 1;

            public static Func<int> Lambda() => () => 1;
        }
    }
}
