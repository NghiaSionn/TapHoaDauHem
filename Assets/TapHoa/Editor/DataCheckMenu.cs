using System.Collections.Generic;
using TapHoa.Logic.Foundation;
using UnityEditor;
using UnityEngine;

namespace TapHoa.EditorTools
{
    /// <summary>
    /// The menu item TapHoa/Kiểm dữ liệu, which writes what <see cref="DataCheck.RunProject"/> finds to the Console.
    /// Main thread only.
    /// </summary>
    public static class DataCheckMenu
    {
        /// <summary>
        /// Checks the data under a folder and logs one line for each problem, then one summary line, which is
        /// there also when nothing is wrong.
        /// </summary>
        /// <param name="rootFolder">An asset folder without a slash at the end.</param>
        /// <param name="shippedIds">One ID on each line. Null means that the file is missing.</param>
        /// <example><code>
        /// DataCheckMenu.CheckAndLog(DataCheck.ProjectFolder, DataCheck.ReadShippedIds());
        /// </code></example>
        public static void CheckAndLog(string rootFolder, string shippedIds) =>
            Log(DataCheck.Run(rootFolder, shippedIds));

        [MenuItem("TapHoa/Kiểm dữ liệu")]
        private static void CheckProject() => Log(DataCheck.RunProject());

        private static void Log(List<DataProblem> problems)
        {
            int errors = 0;
            foreach (DataProblem problem in problems)
            {
                string text = $"Data check: {problem.Source}: {problem.Message}";
                if (problem.Severity == Severity.Error)
                {
                    errors++;
                    Debug.LogError(text);
                }
                else
                {
                    Debug.LogWarning(text);
                }
            }

            Debug.Log($"Data check done. Errors: {errors}, warnings: {problems.Count - errors}");
        }
    }
}
