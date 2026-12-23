using UsenetDesk.Tui.App;
using UsenetDesk.Tui.Rendering;
using UsenetDesk.Tui.Terminal;

namespace UsenetDesk.Tui.Views {
    /// <summary>A scrolling list with a highlighted row. Subclasses decide what a row looks like and what the other keys do.</summary>
    public abstract class ListView<T> : View {
        private int _top;

        protected IReadOnlyList<T> Items { get; set; } = [];

        protected int Selected { get; set; }

        protected string EmptyMessage { get; set; } = "Nothing here yet.";

        protected T? Current => Selected >= 0 && Selected < Items.Count ? Items[Selected] : default;

        protected abstract string RowText(T item, int width);

        protected virtual Style RowStyle(T item, TuiPalette palette) {
            return palette.Normal;
        }

        public override void Draw(Canvas canvas, TuiPalette palette) {
            if (Items.Count == 0) {
                canvas.Text(2, 1, EmptyMessage, palette.Muted);
                return;
            }

            Selected = Math.Clamp(Selected, 0, Items.Count - 1);
            if (Selected < _top) {
                _top = Selected;
            } else if (Selected >= _top + canvas.Height) {
                _top = Selected - canvas.Height + 1;
            }

            for (var row = 0; row < canvas.Height && _top + row < Items.Count; row++) {
                var item = Items[_top + row];
                var style = _top + row == Selected ? palette.Selected : RowStyle(item, palette);
                canvas.Fit(0, row, canvas.Width, RowText(item, canvas.Width), style);
            }
        }

        /// <summary>Handles movement keys. Returns true when the key was one of them.</summary>
        protected bool Navigate(Key key, int pageSize = 10) {
            switch (key.Code) {
                case KeyCode.Up:
                    Selected--;
                    break;
                case KeyCode.Down:
                    Selected++;
                    break;
                case KeyCode.PageUp:
                    Selected -= pageSize;
                    break;
                case KeyCode.PageDown:
                    Selected += pageSize;
                    break;
                case KeyCode.Home:
                    Selected = 0;
                    break;
                case KeyCode.End:
                    Selected = Items.Count - 1;
                    break;
                default:
                    if (key.Is('k')) {
                        Selected--;
                    } else if (key.Is('j')) {
                        Selected++;
                    } else if (key.Is('g')) {
                        Selected = 0;
                    } else if (key.Is('G')) {
                        Selected = Items.Count - 1;
                    } else {
                        return false;
                    }

                    break;
            }

            Selected = Math.Clamp(Selected, 0, Math.Max(0, Items.Count - 1));
            return true;
        }
    }
}
