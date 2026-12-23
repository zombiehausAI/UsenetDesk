using System.Text;
using UsenetDesk.Core.Api;
using UsenetDesk.Core.Text;
using UsenetDesk.Tui.App;
using UsenetDesk.Tui.Terminal;

namespace UsenetDesk.Tui.Views {
    public sealed class AttachmentListView : ListView<AttachmentDto> {
        private readonly ArticleContentDto _article;

        public AttachmentListView(ArticleContentDto article) {
            _article = article;
            Items = article.Attachments;
            EmptyMessage = "This message has no attachments.";
        }

        public override string Title => "Attachments";

        public override string Hints => "Enter open image · Esc back";

        protected override string RowText(AttachmentDto item, int width) {
            var kind = item.IsImage ? "image" : item.ContentType;
            return $" {TextSanitizer.ForSingleLine(item.FileName)}  ({kind}, {item.Size / 1024} KB)";
        }

        public override async Task HandleKeyAsync(Key key, ITuiHost host) {
            if (Navigate(key)) {
                return;
            }

            if (key.Code == KeyCode.Escape || key.Is('q')) {
                host.Pop();
            } else if (key.Code == KeyCode.Enter && Current is { } attachment) {
                await OpenAsync(attachment, host);
            }
        }

        private async Task OpenAsync(AttachmentDto attachment, ITuiHost host) {
            if (!attachment.IsImage) {
                host.ShowError("Only images open from here. Other files belong in the Binaries section.");
                return;
            }

            AttachmentData? data = null;
            if (!await host.RunAsync("Downloading…", async ct => data = await host.Backend.GetAttachmentAsync(_article.Id, attachment.Index, ct)) || data is null) {
                return;
            }

            var folder = Path.Combine(host.CacheDirectory, "attachments");
            var directory = Directory.CreateDirectory(folder, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            var name = Path.GetFileName(data.FileName);
            var path = Path.Combine(directory.FullName, $"{Guid.CreateVersion7():N}-{name}");
            await File.WriteAllBytesAsync(path, data.Data);
            File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
            if (host.Tools.Open(path)) {
                host.ShowInfo($"Opened {name}.");
            } else {
                host.ShowError($"No image viewer could be started. The file is at {path}");
            }
        }
    }
}
