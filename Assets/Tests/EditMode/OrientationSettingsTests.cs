using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;

namespace TapHoa.Tests.EditMode
{
    /// <summary>ADR-0006, section 11: the game is only played in landscape.</summary>
    public class OrientationSettingsTests
    {
        // Getters, so a change made while the editor is open is seen without a recompile.
        private static IEnumerable<TestCaseData> Settings()
        {
            yield return Setting("defaultInterfaceOrientation", UIOrientation.AutoRotation,
                () => PlayerSettings.defaultInterfaceOrientation);
            yield return Setting("allowedAutorotateToPortrait", false,
                () => PlayerSettings.allowedAutorotateToPortrait);
            yield return Setting("allowedAutorotateToPortraitUpsideDown", false,
                () => PlayerSettings.allowedAutorotateToPortraitUpsideDown);
            yield return Setting("allowedAutorotateToLandscapeLeft", true,
                () => PlayerSettings.allowedAutorotateToLandscapeLeft);
            yield return Setting("allowedAutorotateToLandscapeRight", true,
                () => PlayerSettings.allowedAutorotateToLandscapeRight);
            yield return Setting("Android.autoRotationBehavior", AndroidAutoRotationBehavior.User,
                () => PlayerSettings.Android.autoRotationBehavior);
            yield return Setting("Android.resizeableActivity", false,
                () => PlayerSettings.Android.resizeableActivity);
            yield return Setting("Android.systemBarsBehavior", AndroidSystemBarsBehavior.ShowTransientBarsBySwipe,
                () => PlayerSettings.Android.systemBarsBehavior);

            // Android 16 ignores the orientation lock on large screens, except for games.
            yield return Setting("Android.appCategory", "game",
                () => PlayerSettings.Android.appCategory);
        }

        [TestCaseSource(nameof(Settings))]
        public void PlayerSettings_OrientationSetting_MatchesTheAdr(string setting, object expected, Func<object> read)
        {
            Assert.AreEqual(expected, read(), $"PlayerSettings.{setting}, see ADR-0006 section 11");
        }

        private static TestCaseData Setting(string name, object expected, Func<object> read) =>
            new TestCaseData(name, expected, read).SetName($"PlayerSettings_{name}_MatchesTheAdr");
    }
}
