using UsenetDesk.Core.Api;

namespace UsenetDesk.Daemon.Servers {
    /// <summary>Checks server settings before saving, with messages that say how to fix the problem.</summary>
    public static class ServerInputValidator {
        public static void Validate(ServerInput input) {
            if (string.IsNullOrWhiteSpace(input.Name)) {
                throw new ArgumentException("Give the server a name, for example \"My provider\".");
            }

            if (string.IsNullOrWhiteSpace(input.Host) || input.Host.Any(c => char.IsWhiteSpace(c) || c is '/' or '\\')) {
                throw new ArgumentException("Enter the server address without spaces or slashes, for example news.example.com.");
            }

            if (input.Port is < 1 or > 65535) {
                throw new ArgumentException("The port must be a number from 1 to 65535. Most servers use 563 with TLS.");
            }

            if (input.MaxConnections is < 1 or > 100) {
                throw new ArgumentException("The number of connections must be between 1 and 100.");
            }

            if (input.ReservedReadConnections < 0 || input.ReservedReadConnections >= input.MaxConnections) {
                throw new ArgumentException("Reserved reading connections must be fewer than the total number of connections.");
            }
        }
    }
}
