using UsenetDesk.Core.Retention;

namespace UsenetDesk.Core.Groups {
    public sealed class Newsgroup {
        public Guid Id { get; set; } = Guid.CreateVersion7();

        public string Name { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public bool Subscribed { get; set; }

        public GroupSection Section { get; set; } = GroupSection.Discussions;

        /// <summary>Overrides the global header retention for this group. Null means use the default.</summary>
        public RetentionPeriod? Retention { get; set; }

        /// <summary>Posts to this group go through this server instead of the default posting server. Null means use the default.</summary>
        public Guid? PostingServerId { get; set; }
    }
}
