# The window

The desktop window is a Blazor UI inside a Photino (WebKitGTK) shell, project `src/UsenetDesk.UI`, executable `usenetdesk`. Like the terminal UI it never touches the database or NNTP: everything goes through the daemon with `UsenetDesk.Client`. If the daemon is not running the window starts it (`usenetdeskd` next to the window, in `~/.local/bin`, or on `PATH`; `USENETDESK_DAEMON` overrides).

Run it with `./usenetdesk.sh run`.

## Structure

- `State/`: view models with no UI code, unit tested with `FakeDeskBackend`. `DiscussionsViewModel`, `ComposeViewModel`, `ServerSetupViewModel`, `ImageViewerViewModel`, `ImageCache`, `MessageFormatter`.
- `Components/`: small Razor components that only bind to the view models.
- `Pages/DiscussionsPage.razor`, `SearchPage.razor`, `QueuePage.razor`: one page per section, chosen by `NavigationViewModel`. The other sections keep their state while hidden. Discussions handles N (new post), R (reply), F5 (fetch), Esc (close).
- `Theming/`: turns theme colours into CSS variables. Sizes, fonts and spacing live in `wwwroot/css/tokens.css`; no component hard-codes them. A theme file at `~/.usenetdesk/themes/window.json` overrides the colours; otherwise the system dark or light setting is followed.
- `wwwroot/`: host page, styles and the icon sprite.

## Security

- Message text is drawn as text and links only, never as HTML.
- The page has a strict Content-Security-Policy: only the app itself and the `usenetdesk://` picture scheme.
- Pictures are served by a custom scheme from an in-memory cache (96 MB total, 20 MB each), raster types only (no SVG). Nothing is fetched from the internet.
- Links open in the system handler (`xdg-open`, http, https and mailto only) after a click.
- Developer tools are enabled in debug builds only.

## Search

Two tabs. **Releases** asks every enabled indexer at once through the daemon (duplicates merged, one failing indexer never hides the others) and can filter by category (Software, Audio, Video, Books map to the standard Newznab numbers). **Messages** searches the headers already stored. With no indexer set up, the Releases tab shows a short form that tests the address and key before saving. A release goes to the queue with Download; a message opens in Discuss.

## Queue

Lists downloads in progress and finished, refreshed every two seconds while the screen is open. Each job can be paused, resumed, removed, cleared, or opened in the file manager once complete; a failed job says why and Try again resumes it from the pieces already on disk. "Add an NZB file…" uses the system file dialog; files over 50 MB are refused.

Not in the window yet: indexer and download-folder management (arrives with the Settings screen), a global pause, speed limit and priorities (the daemon does not offer them yet).
