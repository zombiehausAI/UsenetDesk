# UsenetDesk: Project Specification

The "Rules" live in `CLAUDE.md` and apply to every session. This file says **what** we are building. Where they overlap, `CLAUDE.md` wins.

## What we are building

A standalone Usenet newsreader, poster and downloader for **Linux x64**, used only on the local machine. It must not depend on a particular desktop environment (KDE and GNOME are the tested minimum). It should be very easy to use.

- **Window** (Blazor on Photino): two sections, plus search, queue, settings.
  - **Discussions**: text newsgroups. Reading, threading, posting, inline images.
  - **Binaries**: header-based browsing of binary groups, grouped into releases, with thumbnails and one-click download. Also search across Newznab indexers.
- **Terminal UI**: rudimentary reading and posting of text messages.
- **Daemon** (`usenetdeskd`): all network, database and download work.
- **Tray icon**: status and quick actions. Everything must still work without it.

## Decisions (fixed)

| Topic | Decision |
|---|---|
| Database | **SQLite only** for the first iteration. The Data layer stays provider-agnostic so PostgreSQL can be added later (see "Future"). |
| User folder | Everything the user owns lives in one hidden folder: `~/.usenetdesk/`, mode 700. |
| Install location | `~/.local/share/usenetdesk` (program), `~/.local/bin` (launchers), `~/.local/share/applications` and `~/.local/share/icons` (menu entry). No sudo, ever. |
| Packaging | Self-contained linux-x64 publish (no .NET runtime needed), distributed as `.tar.gz` with an `install.sh` inside. |
| Build tooling | One script, `usenetdesk.sh`, does everything. |
| Updates | The app updates itself from GitHub releases (`zombiehausAI/UsenetDesk`), after prompting the user. |
| Header retention | The user chooses how long to keep headers, in days, weeks, months or years, per group or globally. |
| Webview and daemon | The webview never talks to the Unix socket. Blazor runs in the .NET process, which uses `UsenetDesk.Client`. Images and thumbnails reach the webview through a Photino custom scheme. |
| Tray | Ported from StickLock's `TrayIcon`: GTK3 + AppIndicator via P/Invoke on a private thread, falling back to window-only. No Avalonia. |

## User folder layout

```
~/.usenetdesk/
  config.json         bootstrap config (database path, socket, retention defaults, update settings)
  secrets/master.key  random key, mode 0600
  db/usenetdesk.db    SQLite database (+ WAL files)
  themes/             theme JSON files
  cache/              article, image and thumbnail caches (rebuildable)
  downloads/          default download folder (changeable)
  incomplete/         work-in-progress downloads
  backups/            automatic configuration backups
  logs/
  run/usenetdeskd.sock   local API socket (mode 0600, folder mode 0700)
```

Nothing is written outside `~/.usenetdesk/` at runtime, except the downloads folder when the user picks another place. The installer writes only to the install locations above.

## User interface

The UI must be extremely user friendly, usable and very polished, designed for this app. **No boilerplate.** A working but generic screen is not finished.

### Look
- No Blazor template layout, sample pages, default Bootstrap styling or untouched component library theme.
- Design system first: color, type, spacing, radius, elevation and motion tokens, used everywhere. Light and dark themes, following the system by default.
- **Themeable.** Every color, font, size, spacing and radius comes from theme tokens; nothing is hard-coded. A theme is a JSON file. Users can pick, duplicate, edit (with live preview), import and export themes. A bad or incomplete theme falls back to the default and says why. The terminal UI takes its colors from the same theme.
- Our own components, a consistent icon set. Bundled fonts and icons; no CDN.
- Designed for this content: release cards with thumbnails, a live queue, server and indexer health.

### Ease of use
- First-run setup walks through adding a news server and an indexer, each with a "Test connection" button. It can be skipped and resumed.
- Plain language. Jargon such as yEnc, PAR2 or segment IDs stays in a details view.
- Main path is three steps: search, preview, Get. Repair and extraction happen automatically.
- One queue with clear status, speed, time left, pause, retry and "Open folder".
- Every view has designed empty, loading, offline and error states. Errors say what happened and what to do next.
- Good defaults; advanced settings are tucked away but reachable.
- Full keyboard use, visible focus, readable contrast, adjustable text size.
- Confirm only destructive actions; prefer undo.

### Quality bar
- Responsive with very large lists (virtualize); never blocks on network or disk.
- Resizes cleanly from a small laptop window to a large monitor.
- Tested inside WebKitGTK, not only in a desktop browser.
- The terminal UI is rudimentary in features, not in care: clear layout, visible key hints, consistent keys.

### Process
- For each screen, show a mockup with realistic sample content, including empty and error states. **Wait for approval before building it.** Mockups are static HTML using the real theme tokens, kept in `design/`.

## Configuration, backup and restore

All configuration exports to and imports from JSON.

