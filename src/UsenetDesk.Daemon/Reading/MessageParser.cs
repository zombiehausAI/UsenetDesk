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
