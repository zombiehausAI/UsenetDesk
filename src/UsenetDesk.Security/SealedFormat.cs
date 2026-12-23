using UsenetDesk.Core.Secrets;
using System.Globalization;

namespace UsenetDesk.Security {
    /// <summary>Text envelope for encrypted values: a version tag followed by '$'-separated base64 or parameter fields.</summary>
    internal static class SealedFormat {
        public const string SecretTag = "ud1";
        public const string PassphraseTag = "ud1p";

        public static string Join(params string[] fields) {
            return string.Join('$', fields);
        }

        public static string[] Split(string value, string expectedTag, int fieldCount) {
            var fields = value.Split('$');
            if (fields.Length != fieldCount || fields[0] != expectedTag) {
                throw new SecretException("The protected value is not in a format this version understands.");
            }

            return fields;
        }

        public static byte[] FromBase64(string field) {
            try {
                return Convert.FromBase64String(field);
            } catch (FormatException ex) {
                throw new SecretException("The protected value is damaged.", ex);
            }
        }

        public static string ParametersToText(Argon2Parameters parameters) {
            return string.Create(CultureInfo.InvariantCulture, $"m={parameters.MemoryKiB},t={parameters.Iterations},p={parameters.Parallelism}");
        }

        public static Argon2Parameters ParametersFromText(string text) {
            var parts = text.Split(',');
            if (parts.Length != 3 || !parts[0].StartsWith("m=", StringComparison.Ordinal) || !parts[1].StartsWith("t=", StringComparison.Ordinal) || !parts[2].StartsWith("p=", StringComparison.Ordinal)) {
                throw new SecretException("The protected value is damaged.");
            }

            if (!int.TryParse(parts[0].AsSpan(2), NumberStyles.None, CultureInfo.InvariantCulture, out var memory) ||
                !int.TryParse(parts[1].AsSpan(2), NumberStyles.None, CultureInfo.InvariantCulture, out var iterations) ||
                !int.TryParse(parts[2].AsSpan(2), NumberStyles.None, CultureInfo.InvariantCulture, out var parallelism)) {
                throw new SecretException("The protected value is damaged.");
            }

            var parameters = new Argon2Parameters(memory, iterations, parallelism);
            parameters.Validate();
            return parameters;
        }
    }
}
