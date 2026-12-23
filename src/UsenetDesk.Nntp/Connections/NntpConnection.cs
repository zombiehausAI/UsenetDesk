using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using UsenetDesk.Core.Articles;
using UsenetDesk.Core.Groups;
using UsenetDesk.Core.Servers;
using UsenetDesk.Nntp.Errors;
using UsenetDesk.Nntp.Parsing;
using UsenetDesk.Nntp.Protocol;

namespace UsenetDesk.Nntp.Connections {
    /// <summary>One signed-in NNTP connection. Not thread-safe: use it from one caller at a time (the pool guarantees this).</summary>
    public sealed partial class NntpConnection : IAsyncDisposable {
        public static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(20);
        public static readonly TimeSpan CommandTimeout = TimeSpan.FromSeconds(60);

        private readonly NntpWire _wire;
        private readonly TcpClient _tcp;

        private NntpConnection(NntpWire wire, TcpClient tcp, NntpResponse greeting) {
            _wire = wire;
            _tcp = tcp;
            Greeting = greeting;
        }

        public NntpResponse Greeting { get; }

        /// <summary>False once an I/O error means this connection must not be reused.</summary>
        public bool IsHealthy { get; private set; } = true;

        public ServerCapabilities? Capabilities { get; private set; }

        [GeneratedRegex(@"^[A-Za-z0-9][A-Za-z0-9.+_\-]*$", RegexOptions.None, matchTimeoutMilliseconds: 1000)]
        private static partial Regex GroupName();

        /// <summary>Connects (with TLS when asked) and reads the greeting. Does not sign in.</summary>
        public static async Task<NntpConnection> ConnectAsync(NntpEndpoint endpoint, CancellationToken cancellationToken) {
            var tcp = new TcpClient();
            try {
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                timeout.CancelAfter(ConnectTimeout);
                await tcp.ConnectAsync(endpoint.Host, endpoint.Port, timeout.Token);

                Stream stream = tcp.GetStream();
                if (endpoint.UseTls) {
                    var ssl = new SslStream(stream);
                    await ssl.AuthenticateAsClientAsync(new SslClientAuthenticationOptions { TargetHost = endpoint.Host }, timeout.Token);
                    stream = ssl;
                }

                var wire = new NntpWire(stream);
                var greeting = await wire.ReadResponseAsync(timeout.Token);
                if (greeting.Code is not (200 or 201)) {
                    await wire.DisposeAsync();
                    throw new NntpException(greeting.Code, $"The server did not accept the connection ({greeting.Code} {greeting.Text}). It may be full or your account may be blocked.");
                }

                return new NntpConnection(wire, tcp, greeting);
            } catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested) {
                tcp.Dispose();
                throw new NntpException($"Could not reach {endpoint} in time. Check the address and your network.", new TimeoutException());
            } catch (Exception ex) when (ex is SocketException or System.Security.Authentication.AuthenticationException or IOException) {
                tcp.Dispose();
                throw new NntpException($"Could not connect to {endpoint}: {Describe(ex)}", ex);
            } catch {
                tcp.Dispose();
                throw;
            }
        }

        /// <summary>Signs in, then reads CAPABILITIES. Refuses to send a password over an unencrypted link to another machine.</summary>
        public async Task<ServerCapabilities> SignInAsync(NntpEndpoint endpoint, CancellationToken cancellationToken) {
            if (!string.IsNullOrEmpty(endpoint.Username)) {
                if (!endpoint.UseTls && !IsLoopback(endpoint.Host)) {
                    throw new InsecureCredentialsException();
                }

                var user = await SendAsync("AUTHINFO USER " + endpoint.Username, cancellationToken);
                if (user.Code == 381) {
                    var pass = await SendAsync("AUTHINFO PASS " + endpoint.Password, cancellationToken);
                    if (pass.Code != 281) {
                        throw new AuthenticationFailedException(pass.Code, pass.Text);
                    }
                } else if (user.Code != 281) {
                    throw new AuthenticationFailedException(user.Code, user.Text);
                }
            }

            return await ReadCapabilitiesAsync(cancellationToken);
        }

