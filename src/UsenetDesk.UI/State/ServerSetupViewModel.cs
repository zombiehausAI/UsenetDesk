using System.Globalization;
using UsenetDesk.Client;
using UsenetDesk.Core.Api;
using UsenetDesk.Core.Servers;

namespace UsenetDesk.UI.State {
    /// <summary>The first-run server form: try the connection, then save only if it works.</summary>
    public sealed class ServerSetupViewModel : ViewModelBase {
        private readonly IDeskBackend _backend;

        public ServerSetupViewModel(IDeskBackend backend) {
            _backend = backend;
        }

        public string Name { get; set; } = "My provider";

        public string Host { get; set; } = string.Empty;

        public string Username { get; set; } = string.Empty;

        public string Password { get; set; } = string.Empty;

        public int Port { get; set; } = 563;

        public bool UseTls { get; set; } = true;

        public bool Busy { get; private set; }

        public string Result { get; private set; } = string.Empty;

        public bool ResultIsGood { get; private set; }

        public ServerInput ToInput() {
            return new ServerInput(Name.Trim(), Host.Trim(), Port, UseTls, Username.Trim(), Password.Length == 0 ? null : Password, 0, 10, 2, false, true, PostingMode.Auto);
        }

        public async Task<bool> TestAsync() {
            if (Problem() is { } problem) {
                Show(problem, false);
                return false;
            }

            Busy = true;
            Show("Testing the connection…", true);
            try {
                var result = await _backend.TestServerAsync(ToInput(), CancellationToken.None);
                Show(result.Message, result.Ok);
                return result.Ok;
            } catch (Exception ex) when (FailureReader.From(ex) is { } failure) {
                Show(failure.Message, false);
                return false;
            } finally {
                Busy = false;
                Notify();
            }
        }

        /// <summary>Saves the server if the test passes. Returns true when it was saved.</summary>
        public async Task<bool> SaveAsync() {
            if (!await TestAsync()) {
                return false;
            }

            try {
                await _backend.CreateServerAsync(ToInput(), CancellationToken.None);
                return true;
            } catch (Exception ex) when (FailureReader.From(ex) is { } failure) {
                Show(failure.Message, false);
                return false;
            }
        }

        private string? Problem() {
            if (Host.Trim().Length == 0) {
                return "Enter the server address your provider gave you, for example news.example.com.";
            }

            return Port is < 1 or > 65535 ? string.Create(CultureInfo.InvariantCulture, $"The port must be between 1 and 65535.") : null;
        }

        private void Show(string message, bool good) {
            Result = message;
            ResultIsGood = good;
            Notify();
        }
    }
}
