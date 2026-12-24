using UsenetDesk.Core.Api;
using UsenetDesk.TestSupport;
using UsenetDesk.UI.State;

namespace UsenetDesk.UI.Tests {
    public sealed class ImageCacheTests {
        private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47];

        [Fact]
        public async Task ALoadedPictureIsServedByTheSchemeHandler() {
            var backend = new FakeDeskBackend { Attachment = new AttachmentData("a.png", "image/png", Png) };
            var cache = new ImageCache();
            var id = Guid.NewGuid();

            Assert.Equal(ImageLoad.Ready, await cache.EnsureAsync(backend, id, 0, Png.Length));

            using var stream = new ImageSchemeHandler(cache).Handle(ImageCache.UrlFor(id, 0), out var type);
            Assert.NotNull(stream);
            Assert.Equal("image/png", type);
        }

        [Fact]
        public async Task PicturesOverTheSizeLimitAreNotFetched() {
            var cache = new ImageCache();

            Assert.Equal(ImageLoad.TooLarge, await cache.EnsureAsync(new FakeDeskBackend(), Guid.NewGuid(), 0, ImageCache.MaxOneBytes + 1));
        }

        [Theory]
        [InlineData("image/svg+xml")]
        [InlineData("text/html")]
        [InlineData("application/octet-stream")]
        public async Task OnlyRasterImageTypesAreServed(string contentType) {
            var backend = new FakeDeskBackend { Attachment = new AttachmentData("x", contentType, Png) };
            var cache = new ImageCache();
            var id = Guid.NewGuid();
            await cache.EnsureAsync(backend, id, 0, Png.Length);

            Assert.Null(new ImageSchemeHandler(cache).Handle(ImageCache.UrlFor(id, 0), out _));
        }

        [Fact]
        public void UnknownAddressesAreRefused() {
            Assert.Null(new ImageSchemeHandler(new ImageCache()).Handle("usenetdesk://attachment/none/0", out _));
        }
    }
}
