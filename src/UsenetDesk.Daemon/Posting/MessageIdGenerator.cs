using System.Security.Cryptography;

namespace UsenetDesk.Daemon.Posting {
    /// <summary>Makes a unique Message-ID. The domain is configurable; the default ends in ".invalid" so it never reveals the machine's name or address.</summary>
    public static class MessageIdGenerator {
        public const string DefaultDomain = "usenetdesk.invalid";
        private const string Alphabet = "abcdefghijklmnopqrstuvwxyz234567";

        public static string Create(string? domain) {
            var host = string.IsNullOrWhiteSpace(domain) ? DefaultDomain : domain.Trim();
            var bytes = RandomNumberGenerator.GetBytes(16);
            var chars = new char[26];
            for (var i = 0; i < chars.Length; i++) {
                chars[i] = Alphabet[bytes[i % bytes.Length] % 32];
            }

            return $"<{DateTimeOffset.UtcNow:yyyyMMddHHmmss}.{new string(chars)}@{host}>";
        }
    }
}
