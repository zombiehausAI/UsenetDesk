using UsenetDesk.Core.Secrets;

namespace UsenetDesk.Security.Tests {
    public sealed class PassphraseCipherTests {
        [Fact]
        public void TextRoundTrips() {
            var sealedValue = PassphraseCipher.SealText("api-key-123", "correct horse", TestCost.Fast);

            Assert.Equal("api-key-123", PassphraseCipher.OpenText(sealedValue, "correct horse"));
        }

        [Fact]
        public void WrongPassphraseIsRejected() {
            var sealedValue = PassphraseCipher.SealText("api-key-123", "correct horse", TestCost.Fast);

            Assert.Throws<SecretException>(() => PassphraseCipher.OpenText(sealedValue, "battery staple"));
        }

        [Fact]
        public void CostSettingsTravelWithTheValue() {
            var sealedValue = PassphraseCipher.SealText("x", "pw", new Argon2Parameters(128, 2, 1));

            Assert.Contains("m=128,t=2,p=1", sealedValue, StringComparison.Ordinal);
            Assert.Equal("x", PassphraseCipher.OpenText(sealedValue, "pw"));
        }

        [Fact]
        public void TamperedCostSettingsAreRejected() {
            var sealedValue = PassphraseCipher.SealText("x", "pw", TestCost.Fast);
            var changed = sealedValue.Replace("m=64,t=1,p=1", "m=65,t=1,p=1", StringComparison.Ordinal);

            Assert.Throws<SecretException>(() => PassphraseCipher.OpenText(changed, "pw"));
        }

        [Theory]
        [InlineData("ud1p$m=99999999,t=3,p=4$AAAA$AAAA$AAAA$AAAA")]
        [InlineData("ud1p$m=64,t=0,p=1$AAAA$AAAA$AAAA$AAAA")]
        [InlineData("ud1p$garbage$AAAA$AAAA$AAAA$AAAA")]
        [InlineData("nonsense")]
        public void UnsafeOrMalformedValuesAreRejected(string value) {
            Assert.Throws<SecretException>(() => PassphraseCipher.OpenText(value, "pw"));
        }
    }
}
