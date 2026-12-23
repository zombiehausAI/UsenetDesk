namespace UsenetDesk.Tui.Terminal {
    public readonly record struct Key(KeyCode Code, string Text = "", bool Ctrl = false) {
        public static Key Of(char c) {
            return new Key(KeyCode.Character, c.ToString());
        }

        public static Key Special(KeyCode code) {
            return new Key(code);
        }

        public bool Is(char c) {
            return Code == KeyCode.Character && !Ctrl && Text.Length == 1 && Text[0] == c;
        }
    }
}
