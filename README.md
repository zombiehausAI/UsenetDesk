# UsenetDesk

A Usenet newsreader, poster and downloader for Linux. Read and post to newsgroups, browse binary groups as release cards, search indexers, and download with automatic repair and extraction, from one polished desktop app.

[![Release](https://img.shields.io/github/v/release/zombiehausAI/UsenetDesk?label=release)](https://github.com/zombiehausAI/UsenetDesk/releases)
[![Platform](https://img.shields.io/badge/Platform-Linux%20x64-FCC624?logo=linux&logoColor=black)](docs/dependencies.md)
[![.NET 10](https://img.shields.io/badge/.NET-10.0-purple?logo=dotnet)](https://dotnet.microsoft.com)
[![License](https://img.shields.io/badge/License-MIT-green)](LICENSE)
[![Ko-fi](https://img.shields.io/badge/Ko--fi-Support-FF5E5B?logo=ko-fi&logoColor=white)](https://ko-fi.com/zombiehaus)

> **Status: early development.** The project layout and rules are in place; features land step by step (see [Roadmap](#roadmap)). This README is updated as they arrive.

## What it is

- **Discussions**: read and post to text newsgroups, with threading, search and inline images.
- **Binaries**: browse binary groups as release cards with thumbnails, then press Get.
- **Indexer search**: query several Newznab indexers at once.
- **Download queue**: one queue with speed, time left, pause and retry. Repair and extraction happen automatically.
- **Terminal UI**: read and post text messages from a terminal.
- **Tray icon**: status and quick actions (optional).
- **Themeable**: light, dark and your own JSON themes.
- **Private by design**: everything stays on your machine, in `~/.usenetdesk/`. Secrets are encrypted.
- **No root**: installs and updates entirely in your home directory, and updates itself from GitHub releases after asking you.

Screenshots will appear here once the features exist.

## Install

Download the latest `usenetdesk-vX.Y.Z-linux-x64.tar.gz` from [Releases](https://github.com/zombiehausAI/UsenetDesk/releases), then:

```bash
tar xzf usenetdesk-v*-linux-x64.tar.gz
cd usenetdesk-v*-linux-x64
./install.sh install
```

The app is self-contained: no .NET needed. It does need a few desktop libraries (WebKitGTK 4.1, GTK 3). The installer checks and tells you the command for your distro. See [system dependencies](docs/dependencies.md).

It appears in your application menu (KDE, GNOME and others). To remove it:

```bash
./install.sh uninstall           # keeps your settings and data
./install.sh uninstall --purge   # removes ~/.usenetdesk too
```

## Build from source

```bash
git clone https://github.com/zombiehausAI/UsenetDesk.git
cd UsenetDesk
./usenetdesk.sh doctor    # check tools
./usenetdesk.sh build
./usenetdesk.sh run
```

Everything goes through `usenetdesk.sh`. See [build and release](docs/build-and-release.md).

## Your data

All settings, the database, secrets and caches live in `~/.usenetdesk/`. Settings can be exported to and imported from a single JSON file, with secrets re-encrypted under a passphrase you choose.

## Documentation

- [Specification](SPEC.md): what we are building
- [Architecture](docs/architecture.md)
- [Build, install and release](docs/build-and-release.md)
- [System dependencies](docs/dependencies.md): packages for Tumbleweed, Debian/Ubuntu, Fedora and Arch
- [Testing](docs/testing.md)
- [Contributor rules](CLAUDE.md)

## Roadmap

- [x] Solution layout, build script, CI
- [x] Core, secrets, SQLite
- [x] Daemon and local API
- [x] NNTP and header retention
- [x] Terminal UI (read, search, post; see [docs/terminal-ui.md](docs/terminal-ui.md))
- [x] Indexers and search: Newznab library and daemon API (screens arrive with the window; see [docs/indexers.md](docs/indexers.md))
- [x] Download pipeline: queue, yEnc, PAR2 repair, unpacking (see [docs/downloads.md](docs/downloads.md); thumbnails arrive with the window)
- [x] Window: Discussions screen, with reading, posting and the picture viewer (see [docs/window.md](docs/window.md))
- [x] Window: Search (releases and messages) and Queue screens
- [ ] Window: settings screen
- [ ] Binaries section
- [ ] Tray, auto-update, packaging

## Support

If UsenetDesk is useful to you, consider supporting development:

[![Support me on Ko-fi](https://ko-fi.com/img/githubbutton_sm.svg)](https://ko-fi.com/zombiehaus)

## License

[MIT](LICENSE)
