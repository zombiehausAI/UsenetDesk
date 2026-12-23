# System dependencies

UsenetDesk ships self-contained: no .NET runtime is needed. The release tarball also bundles `ffmpeg`, `ffprobe`, `par2` and `7zz`. What it cannot bundle are desktop libraries, which must come from your distro.

`./usenetdesk.sh doctor` checks all of this and prints the command for your distro. `install.sh` does the same check. Neither runs `sudo` for you.

## Runtime (needed by users)

| Need | Why | Required? |
|---|---|---|
| WebKitGTK **4.1** | Renders the window (Photino) | Window only. The daemon and TUI work without it. |
| GTK 3 | Window and tray | Window and tray |
| AppIndicator (Ayatana) | Tray icon | Optional. Without it there is no tray; everything else works. |
| libnotify | Desktop notifications | Optional |
| `xdg-utils` (`xdg-open`) | Open folders, links and images | Recommended |
| zenity or kdialog | Native file dialogs | Recommended |

On GNOME the tray needs the "AppIndicator and KStatusNotifierItem Support" extension. KDE Plasma works out of the box.

### Package names

| Distro | Command |
|---|---|
| **openSUSE Tumbleweed** | `sudo zypper install libwebkit2gtk-4_1-0 libgtk-3-0 libayatana-appindicator3-1 libnotify4 xdg-utils zenity` |
| Debian / Ubuntu | `sudo apt install libwebkit2gtk-4.1-0 libgtk-3-0 libayatana-appindicator3-1 libnotify4 xdg-utils zenity` |
| Fedora | `sudo dnf install webkit2gtk4.1 gtk3 libayatana-appindicator-gtk3 libnotify xdg-utils zenity` |
| Arch / Manjaro | `sudo pacman -S --needed webkit2gtk-4.1 gtk3 libayatana-appindicator libnotify xdg-utils zenity` |

The Tumbleweed names were checked against its repositories. The others follow each distro's usual naming; if one differs, `doctor` reports the missing library by name.

## Development (needed to build)

| Need | Tumbleweed | Debian / Ubuntu | Fedora | Arch |
|---|---|---|---|---|
| .NET SDK 10 | `dotnet-sdk-10.0` or the Microsoft install script | `dotnet-sdk-10.0` | `dotnet-sdk-10.0` | `dotnet-sdk` |
| shellcheck | `ShellCheck` | `shellcheck` | `ShellCheck` | `shellcheck` |
| par2 (tests, dev runs) | `par2cmdline` | `par2` | `par2cmdline` | `par2cmdline` |
| 7-Zip (tests, dev runs) | `7zip` | `7zip` | `7zip` | `7zip` |
| unrar (RAR tests) | `unrar` | `unrar` | `unrar` | `unrar` |
| ffmpeg (thumbnails) | `ffmpeg` | `ffmpeg` | `ffmpeg` | `ffmpeg` |
| git, curl, gh | `git curl gh` | `git curl gh` | `git curl gh` | `git curl github-cli` |

Tumbleweed one-liner for the tools most often missing:

```bash
sudo zypper install ShellCheck par2cmdline
```

When developing, `usenetdesk.sh run` uses the system `par2`, `7zz` and `ffmpeg` if the bundled copies are not present.
