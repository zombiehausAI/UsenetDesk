using System.Globalization;
using UsenetDesk.Core.Api;
using UsenetDesk.Core.Servers;
using UsenetDesk.Tui.App;

namespace UsenetDesk.Tui.Views {
    /// <summary>The first-run questions: a news server and a posting identity.</summary>
    public static class SetupForms {
        public static FormView Server() {
            FormField[] fields = [
                new("Name", "My provider", hint: "Any label you like"),
                new("Host", hint: "For example news.example.com"),
                new("Port", "563", hint: "563 for TLS, 119 without"),
                new("TLS (yes/no)", "yes", hint: "Keep yes unless your provider offers nothing else"),
                new("Username"),
                new("Password", masked: true, hint: "Stored encrypted; never shown again"),
                new("Connections", "10", hint: "Most providers allow 10 to 50"),
            ];
            return new FormView("Add a news server", "Your provider's details. Esc skips this; you can add it later.", fields, SubmitServerAsync);
        }

        public static FormView Identity() {
            FormField[] fields = [
                new("Name shown", hint: "Shown as the sender of your posts"),
                new("Email", hint: "Posts are public; use an address you are happy to share, or a fake one such as you@example.invalid"),
            ];
            return new FormView("Who are you when you post?", "Needed once before the first post.", fields, SubmitIdentityAsync);
        }

        private static async Task<bool> SubmitServerAsync(IReadOnlyList<FormField> fields, ITuiHost host) {
            if (!int.TryParse(fields[2].Value, CultureInfo.InvariantCulture, out var port) || port is < 1 or > 65535) {
                host.ShowError("The port must be a number between 1 and 65535.");
                return false;
            }

            if (!int.TryParse(fields[6].Value, CultureInfo.InvariantCulture, out var connections) || connections < 1) {
                host.ShowError("Connections must be a number, 1 or more.");
                return false;
            }

            var tls = fields[3].Value.Trim().StartsWith('y');
            var input = new ServerInput(fields[0].Value.Trim(), fields[1].Value.Trim(), port, tls, fields[4].Value.Trim(),
                fields[5].Value.Length == 0 ? null : fields[5].Value, 0, connections, Math.Min(2, Math.Max(0, connections - 1)), false, true, PostingMode.Auto);
            ConnectionTestResult? test = null;
            if (!await host.RunAsync("Testing the connection…", async ct => test = await host.Backend.TestServerAsync(input, ct))) {
                return false;
            }

            if (test is { Ok: false }) {
                host.ShowError(test.Message);
                return false;
            }

            if (!await host.RunAsync("Saving…", ct => host.Backend.CreateServerAsync(input, ct))) {
                return false;
            }

            host.ShowInfo("Server saved. Press a to subscribe to a group.");
            return true;
        }

        private static async Task<bool> SubmitIdentityAsync(IReadOnlyList<FormField> fields, ITuiHost host) {
            var name = fields[0].Value.Trim();
            var email = fields[1].Value.Trim();
            if (name.Length == 0 || !email.Contains('@', StringComparison.Ordinal)) {
                host.ShowError("Enter a name and an email address (it needs an @).");
                return false;
            }

            var saved = await host.RunAsync("Saving…", ct => host.Backend.CreateIdentityAsync(new IdentityInput(name, name, email, string.Empty, true), ct));
            if (saved) {
                host.ShowInfo("Saved. Now try the post again.");
            }

            return saved;
        }
    }
}
