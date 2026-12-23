#!/usr/bin/env bash
# UsenetDesk: the single entry point for build, test, check, run and (later) packaging.
# Never uses sudo. See docs/build-and-release.md.
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
VERSION="$(tr -d '[:space:]' < "${ROOT_DIR}/VERSION" 2>/dev/null || echo "0.0.0")"
SOLUTION="${ROOT_DIR}/UsenetDesk.slnx"
MAX_LINES=500

if [[ -t 1 && -z "${NO_COLOR:-}" ]]; then
    RED=$'\e[31m'; GREEN=$'\e[32m'; YELLOW=$'\e[33m'; BOLD=$'\e[1m'; RESET=$'\e[0m'
else
    RED=""; GREEN=""; YELLOW=""; BOLD=""; RESET=""
fi
info() { echo "${BOLD}==>${RESET} $*"; }
ok()   { echo "${GREEN}[ok]${RESET} $*"; }
warn() { echo "${YELLOW}[warn]${RESET} $*" >&2; }
die()  { echo "${RED}[error]${RESET} $*" >&2; exit 1; }
have() { command -v "$1" >/dev/null 2>&1; }

usage() {
    cat <<EOF
UsenetDesk v${VERSION}

Usage: ./usenetdesk.sh <command>

Develop:
  build        Build the solution
  clean        Remove bin/, obj/ and dist/
  test         Run all tests
  format       Apply dotnet format
  lint         Check scripts, data files, brace style, file length
  check        Everything required before finishing (build -warnaserror, format, test, lint)
  run          Launch the window
  daemon       Run usenetdeskd in the foreground
  tui          Run the terminal UI

Release and install:
  publish      Self-contained linux-x64 publish into dist/
  package      Build dist/usenetdesk-vX.Y.Z-linux-x64.tar.gz (+ .sha256)
  install      Install for the current user (~/.local)
  update       Install the newest GitHub release
  uninstall    Remove the installation (add --purge to also remove ~/.usenetdesk)
  status       Show what is installed

Other:
  doctor       Check system dependencies
  version      Print the version
  help         Show this help
EOF
}

# ---------------------------------------------------------------- helpers

# Lists tracked-style source files (no build output, no VCS folders), NUL separated.
find_files() { # find expression...
    find "${ROOT_DIR}" \
        \( -name bin -o -name obj -o -name .git -o -name dist -o -name node_modules -o -name .vs \) -prune -o \
        -type f \( "$@" \) -print0
}

project_for() { # name -> csproj path or empty
    local path="${ROOT_DIR}/src/UsenetDesk.$1/UsenetDesk.$1.csproj"
    [[ -f "${path}" ]] && echo "${path}" || true
}

run_project() { # name, label
    local project
    project="$(project_for "$1")"
    [[ -n "${project}" ]] || die "$2 does not exist yet (see the build order in SPEC.md)."
    dotnet run --project "${project}" -- "${@:3}"
}

not_yet() {
    die "'$1' arrives with build step 10 (packaging and install). Use build, test and check for now."
}

# ---------------------------------------------------------------- commands

cmd_build() {
    dotnet build "${SOLUTION}" "$@"
}

cmd_clean() {
    info "Cleaning"
    dotnet clean "${SOLUTION}" --verbosity quiet || true
    find "${ROOT_DIR}" -type d \( -name bin -o -name obj \) -not -path "*/.git/*" -prune -exec rm -rf {} +
    rm -rf "${ROOT_DIR}/dist"
    ok "Clean"
}

cmd_test() {
    dotnet test --solution "${SOLUTION}" "$@"
}

cmd_format() {
    dotnet format "${SOLUTION}"
}

lint_shell() {
    local failed=0 file
    while IFS= read -r -d '' file; do
        bash -n "${file}" || { echo "syntax error: ${file}" >&2; failed=1; }
    done < <(find_files -name '*.sh')

    if have shellcheck; then
        while IFS= read -r -d '' file; do
            shellcheck -S warning "${file}" || failed=1
        done < <(find_files -name '*.sh')
    elif [[ -n "${CI:-}" ]]; then
        warn "shellcheck is required in CI"
        failed=1
    else
        warn "shellcheck not installed: shell scripts were only syntax-checked (bash -n)."
    fi
    return "${failed}"
}

lint_data() {
    local failed=0 file
    have python3 || { warn "python3 not found: JSON/XML parse checks skipped."; return 0; }
    while IFS= read -r -d '' file; do
        python3 -I - "${file}" <<'PY' || { echo "does not parse: ${file}" >&2; failed=1; }
import json, sys
import xml.etree.ElementTree as ET
path = sys.argv[1]
if path.endswith(".json"):
    with open(path, encoding="utf-8") as handle:
        json.load(handle)
else:
    ET.parse(path)
PY
    done < <(find_files -name '*.json' -o -name '*.xml' -o -name '*.svg' -o -name '*.csproj' -o -name '*.props' -o -name '*.targets' -o -name '*.slnx')
    return "${failed}"
}

