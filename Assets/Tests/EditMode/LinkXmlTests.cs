using System.Linq;
using System.Xml.Linq;
using NUnit.Framework;

namespace TapHoa.Tests.EditMode
{
    /// <summary>AC-4 of app-shell story 004: IL2CPP code stripping must leave TapHoa.Logic whole.</summary>
    public class LinkXmlTests
    {
        private const string LinkXmlPath = "Assets/TapHoa/link.xml";

        [Test]
        public void LinkXml_LogicAssembly_IsPreservedWhole()
        {
            XElement linker = XDocument.Load(LinkXmlPath).Root;

            XElement logic = linker.Elements("assembly")
                .Single(a => (string)a.Attribute("fullname") == "TapHoa.Logic");

            Assert.AreEqual("linker", linker.Name.LocalName);
            Assert.AreEqual("all", (string)logic.Attribute("preserve"));
        }
    }
}
