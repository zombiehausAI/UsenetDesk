using Microsoft.AspNetCore.Components;
using UsenetDesk.UI.State;

namespace UsenetDesk.UI.Components {
    /// <summary>A component that redraws whenever the view models it watches change.</summary>
    public abstract class WatchingComponent : ComponentBase, IDisposable {
        private readonly List<ViewModelBase> _watched = [];

        protected void Watch(ViewModelBase model) {
            model.Changed += Refresh;
            _watched.Add(model);
        }

        public void Dispose() {
            foreach (var model in _watched) {
                model.Changed -= Refresh;
            }

            Closed();
            GC.SuppressFinalize(this);
        }

        /// <summary>Called when the component goes away, after it stops watching.</summary>
        protected virtual void Closed() {
        }

        private void Refresh() {
            _ = InvokeAsync(StateHasChanged);
        }
    }
}