        public async Task<ServerCapabilities> ReadCapabilitiesAsync(CancellationToken cancellationToken) {
            var response = await SendAsync("CAPABILITIES", cancellationToken);
            Capabilities = response.Code == 101
                ? CapabilitiesParser.Parse(Greeting.Code, Greeting.Text, Encoding.UTF8.GetString(await ReadBlockAsync(NntpWire.DefaultMaxBlockBytes, cancellationToken)))
                : CapabilitiesParser.Unavailable(Greeting.Code, Greeting.Text);
            return Capabilities;
        }

        public async Task<GroupInfo> SelectGroupAsync(string group, CancellationToken cancellationToken) {
            if (!GroupName().IsMatch(group)) {
                throw new ArgumentException("That is not a valid newsgroup name.", nameof(group));
            }

            var response = await SendAsync("GROUP " + group, cancellationToken);
            if (response.Code == 411) {
                throw new NoSuchGroupException(group);
            }

            Expect(response, 211);
            var parts = response.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 3 || !long.TryParse(parts[1], out var low) || !long.TryParse(parts[2], out var high)) {
                throw new NntpException(response.Code, "The server described the group in a way we could not read.");
            }

            return new GroupInfo(group, low, high, PostingStatus.Unknown);
        }

        /// <summary>Overview lines for an article number range in the selected group. Uses OVER, or XOVER on older servers.</summary>
        public async Task<(IReadOnlyList<ArticleHeader> Headers, int Skipped)> GetOverviewAsync(long low, long high, CancellationToken cancellationToken) {
            var range = $"{low}-{high}";
            var response = await SendAsync("OVER " + range, cancellationToken);
            if (response.Code is 500 or 501) {
                response = await SendAsync("XOVER " + range, cancellationToken);
            }

            if (response.Code == 423) {
                return ([], 0);
            }

            Expect(response, 224);
            return OverviewParser.ParseBlock(Encoding.UTF8.GetString(await ReadBlockAsync(NntpWire.DefaultMaxBlockBytes, cancellationToken)));
        }

        public Task<byte[]> GetArticleAsync(string messageId, CancellationToken cancellationToken) {
            return FetchAsync("ARTICLE", messageId, 220, cancellationToken);
        }

        public Task<byte[]> GetHeadAsync(string messageId, CancellationToken cancellationToken) {
            return FetchAsync("HEAD", messageId, 221, cancellationToken);
        }

        public Task<byte[]> GetBodyAsync(string messageId, CancellationToken cancellationToken) {
            return FetchAsync("BODY", messageId, 222, cancellationToken);
        }

        /// <summary>True if the server has the article.</summary>
        public async Task<bool> ExistsAsync(string messageId, CancellationToken cancellationToken) {
            RequireMessageId(messageId);
            var response = await SendAsync("STAT " + messageId, cancellationToken);
            if (response.Code == 223) {
                return true;
            }

            if (response.Code is 430 or 423) {
                return false;
            }

            throw new NntpException(response.Code, $"Unexpected answer to STAT ({response.Code} {response.Text}).");
        }

        public async Task<IReadOnlyList<GroupInfo>> ListActiveAsync(string wildmat, CancellationToken cancellationToken) {
            if (wildmat.Any(c => c <= ' ')) {
                throw new ArgumentException("A group pattern cannot contain spaces.", nameof(wildmat));
            }

            Expect(await SendAsync("LIST ACTIVE " + wildmat, cancellationToken), 215);
            return ListActiveParser.ParseBlock(Encoding.UTF8.GetString(await ReadBlockAsync(NntpWire.DefaultMaxBlockBytes * 4, cancellationToken)));
        }

        /// <summary>Sends a post. The article text must already contain its own Message-ID header so a retry elsewhere cannot duplicate it.</summary>
        public async Task PostAsync(string article, CancellationToken cancellationToken) {
            var ready = await SendAsync("POST", cancellationToken);
            if (ready.Code is 440) {
                throw new PostingRefusedException(ready.Code, ready.Text);
            }

            Expect(ready, 340);
            var done = await RunAsync(async token => {
                await _wire.WriteRawAsync(PostEncoder.Encode(article), token);
                return await _wire.ReadResponseAsync(token);
            }, cancellationToken);

            if (done.Code is 441 or 440) {
                throw new PostingRefusedException(done.Code, done.Text);
            }

            Expect(done, 240);
        }

        public async Task QuitAsync() {
            try {
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(3));
                await SendAsync("QUIT", timeout.Token);
            } catch (Exception ex) when (ex is NntpException or OperationCanceledException) {
                // The connection is being closed anyway.
            }
        }

        public async ValueTask DisposeAsync() {
            IsHealthy = false;
            await _wire.DisposeAsync();
            _tcp.Dispose();
        }

        private async Task<byte[]> FetchAsync(string verb, string messageId, int expected, CancellationToken cancellationToken) {
            RequireMessageId(messageId);
            var response = await SendAsync($"{verb} {messageId}", cancellationToken);
            if (response.Code is 430 or 423 or 420) {
                throw new ArticleNotFoundException(response.Code, response.Text);
            }

            Expect(response, expected);
            return await ReadBlockAsync(NntpWire.DefaultMaxBlockBytes, cancellationToken);
        }

        private Task<NntpResponse> SendAsync(string command, CancellationToken cancellationToken) {
            return RunAsync(async token => {
                await _wire.WriteLineAsync(command, token);
                return await _wire.ReadResponseAsync(token);
            }, cancellationToken);
        }

        private Task<byte[]> ReadBlockAsync(long maxBytes, CancellationToken cancellationToken) {
            return RunAsync(token => _wire.ReadBlockAsync(maxBytes, token), cancellationToken);
        }

        private async Task<T> RunAsync<T>(Func<CancellationToken, Task<T>> action, CancellationToken cancellationToken) {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(CommandTimeout);
            try {
                return await action(timeout.Token);
            } catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested) {
                IsHealthy = false;
                throw new NntpException("The server stopped answering. Try again.", new TimeoutException());
            } catch (Exception ex) when (ex is IOException or SocketException) {
                IsHealthy = false;
                throw new NntpException($"The connection to the server was lost: {Describe(ex)}", ex);
            } catch (NntpException) {
                IsHealthy = false;
                throw;
            }
        }

        private static void Expect(NntpResponse response, int expected) {
            if (response.Code == expected) {
                return;
            }

            throw response.Code switch {
                480 or 481 or 482 => new AuthenticationFailedException(response.Code, response.Text),
                _ => new NntpException(response.Code, $"The server answered {response.Code} {response.Text} where {expected} was expected."),
            };
        }

        private static void RequireMessageId(string messageId) {
            if (!MessageIdRules.IsValid(messageId)) {
                throw new ArgumentException("That is not a valid Message-ID.", nameof(messageId));
            }
        }

        private static bool IsLoopback(string host) {
            return host.Equals("localhost", StringComparison.OrdinalIgnoreCase) || (IPAddress.TryParse(host, out var address) && IPAddress.IsLoopback(address));
        }

        private static string Describe(Exception ex) {
            return ex switch {
                SocketException { SocketErrorCode: SocketError.HostNotFound or SocketError.NoData } => "the host name was not found.",
                SocketException { SocketErrorCode: SocketError.ConnectionRefused } => "the connection was refused. Check the port.",
                System.Security.Authentication.AuthenticationException => "the server's security certificate could not be verified.",
                _ => ex.Message,
            };
        }
    }
}
