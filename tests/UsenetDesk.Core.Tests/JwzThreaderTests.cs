using UsenetDesk.Core.Threading;

namespace UsenetDesk.Core.Tests {
    public sealed class JwzThreaderTests {
        private static readonly DateTimeOffset Start = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);

        private static ThreadInput Msg(string id, string subject, int hour, params string[] references) {
            return new ThreadInput(Guid.CreateVersion7(), id, references, subject, Start.AddHours(hour));
        }

        private static List<string> Ids(ThreadNode node) {
            var ids = new List<string>();
            if (node.Message is not null) {
                ids.Add(node.Message.MessageId);
            }

            foreach (var child in node.Children) {
                ids.AddRange(Ids(child));
            }

            return ids;
        }

        [Fact]
        public void RepliesNestUnderTheirParents() {
            var threads = JwzThreader.Build([
                Msg("<a>", "Topic", 1),
                Msg("<b>", "Re: Topic", 2, "<a>"),
                Msg("<c>", "Re: Topic", 3, "<a>", "<b>"),
            ]);

            var root = Assert.Single(threads);
            Assert.Equal("<a>", root.Message!.MessageId);
            var reply = Assert.Single(root.Children);
            Assert.Equal("<b>", reply.Message!.MessageId);
            Assert.Equal("<c>", Assert.Single(reply.Children).Message!.MessageId);
        }

        [Fact]
        public void OrderOfArrivalDoesNotMatter() {
            var threads = JwzThreader.Build([
                Msg("<c>", "Re: Topic", 3, "<a>", "<b>"),
                Msg("<b>", "Re: Topic", 2, "<a>"),
                Msg("<a>", "Topic", 1),
            ]);

            Assert.Equal(["<a>", "<b>", "<c>"], Ids(Assert.Single(threads)));
        }

        [Fact]
        public void MissingParentLeavesAPlaceholderWhenTwoRepliesShareIt() {
            var threads = JwzThreader.Build([
                Msg("<b>", "Re: Lost", 2, "<gone>"),
                Msg("<c>", "Re: Lost", 3, "<gone>"),
            ]);

            var root = Assert.Single(threads);
            Assert.Null(root.Message);
            Assert.Equal(2, root.Children.Count);
            Assert.Equal(2, root.Count);
        }

        [Fact]
        public void SingleReplyToAMissingParentBecomesARoot() {
            var threads = JwzThreader.Build([Msg("<b>", "Re: Lost", 2, "<gone>")]);

            Assert.Equal("<b>", Assert.Single(threads).Message!.MessageId);
        }

        [Fact]
        public void StrayRepliesJoinTheThreadBySubject() {
            var threads = JwzThreader.Build([
                Msg("<a>", "Linux question", 1),
                Msg("<b>", "Re: Linux question", 2),
            ]);

            var root = Assert.Single(threads);
            Assert.Equal("<a>", root.Message!.MessageId);
            Assert.Equal("<b>", Assert.Single(root.Children).Message!.MessageId);
        }

        [Fact]
        public void UnrelatedSubjectsStaySeparateAndNewestThreadComesFirst() {
            var threads = JwzThreader.Build([
                Msg("<a>", "Old thread", 1),
                Msg("<b>", "New thread", 5),
                Msg("<c>", "Re: Old thread", 9, "<a>"),
            ]);

            Assert.Equal(2, threads.Count);
            Assert.Equal("<a>", threads[0].Message!.MessageId);
            Assert.Equal("<b>", threads[1].Message!.MessageId);
        }

        [Fact]
        public void ReferenceLoopsDoNotHangOrLoseMessages() {
            var threads = JwzThreader.Build([
                Msg("<a>", "Loop", 1, "<b>"),
                Msg("<b>", "Loop", 2, "<a>"),
            ]);

            Assert.Equal(2, threads.Sum(thread => thread.Count));
        }

        [Fact]
        public void SelfReferenceIsIgnored() {
            var threads = JwzThreader.Build([Msg("<a>", "Me", 1, "<a>")]);

            Assert.Equal("<a>", Assert.Single(threads).Message!.MessageId);
        }

        [Fact]
        public void DuplicateMessageIdsKeepBothMessages() {
            var threads = JwzThreader.Build([Msg("<a>", "Dup", 1), Msg("<a>", "Dup other", 2)]);

            Assert.Equal(2, threads.Sum(thread => thread.Count));
        }

        [Theory]
        [InlineData("Re: Hello", "Hello")]
        [InlineData("RE: Re: Hello", "Hello")]
        [InlineData("Aw: Hello", "Hello")]
        [InlineData("Re[2]: Hello", "Hello")]
        [InlineData("Hello", "Hello")]
        [InlineData("Re: ", "")]
        public void ReplyPrefixesAreRemoved(string subject, string expected) {
            Assert.Equal(expected, JwzThreader.NormalizeSubject(subject));
        }

        [Fact]
        public void EveryMessageAppearsExactlyOnceInALargeMixedSet() {
            var messages = new List<ThreadInput>();
            for (var i = 0; i < 300; i++) {
                var references = i % 3 == 0 ? Array.Empty<string>() : new[] { $"<m{i - (i % 3)}>" };
                messages.Add(Msg($"<m{i}>", i % 3 == 0 ? $"Topic {i}" : $"Re: Topic {i - (i % 3)}", i, references));
            }

            var threads = JwzThreader.Build(messages);

            Assert.Equal(300, threads.Sum(thread => thread.Count));
            Assert.Equal(300, threads.SelectMany(Ids).Distinct().Count());
        }
    }
}
