using MimeKit;
using UsenetDesk.Core.Api;
using UsenetDesk.Core.Text;

namespace UsenetDesk.Daemon.Reading {
    /// <summary>Turns raw article bytes into display text: decodes MIME and charsets, picks the plain-text part, lists attachments. Never produces HTML.</summary>
    public static class MessageParser {
        private const int SniffBytes = 16;
        private const long MaxSniffSize = 25L * 1024 * 1024;

        public static async Task<ArticleContentDto> ParseAsync(Guid id, string fallbackMessageId, DateTimeOffset fallbackDate, byte[] raw, CancellationToken cancellationToken) {
            using var stream = new MemoryStream(raw);
            var message = await MimeMessage.LoadAsync(stream, cancellationToken);

            var attachments = new List<AttachmentDto>();
            var index = 0;
            foreach (var entity in message.Attachments) {
                if (entity is MimePart part) {
                    attachments.Add(await DescribeAsync(index, part, cancellationToken));
                }

                index++;
            }

            return new ArticleContentDto(
                id,
                string.IsNullOrEmpty(message.MessageId) ? fallbackMessageId : "<" + message.MessageId + ">",
                TextSanitizer.ForSingleLine(message.Subject),
                TextSanitizer.ForSingleLine(message.From.ToString()),
                message.Date == DateTimeOffset.MinValue ? fallbackDate : message.Date.ToUniversalTime(),
                TextSanitizer.ForSingleLine(message.Headers[HeaderId.Newsgroups]),
                TextSanitizer.ForSingleLine(message.Headers[HeaderId.References]),
                TextSanitizer.ForDisplay(BodyText(message)),
                attachments,
                HeaderText(message));
        }

        /// <summary>Decodes one attachment. The content type is decided from the bytes, never from the declared type or file name.</summary>
        public static async Task<AttachmentData> ExtractAttachmentAsync(byte[] raw, int index, CancellationToken cancellationToken) {
            using var stream = new MemoryStream(raw);
            var message = await MimeMessage.LoadAsync(stream, cancellationToken);
            var entity = message.Attachments.ElementAtOrDefault(index) as MimePart;
            if (entity?.Content is not { } content) {
                throw new KeyNotFoundException("That attachment is not in this message.");
            }

            using var decoded = new MemoryStream();
            await content.DecodeToAsync(decoded, cancellationToken);
            var bytes = decoded.ToArray();
            var type = ImageSniffer.Detect(bytes) ?? "application/octet-stream";
            var name = TextSanitizer.ForSingleLine(entity.FileName ?? entity.ContentType.Name ?? $"attachment-{index + 1}");
            return new AttachmentData(SafeFileName(name), type, bytes);
        }

        /// <summary>A file name that cannot escape its folder or hide as something else.</summary>
        public static string SafeFileName(string name) {
            var leaf = Path.GetFileName(name.Replace('\\', '/'));
            var cleaned = new string(leaf.Where(c => !char.IsControl(c) && c is not ('/' or '\\' or ':' or '*' or '?' or '"' or '<' or '>' or '|')).ToArray()).Trim(' ', '.');
            return cleaned.Length == 0 ? "attachment" : cleaned.Length > 120 ? cleaned[..120] : cleaned;
        }

        private static string BodyText(MimeMessage message) {
            if (message.TextBody is { } plain) {
                return plain;
            }

            if (message.HtmlBody is { } html) {
                var converter = new MimeKit.Text.HtmlToText();
                using var reader = new StringReader(html);
                using var writer = new StringWriter();
                converter.Convert(reader, writer);
                return writer.ToString();
            }

            return message.Body is TextPart text ? text.Text : string.Empty;
        }

        private static async Task<AttachmentDto> DescribeAsync(int index, MimePart part, CancellationToken cancellationToken) {
            var name = TextSanitizer.ForSingleLine(part.FileName ?? part.ContentType.Name ?? $"attachment-{index + 1}");
            var content = part.Content;
            var size = content?.Stream?.Length ?? 0;
            var isImage = false;
            if (content is not null && size > 0 && size <= MaxSniffSize) {
                using var head = new MemoryStream();
                await content.DecodeToAsync(head, cancellationToken);
                var bytes = head.GetBuffer().AsSpan(0, (int)Math.Min(head.Length, SniffBytes));
                isImage = ImageSniffer.Detect(bytes) is not null;
                size = head.Length;
            }

            return new AttachmentDto(index, name, part.ContentType.MimeType, size, isImage);
        }

        private static string HeaderText(MimeMessage message) {
            var lines = new List<string>();
            foreach (var header in message.Headers) {
                lines.Add(TextSanitizer.ForSingleLine(header.Field) + ": " + TextSanitizer.ForSingleLine(header.Value));
            }

            return string.Join('\n', lines);
        }
    }
}
