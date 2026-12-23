using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace TapHoa.Tests.EditMode.Save
{
    /// <summary>AC-4 of save-load story 004: no test may touch the developer's own save files.</summary>
    public class SaveFolderUsageTests
    {
        private const string TestFolder = "Assets/Tests";
        private const string StartsAGame = @"\bShopScene\b|ShopPath|:\s*GameRoot\b|AddComponent<GameRoot>";
        private const string HasOwnFolder = @":\s*GameRootTestBase\b|GameRoot\.SaveFolderKey";

        [Test]
        public void Source_EveryTestThatStartsAGame_HasItsOwnSaveFolder()
        {
            var files = Directory.GetFiles(TestFolder, "*Tests.cs", SearchOption.AllDirectories)
                .Where(f => Path.GetFileName(f) != nameof(SaveFolderUsageTests) + ".cs")
                .Select(f => (Name: Path.GetFileName(f), Text: File.ReadAllText(f)))
                .Where(f => Regex.IsMatch(f.Text, StartsAGame))
                .ToArray();

            // Fewer would mean that the pattern has stopped finding them.
            Assert.GreaterOrEqual(files.Length, 10);
            Assert.IsEmpty(files.Where(f => !Regex.IsMatch(f.Text, HasOwnFolder)).Select(f => f.Name));
        }
    }
}
