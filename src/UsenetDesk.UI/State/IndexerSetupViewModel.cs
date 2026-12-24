using UsenetDesk.Client;
using UsenetDesk.Core.Api;

namespace UsenetDesk.UI.State {
    /// <summary>The "add an indexer" form: try the address and key, then save only if they work.</summary>
    public sealed class IndexerSetupViewModel : ViewModelBase {
        private readonly IDeskBackend _backend;

        public IndexerSetupViewModel(IDeskBackend backend) {
            _backend = backend;
        }

        public string Name { get; set; } = "My indexer";

        public string BaseUrl { get; set; } = string.Empty;

        public string ApiKey { get; set; } = string.Empty;

        public bool Busy { get; private set; }

        public string Result { get; private set; } = string.Empty;

        public bool ResultIsGood { get; private set; }

        public async Task<bool> TestAsync() {
            if (Problem() is { } problem) {
                Show(problem, false);
                return false;
            }

            Busy = true;
            Show("Testing the indexer…", true);
            try {
                var result = await _backend.TestIndexerAsync(ToInput(), CancellationToken.None);
                Show(result.Message, result.Ok);
                return result.Ok;
            } catch (Exception ex) when (FailureReader.From(ex) is { } failure) {
                Show(failure.Message, false);
                return false;
            } finally {
                Busy = false;
                Notify();
            }
        }

        public async Task<bool> SaveAsync() {
            if (!await TestAsync()) {
                return false;
            }

            try {
                await _backend.CreateIndexerAsync(ToInput(), CancellationToken.None);
                return true;
            } catch (Exception ex) when (FailureReader.From(ex) is { } failure) {
                Show(failure.Message, false);
                return false;
            }
        }

        private IndexerInput ToInput() {
            return new IndexerInput(Name.Trim(), BaseUrl.Trim(), ApiKey.Length == 0 ? null : ApiKey, true, 0, 1);
        }

        private string? Problem() {
            if (Name.Trim().Length == 0) {
                return "Give the indexer a name so you can tell it apart.";
            }

            return BaseUrl.Trim().Length == 0 ? "Enter the address your indexer gave you, for example https://indexer.example.com." : null;
        }

        private void Show(string text, bool good) {
            (Result, ResultIsGood) = (text, good);
            Notify();
        }
    }
}
