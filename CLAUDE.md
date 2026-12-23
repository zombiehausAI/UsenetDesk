# CLAUDE.md

Guidance for Claude Code in this repository. `SPEC.md` says what we are building; this file says how we work. Details live in `docs/`.

## Rules

### Structure
1. **One file, one class, one purpose.** A class may have several methods if they serve that purpose. The file name matches the class. Records, enums and interfaces get their own files.
2. **Keep files short.** About 120 to 500 lines is acceptable; split by purpose before a file passes 500. Smaller is fine when the purpose is small; never pad or merge to reach a length. Keep Razor components small and move logic into classes. Generated files (EF migrations) are exempt.
3. Separate code into the projects and folders in `SPEC.md`. Folders group by feature. Namespaces match folders.
4. No circular project references. UI projects never touch the database or NNTP directly; they go through the daemon via `UsenetDesk.Client`. The dependency graph is enforced by the architecture test.
5. No abstraction without a second real use or a testing need.

### Formatting
6. Strict OTBS in every language. **Never put an opening brace on its own line**, including namespaces, types and methods. `else`, `catch` and `finally` go on the same line as the closing brace. Braces are mandatory, even for one-line bodies. Namespaces use braces, not file-scoped declarations.
7. `.editorconfig` at the root enforces this; keep it in step with these rules.

### Editing
8. Edit one file at a time.
9. Before editing, check the whole project for what depends on that file (callers, interfaces, DI registration, project references, scripts, docs).
10. If an edit affects other files, update them one at a time before calling the task done.
11. Fix small, safe issues you find immediately and say what you fixed. For anything larger, report it instead of widening the task.

### Before finishing
12. Validate every file, not only the changed ones, with `./usenetdesk.sh check`, which runs:
    - `dotnet build -warnaserror`
    - `dotnet format --verify-no-changes`
    - `dotnet test`
    - `bash -n` on every shell script, plus `shellcheck`
    - parse checks for JSON, XML, SVG and project files
    - manual check of rules 1 and 6 (tools do not enforce all of it)
13. Report anything you could not run or verify. Do not call it passing.
14. No stubs, placeholders or TODOs in finished work.
15. Check current library documentation, versions and licenses before using a package. Ask before adding any dependency. No preview packages.
16. **Keep `README.md` current** as features land. In-depth documentation goes in `docs/`, linked from the README. Update docs in the same change as the code.

### Where things live (hard rules)
17. Everything the user owns (config, data, secrets, caches, logs, socket) lives in `~/.usenetdesk/`, mode 700. Never write elsewhere at runtime except the user-chosen downloads folder.
18. Install is user-level only (`~/.local`). **Never require or use sudo.** Scripts may print a `sudo` command for the user to run for system packages, but never run it.
19. **Every build, clean, test, publish, install and uninstall action goes through `usenetdesk.sh`.** Do not add other entry points; extend the script.
20. Uninstall removes everything except `~/.usenetdesk/`. `--purge` removes that as well.

### Code conventions
21. Nullable enabled, warnings are errors, analyzers on. Async with `CancellationToken` everywhere that does I/O. All stored times are UTC.
22. Comments explain why, not what.
23. Never log secrets (passwords, API keys, tokens). Use structured logging with redaction.
24. Run external tools (`par2`, `7zz`, `ffmpeg`) with argument arrays, never through a shell, and with timeouts.
25. Never render message text as raw HTML (no `MarkupString` on user content). Strip terminal control sequences in the terminal UI. Release builds disable webview devtools and block external navigation; links open in the system handler only after a click.
26. Every new setting is added to export/import with a round-trip test.

### Testing
27. Protocol parsers (NNTP, yEnc, JWZ threading, Newznab, NZB, subject parsing) are developed against fixture files.
28. NNTP behaviour is tested against an in-process fake NNTP server, not mocks.
29. Tests must pass without network, a display or real Usenet access.
30. Each screen has a manual WebKitGTK checklist in `docs/testing.md`, since that cannot be automated.

### UI process
31. For each screen, show a static HTML mockup (using the real theme tokens, in `design/`) with realistic content including empty and error states. **Wait for approval before building it.**
32. No hard-coded colors, fonts, sizes, spacing or radii. Everything comes from theme tokens.

### Git and releases
33. Branches: `main` (releases) and `dev` (development). Work on `dev`; merge to `main` to release. Only `main` builds on GitHub.
34. Commit messages follow Conventional Commits (`feat:`, `fix:`, `docs:`, `chore:`, `refactor:`, `test:`). `feat:` bumps minor, `fix:` bumps patch, `!` or `BREAKING CHANGE:` bumps major. CI computes the version; never hand-edit `VERSION` on `main`.
35. Never commit secrets, `.db` files, downloaded content or build output.

## Commands

All through `./usenetdesk.sh <command>` (see `docs/build-and-release.md`):
`build`, `clean`, `test`, `format`, `lint`, `check`, `run`, `daemon`, `tui`, `publish`, `package`, `install`, `update`, `uninstall [--purge]`, `status`, `doctor`, `version`.

## Layout

See `SPEC.md` for projects and `docs/architecture.md` for the dependency graph and design notes.
