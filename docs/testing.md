# Testing

## Automated

`./usenetdesk.sh test` runs every test project. Tests need no network, display or Usenet account.

- Parsers (NNTP responses, yEnc, JWZ threading, Newznab, NZB, subject parsing) use fixture files in each test project.
- NNTP behaviour is tested against an in-process fake NNTP server.
- Every setting has a configuration export/import round-trip test.
- `UsenetDesk.UI.Tests` covers the window's view models, message formatting and picture cache against the fake backend. Real rendering is checked by hand (below) or by running the window under Xvfb.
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

### Discussions screen

- [ ] First run (no server): the form shows in the reading pane; Test connection and Save work; Skip for now leaves a usable screen
- [ ] Background service stopped: "Can't reach" state with Try again, which restarts it
- [ ] Group, thread and message panes: unread dots, indented replies, filter box, quoted lines, links open only after a click
- [ ] Pictures: hidden by default only in binary groups; click to show; the viewer opens, zooms, rotates, steps with the arrow keys, saves
- [ ] Reply (R) and new post (N): draft saves by itself, preview lists the checks, Post is disabled while an error check stands
- [ ] F5 fetches new headers; Esc closes the viewer or the compose sheet
- [ ] No identity yet: the compose sheet asks for one, then continues to the editor

### Search screen

- [ ] No indexer: the form tests before it saves, and the Releases tab then shows the search box
- [ ] Release search shows results, category chips refilter, the detail pane follows the selected row, Download adds a job and shows a banner
- [ ] One indexer failing shows a banner with Retry and keeps the other results; all failing shows the error state
- [ ] Messages tab searches stored headers; Open in Discuss shows the message

### Queue screen

- [ ] Empty state, busy list, failed job with its reason, and offline banner all look right
- [ ] Pause, resume, remove, clear and Try again work; Open the folder opens the file manager
- [ ] Add an NZB file… opens the native dialog (not automatable: check on GNOME and KDE) and queues the chosen file

## Manual terminal checklist

The terminal UI is tested with scripted keys against a virtual screen. A real terminal still needs a look, in at least one of Konsole, GNOME Terminal and a plain Linux console:

- [ ] Colours match the theme in truecolor; `NO_COLOR=1` gives readable plain text
- [ ] Resizing the window redraws cleanly
- [ ] Your editor opens for a new post or reply and the screen returns intact afterwards
- [ ] The first key typed in the editor is not lost
- [ ] Ctrl+C leaves the terminal in a normal state (cursor visible, no alternate screen)
- [ ] Wide characters (CJK, emoji) in subjects do not shift columns
