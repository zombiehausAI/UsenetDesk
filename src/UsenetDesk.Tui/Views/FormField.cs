namespace UsenetDesk.Tui.Views {
    public sealed class FormField {
        public FormField(string label, string value = "", bool masked = false, string hint = "") {
            Label = label;
            Value = value;
            Masked = masked;
            Hint = hint;
        }

        public string Label { get; }

        public string Value { get; set; }

        public bool Masked { get; }

        public string Hint { get; }
    }
}
