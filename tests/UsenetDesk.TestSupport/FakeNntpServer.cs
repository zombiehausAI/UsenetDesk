using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace UsenetDesk.TestSupport {
    /// <summary>A small in-process NNTP server on loopback, scripted by FakeServerOptions. Not a general NNTP implementation.</summary>
    public sealed class FakeNntpServer : IAsyncDisposable {
        private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
        private readonly CancellationTokenSource _stop = new();
        private readonly Task _acceptLoop;

        public FakeNntpServer(FakeServerOptions? options = null) {
            Options = options ?? new FakeServerOptions();
            _listener.Start();
            _acceptLoop = Task.Run(AcceptAsync);
        }

        public FakeServerOptions Options { get; }

        public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;

        public ConcurrentQueue<string> Commands { get; } = new();

        public ConcurrentQueue<string> PostedArticles { get; } = new();

        public int ConnectionsAccepted { get; private set; }

        public async ValueTask DisposeAsync() {
            await _stop.CancelAsync();
            _listener.Stop();
            try {
                await _acceptLoop;
            } catch (OperationCanceledException) {
                // Expected on shutdown.
            }
        }

        private async Task AcceptAsync() {
            while (!_stop.IsCancellationRequested) {
                TcpClient client;
                try {
                    client = await _listener.AcceptTcpClientAsync(_stop.Token);
                } catch (Exception ex) when (ex is OperationCanceledException or ObjectDisposedException or SocketException) {
                    return;
                }

                ConnectionsAccepted++;
                _ = Task.Run(() => ServeAsync(client));
            }
        }

        private async Task ServeAsync(TcpClient client) {
            using var connection = client;
            await using var stream = client.GetStream();
            using var reader = new StreamReader(stream, Encoding.UTF8);
            var writer = new StreamWriter(stream, new UTF8Encoding(false)) { NewLine = "\r\n", AutoFlush = true };
            var authenticated = Options.RequiredUser is null;
            string? pendingUser = null;

            try {
                await writer.WriteLineAsync($"{Options.GreetingCode} fake server ready");
                while (await reader.ReadLineAsync(_stop.Token) is { } line) {
                    Commands.Enqueue(line.StartsWith("AUTHINFO PASS", StringComparison.Ordinal) ? "AUTHINFO PASS ***" : line);
                    var space = line.IndexOf(' ', StringComparison.Ordinal);
                    var verb = (space < 0 ? line : line[..space]).ToUpperInvariant();
                    var argument = space < 0 ? string.Empty : line[(space + 1)..];

                    if (!authenticated && verb is not ("CAPABILITIES" or "AUTHINFO" or "QUIT")) {
                        await writer.WriteLineAsync("480 authentication required");
                        continue;
                    }

                    switch (verb) {
                        case "CAPABILITIES":
                            if (Options.Capabilities is null) {
                                await writer.WriteLineAsync("500 what?");
                            } else {
                                await WriteBlockAsync(writer, "101 Capability list:", Options.Capabilities);
                            }

                            break;
                        case "AUTHINFO":
                            (authenticated, pendingUser) = await HandleAuthAsync(writer, argument, pendingUser);
                            break;
                        case "GROUP":
                            await HandleGroupAsync(writer, argument);
                            break;
                        case "OVER" or "XOVER":
                            await HandleOverAsync(writer, verb, argument);
                            break;
                        case "ARTICLE" or "HEAD" or "BODY" or "STAT":
                            await HandleArticleAsync(writer, verb, argument);
                            break;
                        case "LIST":
                            await HandleListAsync(writer, argument);
                            break;
                        case "POST":
                            await HandlePostAsync(writer, reader);
                            break;
                        case "QUIT":
                            await writer.WriteLineAsync("205 bye");
                            return;
                        default:
                            await writer.WriteLineAsync("500 unknown command");
                            break;
                    }

                }
            } catch (Exception ex) when (ex is IOException or OperationCanceledException or ObjectDisposedException) {
                // Client went away.
            }
        }

        private async Task<(bool Authenticated, string? PendingUser)> HandleAuthAsync(StreamWriter writer, string argument, string? pendingUser) {
            if (argument.StartsWith("USER ", StringComparison.Ordinal)) {
                await writer.WriteLineAsync("381 password please");
                return (false, argument[5..]);
            }

            var ok = argument.StartsWith("PASS ", StringComparison.Ordinal) && pendingUser == Options.RequiredUser && argument[5..] == Options.RequiredPassword;
            await writer.WriteLineAsync(ok ? "281 welcome" : "481 authentication failed");
            return (ok, null);
        }

        private async Task HandleGroupAsync(StreamWriter writer, string name) {
            if (name != Options.GroupName) {
                await writer.WriteLineAsync("411 no such group");
                return;
            }

            await writer.WriteLineAsync($"211 {Options.Articles.Count} {LowNumber()} {HighNumber()} {name}");
        }

        private async Task HandleOverAsync(StreamWriter writer, string verb, string range) {
            if (verb == "OVER" && Options.OnlyXover) {
                await writer.WriteLineAsync("500 OVER not supported");
                return;
            }

            var parts = range.Split('-');
            var low = long.Parse(parts[0]);
            var high = parts.Length > 1 && parts[1].Length > 0 ? long.Parse(parts[1]) : long.MaxValue;
            var lines = Options.Articles.Where(article => article.Number >= low && article.Number <= high).Select(article => article.OverviewLine).ToArray();
            if (lines.Length == 0) {
                await writer.WriteLineAsync("423 no articles");
                return;
            }

            await WriteBlockAsync(writer, "224 overview follows", lines);
        }

        private async Task HandleArticleAsync(StreamWriter writer, string verb, string messageId) {
            var article = Options.Articles.FirstOrDefault(candidate => candidate.MessageId == messageId);
            if (article is null) {
                await writer.WriteLineAsync("430 no such article");
                return;
            }

            switch (verb) {
                case "STAT":
                    await writer.WriteLineAsync($"223 0 {messageId}");
                    break;
                case "HEAD":
                    await WriteBlockAsync(writer, $"221 0 {messageId}", article.Head.Split("\r\n"));
                    break;
                case "BODY" when article.RawBody is not null:
                    await WriteRawBlockAsync(writer, $"222 0 {messageId}", article.RawBody);
                    break;
                case "BODY":
                    await WriteBlockAsync(writer, $"222 0 {messageId}", article.Body.Split("\r\n"));
                    break;
                default:
                    await WriteBlockAsync(writer, $"220 0 {messageId}", article.Full.Split("\r\n"));
                    break;
            }
        }

        private async Task HandleListAsync(StreamWriter writer, string argument) {
            var pattern = argument.Split(' ', StringSplitOptions.RemoveEmptyEntries).Skip(1).FirstOrDefault() ?? "*";
            var regex = "^" + System.Text.RegularExpressions.Regex.Escape(pattern).Replace("\\*", ".*", StringComparison.Ordinal).Replace("\\?", ".", StringComparison.Ordinal) + "$";
            var lines = System.Text.RegularExpressions.Regex.IsMatch(Options.GroupName, regex) ? new[] { $"{Options.GroupName} {HighNumber()} {LowNumber()} {Options.GroupStatus}" } : [];
            await WriteBlockAsync(writer, "215 list follows", lines);
        }

        private async Task HandlePostAsync(StreamWriter writer, StreamReader reader) {
            if (Options.RefusePostWith is int refused) {
                await writer.WriteLineAsync($"{refused} posting not permitted");
                return;
            }

            await writer.WriteLineAsync("340 send article");
            var text = new StringBuilder();
            while (await reader.ReadLineAsync(_stop.Token) is { } line && line != ".") {
                text.Append(line.StartsWith("..", StringComparison.Ordinal) ? line[1..] : line).Append("\r\n");
            }

            if (Options.FailPostAfterSending) {
                await writer.WriteLineAsync("441 posting failed: duplicate");
                return;
            }

            PostedArticles.Enqueue(text.ToString());
            Remember(text.ToString());
            await writer.WriteLineAsync("240 article received");
        }

        private void Remember(string article) {
            var id = article.Split("\r\n").FirstOrDefault(line => line.StartsWith("Message-ID:", StringComparison.OrdinalIgnoreCase))?[11..].Trim();
            if (id is not null && Options.Articles.All(existing => existing.MessageId != id)) {
                Options.Articles.Add(new FakeArticle(HighNumber() + 1, id, "posted", "me", "Tue, 22 Dec 2026 10:00:00 +0000", string.Empty, "posted"));
            }
        }

        private static async Task WriteRawBlockAsync(StreamWriter writer, string status, byte[] body) {
            await writer.WriteLineAsync(status);
            var stream = writer.BaseStream;
            var start = 0;
            for (var i = 0; i <= body.Length; i++) {
                if (i == body.Length || body[i] == (byte)'\n') {
                    var end = i > start && body[i - 1] == (byte)'\r' ? i - 1 : i;
                    if (end > start || i < body.Length) {
                        if (end > start && body[start] == (byte)'.') {
                            stream.WriteByte((byte)'.');
                        }

                        await stream.WriteAsync(body.AsMemory(start, end - start));
                        await stream.WriteAsync("\r\n"u8.ToArray());
                    }

                    start = i + 1;
                }
            }

            await writer.WriteLineAsync(".");
        }

        private static async Task WriteBlockAsync(StreamWriter writer, string status, IEnumerable<string> lines) {
            await writer.WriteLineAsync(status);
            foreach (var line in lines) {
                await writer.WriteLineAsync(line.StartsWith('.') ? "." + line : line);
            }

            await writer.WriteLineAsync(".");
        }

        private long LowNumber() {
            return Options.Articles.Count == 0 ? 0 : Options.Articles.Min(article => article.Number);
        }

        private long HighNumber() {
            return Options.Articles.Count == 0 ? 0 : Options.Articles.Max(article => article.Number);
        }
    }
}
