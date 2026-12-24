namespace UsenetDesk.UI.State {
    /// <summary>A run of text in a message line. Url is set only for web links, which open after a click.</summary>
    public sealed record BodyPiece(string Text, string? Url);
}
