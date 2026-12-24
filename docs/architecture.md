# Architecture

## Process model

```
 usenetdesk (window)  usenetdesk-tui   usenetdesk-tray
        \                  |                /
         \_______ UsenetDesk.Client ________/
                       |  HTTP + SignalR over a Unix socket
                       v
                 usenetdeskd (daemon)
          NNTP · indexers · downloads · database
```

The daemon owns the network, the database and the download pipeline. Front ends are thin. The Blazor UI runs inside the Photino process on the .NET side, so it calls the daemon through `UsenetDesk.Client`. The webview itself never opens the socket. Images and thumbnails are served to it through a Photino custom scheme handler.

The socket lives at `~/.usenetdesk/run/usenetdeskd.sock`. The folder is mode 700, the socket 600. There is no TCP port.

## Project dependency graph

Arrows mean "may reference". Anything not listed is forbidden, and `tests/UsenetDesk.Architecture.Tests` fails the build if it happens.

```
Core        <- (nothing)
Security    -> Core
Data        -> Core
Data.Sqlite -> Data, Core
Nntp        -> Core
Newznab     -> Core
Downloads   -> Core, Nntp
Updates     -> Core
Daemon      -> Core, Security, Data, Data.Sqlite, Nntp, Newznab, Downloads, Updates
Client      -> Core
UI, Tui, Tray -> Client, Core (UI also uses the PhotinoX.Blazor package)
```

`UI`, `Tui` and `Tray` never reference `Data`, `Nntp`, `Newznab` or `Downloads`.

## Data

SQLite in WAL mode, UUIDv7 keys. Headers are ingested with bulk SQL for speed, filtered by the retention period at ingest. EF Core handles everything else. Code outside `Data.Sqlite` must not assume SQLite, so a PostgreSQL provider can be added later.

## Configuration

Bootstrap settings live in `~/.usenetdesk/config.json` (they must be readable before the database opens). All other settings live in the database. Both are covered by export and import.

## Security notes

- Secrets use AES-256-GCM, with a master key file at mode 0600 and an optional Argon2id passphrase.
- Message text is never rendered as HTML. SVG is never rendered inline.
- Remote images are never fetched without a click.
- Archive extraction blocks path traversal, symlink escapes and oversized expansion.