- **Covered:** settings, news servers, indexers, posting identities (name, address, signature), category mappings, newsgroup subscriptions, retention settings, filters, window layout, key bindings, themes. Optionally read/unread state, saved searches and unsent drafts.
- **Not covered:** downloaded files, cached articles, search indexes and thumbnails.
- **Secrets:** never written in plain text. The local master key does not travel, so exported passwords and API keys are re-encrypted with a user-chosen passphrase (Argon2id plus AES-256-GCM). The user may instead leave secrets out and enter them after import.
- Export everything or selected sections, from the window or the command line (`usenetdesk-tui export`, `usenetdesk-tui import`).
- Files carry a schema version; newer app versions migrate older files.
- Import validates the whole file first, shows what will change, offers merge or replace, saves a backup of the current configuration, and applies all or nothing.
- Exported files are created with mode 0600.
- Scheduled automatic backups to a user-chosen folder (default `~/.usenetdesk/backups/`), keeping the last few.
- Every new setting must be added to export and import, with a round-trip test.
- **Import from other programs** (a separate importer per program, each developed against fixture files, validated and previewed like any import, never applied half-way):
  - **NZBGet:** servers from `nzbget.conf` (`ServerN.Name/Host/Port/Username/Password/Encryption/Connections/Level/Optional/Active`). Level maps to priority, Optional to fill-only. Passwords are re-encrypted into the secret store.
  - **SleazyNews:** servers and indexers. The file format must be confirmed from a real (secret-free) export before the importer is written; nothing is guessed.

## Projects

| Project | Holds |
|---|---|
| `src/UsenetDesk.Core` | Models, interfaces, shared rules |
| `src/UsenetDesk.Nntp` | Servers, connection pools, headers, articles, posting |
| `src/UsenetDesk.Newznab` | Indexer search and NZB retrieval |
| `src/UsenetDesk.Downloads` | Queue, yEnc, PAR2, extraction, thumbnails |
| `src/UsenetDesk.Security` | Secret storage |
| `src/UsenetDesk.Data` | EF Core context, queries, bulk header ingest, retention purge |
| `src/UsenetDesk.Data.Sqlite` | SQLite provider and migrations |
| `src/UsenetDesk.Daemon` | Host and local API |
| `src/UsenetDesk.Client` | Client for the local API, shared by all front ends |
| `src/UsenetDesk.Updates` | GitHub release check, checksum verify, install handoff |
| `src/UsenetDesk.UI` | Photino.Blazor window |
| `src/UsenetDesk.Tui` | Terminal UI |
| `src/UsenetDesk.Tray` | Tray icon (GTK3 + AppIndicator) |
| `tests/` | One test project per library, plus an architecture test |
| `packaging/` | `install.sh`, `.desktop`, systemd unit, icons |
| `design/` | Screen mockups |
| `docs/` | In-depth documentation |

Target .NET 10. Candidate packages, to be verified before use: `PhotinoX.Blazor` (needs WebKitGTK 4.1), `Spottarr.Usenet` (NNTP, NZB, yEnc), `MimeKit`, `Terminal.Gui`, a libsodium-based Argon2id library.

The dependency graph is enforced by an architecture test (see `docs/architecture.md`).

## Daemon
- systemd user unit `usenetdesk.service`, `Type=notify`, using `Microsoft.Extensions.Hosting.Systemd`. Runs in the foreground, never forks. Installed to `~/.config/systemd/user`.
- Without systemd, desktop autostart launches `usenetdeskd`. Front ends start the daemon on demand if it is not running.
- Single instance, enforced by a lock.
- Local API: HTTP plus SignalR over a Unix socket readable only by the user. No TCP port.

## News servers
- Any number of servers, presented as one view. Use TLS.
- Merge articles on Message-ID (article numbers differ per server).
- Tables: `Server`, `Newsgroup`, `ServerGroup` (watermarks), `Article` (unique Message-ID), `ArticleLocation`.
- Server priority, fallback on error 430, backbone awareness, "fill only" option for block accounts.
- Per-server connection pools, with connections reserved for reading.

## Header retention
- The user picks a retention period (days, weeks, months, years), as a global default with per-group overrides.
- Enforced at ingest: headers older than the period are never stored. A purge job removes expired headers, and orphaned locations, on a schedule and on demand.
- Header ingest uses bulk SQL, not EF change tracking. The UI shows how much space headers use and offers "Clean up now".

## Reading and posting (Discussions)
- Thread on the `References` header (JWZ algorithm).
- Full-text search with SQLite FTS5, behind one interface.
- Terminal UI composes in `$EDITOR`, shows a preview and asks before sending.
- Post to one server only; Usenet propagates it. The user sets a default posting server and can override it per group or per message.
- **Check posting is allowed** (RFC 3977): after connecting and signing in, read `CAPABILITIES` for `POST` and note the 200 (allowed) or 201 (prohibited) greeting. Show it in server settings, re-check on reconnect, offer only servers that can post.
- **Per-server "Posting on my account":** Auto (default), Enabled or Disabled. Auto follows the check. Disabled never posts there. Enabled offers the server even if the check says no, with a warning showing what the server reported. If `POST` is refused (440), show that next to the setting.
- Check the group's status from `LIST ACTIVE`: `n` means no posting, `m` means moderated (warn that the post goes to a moderator). The chosen server must carry every group posted to.
- `POST` must answer 340 before sending and 240 after. On 440 or 441, keep the draft and show the server's reason.
- If the server fails, offer another posting server and reuse the same Message-ID so a post that did get through is not duplicated. Never switch servers without asking. If no server can post, disable Reply and New post and say why.
- Outgoing posts: UTF-8 with correct MIME headers, quote wrapping, signature separator `-- `, a `User-Agent` header, and no leak of the local hostname or IP. The Message-ID domain is configurable.
- Never render message text as raw HTML. Strip terminal control sequences in the terminal UI.

