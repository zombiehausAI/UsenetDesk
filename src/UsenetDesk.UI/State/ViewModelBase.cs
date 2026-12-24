namespace UsenetDesk.UI.State {
    public abstract class ViewModelBase {
        /// <summary>Raised after any change, so the page redraws.</summary>
        public event Action? Changed;

        protected void Notify() {
            Changed?.Invoke();
        }
    }
}
