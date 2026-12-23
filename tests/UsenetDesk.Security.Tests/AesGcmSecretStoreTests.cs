using System.Security.Cryptography;
using UsenetDesk.Core.Secrets;

namespace UsenetDesk.Security.Tests {
    public sealed class AesGcmSecretStoreTests {
        private static AesGcmSecretStore NewStore() {
            return new AesGcmSecretStore(RandomNumberGenerator.GetBytes(32));
        }

        [Fact]
        public void ProtectedValueRoundTrips() {
            using var store = NewStore();

            var sealedValue = store.Protect("p@ss wörd ✓", "server:1:password");

            Assert.Equal("p@ss wörd ✓", store.Unprotect(sealedValue, "server:1:password"));
        }

        [Fact]
        public void ProtectedValueDoesNotContainThePlaintext() {
            using var store = NewStore();

            Assert.DoesNotContain("hunter2", store.Protect("hunter2", "x"), StringComparison.Ordinal);
        }

        [Fact]
        public void SamePlaintextGivesDifferentCiphertexts() {
            using var store = NewStore();

            Assert.NotEqual(store.Protect("same", "ctx"), store.Protect("same", "ctx"));
        }

        [Fact]
        public void WrongContextIsRejected() {
            using var store = NewStore();
            var sealedValue = store.Protect("secret", "server:1:password");

            Assert.Throws<SecretException>(() => store.Unprotect(sealedValue, "server:2:password"));
        }

        [Fact]
        public void WrongKeyIsRejected() {
            using var first = NewStore();
            using var second = NewStore();
            var sealedValue = first.Protect("secret", "ctx");

            Assert.Throws<SecretException>(() => second.Unprotect(sealedValue, "ctx"));
        }

        [Fact]
        public void TamperedValueIsRejected() {
            using var store = NewStore();
            var parts = store.Protect("secret", "ctx").Split('$');
            var cipher = Convert.FromBase64String(parts[2]);
            cipher[0] ^= 0x01;
            parts[2] = Convert.ToBase64String(cipher);

            Assert.Throws<SecretException>(() => store.Unprotect(string.Join('$', parts), "ctx"));
        }

        [Theory]
        [InlineData("not a secret")]
        [InlineData("ud1$AAAA")]
        [InlineData("ud2$AAAA$AAAA$AAAA")]
        [InlineData("ud1$%%%$AAAA$AAAA")]
        public void MalformedValuesAreRejectedWithAFriendlyError(string value) {
            using var store = NewStore();

            Assert.Throws<SecretException>(() => store.Unprotect(value, "ctx"));
        }

        [Fact]
        public void EmptyPlaintextIsAllowed() {
            using var store = NewStore();

            Assert.Equal(string.Empty, store.Unprotect(store.Protect(string.Empty, "ctx"), "ctx"));
        }

        [Fact]
        public void ShortKeyIsRejected() {
            Assert.Throws<ArgumentException>(() => new AesGcmSecretStore(new byte[16]));
        }
    }
}
