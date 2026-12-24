namespace UsenetDesk.UI.State {
    public sealed record BodyLine(bool IsQuote, IReadOnlyList<BodyPiece> Pieces);
}
