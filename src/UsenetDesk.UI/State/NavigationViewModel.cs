namespace UsenetDesk.UI.State {
    /// <summary>Which section of the app is showing. The other sections keep their state while hidden.</summary>
    public sealed class NavigationViewModel : ViewModelBase {
        public AppSection Section { get; private set; }

        public void Go(AppSection section) {
            if (Section != section) {
                Section = section;
                Notify();
            }
        }
    }
}
