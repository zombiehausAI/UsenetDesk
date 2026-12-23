# Terminal UI

`./usenetdesk.sh tui` (or `usenetdesk-tui` once installed) is a keyboard-driven reader and poster. It talks to the background service, which it starts if needed.

## First run

With no news server saved, a form asks for your provider's details. The connection is tested before anything is saved, and the password is stored encrypted. Press Esc to skip and come back later.

## Keys

| Screen | Keys |
|---|---|
| Everywhere | arrows or `j`/`k` move, `Enter` opens, `Esc` or `q` goes back, `Ctrl+C` quits |
| Groups | `a` subscribe, `u` unsubscribe (asks first), `s` fetch headers, `/` search, `n` new post, `?` help |
| Threads | `Enter` read, `r` reply, `n` new post, `m`/`M` mark read/unread, `s` fetch headers |
| Message | `Space`/`b` page, `a` attachments, `r` reply |
| Attachments | `Enter` opens an image in your viewer (`xdg-open`) |

## Posting

`n` or `r` opens your editor (`$VISUAL`, then `$EDITOR`, then `nano`) on a file with `Newsgroups:` and `Subject:` lines, a blank line and the body. Saving and quitting shows a preview with the checks (for example an empty subject). Only `y` in the preview sends; `Enter` never does. `Esc` keeps the draft. If you quit the editor without changing anything, the draft is discarded. A retry never posts twice.

## Safety

- Message text has terminal escape sequences and control characters removed before it is drawn.
- Only images open from the message screen; they are saved with mode 0600 under `~/.usenetdesk/cache/`.
- Compose files live in `~/.usenetdesk/cache/compose/` (mode 0700) and are deleted afterwards.

## Colours

The TUI uses `~/.usenetdesk/themes/terminal.json` if present (same schema as other themes), otherwise the built-in dark theme. A bad theme falls back and says why. `NO_COLOR=1` turns colours off; reverse video and bold mark the selection.
