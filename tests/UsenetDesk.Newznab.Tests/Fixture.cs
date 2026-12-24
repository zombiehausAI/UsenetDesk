using System.Xml.Linq;

namespace UsenetDesk.Newznab.Tests {
    internal static class Fixture {
        public static string Text(string name) {
            return File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", name));
        }

        public static XDocument Xml(string name) {
            return XDocument.Parse(Text(name));
        }
    }
}
