# Handoff, 2026-12-26

## Where we are

Phases 0 to 7 work. The config window follows the mockup the user chose: Rules, Browsers, History, Settings.

## Done this session

- Remembered rules keep the chosen profile, replace the earlier rule for the same site, and are saved before the app exits.
- Windows registration writes the keys Default apps needs (`RegisteredApplications` and a URL ProgId).
- `private`, global `stripTracking`, `unshorten` and `inventoryCacheTtl` now take effect. `unshortenTimeout` and per-rule `unshorten` were removed.
- Unreadable config, invalid regex and uninstalled browsers no longer drop links.
- Windows messages use a message box; `msg.exe` is missing on Home editions. No console window when a link is clicked.
- Browsers installed per user on Windows are discovered.
- The Native AOT build works again: the app resources are compiled in `AvaloniaApp.axaml`.
- Config window in `src/AskMeFirst.ConfigUi`, opened by `askmefirst config` or without arguments.
- `picker` config section sets order, names and visibility. `browsers` adds or overrides apps.
- Entries missing from the config file keep their defaults instead of becoming null.
- The picker opens under the mouse pointer, shows its keys, and opens private windows with `Ctrl`.
- Rules can be limited to the app a link came from (`fromApp`, Windows and macOS), in the picker, the rule editor and the config file.
- The user tried the Windows build as default browser and it works.
- macOS receives links through the open-URL event and reads the source app from it (`MacOsLinks`, `MacOsSourceApps`). Checked on a real Mac with a test app sending links, with the screen locked.
- CI runs on pull requests, and `v*` tags publish a GitHub release.

## Next

1. Tag the first release, after the user agrees.
2. Source-app rules on Linux (X11 active window), if the user wants them.
3. macOS: try the app as the default browser, and check that the picker takes keyboard focus.

## Known gaps

- macOS: windows cannot open while the display is asleep; Avalonia fails to start its render timer (-6661).
- Library `#pragma` suppressions do not silence trim errors in the AOT compiler. Fix the cause instead.
- Saving from the window drops comments in the config file.
- The app has no icon of its own.
- Config records use `set`, not `init`: the JSON source generator nulls missing `init` properties.
- The launch benchmark measures in-process work only, not process start.

## Style rules

See `AGENTS.md`. Also: never use `var`, always use braces, one type per file, no dead code.
