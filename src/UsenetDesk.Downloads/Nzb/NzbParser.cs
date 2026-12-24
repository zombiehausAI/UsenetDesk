using System.Globalization;
using System.Xml;
using System.Xml.Linq;
using UsenetDesk.Core.Text;
using UsenetDesk.Nntp.Parsing;

namespace UsenetDesk.Downloads.Nzb {
    public static class NzbParser {
        public const int MaxFiles = 20_000;
        public const int MaxSegments = 1_000_000;
        public const int MaxBytes = 128 * 1024 * 1024;

        public static NzbDocument Parse(byte[] data) {
            if (data.Length > MaxBytes) {
                throw new NzbException("This NZB file is far larger than any normal one, so it was not opened.");
            }

            XDocument document;
            try {
                var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Ignore, XmlResolver = null };
                using var reader = XmlReader.Create(new MemoryStream(data), settings);
                document = XDocument.Load(reader);
            } catch (XmlException) {
                throw new NzbException("This file is not a valid NZB. It may be incomplete, or an error page saved with the wrong name.");
            }

            if (document.Root is not { Name.LocalName: "nzb" } root) {
                throw new NzbException("This file is XML but not an NZB.");
            }

            var meta = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var entry in root.Elements().Where(e => e.Name.LocalName == "head").Elements().Where(e => e.Name.LocalName == "meta")) {
                var type = (string?)entry.Attribute("type");
                if (type is not null) {
                    meta[TextSanitizer.ForSingleLine(type)] = TextSanitizer.ForSingleLine(entry.Value);
                }
            }

            var files = new List<NzbFile>();
            var segments = 0;
            foreach (var element in root.Elements().Where(e => e.Name.LocalName == "file")) {
                var file = ParseFile(element);
                if (file.Segments.Count == 0) {
                    continue;
                }

                segments += file.Segments.Count;
                if (files.Count >= MaxFiles || segments > MaxSegments) {
                    throw new NzbException("This NZB lists an unreasonable number of files or parts, so it was not opened.");
                }

                files.Add(file);
            }

            if (files.Count == 0) {
                throw new NzbException("This NZB contains no downloadable files.");
            }

            return new NzbDocument(meta, files);
        }

        private static NzbFile ParseFile(XElement element) {
            var groups = element.Elements().Where(e => e.Name.LocalName == "groups").Elements().Select(g => g.Value.Trim()).Where(g => g.Length > 0).ToList();
            var segments = new List<NzbSegment>();
            foreach (var segment in element.Elements().Where(e => e.Name.LocalName == "segments").Elements().Where(e => e.Name.LocalName == "segment")) {
                var id = segment.Value.Trim().Trim('<', '>');
                if (int.TryParse((string?)segment.Attribute("number"), CultureInfo.InvariantCulture, out var number) && number > 0
                    && long.TryParse((string?)segment.Attribute("bytes"), CultureInfo.InvariantCulture, out var bytes) && bytes >= 0
                    && MessageIdRules.IsValid("<" + id + ">")) {
                    segments.Add(new NzbSegment(number, bytes, id));
                }
            }

            DateTimeOffset date = DateTimeOffset.UnixEpoch;
            if (long.TryParse((string?)element.Attribute("date"), CultureInfo.InvariantCulture, out var seconds) && seconds is > 0 and < 32_503_680_000) {
                date = DateTimeOffset.FromUnixTimeSeconds(seconds);
            }

            return new NzbFile(
                TextSanitizer.ForSingleLine((string?)element.Attribute("subject")),
                TextSanitizer.ForSingleLine((string?)element.Attribute("poster")),
                date,
                groups,
                segments.GroupBy(s => s.Number).Select(g => g.First()).OrderBy(s => s.Number).ToList());
        }
    }
}
