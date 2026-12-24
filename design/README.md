# Design mockups

Static HTML mockups for each screen, using the real theme tokens in `tokens.css` (the same colours as `BuiltInThemes`). Open them in any browser. The strip at the top of a mockup is for reviewing only; it is not part of the app.

A screen is built only after its mockup is approved (see `CLAUDE.md`, rule 31).

| Screen | File | Status |
|---|---|---|
| Discussions (groups, threads, message, compose, preview, image viewer) | `discussions.html` | approved, built |
| Search (releases from indexers, messages from your headers) | `search.html` | built (owner approved building without review) |
| Queue (progress, pause, retry, open folder) | `queue.html` | built (owner approved building without review) |

States shown: normal, first run (no server), no groups, empty group, loading, offline, error, compose, preview, image viewer, light and dark. Deep-link a state with `discussions.html?state=offline` or an overlay with `?open=viewer`.
