namespace UsenetDesk.Architecture.Tests {
    public sealed class DependencyRulesTests {
        [Fact]
        public void EverySourceProjectIsInTheDependencyGraph() {
            foreach (var project in ProjectFiles.SourceProjects()) {
                var name = Path.GetFileNameWithoutExtension(project);
                Assert.True(DependencyGraph.Allowed.ContainsKey(name), $"{name} is not listed in the dependency graph (docs/architecture.md).");
            }
        }

        [Fact]
        public void ProjectsOnlyReferenceWhatTheGraphAllows() {
            foreach (var project in ProjectFiles.SourceProjects()) {
                var name = Path.GetFileNameWithoutExtension(project);
                var allowed = DependencyGraph.Allowed[name];
                foreach (var reference in ProjectFiles.References(project)) {
                    Assert.True(allowed.Contains(reference), $"{name} must not reference {reference}.");
                }
            }
        }

        [Fact]
        public void FrontEndsNeverReachTheDatabaseOrNetwork() {
            string[] frontEnds = ["UsenetDesk.UI", "UsenetDesk.Tui", "UsenetDesk.Tray"];
            string[] forbidden = ["UsenetDesk.Data", "UsenetDesk.Data.Sqlite", "UsenetDesk.Nntp", "UsenetDesk.Newznab", "UsenetDesk.Downloads", "UsenetDesk.Daemon"];

            foreach (var frontEnd in frontEnds) {
                Assert.DoesNotContain(frontEnd, DependencyGraph.Allowed.Where(pair => pair.Value.Intersect(forbidden).Any()).Select(pair => pair.Key));
            }
        }

        [Fact]
        public void TheGraphHasNoCycles() {
            foreach (var start in DependencyGraph.Allowed.Keys) {
                var seen = new HashSet<string>();
                var pending = new Stack<string>(DependencyGraph.Allowed[start]);
                while (pending.Count > 0) {
                    var current = pending.Pop();
                    Assert.NotEqual(start, current);
                    if (seen.Add(current)) {
                        foreach (var next in DependencyGraph.Allowed[current]) {
                            pending.Push(next);
                        }
                    }
                }
            }
        }
    }
}