## Reader window and images
- Group list, thread list and message pane, with unread tracking.
- **Reply and new post** from the window: quoted text on reply, chosen server and identity, preview, confirm before sending. Drafts save automatically; a failed send keeps the draft and says why.
- The window and terminal UI share the same composing and posting logic in the daemon, so headers, quoting and checks are identical.
- Images attached to a post (MIME, yEnc, uuencode) show inline. Clicking opens a viewer with zoom, fit, rotate, previous/next through the thread and "Save".
- Images split over several articles are assembled first, with progress shown.
- Load on demand, with a size limit and a cache. A setting keeps images hidden until clicked, on by default for binary groups.
- Identify images by content, not file name. Do not render SVG inline.
- Never fetch remote images linked in a post without a click.
- The terminal UI lists attached images and opens a chosen one in the system image viewer.

## Binaries section
- Browse binary groups from headers: group multi-part posts into files, and files into releases (one card per release), using subject parsing and PAR2 for real names.
- Release cards show thumbnails (built on demand, cached), size, age, completeness and which servers carry it.
- Selecting a card and pressing Get adds it to the same download queue as indexer results.
- Completeness is estimated from the headers before downloading anything.
- Respects header retention, and only reads groups the user has subscribed to in this section.

## Indexers
- Any number of Newznab indexers (address plus API key): `t=caps`, `t=search`, `t=tvsearch`, `t=movie`.
- Query in parallel, map categories, respect rate limits.
- Fetch the NZB only when the user chooses Get.
- De-duplicate by title, size, poster and date, then by segment IDs. Fall back to another indexer on failure.
- Behind `ISearchProvider`. Never log API keys.

## Downloads
- Consolidate segments into files and files into one card per release.
- Pipeline: download, yEnc decode, PAR2 verify/repair, extract (7z and RAR), clean up.
- Block path traversal, archive bombs and symlink escapes. Check free disk space first. Never run downloaded files.
- External tools run with argument arrays (never a shell) and timeouts.

## Database
- SQLite in WAL mode, UUIDv7 keys, EF Core migrations in `UsenetDesk.Data.Sqlite`.
- Search indexes and thumbnail cache are rebuildable, not backed up.

## Secrets
- No desktop keyring. Own `ISecretStore` using AES-256-GCM (unique nonce per value, context bound as associated data).
- Random master key in a file with mode 0600. Optional passphrase with Argon2id.

## Updates
- On start and then daily (user can disable), the app asks the GitHub releases API for the latest release.
- If newer: show an unobtrusive banner with the version and release notes. **Prompt before installing.**
- Download `usenetdesk-vX.Y.Z-linux-x64.tar.gz` and its `.sha256`, verify, extract, run the tarball's `install.sh install`, then **prompt to restart**.
- Failure leaves the current install untouched and says why.

## Install and packaging
- `usenetdesk.sh` is the single entry point (see `docs/build-and-release.md`).
- Programs: `usenetdesk`, `usenetdesk-tui`, `usenetdesk-tray`, `usenetdeskd`.
- Menu entry (`.desktop`) and icons in the user's `~/.local/share`, working on KDE and GNOME at minimum. Tray autostart entry.
- Self-contained linux-x64 publish with static `ffmpeg`, `ffprobe`, `par2`, `7zz` on the daemon's path (confirm RAR support and licenses before public release).
- `install.sh` checks for WebKitGTK 4.1, GTK3, AppIndicator and libnotify, and prints the right command for the user's distro. It never needs root.
- Config and data folders mode 700.
- Uninstall removes everything except `~/.usenetdesk/`. `--purge` removes that too.

## Releases and CI
- Branches: `main` (releases) and `dev` (development). **Only `main` builds on GitHub.**
- Push to `main`: GitHub Actions tests, computes the next semantic version from commit messages (Conventional Commits), updates `VERSION`, tags, packages and publishes a release with the tarball and checksum.
- Pull requests into `main` run build, test, format check and shellcheck.

## Build order
1. Repo files, solution layout, `.editorconfig`, `Directory.Build.props`, `usenetdesk.sh`, CI
2. Core, secrets, SQLite
3. Daemon and local API
4. NNTP: servers, groups, headers, articles, retention
5. Terminal UI: read, then post
6. Indexers and search
7. Download pipeline
8. Window: Discussions with image viewer, posting; then search, queue, thumbnails
9. Binaries section
10. Tray, updater, packaging, install test
11. README screenshots of every feature

Finish and validate each step before starting the next. Screens are designed (mockup, approval) during implementation.

## Future (not in the first iteration)
- PostgreSQL provider and switchable SQLite/PostgreSQL with sync (UUIDv7 keys and a change log were chosen with this in mind).
