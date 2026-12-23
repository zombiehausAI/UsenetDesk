# Build, install and release

## `usenetdesk.sh`

The single entry point for every build and maintenance action. It is modeled on gasp's `gasp.sh`. It never uses sudo.

| Command | What it does |
|---|---|
| `build` | Build the whole solution |
| `clean` | Remove `bin/`, `obj/` and `dist/` |
| `test` | Run all tests |
| `format` | Apply `dotnet format` |
| `lint` | `bash -n` and `shellcheck` on scripts; parse checks for JSON, XML, SVG, project files |
| `check` | Everything required before finishing: build with `-warnaserror`, `dotnet format --verify-no-changes`, tests, lint |
| `run` | Launch the window (starts the daemon if needed) |
| `daemon` | Run `usenetdeskd` in the foreground |
| `tui` | Run the terminal UI |
| `publish` | Self-contained linux-x64 publish into `dist/linux-x64/` |
| `package` | Publish, then build `dist/usenetdesk-vX.Y.Z-linux-x64.tar.gz` and `.sha256` |
| `install` | Package, then install for the current user |
| `update` | Install the newest GitHub release |
| `uninstall [--purge]` | Remove the installation; `--purge` also removes `~/.usenetdesk/` |
| `status` | Show what is installed and the service state |
| `doctor` | Check system dependencies (see [dependencies.md](dependencies.md)) |
| `version` | Print the current version |

> **Status:** `publish`, `package`, `install`, `update`, `uninstall` and `status` are built in step 10 of the build order; until then the script says so. The release workflow (`release.yml`) arrives with them. Everything else works today.

## Install locations

| What | Where |
|---|---|
| Program | `~/.local/share/usenetdesk/` |
| Launchers | `~/.local/bin/usenetdesk`, `usenetdesk-tui`, `usenetdesk-tray`, `usenetdeskd` |
| Menu entry | `~/.local/share/applications/usenetdesk.desktop` (KDE, GNOME and others) |
| Icons | `~/.local/share/icons/hicolor/` |
| Tray autostart | `~/.config/autostart/usenetdesk-tray.desktop` |
| Daemon unit | `~/.config/systemd/user/usenetdesk.service` |
| **User data** | `~/.usenetdesk/` (kept on uninstall) |

Uninstall removes everything in the table except the last row. `--purge` removes that too.

## Versioning and releases

- `VERSION` holds `MAJOR.MINOR.PATCH` and is the single source of truth. It is stamped into the assemblies so the updater can compare.
- Branches: **`main`** is released, **`dev`** is development. Only `main` builds on GitHub. On `dev`, run `./usenetdesk.sh check` locally.
- On every push to `main`, the Release workflow:
  1. Finds the last `vX.Y.Z` tag and reads commit messages since then (Conventional Commits).
  2. Picks the bump: `!` or `BREAKING CHANGE:` is major, `feat:` is minor, anything else that changes code (`fix:`, `perf:`, `refactor:`) is patch. If only `docs:`/`chore:`/`test:` commits exist, no release is made.
  3. Writes the new `VERSION`, commits it with `[skip ci]`, and tags it.
  4. Runs `./usenetdesk.sh check`, then `./usenetdesk.sh package`.
  5. Publishes a GitHub release with the tarball, the `.sha256` and the standalone `install.sh`.
- Pull requests into `main` run the CI workflow: build, test, format check, shellcheck.

Repository setting required: Actions needs **write** permission to contents (Settings, Actions, General, Workflow permissions). If `main` is protected, allow the Actions bot to push the version commit.

## Auto-update

The app reads `https://api.github.com/repos/zombiehausAI/UsenetDesk/releases/latest` on start and daily. It expects the assets `usenetdesk-vX.Y.Z-linux-x64.tar.gz` and its `.sha256`. When a newer version exists it prompts; on approval it downloads, verifies the checksum, runs the tarball's `install.sh install`, and then prompts to restart. The check can be turned off in Settings.
