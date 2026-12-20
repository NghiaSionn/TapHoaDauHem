using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace TapHoa.Tests.EditMode
{
    /// <summary>
    /// ADR-0002: only GameRoot reads the engine's time, only the two values it needs, and nothing sets the
    /// time scale.
    /// Reads the source files, so text in comments counts too.
    /// </summary>
    public class TimeUsageTests
    {
        private const string SourceFolder = "Assets/TapHoa";
        private const string TimeReader = "Assets/TapHoa/Game/App/GameRoot.cs";

        private const string AnyUse = @"\bTime\.";
        private const string NotAllowedInTimeReader = @"\bTime\.(?!(unscaledDeltaTime|timeScale)\b)";
        private const string ScaleAssignment =
            @"\bTime\.timeScale\s*([-+*/%]?=(?!=)|\+\+|--)|(\+\+|--)\s*(global::)?(UnityEngine\.)?Time\.timeScale\b";
        private const string StaticUsing = @"using\s+static\s+(global::)?UnityEngine\.Time\b";
        private const string Alias = @"using\s+\w+\s*=\s*(global::)?UnityEngine\.Time\b";

        [Test]
        public void Source_TimeUse_IsOnlyInGameRoot()
        {
            string[] violations = Find(AnyUse).Where(u => u.File != TimeReader).Select(u => u.Place).ToArray();

            Assert.IsEmpty(violations, "Time used outside GameRoot: " + string.Join(", ", violations));
        }

        // Also proves that the other tests here really read the files.
        [Test]
        public void Source_UnscaledDeltaTime_IsReadOnceInGameRoot()
        {
            string[] files = Find(@"\bTime\.unscaledDeltaTime\b").Select(u => u.File).ToArray();

            CollectionAssert.AreEqual(new[] { TimeReader }, files);
        }

        [TestCase(NotAllowedInTimeReader)]
        [TestCase(ScaleAssignment)]
        [TestCase(StaticUsing)]
        [TestCase(Alias)]
        public void Source_ForbiddenPattern_IsNowhere(string pattern)
        {
            string[] violations = Find(pattern).Select(u => u.Place).ToArray();

            Assert.IsEmpty(violations, "Forbidden use of Time: " + string.Join(", ", violations));
        }

        // A mistyped pattern finds nothing, and then the test above would pass for the wrong reason.
        [TestCase(NotAllowedInTimeReader, "Time.deltaTime", true)]
        [TestCase(NotAllowedInTimeReader, "Time.time", true)]
        [TestCase(NotAllowedInTimeReader, "Time.unscaledDeltaTime", false)]
        [TestCase(NotAllowedInTimeReader, "Time.timeScale", false)]
        [TestCase(ScaleAssignment, "Time.timeScale = 0", true)]
        [TestCase(ScaleAssignment, "Time.timeScale *= 2", true)]
        [TestCase(ScaleAssignment, "Time.timeScale++", true)]
        [TestCase(ScaleAssignment, "++Time.timeScale", true)]
        [TestCase(ScaleAssignment, "--global::UnityEngine.Time.timeScale", true)]
        [TestCase(ScaleAssignment, "Time.timeScale == 1", false)]
        [TestCase(ScaleAssignment, "Time.timeScale != 1", false)]
        [TestCase(ScaleAssignment, "timeScale = x", false)]
        [TestCase(StaticUsing, "using static UnityEngine.Time;", true)]
        [TestCase(StaticUsing, "using static global::UnityEngine.Time;", true)]
        [TestCase(StaticUsing, "using UnityEngine;", false)]
        [TestCase(Alias, "using T = UnityEngine.Time;", true)]
        [TestCase(Alias, "using T = global::UnityEngine.Time;", true)]
        [TestCase(Alias, "using Object = UnityEngine.Object;", false)]
        public void ForbiddenPattern_Sample_MatchesOnlyForbiddenUse(string pattern, string sample, bool expected)
        {
            Assert.AreEqual(expected, Regex.IsMatch(sample, pattern));
        }

        [TestCase("RealTime.")]
        [TestCase("GameTime.")]
        public void AnyUsePattern_LongerName_DoesNotMatch(string sample)
        {
            Assert.IsFalse(Regex.IsMatch(sample, AnyUse));
        }

        /// <summary>Finds every match in the game's source, with its path and its place as "path:line".</summary>
        private static IEnumerable<(string File, string Place)> Find(string pattern)
        {
            foreach (string path in Directory.GetFiles(SourceFolder, "*.cs", SearchOption.AllDirectories))
            {
                string file = path.Replace('\\', '/');
                string text = File.ReadAllText(path);
                foreach (Match match in Regex.Matches(text, pattern))
                {
                    int line = text.Take(match.Index).Count(c => c == '\n') + 1;
                    yield return (file, $"{file}:{line}");
                }
            }
        }
    }
}
