using UsenetDesk.Core.Api;

namespace UsenetDesk.UI.State {
    public sealed record ThreadRow(ThreadDto Node, int Depth);
}
