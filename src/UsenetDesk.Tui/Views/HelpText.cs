namespace UsenetDesk.Tui.Views {
    public static class HelpText {
        public static TextView View() {
            return new TextView("Help", """
                Moving: arrow keys or j/k, PageUp/PageDown, g/G for first/last.
                Enter opens, Esc or q goes back. Ctrl+C quits from anywhere.

                Groups:   a subscribe · u unsubscribe · s fetch new headers · / search · n new post
                Threads:  Enter read · r reply · n new post · m mark read · M mark unread · s fetch new headers
                Message:  Space/PageDown scroll · b/PageUp back · a attachments · r reply

                Posting opens your editor ($VISUAL or $EDITOR). Nothing is sent until you have seen the preview and pressed y.
                Colours come from your theme; set NO_COLOR=1 for plain text.
                """);
        }
    }
}
