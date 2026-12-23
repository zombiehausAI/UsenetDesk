# Testing

## Automated

`./usenetdesk.sh test` runs every test project. Tests need no network, display or Usenet account.

- Parsers (NNTP responses, yEnc, JWZ threading, Newznab, NZB, subject parsing) use fixture files in each test project.
- NNTP behaviour is tested against an in-process fake NNTP server.
- Every setting has a configuration export/import round-trip test.
- `UsenetDesk.Architecture.Tests` enforces the project dependency graph.

## Manual WebKitGTK checklist

Run per screen, inside the real Photino window (not a desktop browser):

- [ ] Renders correctly in light and dark themes
- [ ] Empty, loading, offline and error states look right
- [ ] Resizes cleanly from about 900x600 to a large monitor
- [ ] Keyboard only: every action reachable, focus always visible
- [ ] Text size setting scales the layout without clipping
- [ ] Large lists scroll smoothly (virtualized)
- [ ] No console errors

## Manual terminal checklist

The terminal UI is tested with scripted keys against a virtual screen. A real terminal still needs a look, in at least one of Konsole, GNOME Terminal and a plain Linux console:

- [ ] Colours match the theme in truecolor; `NO_COLOR=1` gives readable plain text
- [ ] Resizing the window redraws cleanly
- [ ] Your editor opens for a new post or reply and the screen returns intact afterwards
- [ ] The first key typed in the editor is not lost
- [ ] Ctrl+C leaves the terminal in a normal state (cursor visible, no alternate screen)
- [ ] Wide characters (CJK, emoji) in subjects do not shift columns
