using UsenetDesk.Core.Groups;
using UsenetDesk.Core.Retention;

namespace UsenetDesk.Core.Tests {
    public sealed class RetentionPeriodTests {
        private static readonly DateTimeOffset Now = new(2026, 3, 31, 12, 0, 0, TimeSpan.Zero);

        [Theory]
        [InlineData(10, RetentionUnit.Days, "2026-03-21")]
        [InlineData(2, RetentionUnit.Weeks, "2026-03-17")]
        [InlineData(1, RetentionUnit.Months, "2026-02-28")]
        [InlineData(2, RetentionUnit.Years, "2024-03-31")]
        public void CutoffCountsBackFromNow(int amount, RetentionUnit unit, string expectedDate) {
            var cutoff = new RetentionPeriod(amount, unit).CutoffFrom(Now);

            Assert.Equal(DateTimeOffset.Parse(expectedDate + "T12:00:00+00:00"), cutoff);
        }

        [Fact]
        public void HugePeriodsClampInsteadOfFailing() {
            Assert.Equal(DateTimeOffset.MinValue, new RetentionPeriod(10000, RetentionUnit.Years).CutoffFrom(Now));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-5)]
        [InlineData(10001)]
        public void OutOfRangeAmountsAreRejected(int amount) {
            Assert.Throws<ArgumentOutOfRangeException>(() => new RetentionPeriod(amount, RetentionUnit.Days).CutoffFrom(Now));
        }

        [Theory]
        [InlineData(1, RetentionUnit.Days, "1 day")]
        [InlineData(30, RetentionUnit.Days, "30 days")]
        [InlineData(6, RetentionUnit.Months, "6 months")]
        public void TextIsPlainLanguage(int amount, RetentionUnit unit, string expected) {
            Assert.Equal(expected, new RetentionPeriod(amount, unit).ToString());
        }

        [Fact]
        public void GroupOverrideWinsOverTheDefault() {
            var group = new Newsgroup { Retention = new RetentionPeriod(1, RetentionUnit.Years) };

            Assert.Equal(new RetentionPeriod(1, RetentionUnit.Years), RetentionResolver.For(group, RetentionPeriod.Default));
            Assert.Equal(RetentionPeriod.Default, RetentionResolver.For(new Newsgroup(), RetentionPeriod.Default));
        }
    }
}
