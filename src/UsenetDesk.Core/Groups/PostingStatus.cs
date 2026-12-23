namespace UsenetDesk.Core.Groups {
    /// <summary>A group's status from LIST ACTIVE.</summary>
    public enum PostingStatus {
        Unknown = 0,
        /// <summary>"y": posting allowed.</summary>
        Allowed = 1,
        /// <summary>"n": no posting.</summary>
        NotAllowed = 2,
        /// <summary>"m": moderated, posts go to a moderator.</summary>
        Moderated = 3,
    }
}
