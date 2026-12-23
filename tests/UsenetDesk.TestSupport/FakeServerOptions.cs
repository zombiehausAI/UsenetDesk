namespace UsenetDesk.TestSupport {
    /// <summary>How the fake server behaves. Defaults describe a normal server that allows posting.</summary>
    public sealed class FakeServerOptions {
        public int GreetingCode { get; set; } = 200;

        public string[]? Capabilities { get; set; } = ["VERSION 2", "READER", "OVER", "POST"];

        public string? RequiredUser { get; set; }

        public string? RequiredPassword { get; set; }

        /// <summary>When true, OVER is answered 500 so the client must fall back to XOVER.</summary>
        public bool OnlyXover { get; set; }

        /// <summary>Answer POST with this code (e.g. 440) instead of 340.</summary>
        public int? RefusePostWith { get; set; }

        /// <summary>Answer the finished post with 441 instead of 240.</summary>
        public bool FailPostAfterSending { get; set; }

        public string GroupName { get; set; } = "test.group";

        public string GroupStatus { get; set; } = "y";

        public List<FakeArticle> Articles { get; } = [];
    }
}