# Rules 1, 2 and 6 as far as a script can check them.
lint_style() {
    local failed=0 file lines
    while IFS= read -r -d '' file; do
        case "${file}" in */Migrations/*) continue ;; esac
        if grep -nE '^[[:space:]]*\{[[:space:]]*$' "${file}" >/dev/null; then
            echo "opening brace on its own line: ${file}" >&2; failed=1
        fi
        if grep -nE '^[[:space:]]*namespace [^{]*;[[:space:]]*$' "${file}" >/dev/null; then
            echo "file-scoped namespace (use a braced namespace): ${file}" >&2; failed=1
        fi
        lines="$(wc -l < "${file}")"
        if (( lines > MAX_LINES )); then
            echo "${lines} lines (limit ${MAX_LINES}), split by purpose: ${file}" >&2; failed=1
        fi
    done < <(find_files -name '*.cs' -o -name '*.razor')

    # One top-level type per .cs file, named like the file (rule 1). Heuristic: count type declarations at namespace level.
    while IFS= read -r -d '' file; do
        case "${file}" in */Migrations/*) continue ;; esac
        local count
        count="$(grep -cE '^    (public |internal )?(sealed |static |abstract |partial |readonly )*(class|record|struct|interface|enum) ' "${file}" || true)"
        if (( count > 1 )); then
            echo "${count} top-level types in one file (one file, one class): ${file}" >&2; failed=1
        fi
    done < <(find_files -name '*.cs')
    return "${failed}"
}

cmd_lint() {
    local failed=0
    info "Shell scripts"; lint_shell || failed=1
    info "Data and project files"; lint_data || failed=1
    info "Style (braces, namespaces, file length, one type per file)"; lint_style || failed=1
    (( failed == 0 )) || die "lint failed"
    ok "lint"
}

cmd_check() {
    info "Build (warnings are errors)"
    dotnet build "${SOLUTION}" -warnaserror
    info "Format"
    dotnet format "${SOLUTION}" --verify-no-changes
    info "Tests"
    dotnet test --solution "${SOLUTION}"
    cmd_lint
    ok "All checks passed. Still verify rules 1 and 6 by eye, and run anything this script could not (see warnings above)."
}

cmd_run()    { run_project UI "the window" "$@"; }
cmd_daemon() { run_project Daemon "the daemon" "$@"; }
cmd_tui()    { run_project Tui "the terminal UI" "$@"; }

cmd_doctor() {
    echo "=== UsenetDesk system check ==="
    local missing=0 tool
    for tool in dotnet git curl; do
        if have "${tool}"; then echo "  [OK]   ${tool}"; else echo "  [MISS] ${tool}"; missing=1; fi
    done
    for tool in shellcheck par2 7zz unrar ffmpeg xdg-open; do
        if have "${tool}"; then echo "  [OK]   ${tool}"; else echo "  [opt]  ${tool} (not found)"; fi
    done

    local libs
    libs="$(ldconfig -p 2>/dev/null || /sbin/ldconfig -p 2>/dev/null || true)"
    local entry
    for entry in "libwebkit2gtk-4.1:WebKitGTK 4.1 (the window)" "libgtk-3:GTK 3 (window, tray)" \
                 "libayatana-appindicator3:AppIndicator (tray, optional)" "libnotify:libnotify (notifications, optional)"; do
        if grep -q "${entry%%:*}" <<<"${libs}"; then echo "  [OK]   ${entry#*:}"; else echo "  [MISS] ${entry#*:}"; fi
    done
    echo
    echo "Package names for your distro: docs/dependencies.md"
    return "${missing}"
}

cmd_version() { echo "${VERSION}"; }

case "${1:-help}" in
    build)     shift; cmd_build "$@" ;;
    clean)     cmd_clean ;;
    test)      shift; cmd_test "$@" ;;
    format)    cmd_format ;;
    lint)      cmd_lint ;;
    check)     cmd_check ;;
    run)       shift; cmd_run "$@" ;;
    daemon)    shift; cmd_daemon "$@" ;;
    tui)       shift; cmd_tui "$@" ;;
    publish|package|install|update|uninstall|status) not_yet "$1" ;;
    doctor)    cmd_doctor ;;
    version)   cmd_version ;;
    help|-h|--help) usage ;;
    *) echo "Unknown command: $1" >&2; usage; exit 1 ;;
esac
