# Handoff, 2026-12-25

## Where we are

Phases 0 to 6 work. The old management window was removed and is being redesigned with the user. Structure is agreed (Rules, Browsers, History, Settings); the visual design needs approval before building.

## Done this session

- Remembered rules keep the chosen profile, replace the earlier rule for the same site, and are saved before the app exits.
- Windows registration writes the keys Default apps needs (`RegisteredApplications` and a URL ProgId).
- `private`, global `stripTracking`, `unshorten` and `inventoryCacheTtl` now take effect. `unshortenTimeout` and per-rule `unshorten` were removed.
- Unreadable config, invalid regex and uninstalled browsers no longer drop links.
- Windows messages use a message box; `msg.exe` is missing on Home editions. No console window when a link is clicked.
- Browsers installed per user on Windows are discovered.
- The Native AOT build works again: the app resources are compiled in `AvaloniaApp.axaml`.
- CI runs on pull requests, and `v*` tags publish a GitHub release.

## Next

1. Build the config window as `askmefirst config`, also opened when the app starts without arguments.
2. Wire the `browsers` config section (custom apps, names, order) as part of that window. Nothing reads it yet.
3. macOS: handle the open-URL event. Until then the app cannot be the default browser there.
4. Register on a real Windows machine and click links end to end.
5. Tag the first release.

## Known gaps

- Library `#pragma` suppressions do not silence trim errors in the AOT compiler. Fix the cause instead.
- The launch benchmark measures in-process work only, not process start.

## Style rules

See `AGENTS.md`. Also: never use `var`, always use braces, one type per file, no dead code.
