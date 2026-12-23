namespace UsenetDesk.Daemon.Posting {
    public static class ReferencesBuilder {
        private const int MaxLength = 900;

        /// <summary>The References for a reply: the parent's list plus the parent itself. If too long, drop from the middle, keeping the thread's first message.</summary>
        public static IReadOnlyList<string> ForReply(string parentReferences, string parentMessageId) {
            var ids = parentReferences.Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(id => id != parentMessageId).ToList();
            ids.Add(parentMessageId);
            while (ids.Sum(id => id.Length + 1) > MaxLength && ids.Count > 3) {
                ids.RemoveAt(1);
            }

            return ids;
        }

        public static string ReplySubject(string subject) {
            var trimmed = subject.Trim();
            return trimmed.StartsWith("Re:", StringComparison.OrdinalIgnoreCase) ? trimmed : "Re: " + trimmed;
        }
    }
}
