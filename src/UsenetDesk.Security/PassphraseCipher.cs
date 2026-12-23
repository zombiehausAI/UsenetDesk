using System.Security.Cryptography;
using System.Text;
using UsenetDesk.Core.Secrets;

namespace UsenetDesk.Security {
    /// <summary>
    /// Encrypts bytes with a user passphrase (Argon2id key, AES-256-GCM). Used to wrap the master key and to
    /// re-encrypt secrets in configuration exports, because the local master key never leaves the machine.
    /// </summary>
    public static class PassphraseCipher {
        private const int NonceSize = 12;
        private const int TagSize = 16;

        public static string Seal(byte[] plaintext, string passphrase, Argon2Parameters? parameters = null) {
            var cost = parameters ?? Argon2Parameters.Default;
            var salt = RandomNumberGenerator.GetBytes(Argon2Kdf.SaltSize);
            var nonce = RandomNumberGenerator.GetBytes(NonceSize);
            var cipher = new byte[plaintext.Length];
            var tag = new byte[TagSize];
            var parameterText = SealedFormat.ParametersToText(cost);
            var key = Argon2Kdf.DeriveKey(passphrase, salt, cost);
            try {
                using var aes = new AesGcm(key, TagSize);
                aes.Encrypt(nonce, plaintext, cipher, tag, Header(parameterText));
            } finally {
                Array.Clear(key);
            }

            return SealedFormat.Join(SealedFormat.PassphraseTag, parameterText, Convert.ToBase64String(salt), Convert.ToBase64String(nonce), Convert.ToBase64String(cipher), Convert.ToBase64String(tag));
        }

        public static byte[] Open(string sealedValue, string passphrase) {
            var fields = SealedFormat.Split(sealedValue, SealedFormat.PassphraseTag, 6);
            var cost = SealedFormat.ParametersFromText(fields[1]);
            var salt = SealedFormat.FromBase64(fields[2]);
            var nonce = SealedFormat.FromBase64(fields[3]);
            var cipher = SealedFormat.FromBase64(fields[4]);
            var tag = SealedFormat.FromBase64(fields[5]);
            if (nonce.Length != NonceSize || tag.Length != TagSize || salt.Length != Argon2Kdf.SaltSize) {
                throw new SecretException("The protected data is damaged.");
            }

            var key = Argon2Kdf.DeriveKey(passphrase, salt, cost);
            var plaintext = new byte[cipher.Length];
            try {
                using var aes = new AesGcm(key, TagSize);
                aes.Decrypt(nonce, cipher, tag, plaintext, Header(fields[1]));
                return plaintext;
            } catch (CryptographicException ex) {
                Array.Clear(plaintext);
                throw new SecretException("The passphrase is wrong, or the data is damaged.", ex);
            } finally {
                Array.Clear(key);
            }
        }

        public static string SealText(string plaintext, string passphrase, Argon2Parameters? parameters = null) {
            var data = Encoding.UTF8.GetBytes(plaintext);
            try {
                return Seal(data, passphrase, parameters);
            } finally {
                Array.Clear(data);
            }
        }

        public static string OpenText(string sealedValue, string passphrase) {
            var data = Open(sealedValue, passphrase);
            try {
                return Encoding.UTF8.GetString(data);
            } finally {
                Array.Clear(data);
            }
        }

        private static byte[] Header(string parameterText) {
            return Encoding.UTF8.GetBytes(SealedFormat.PassphraseTag + "$" + parameterText);
        }
    }
}
