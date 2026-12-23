namespace UsenetDesk.Core.Threading {
    /// <summary>A message in a thread tree. Message is null for a placeholder: a parent we never received but others refer to.</summary>
    public sealed class ThreadNode {
        public ThreadInput? Message { get; set; }

        public List<ThreadNode> Children { get; } = [];

        /// <summary>The newest date in this node's subtree, used to order threads.</summary>
        public DateTimeOffset LatestDate {
            get {
                var latest = Message?.Date ?? DateTimeOffset.MinValue;
                foreach (var child in Children) {
                    var childLatest = child.LatestDate;
                    if (childLatest > latest) {
                        latest = childLatest;
                    }
                }

                return latest;
            }
        }

        public int Count => (Message is null ? 0 : 1) + Children.Sum(child => child.Count);
    }
}
