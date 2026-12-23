using System.Reflection;
using System.Text;
using MimeKit;
using UsenetDesk.Core.Posting;

namespace UsenetDesk.Daemon.Posting {
    /// <summary>Builds the exact article text that goes on the wire. Used by the window and the terminal UI alike, so headers are identical.</summary>
    public static class ArticleComposer {
        public static string Compose(Draft draft, Identity identity, DateTimeOffset now) {
            var message = new MimeMessage {
                Subject = draft.Subject.Trim(),
                Date = now,
                // Always set explicitly: left unset, MimeKit invents one containing this machine's host name.
                MessageId = draft.MessageId.Trim('<', '>', ' '),
            };
            message.From.Add(new MailboxAddress(identity.DisplayName, identity.Email));
            message.Headers.Add("Newsgroups", string.Join(',', SplitGroups(draft.Newsgroups)));
            var references = draft.References.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (references.Length > 0) {
                message.Headers.Add("References", string.Join(' ', references));
            }

            message.Headers.Add("User-Agent", "UsenetDesk/" + Version());

            var body = draft.Body.Replace("\r\n", "\n", StringComparison.Ordinal).TrimEnd('\n') + "\n";
            if (!string.IsNullOrWhiteSpace(identity.Signature)) {
                body += "\n-- \n" + identity.Signature.Replace("\r\n", "\n", StringComparison.Ordinal).TrimEnd('\n') + "\n";
            }

            message.Body = new TextPart("plain") {
                Text = body,
                ContentTransferEncoding = ContentEncoding.EightBit,
            };

            var options = FormatOptions.Default.Clone();
            options.NewLineFormat = NewLineFormat.Dos;
            using var stream = new MemoryStream();
            message.WriteTo(options, stream);
            return UsenetHeaderCase(Encoding.UTF8.GetString(stream.ToArray()));
        }

        /// <summary>MimeKit writes "Message-Id"; Usenet convention (and some older software) expects "Message-ID". Only the header block is touched.</summary>
        private static string UsenetHeaderCase(string article) {
            var headerEnd = article.IndexOf("\r\n\r\n", StringComparison.Ordinal);
            var headers = headerEnd < 0 ? article : article[..headerEnd];
            var rest = headerEnd < 0 ? string.Empty : article[headerEnd..];
            return headers.Replace("\r\nMessage-Id:", "\r\nMessage-ID:", StringComparison.Ordinal) + rest;
        }

        public static IReadOnlyList<string> SplitGroups(string newsgroups) {
            return newsgroups.Split([',', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }

        private static string Version() {
            return (typeof(ArticleComposer).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "0.0.0").Split('+')[0];
        }
    }
}
