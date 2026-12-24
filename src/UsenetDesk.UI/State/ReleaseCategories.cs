namespace UsenetDesk.UI.State {
    public static class ReleaseCategories {
        /// <summary>The standard Newznab category numbers each filter stands for.</summary>
        public static IReadOnlyList<int>? Ids(ReleaseCategory category) {
            return category switch {
                ReleaseCategory.Software => [4000],
                ReleaseCategory.Audio => [3000],
                ReleaseCategory.Video => [2000, 5000],
                ReleaseCategory.Books => [7000],
                _ => null,
            };
        }
    }
}
