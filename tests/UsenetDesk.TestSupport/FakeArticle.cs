namespace UsenetDesk.TestSupport {
    /// <summary>An article the fake server holds: its number, the overview fields and the full text.</summary>
    public sealed record FakeArticle(long Number, string MessageId, string Subject, string From, string Date, string References, string Body) {
        public string Head => $"Message-ID: {MessageId}\r\nSubject: {Subject}\r\nFrom: {From}\r\nDate: {Date}\r\nReferences: {References}\r\nNewsgroups: test.group";

        public string Full => Head + "\r\n\r\n" + Body;

        public string OverviewLine => $"{Number}\t{Subject}\t{From}\t{Date}\t{MessageId}\t{References}\t{Body.Length}\t{Body.Split('\n').Length}";
    }
}
