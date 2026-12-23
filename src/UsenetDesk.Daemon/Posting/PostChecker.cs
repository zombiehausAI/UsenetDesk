using UsenetDesk.Core.Api;
using UsenetDesk.Core.Groups;
using UsenetDesk.Core.Posting;
using UsenetDesk.Core.Servers;
using UsenetDesk.Daemon.Groups;
using UsenetDesk.Nntp.Connections;

namespace UsenetDesk.Daemon.Posting {
    /// <summary>The checks run before every send: the content, the identity, the server's posting permission, and each group's status on that server.</summary>
    public static class PostChecker {
        private const int CrosspostWarningLimit = 5;

        public static async Task<IReadOnlyList<PostCheckDto>> CheckAsync(Draft draft, Identity? identity, Server? server, NntpConnection? connection, CancellationToken cancellationToken) {
            var checks = new List<PostCheckDto>();
            CheckContent(draft, identity, checks);
            if (server is null) {
                checks.Add(Error("No server can post. Open Settings and turn on posting for a server."));
                return checks;
            }

            CheckServer(server, checks);
            if (connection is not null) {
                await CheckGroupsAsync(draft, server, connection, checks, cancellationToken);
            }

            return checks;
        }

        private static void CheckContent(Draft draft, Identity? identity, List<PostCheckDto> checks) {
            if (identity is null) {
                checks.Add(Error("Add a posting identity (your name and email address) in Settings first."));
            } else if (!identity.Email.Contains('@', StringComparison.Ordinal) || identity.Email.Any(char.IsWhiteSpace)) {
                checks.Add(Error("The email address in your posting identity does not look right."));
            }

            if (string.IsNullOrWhiteSpace(draft.Subject)) {
                checks.Add(Error("Add a subject."));
            }

            if (string.IsNullOrWhiteSpace(draft.Body)) {
                checks.Add(Error("The message is empty."));
            }

            var groups = ArticleComposer.SplitGroups(draft.Newsgroups);
            if (groups.Count == 0) {
                checks.Add(Error("Choose a newsgroup to post to."));
            }

            foreach (var group in groups.Where(group => !IsValidName(group))) {
                checks.Add(Error($"\"{group}\" is not a valid newsgroup name."));
            }

            if (groups.Count > CrosspostWarningLimit) {
                checks.Add(new PostCheckDto(PostSeverity.Warning, $"This goes to {groups.Count} groups. Posting to many groups at once is usually unwelcome."));
            }

            if (draft.Body.Length > 1_000_000) {
                checks.Add(new PostCheckDto(PostSeverity.Warning, "This message is very large. Text groups are not meant for big attachments."));
            }
        }

        private static void CheckServer(Server server, List<PostCheckDto> checks) {
            if (server.PostingMode == PostingMode.Disabled) {
                checks.Add(Error($"Posting is turned off for {server.Name} in Settings."));
            } else if (!server.Enabled) {
                checks.Add(Error($"{server.Name} is switched off."));
            } else if (server.PostingMode == PostingMode.Enabled && server.PostingCapability == PostingCapability.Prohibited) {
                checks.Add(new PostCheckDto(PostSeverity.Warning, $"{server.Name} reported that posting is not allowed ({server.PostingReport}). You have forced posting on, so we will try."));
            } else if (!server.CanPost) {
                checks.Add(Error($"{server.Name} does not allow posting on your account. {server.PostingReport}".Trim()));
            }
        }

        private static async Task CheckGroupsAsync(Draft draft, Server server, NntpConnection connection, List<PostCheckDto> checks, CancellationToken cancellationToken) {
            foreach (var group in ArticleComposer.SplitGroups(draft.Newsgroups).Where(IsValidName)) {
                var listed = await connection.ListActiveAsync(group, cancellationToken);
                if (listed.Count == 0) {
                    checks.Add(Error($"{server.Name} does not carry {group}. Choose another server, or another group."));
                    continue;
                }

                switch (listed[0].Status) {
                    case PostingStatus.NotAllowed:
                        checks.Add(Error($"{group} does not allow posting."));
                        break;
                    case PostingStatus.Moderated:
                        checks.Add(new PostCheckDto(PostSeverity.Warning, $"{group} is moderated: your post goes to a moderator first, and may not appear right away."));
                        break;
                    default:
                        break;
                }
            }
        }

        private static bool IsValidName(string name) {
            try {
                GroupNameRules.RequireName(name);
                return true;
            } catch (ArgumentException) {
                return false;
            }
        }

        private static PostCheckDto Error(string message) {
            return new PostCheckDto(PostSeverity.Error, message);
        }
    }
}
