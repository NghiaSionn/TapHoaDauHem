using System.Linq;
using NUnit.Framework;
using TapHoa.Logic.Presentation;

namespace TapHoa.Tests.EditMode
{
    /// <summary>ADR-0001: game rules must not depend on Unity.</summary>
    public class LogicAssemblyTests
    {
        [Test]
        public void Logic_References_NoUnityAssembly()
        {
            string[] unity = typeof(MoneyFormat).Assembly.GetReferencedAssemblies()
                .Select(a => a.Name)
                .Where(n => n.StartsWith("Unity"))
                .ToArray();

            Assert.IsEmpty(unity);
        }
    }
}
