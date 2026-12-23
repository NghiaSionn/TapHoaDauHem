using System;
using System.Collections.Generic;
using System.Linq;
using TapHoa.Logic.Foundation;
using UnityEditor.Build;
using UnityEngine;

namespace TapHoa.EditorTools
{
    /// <summary>
    /// Stops a build when the game data has an error. Unity calls it at the start of every build. Rules:
    /// ADR-0003, section 3. Main thread only.
    /// </summary>
    public sealed class DataCheckBeforeBuild : IPreprocessBuildWithContext
    {
        /// <inheritdoc/>
        public int callbackOrder => 0;

        /// <inheritdoc/>
        public void OnPreprocessBuild(BuildCallbackContext ctx) =>
            ThrowIfAnyError(() => DataCheck.Run(DataCheck.ProjectFolder, DataCheck.ReadShippedIds()));

        /// <summary>
        /// Runs a check and logs its warnings. Throws one <see cref="BuildFailedException"/> that lists every
        /// error. When the check itself throws, the exception becomes a <see cref="BuildFailedException"/> too,
        /// because Unity may build on after other types.
        /// </summary>
        /// <param name="check">Returns every problem of the data.</param>
        /// <example><code>
        /// DataCheckBeforeBuild.ThrowIfAnyError(() => DataCheck.Run("Assets/TapHoa", shippedIds));
        /// </code></example>
        public static void ThrowIfAnyError(Func<List<DataProblem>> check)
        {
            string[] errors;
            try
            {
                List<DataProblem> problems = check();
                foreach (DataProblem warning in problems.Where(p => p.Severity == Severity.Warning))
                {
                    Debug.LogWarning($"Data check: {warning.Source}: {warning.Message}");
                }

                errors = problems.Where(p => p.Severity == Severity.Error)
                    .Select(p => $"{p.Source}: {p.Message}")
                    .ToArray();
            }
            catch (Exception exception)
            {
                // ToString gives the type, the message and the stack trace.
                throw new BuildFailedException("Data check could not run: " + exception);
            }

            if (errors.Length > 0)
            {
                throw new BuildFailedException(
                    $"Data check failed. Errors: {errors.Length}\n" + string.Join("\n", errors));
            }
        }
    }
}
