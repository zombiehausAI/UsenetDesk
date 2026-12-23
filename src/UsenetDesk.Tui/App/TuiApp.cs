using UsenetDesk.Client;
using UsenetDesk.Tui.Backend;
using UsenetDesk.Tui.Rendering;
using UsenetDesk.Tui.Terminal;

namespace UsenetDesk.Tui.App {
    public sealed class TuiApp : ITuiHost {
        private readonly ITerminal _terminal;
        private readonly Stack<View> _views = new();
        private readonly Style _blank;
        private string _status = string.Empty;
        private bool _statusIsError;
        private bool _quit;
        private View? _justShown;

        public TuiApp(ITerminal terminal, ITuiBackend backend, IExternalTools tools, TuiPalette palette, string cacheDirectory) {
            _terminal = terminal;
            Backend = backend;
            Tools = tools;
            Palette = palette;
            CacheDirectory = cacheDirectory;
            _blank = palette.Normal;
        }

        public ITuiBackend Backend { get; }

        public IExternalTools Tools { get; }

        public TuiPalette Palette { get; }

        public string CacheDirectory { get; }

        public void Push(View view) {
            _views.Push(view);
            _justShown = view;
        }

        public void Pop() {
            if (_views.Count > 0) {
                _views.Pop();
            }

            if (_views.Count == 0) {
                _quit = true;
            } else {
                _justShown = _views.Peek();
            }
        }

        public void Quit() {
            _quit = true;
        }

        public void ShowInfo(string message) {
            _status = message;
            _statusIsError = false;
        }

        public void ShowError(string message) {
            _status = message;
            _statusIsError = true;
        }

        public async Task<bool> RunAsync(string message, Func<CancellationToken, Task> work) {
            ShowInfo(message);
            Draw();
            try {
                await work(CancellationToken.None);
                if (_status == message) {
                    _status = string.Empty;
                }

                return true;
            } catch (DaemonApiException ex) {
                ShowError(ex.Problem.Detail);
            } catch (DaemonUnavailableException ex) {
                ShowError(ex.Message);
            } catch (HttpRequestException ex) {
                ShowError($"Could not reach the background service: {ex.Message}");
            } catch (TaskCanceledException) {
                ShowError("That took too long and was stopped. Try again.");
            }

            return false;
        }

        public Task SuspendAsync(Func<Task> action) {
            return _terminal.SuspendAsync(action);
        }

        public async Task LoopAsync(View first, CancellationToken cancellationToken) {
            Push(first);
            while (!_quit) {
                await ShowPendingAsync();
                if (_quit) {
                    break;
                }

                Draw();
                var key = await _terminal.ReadKeyAsync(cancellationToken);
                if (key is null) {
                    break;
                }

                if (key.Value is { Ctrl: true, Code: KeyCode.Character } && key.Value.Text == "c") {
                    break;
                }

                if (_views.Count > 0) {
                    await RunAsync("Working…", _ => _views.Peek().HandleKeyAsync(key.Value, this));
                }
            }
        }

        private async Task ShowPendingAsync() {
            while (_justShown is { } view && !_quit) {
                _justShown = null;
                var (status, isError) = (_status, _statusIsError);
                if (await RunAsync("Loading…", _ => view.ShownAsync(this))) {
                    // A message the previous view left (such as "Draft kept") must survive the reload.
                    (_status, _statusIsError) = (status, isError);
                }
            }
        }

        private void Draw() {
            var buffer = new ScreenBuffer(_terminal.Width, _terminal.Height, _blank);
            var screen = new Canvas(buffer, 0, 0, buffer.Width, buffer.Height);
            if (_views.Count > 0 && buffer.Height >= 4) {
                var view = _views.Peek();
                screen.Fit(0, 0, screen.Width, $" UsenetDesk · {view.Title}", Palette.Bar);
                view.Draw(screen.Sub(0, 1, screen.Width, screen.Height - 3), Palette);
                screen.Fit(0, screen.Height - 2, screen.Width, " " + view.Hints, Palette.Muted);
                screen.Fit(0, screen.Height - 1, screen.Width, " " + _status, _statusIsError ? Palette.Error : Palette.Success);
            }

            _terminal.Present(buffer);
        }
    }
}
