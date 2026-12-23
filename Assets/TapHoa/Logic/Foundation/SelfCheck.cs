using System;
using System.Collections.Generic;
using System.Numerics;

namespace TapHoa.Logic.Foundation
{
    /// <summary>The outcome of one check of <see cref="SelfCheck"/>. Immutable.</summary>
    /// <example><code>string line = result.Name + (result.Passed ? ": OK" : ": FAIL");</code></example>
    public readonly struct SelfCheckResult
    {
        /// <summary>Short name of the check, in ASCII.</summary>
        public readonly string Name;

        /// <summary>False when the result was wrong or the check threw.</summary>
        public readonly bool Passed;

        /// <summary>Creates the outcome of the check called <paramref name="name"/>.</summary>
        public SelfCheckResult(string name, bool passed)
        {
            Name = name;
            Passed = passed;
        }
    }

    /// <summary>
    /// Runs the vector, math and JSON operations that the rules rely on and compares them with known results,
    /// to prove on a phone that they survive IL2CPP. Rules: ADR-0001 and ADR-0004, Verification Required.
    /// Not thread-safe: call it from the main thread, as <see cref="IJson"/> asks.
    /// </summary>
    /// <example><code>IReadOnlyList&lt;SelfCheckResult&gt; results = new SelfCheck(json).Run();</code></example>
    public sealed class SelfCheck
    {
        private const float Tolerance = 0.00001f;
        private const int MissingNumber = -7;

        // Inputs are instance fields, not constants: a compiler could work out a constant expression during the
        // build, and then the device would run nothing.
        private readonly Vector2 _a = new Vector2(3f, 4f);
        private readonly Vector2 _b = new Vector2(1f, 2f);
        private readonly float _one = 1f;
        private readonly float _two = 2f;
        private readonly float _twoAndHalf = 2.5f;
        private readonly float _threeAndHalf = 3.5f;
        private readonly double _real = 100000.033333333;

        // 2^53 + 1 is the first whole number a double cannot hold.
        private readonly long _whole = (1L << 53) + 1;

        private readonly List<(string Name, Func<bool> Passes)> _checks = new List<(string, Func<bool>)>();
        private readonly IJson _json;

        /// <summary>Sets up the standard checks. None runs before <see cref="Run"/>.</summary>
        public SelfCheck(IJson json)
        {
            _json = json ?? throw new ArgumentNullException(nameof(json));

            Add("Vector2 Add", () => IsNear(_a + _b, new Vector2(4f, 6f)));
            Add("Vector2 Length", () => IsNear(_a.Length(), 5f));
            Add("Vector2 Dot", () => IsNear(Vector2.Dot(_a, _b), 11f));
            Add("Vector2 Normalize", () => IsNear(Vector2.Normalize(_a), new Vector2(0.6f, 0.8f)));
            Add("MathF Sqrt", () => IsNear(MathF.Sqrt(_two), 1.414214f));
            Add("MathF Sin", () => IsNear(MathF.Sin(_one), 0.841471f));
            Add("MathF Round", () => MathF.Round(_twoAndHalf) == 2f && MathF.Round(_threeAndHalf) == 4f);
            Add("JSON double", () =>
                BitConverter.DoubleToInt64Bits(WriteAndRead().real) == BitConverter.DoubleToInt64Bits(_real));
            Add("JSON long", () => WriteAndRead().whole == _whole);

            // Save sections tell a missing number from a real one by this (ADR-0004, section 1).
            Add("JSON missing", () => _json.TryRead("{\"v\":1}", out Sample read) && read.missing == MissingNumber);
        }

        /// <summary>Adds a check after the ones already there.</summary>
        /// <param name="name">Short name in ASCII, shown on the self-check screen.</param>
        /// <param name="passes">Returns true when the result is right. It may throw, which counts as failed.</param>
        /// <example><code>check.Add("MathF Cos", () => MathF.Cos(_zero) == 1f);</code></example>
        public void Add(string name, Func<bool> passes) => _checks.Add((name, passes));

        /// <summary>Runs every check in order, also after one has failed or thrown. Never throws.</summary>
        /// <returns>One result for each check, in the order they were added.</returns>
        /// <example><code>bool isAllGood = check.Run().All(r => r.Passed);</code></example>
        public IReadOnlyList<SelfCheckResult> Run()
        {
            var results = new List<SelfCheckResult>(_checks.Count);
            foreach ((string name, Func<bool> passes) in _checks)
            {
                bool passed;
                try
                {
                    passed = passes();
                }
                catch (Exception)
                {
                    passed = false;
                }

                results.Add(new SelfCheckResult(name, passed));
            }

            return results;
        }

        private static bool IsNear(float actual, float expected) => MathF.Abs(actual - expected) <= Tolerance;

        private static bool IsNear(Vector2 actual, Vector2 expected) =>
            IsNear(actual.X, expected.X) && IsNear(actual.Y, expected.Y);

        private Sample WriteAndRead()
        {
            string text = _json.Write(new Sample { v = 1, real = _real, whole = _whole });
            return _json.TryRead(text, out Sample result)
                ? result
                : throw new InvalidOperationException("Unreadable JSON: " + text);
        }

        // Shaped like save data (ADR-0004), so stripping and JsonUtility treat it the same way.
        [Serializable]
        private sealed class Sample
        {
            public int v;
            public double real;
            public long whole;
            public int missing = MissingNumber;
        }
    }
}
