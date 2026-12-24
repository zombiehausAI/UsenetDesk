using UsenetDesk.Client;
using UsenetDesk.Core.Api;

namespace UsenetDesk.UI.State {
    /// <summary>The full-size picture viewer: which picture, zoom, rotation and saving.</summary>
    public sealed class ImageViewerViewModel : ViewModelBase {
        private static readonly double[] ZoomSteps = [0.25, 0.5, 0.75, 1, 1.5, 2, 3, 4];
        private readonly ImageCache _cache;
        private readonly IDeskBackend _backend;
        private readonly string _saveDirectory;
        private List<AttachmentDto> _images = [];
        private Guid _articleId;

        public ImageViewerViewModel(ImageCache cache, IDeskBackend backend, string saveDirectory) {
            _cache = cache;
            _backend = backend;
            _saveDirectory = saveDirectory;
        }

        public bool IsOpen { get; private set; }

        public int Index { get; private set; }

        public int Count => _images.Count;

        public AttachmentDto? Current => Index >= 0 && Index < _images.Count ? _images[Index] : null;

        public string Url => Current is { } c ? ImageCache.UrlFor(_articleId, c.Index) : string.Empty;

        /// <summary>Null means "fit to the window".</summary>
        public double? Zoom { get; private set; }

        public int Rotation { get; private set; }

        public string Status { get; private set; } = string.Empty;

        public string SavedPath { get; private set; } = string.Empty;

        public bool Loading { get; private set; }

        public async Task OpenAsync(Guid articleId, IReadOnlyList<AttachmentDto> images, int attachmentIndex) {
            _articleId = articleId;
            _images = images.Where(i => i.IsImage).ToList();
            Index = Math.Max(0, _images.ToList().FindIndex(i => i.Index == attachmentIndex));
            IsOpen = true;
            await LoadCurrentAsync();
        }

        public Task NextAsync() => MoveAsync(1);

        public Task PreviousAsync() => MoveAsync(-1);

        public void Close() {
            IsOpen = false;
            Notify();
        }

        public void ZoomIn() => Step(1);

        public void ZoomOut() => Step(-1);

        public void Fit() {
            Zoom = null;
            Notify();
        }

        public void Rotate() {
            Rotation = (Rotation + 90) % 360;
            Notify();
        }

        /// <summary>Saves a copy into the pictures folder under the downloads folder, never overwriting anything.</summary>
        public async Task SaveAsync() {
            if (Current is not { } current) {
                return;
            }

            try {
                var data = await _backend.GetAttachmentAsync(_articleId, current.Index, CancellationToken.None);
                var directory = Directory.CreateDirectory(_saveDirectory).FullName;
                var name = Path.GetFileName(data.FileName);
                var path = Path.Combine(directory, name.Length == 0 ? "picture" : name);
                for (var n = 2; File.Exists(path); n++) {
                    path = Path.Combine(directory, $"{Path.GetFileNameWithoutExtension(name)} ({n}){Path.GetExtension(name)}");
                }

                await File.WriteAllBytesAsync(path, data.Data);
                File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
                SavedPath = path;
                Status = $"Saved to {path}";
            } catch (Exception ex) when (FailureReader.From(ex) is { } failure) {
                Status = failure.Message;
            } catch (IOException) {
                Status = "Could not save the file. Check free space and folder permissions.";
            }

            Notify();
        }

        private async Task MoveAsync(int step) {
            if (_images.Count == 0) {
                return;
            }

            Index = (Index + step + _images.Count) % _images.Count;
            await LoadCurrentAsync();
        }

        private async Task LoadCurrentAsync() {
            (Zoom, Rotation, Status, SavedPath) = (null, 0, string.Empty, string.Empty);
            Loading = true;
            Notify();
            if (Current is { } current) {
                var result = await _cache.EnsureAsync(_backend, _articleId, current.Index, current.Size);
                Status = result switch {
                    ImageLoad.TooLarge => "This picture is too large to show here. Save it to open it in another program.",
                    ImageLoad.Failed => "The picture could not be loaded. It may have expired from your servers.",
                    _ => string.Empty,
                };
            }

            Loading = false;
            Notify();
        }

        private void Step(int direction) {
            var current = Zoom ?? 1;
            var next = direction > 0 ? ZoomSteps.FirstOrDefault(z => z > current + 0.001, ZoomSteps[^1]) : ZoomSteps.LastOrDefault(z => z < current - 0.001, ZoomSteps[0]);
            Zoom = next;
            Notify();
        }
    }
}
