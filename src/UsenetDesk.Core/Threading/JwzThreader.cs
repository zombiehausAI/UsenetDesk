using System.Text.RegularExpressions;

namespace UsenetDesk.Core.Threading {
    /// <summary>
    /// Threads messages with Jamie Zawinski's algorithm: link by the References header, drop empty
    /// placeholders where safe, then join stray roots whose subjects match ("Re: x" under "x").
    /// </summary>
    public static partial class JwzThreader {
        [GeneratedRegex(@"^\s*((re|aw|sv|fw|fwd)(\[\d+\])?\s*:\s*)+", RegexOptions.IgnoreCase, matchTimeoutMilliseconds: 1000)]
        private static partial Regex ReplyPrefix();

        public static IReadOnlyList<ThreadNode> Build(IEnumerable<ThreadInput> messages) {
            var table = new Dictionary<string, Container>(StringComparer.Ordinal);
            var anonymous = new List<Container>();

            foreach (var message in messages) {
                var container = ContainerFor(table, message.MessageId);
                if (container.Message is not null) {
                    anonymous.Add(new Container { Message = message });
                    continue;
                }

                container.Message = message;
                Link(table, container, message);
            }

            var roots = table.Values.Where(container => container.Parent is null).Concat(anonymous).ToList();
            var pruned = new List<Container>();
            foreach (var root in roots) {
                pruned.AddRange(Prune(root));
            }

            var grouped = GroupBySubject(pruned);
            return grouped.OrderByDescending(Latest).Select(ToNode).ToList();
        }

        public static string NormalizeSubject(string subject) {
            return ReplyPrefix().Replace(subject, string.Empty).Trim();
        }

        private static Container ContainerFor(Dictionary<string, Container> table, string messageId) {
            if (!table.TryGetValue(messageId, out var container)) {
                container = new Container();
                table[messageId] = container;
            }

            return container;
        }

        private static void Link(Dictionary<string, Container> table, Container self, ThreadInput message) {
            Container? previous = null;
            foreach (var reference in message.References.Where(reference => reference != message.MessageId)) {
                var current = ContainerFor(table, reference);
                if (previous is not null && current.Parent is null && !IsAncestor(current, previous)) {
                    previous.Children.Add(current);
                    current.Parent = previous;
                }

                previous = current;
            }

            if (previous is not null && !IsAncestor(self, previous)) {
                self.Parent?.Children.Remove(self);
                self.Parent = previous;
                previous.Children.Add(self);
            }
        }

        private static bool IsAncestor(Container possibleAncestor, Container node) {
            for (var current = node; current is not null; current = current.Parent) {
                if (ReferenceEquals(current, possibleAncestor)) {
                    return true;
                }
            }

            return false;
        }

        private static List<Container> Prune(Container container) {
            var kept = new List<Container>();
            foreach (var child in container.Children.ToList()) {
                kept.AddRange(Prune(child));
            }

            container.Children.Clear();
            foreach (var child in kept) {
                child.Parent = container;
                container.Children.Add(child);
            }

            if (container.Message is not null) {
                return [container];
            }

            if (container.Children.Count == 0) {
                return [];
            }

            if (container.Parent is null && container.Children.Count > 1) {
                return [container];
            }

            foreach (var child in container.Children) {
                child.Parent = container.Parent;
            }

            return container.Children;
        }

        private static List<Container> GroupBySubject(List<Container> roots) {
            var bySubject = new Dictionary<string, Container>(StringComparer.OrdinalIgnoreCase);
            var result = new List<Container>();
            foreach (var root in roots.OrderBy(Latest)) {
                var subject = NormalizeSubject(SubjectOf(root));
                if (subject.Length == 0) {
                    result.Add(root);
                    continue;
                }

                if (!bySubject.TryGetValue(subject, out var existing)) {
                    bySubject[subject] = root;
                    result.Add(root);
                    continue;
                }

                var rootIsReply = IsReply(SubjectOf(root));
                var existingIsReply = IsReply(SubjectOf(existing));
                if (existing.Message is not null && root.Message is not null && rootIsReply && !existingIsReply) {
                    existing.Children.Add(root);
                    root.Parent = existing;
                } else if (existing.Message is not null && root.Message is not null && existingIsReply && !rootIsReply) {
                    root.Children.Add(existing);
                    existing.Parent = root;
                    result.Remove(existing);
                    result.Add(root);
                    bySubject[subject] = root;
                } else {
                    result.Add(root);
                }
            }

            return result;
        }

        private static bool IsReply(string subject) {
            return ReplyPrefix().IsMatch(subject);
        }

        private static string SubjectOf(Container container) {
            if (container.Message is not null) {
                return container.Message.Subject;
            }

            return container.Children.Select(SubjectOf).FirstOrDefault(subject => subject.Length > 0) ?? string.Empty;
        }

        private static DateTimeOffset Latest(Container container) {
            var latest = container.Message?.Date ?? DateTimeOffset.MinValue;
            foreach (var child in container.Children) {
                var childLatest = Latest(child);
                if (childLatest > latest) {
                    latest = childLatest;
                }
            }

            return latest;
        }

        private static ThreadNode ToNode(Container container) {
            var node = new ThreadNode { Message = container.Message };
            foreach (var child in container.Children.OrderBy(Latest)) {
                node.Children.Add(ToNode(child));
            }

            return node;
        }

        private sealed class Container {
            public ThreadInput? Message { get; set; }

            public Container? Parent { get; set; }

            public List<Container> Children { get; } = [];
        }
    }
}
