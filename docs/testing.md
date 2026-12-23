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
