# Decisions Log

All design decisions made during planning, with rationale. New contributors should read this first.

**Session date**: 2026-06-26
**Status**: Planning closed. Phase 0 (bootstrap) starting.

Phase 2 update (2026-06-28): decisions 45–54 added during Phase 2 code-quality pass. See [`docs/architecture.md`](./architecture.md) and the cumulative count below.

Phase 3 update (2026-06-28): decisions 55–70 added after grill session. See [`docs/phase-3-design.md`](./phase-3-design.md).

---

## 1. Project name: AskMeFirst

**Rationale**: The name is the pitch. AskMeFirst is a rebuttal to the default-browser behavior of opening links immediately, ignoring user intent. The picker "asks first" before defaulting; "remember" actions lock in decisions forever.

## 2. Language: C#

**Rationale**: Mature cross-platform GUI (Avalonia), clean system integration on all 3 OSes, mainstream readability. See [language-decision.md](./language-decision.md).

**Alternatives considered**: Kotlin (JVM cold start kills the <3s budget; Kotlin/Native desktop tooling too immature).

## 3. Runtime: .NET 10 LTS + Native AOT

**Rationale**: .NET 10 is the current LTS (released Nov 2025, supported until Nov 2028). .NET 9 went EOL in May 2026, just before this project started. Native AOT gives sub-100 ms cold start, single binary distribution, no runtime dependency.

**Alternatives considered**: .NET 9 (EOL'd), .NET 8 LTS (would also work, shorter runway), .NET 11 preview (not stable).

## 4. Daemon mode: Dropped for v1

**Rationale**: Every daemon-driven feature has a stateless equivalent that works fine. No long-running process = no crash recovery, no memory leaks, no in-place upgrade headaches. Add a daemon later in Phase 8+ if a use case (e.g. system tray icon) demands it.

**Reconsider**: if a system tray icon becomes a daily-driver requirement.

## 5. Config format: JSON (with comment-tolerant parser)

**Rationale**: `System.Text.Json` native, AOT-safe, fastest parsing. We configure `JsonCommentHandling.Skip` so the file accepts JSONC-style `//` and `/* */` comments — addresses the main reason people pick YAML over JSON for config. Zero new dependencies.

**Alternatives considered**: YAML (3-10× slower parsing, no .NET BCL support, AOT caveats, Norway/billion-laughs pitfalls), TOML (also a clean pick, slightly less common in tooling).

**Note**: User said manual config editing is not needed once the management UI ships. Comments still supported for the rare hand-edit case.

## 6. App tags: Dropped

**Rationale**: Tag grouping would matter at scale, but with no source-app concept in v1 we don't need indirection. URL patterns and pinned profiles carry the routing signal on their own.

**Reconsider**: only if we re-introduce source-app detection later.

## 7. Config sync across machines: Not considered for v1

**Rationale**: User explicitly deprioritized cross-OS config sharing. Per-OS configs are fine.

## 8. Rule schema: URL-based only

**Rationale**: URL-based predicates cover the routing signals the user cares about (`UrlMatchesAny`, `UrlMatchesAll`, `UrlRegex`, `SchemeIn`). Source-app detection was attempted but is unreliable on Linux (`systemd` shows up as parent) and Windows (no caller contract). Time-of-day and running-browser predicates were dropped alongside source-app to avoid feature drift.

**Predicates included**: `UrlMatchesAny`, `UrlMatchesAll`, `UrlRegex`, `SchemeIn`.
**Predicates excluded**: `ProcessIn`, `TimeBetween`, `WeekdayIn`, `BrowserRunning`, `tag_in`.

## 9. Source-app detection: Dropped entirely

**Rationale**: Cross-platform source-app identity is unreliable. Windows has no caller contract in `ShellExecuteEx`. Linux PPID is commonly `systemd` under modern launchers. macOS would need Apple Events plus Accessibility permission. Routing on URL rules keeps the engine deterministic across OSes; if a future use case needs source context, it ships as opt-in per platform.

**Reconsider**: only as opt-in per-platform addition; never as a core rule predicate.

## 10. Browser profile management: P2 (auto-discovered)

**Rationale**: P0 (no profiles) too coarse — Firefox users with work/personal profiles can't route per-profile. P1 (hardcoded config) requires manual maintenance when profiles change. P2 auto-discovers via `Local State` JSON (Chromium) or `profiles.ini` (Firefox) — surfaces all profiles automatically. User pins/hides via config or management UI (Phase 7+).

**User mentioned**: Firefox Containers support is a future extension. Schema can accommodate via `container` field when ready.

## 11. Picker triggering philosophy: A — rules-first fallback

**Rationale**: "Ask me first" is the *learning* philosophy, not the *daily-driving* philosophy. The picker's job is to gather decisions that *become* rules via "remember." After a week of "remember" actions, picker rarely fires. That's success.

**Alternatives considered**: B (always ask — too annoying), C (confidence threshold — premature optimization).

## 12. Dependency injection: A — hand-rolled composition root

**Rationale**: v1 has ~10 services, all effectively singleton. Manual wiring is ~50 LOC and totally readable. Zero new dependencies, AOT-friendly, "understand all the code." M.E.DI's transitive deps (logging, options, hosting) bump binary size and complicate AOT trim.

**Reconsider**: if dep graph grows past ~20 services with mixed lifetimes. Migrate to M.E.DI later — pure additive change.

## 13. Windows registration: A — StartMenuInternet + Default Apps prompt

**Rationale**: Clean Microsoft-blessed path. One-time 10s user friction. No fragile `UserChoice` registry hacks that break on Windows updates.

**Alternatives considered**: B (URL protocol handler only — too invisible), C (hybrid — doubles registration code), D (UserChoice hack — fragile, actively worked against by Microsoft).

## 14. macOS registration: A — bundle + System Settings prompt

**Rationale**: Mirrors the Windows decision for consistency. Apple's supported path. The one-time System Settings click is small friction.

**Alternatives considered**: B (programmatic — Apple still requires first manual set; brittle), C (handler-only — too invisible).

**Note**: v1 ships unsigned. Right-click → Open on first launch. Phase 9 adds signing + notarization if sharing with others.

## 15. Linux registration: A — xdg-mime + .desktop file

**Rationale**: Standard freedesktop path, zero user action, works on GNOME/KDE/XFCE/Sway/Hyprland/etc. C (per-DE deep integration) is an unmaintainable nightmare.

**Edge cases handled**: Flatpak/Snap browsers (`.desktop` files scanned from their export paths), Wayland (no special handling needed), per-user vs system-wide install (`--system` flag in Phase 9).

## 16. Picker UI: Centered modal, single screen, browser buttons + remember radios

**Rationale**: "Ask me first" demands attention — modal is the right shape. Browser pane uses buttons (click or Enter commits immediately — no phantom "select then confirm"). Remember pane uses radios (state-only — clicking doesn't commit). Default remember = "Just this once" so plain Enter does the safe thing.

**Two flows**:
- *Ignore*: 1 action (default Enter opens with "Just this once")
- *Remember*: 2 actions (set remember radio + click browser)

**Layout**: ~720×440 px, two side-by-side panels. Smaller displays stack vertically. Live URL display (short URL → resolved URL) when Unshortener is in flight.

## 17. Unshortener triggering: Picker-only + known shortener domain + async

**Rationale**: User clarification. Unshortener runs ONLY when:
1. Picker would show (no rule matched)
2. URL is from known shortener domain (built-in list + user extensions)
3. Async, with live UI update — picker is fully interactive during Unshortening
4. User choice stands regardless of Unshortening state

**Why this matters**: Short URLs hide their destination. Without Unshortening, `t.co/abc` would route based on the short domain (Twitter = personal Chrome). With Unshortening, the picker shows the resolved URL (e.g. `company.atlassian.net/...`), letting the user pick based on the actual destination.

**No browser extension**: The browser itself follows redirects natively after we hand it the URL. We don't need to swap tabs.

## 18. Known shortener domains: Built-in default + user extensions

**Rationale**: Built-in list (~27 entries: t.co, bit.ly, tinyurl.com, etc.) covers 95% of cases. User extension via `UnshortenDomainsExtra` handles the long tail (internal company shorteners). `Unshorten_domains_override: true` replaces entirely for power users.

**Management UI**: configurable in Phase 7+.

## 19. Tracking parameters: Built-in default + user extensions (parallel to shorteners)

**Rationale**: Same pattern. Built-in list (~30 entries: utm_*, fbclid, gclid, mc_eid, _ga, ref, etc.) covers 95%. User extension via `TrackingParamsExtra`. `TrackingParamsOverride: true` replaces entirely.

**Trigger**: `settings.StripTracking: true` by default. Per-rule override via `then.StripTracking: bool`.

## 20. "Just this once" semantics: Forever

**Rationale**: User explicitly didn't want to remember, so the URL gets no rule and the picker shows again on the next click. No session cache, no TTL. Stays consistent with the "I didn't want to remember" intent.

## 21. Picker dismissal: Nothing opens

**Rationale**: `Esc` and closing the window cancel — no browser opens, URL is dropped. No auto-timeout. No "fall back to system default." User keeps full control. That's the "ask me first" promise.

## 22. License: MIT

**Rationale**: Permissive, standard for tools, ~everyone understands it. If you ever want to share or accept outside contributions, MIT is the path of least friction.

## 23. Telemetry: None

**Rationale**: This tool sees every URL the user clicks — including work URLs, auth tokens in query strings, internal tools. Even "anonymous" telemetry is a poor fit. Logging goes to stderr (`--verbose`) and a local usage log for the suggestion engine (Phase 7+). No HTTP calls to any server, ever, in v1.

## 24. macOS code signing: Unsigned for v1

**Rationale**: Right-click → Open on first launch is acceptable friction. Avoids $99/yr Apple Developer account + CI signing/notarization setup. Phase 9 revisits if/when sharing with others.

## 25. Update mechanism: Manual download for v1

**Rationale**: User direction. Manual download for v1; package managers (**winget, brew, apt**) on the Phase 9 roadmap. `askmefirst update` command also deferred to Phase 9, behind explicit opt-in (no background checks for privacy).

---

## Phase 2 decisions (added 2026-06-28)

## 45. Predicate evaluation: Strategy pattern (`IPredicateMatcher` per field)

**Rationale**: Phase 2's `PredicateEvaluator.Matches` had a 237-line if-chain over 8 predicate fields. Strategy pattern lets each field own its match logic. Adding a predicate = one new class + register in `RoutingDefaults.Matchers()`. No edit to `PredicateEvaluator`.

## 46. Rule routing: Strategy + Pipeline + Result type mix

**Rationale**: `RuleRouter` had grown 9 dependencies and mixed responsibilities. Split into:
- `ITargetResolver` strategy per selection mode (Explicit / Rule / Fallback)
- `IRoutingExecutor` extracted as separate component
- `RoutingOutcome` as discriminated union (Success / Failure)
- `RoutingIntent` carries per-resolver metadata

## 47. `RoutingIntent` carries `NotFoundExitCode` + `NotFoundMessagePrefix`

**Rationale**: `IntentSource` enum inside `ResolveOutcome` leaked chain knowledge into the executor. Replaced with intent metadata that the executor reads opaquely — resolvers self-describe "if my target browser is missing, here's the exit code + message prefix."

## 48. `RoutingOutcome` as discriminated union

**Rationale**: Scattered `return 4` / `return 5` / `return 0` made routing exit codes hard to track. Abstract record + `Success` / `Failure` sealed records force callers to switch on outcome kind.

## 49. `IRoutingExecutor` extracted as a separate component

**Rationale**: Owns the lookup → profile → strip pipeline. `RuleRouter` no longer knows about inventory or stripper; one fewer responsibility per component.

## 50. `RoutingExitCode` enum replaces magic ints

**Rationale**: 0/2/3/4/5 scattered across routing logic was unreadable. Named members (`Success`, `NoBrowsersDiscovered`, `BrowserNotFound`, `RuleBrowserNotFound`, `NoRouteFound`) make switch statements self-documenting.

## 51. `ProfileSpec` (config) and `BrowserProfile` (runtime) are distinct types

**Rationale**: Config-side spec is the user's stable identity; runtime-side profile is what the platform layer discovered. Conflating them muddled ownership. Two types, clean mapping.

## 52. Top-level `profiles:` section + `then.profileId` (stable ID)

**Rationale**: Old `then.profile` matched on string (name/directory) — fragile. New `ProfileSpec.Id` is the stable handle. Rules reference profiles by ID, not by display string.

## 53. `ConfigValidator` runs at load time

**Rationale**: Unique IDs and reference resolution are best checked once at load. On any validation error → fall back to embedded defaults + log all errors. Keeps runtime routing logic trusting validated input.

## 54. Profile mismatch is soft-fail; browser mismatch is hard-fail

**Rationale**: A rule pointing at a missing profile should warn + fall back to default profile (user might have renamed it). A rule pointing at a missing browser should hard-fail with distinct exit code (user intent is unambiguous).

---

## Phase 3 decisions (added 2026-06-28)

## 55. Picker integration: new `ShowPicker(PickerRequest)` outcome variant

**Rationale**: The picker is a third routing outcome (gates on user input, doesn't launch anything), not a routing intent. Putting it in `RoutingOutcome` admits that to the type system — symmetric with the existing `Success`/`Failure` split. Resolvers stay focused on routing intent; the router handles the picker at the outcome-switch level.

**Alternative rejected**: `PickerFallbackResolver` returning a sentinel `__picker__` `RoutingIntent`. Rejected because the executor would have to special-case the sentinel — same kind of chain-knowledge leak that Phase 2 decision #47 just removed.

## 56. Single binary, in-process Avalonia, deferred init on `pick` command

**Rationale**: Phase 9 distribution story (winget / brew / apt) requires a single binary. Splitting CLI and picker into two artifacts breaks that. Avalonia is statically linked but only initialized when the `pick` command fires — CLI cold-start (~46ms) is unchanged.

**Implementation**: `Program.cs` dispatches: `pick` → builds Avalonia app, blocks on window close; everything else → today's CLI path, Avalonia untouched.

## 57. Five remember radios per existing `rule-engine.md` table

**Rationale**: Already documented in [`docs/rule-engine.md`](./rule-engine.md#rule-generation-from-picker-remember). Picker implements the documented schema; no new design needed. Radios are dynamic (3, 4, or 5 visible depending on whether source-app detection succeeded and whether URL has a host).

## 58. Forget mechanism deferred to Phase 7+ management UI

**Rationale**: The picker only fires on unruled URLs. Once a rule exists, the picker vanishes for that URL. v1 has no in-app path to "I changed my mind about a rule" — user must edit JSON. Phase 7+ management UI provides proper rule editing. Adding a half-baked forget CLI command now is scope creep.

## 59. MVVM with CommunityToolkit.Mvvm (UI surfaces use standard toolkits)

**Rationale**: Hot-path CLI uses minimalism (no DI framework, no CommunityToolkit.Mvvm). UI surfaces (picker, future management UI) use the standard MVVM toolkit — speed is no longer relevant because user latency dwarfs startup cost. Code structure matters more once a user is in front of the screen.

**Cross-cutting principle**: "Hot-path CLI ≠ UI surface." CLI = no deps, hand-rolled composition. UI = standard toolkits, idiomatic patterns.

## 60. State machine: flat `PickerStatus` enum + `[ObservableProperty]` + raw `Task`

**Rationale**: ~5 transitions in one method (Loading → Resolving → Ready → Committing → Done). GoF state pattern earns its keep when state objects have entry/exit behavior. Here the only behavior is "set property," which `[ObservableProperty]` does for free. State pattern would be over-engineering.

## 61. Unshortener cancellation on commit via `CancellationToken`

**Rationale**: The unshortener Task starts before the picker shows and races against user input. If user commits before it resolves, cancel the Task — don't leave it running in the background. User choice stands regardless of resolution state (per architecture.md).

## 62. Config write off-thread; UI closes immediately on commit

**Rationale**: JSON write is ~ms but on slow disks or contention it could block. User shouldn't wait for the picker to write to disk. Close UI immediately, fire config write in background. Browser launch is sync (parent blocks until browser process starts).

## 63. Silent fallback to original URL on unshortener failure

**Rationale**: Network errors, DNS failures, redirect loops — picker shouldn't expose plumbing. On any unshortener exception or timeout, fall back to the original URL silently. User makes the decision based on the URL they clicked.

## 64. Window position: source-app-center where easy, else active-monitor center

**Rationale**: "Ask me first" needs visibility. Best position is over the source app (user just clicked a link there). Fall back to active-monitor center when source-app-window detection is hard (Linux DE-dependent, no portable API).

**Implementation**:
- Windows: `GetWindowRect` on parent PID (easy — we already have parent PID from source-app detection).
- macOS: `CGWindowListCopyWindowInfo` with source app's PID (easy).
- Linux: fall back to active-monitor center. Per-DE source-window detection is unmaintainable.

## 65. Window modeless + always-on-top (not modal)

**Rationale**: Modal blocks the user from the very thing they're routing to (e.g., they can't see the Slack link they're trying to remember context for). Modeless + always-on-top lets them glance at the source app, return, and pick. Visibility comes from always-on-top, not modal blocking.

## 66. X / Esc / Cancel all → `PickerResult.Cancelled`

**Rationale**: Single semantic for "user wants out." Reinforces existing decision #21: "Esc and closing the window cancel — no browser opens, URL is dropped."

## 67. Standard Windows keyboard navigation

**Rationale**: Tab cycles controls, arrows cycle within current group, 1-9 hotkeys for top 9 browser buttons, Enter on focused control commits, Esc cancels. Zero learning curve — every Windows dialog works this way.

**Why not vim-style**: Single-screen picker doesn't warrant dual-mode complexity. Power users can still drive everything via Tab + arrows.

**Note (2026-06-29)**: Split-role arrow navigation — Up/Down cycles within the currently focused section only (browsers among themselves with wrap, radios among themselves with wrap); Left/Right switches sections using each section's own remembered cursor (no cross-section index transfer). Per-section `_browserCursor` + `_rememberCursor` fields; `SyncCursorToFocus()` reconciles them at the start of every keypress so external focus changes (Tab, click) don't drift. See [PickerWindow.axaml.cs](../../src/AskMeFirst.Picker/Views/PickerWindow.axaml.cs).

## 67b. Radio option focus highlight mirrors browser button

**Rationale**: Default Fluent `RadioButton` focus ring is too subtle for users to spot which remember option is currently keyboard-focused. Wrapped each radio's content in a `Border` with class `rememberOptionCard`; styled it identically to `PART_BrowserButton` (light blue `#E5F1FB` background + accent `#0F6CBD` border on focus, plus hover state). Same problem we solved for buttons in the prior session; applied the fix to radios for parity.

**Alternative considered**: set `RadioButton.Background` / `BorderBrush` directly via `:focus` style. Tested mentally — Avalonia's default RadioButton template doesn't render those properties as a visible border, so a Border wrapper is required.

## 68. Initial focus on first browser button; "Just this once" preselected

**Rationale**: Default Enter = safe ignore-flow (one action: launch first browser with no rule written). Matches the existing decision #20: "Just this once" is the default remember semantic.

## 69. `ProfileSpec.Pinned: bool` (default false)

**Rationale**: Sidesteps the 1-9 hotkey limit cleanly. Users with >9 (browser, profile) tuples pin their favorites; picker shows pinned-only. Phase 7+ management UI provides pin/unpin surface.

**Default behavior**: if no profiles are pinned, picker shows ALL profiles (sensible first-time-user default). Users opt into pinning via management UI.

## 70. Post-commit browser-launch failure → OS notification (not silent, not picker re-show)

**Rationale**: User clicked a link and made a decision. Silent failure is a UX hole. Re-showing the picker disrespects the user's commit. System-default-browser fallback surprises the user (they explicitly picked X, not default). OS notification is modern, non-intrusive, and informative ("Couldn't open Chrome. URL is in usage log so you can re-click.")

## 71. Arrow-key roles split between sections

**Rationale**: Two-column picker needs two distinct roles — Up/Down cycle within the focused section (vertical list nav, with wrap), Left/Right switch sections (column nav, with each section's own remembered cursor). This matches every 2D grid picker / settings dialog in mainstream UIs and avoids the awkward "Up from last browser jumps to first radio" surprise of a flat list. Per-section cursors (`_browserCursor`, `_rememberCursor`) mean Right→Left round-trips restore the user's last position in each list independently.

**Alternatives considered**:
- **Flat ordered list** (earlier draft) — same key handles all four directions, walks `[browsers...] + [radios...]` with wrap. Rejected: conflated roles, jumped sections on Up/Down when user didn't expect it.
- **2D grid with row-wrap** — Up/Down in browsers stays, but Right from last browser goes to first browser in next row. Rejected: 2-row layout doesn't justify the complexity.

---

## Summary table

| # | Decision | Pick |
|---|---|---|
| 1 | Project name | AskMeFirst |
| 2 | Language | C# |
| 3 | Runtime | .NET 10 LTS + Native AOT |
| 4 | Daemon mode | Dropped for v1 |
| 5 | Config format | JSON (comment-tolerant parser) |
| 6 | App tags | Dropped |
| 7 | Cross-OS config sync | Not considered for v1 |
| 8 | Rule schema | Rich (per docs) |
| 9 | Source-app detection | L1 (process name only) |
| 10 | Browser profile management | P2 (auto-discovered) |
| 11 | Picker triggering philosophy | A — rules-first fallback |
| 12 | Dependency injection | A — hand-rolled composition root |
| 13 | Windows registration | A — StartMenuInternet + Default Apps prompt |
| 14 | macOS registration | A — bundle + System Settings prompt |
| 15 | Linux registration | A — xdg-mime + .desktop |
| 16 | Picker UI | Centered modal, single screen, browser buttons + remember radios |
| 17 | Unshortener triggering | Picker-only + known shortener + async |
| 18 | Shortener domains | Built-in default + user extensions |
| 19 | Tracking parameters | Built-in default + user extensions |
| 20 | "Just this once" | Forever (no rule, picker reappears) |
| 21 | Picker dismissal | Nothing opens |
| 22 | License | MIT |
| 23 | Telemetry | None |
| 24 | macOS signing | Unsigned |
| 25 | Update mechanism | Manual for v1; winget/brew/apt in Phase 9 |
| 45 | Predicate evaluation | Strategy pattern (`IPredicateMatcher` per field) |
| 46 | Rule routing | Strategy + Pipeline + Result type mix |
| 47 | RoutingIntent metadata | `NotFoundExitCode` + `NotFoundMessagePrefix` (no enum leak) |
| 48 | RoutingOutcome | Discriminated union (abstract record + Success/Failure) |
| 49 | RoutingExecutor | Extracted as `IRoutingExecutor` separate component |
| 50 | RoutingExitCode | Enum replaces magic ints |
| 51 | ProfileSpec vs BrowserProfile | Distinct types (config-side vs runtime-side) |
| 52 | Profile reference | Top-level `profiles:` section + `then.profileId` (stable ID) |
| 53 | ConfigValidator | Runs at load time; fall back to defaults on error |
| 54 | Profile mismatch | Soft-fail (warn + default); browser mismatch hard-fail |
| 55 | Picker integration | `ShowPicker(PickerRequest)` outcome variant |
| 56 | Packaging | Single binary, in-process Avalonia, deferred init |
| 57 | Remember radios | 5 per `rule-engine.md` (dynamic count 3/4/5) |
| 58 | Forget mechanism | Deferred to Phase 7+ management UI |
| 59 | Picker MVVM | CommunityToolkit.Mvvm (UI surfaces = standard toolkits) |
| 60 | State machine | Flat enum + `[ObservableProperty]` + raw `Task` |
| 61 | Unshortener cancellation | `CancellationToken` cancel on commit |
| 62 | Config write timing | Off-thread; UI closes immediately |
| 63 | Unshortener error | Silent fallback to original URL |
| 64 | Window position | Source-app-center where easy, else active-monitor center |
| 65 | Window modal-ness | Modeless + always-on-top |
| 66 | Cancel semantics | X / Esc / Cancel all → `PickerResult.Cancelled` |
| 67 | Keyboard nav | Standard Windows (Tab, arrows, 1-9, Enter, Esc) |
| 67b | Radio focus highlight | Wrapped `Border.rememberOptionCard` styled identically to `PART_BrowserButton` |
| 68 | Initial focus | First browser button; "Just this once" preselected |
| 69 | ProfileSpec.Pinned | `bool` (default false); picker filters to pinned |
| 70 | Post-commit failure | OS notification (not silent, not picker re-show) |
| 71 | Arrow-key roles | Up/Down within section, Left/Right switch sections (per-section cursors) |
| 72 | IIconProvider seam | Cross-OS surface; NullIconProvider on Linux/macOS pending real implementations |
| 73 | SQLitePCLRaw.bundle_e_sqlite3 | Explicit reference overrides Microsoft.Data.Sqlite 10.x default SourceGear native |
| 74 | SkiaSharp in WindowsIconProvider | PNG-encodes GDI bitmap bytes; Avalonia's internal Skia isn't exposed publicly |
| 75 | Rule.Origin field | `"user"` (default) vs `"remember"`; for Phase 7 management UI |
| 76 | macOS `.app` bundle | MSBuild `MacOsBundle.targets` wraps `dotnet publish` output into `AskMeFirst.app` |
| 77 | Linux `.desktop` Exec= | Absolute path via `Environment.ProcessPath`; re-evaluate for Flatpak in Phase 9 |
| 78 | ISourceAppWindowLocator location | Moved from Picker to `Core/Abstractions/`; Platforms.\* can implement |
| 79 | FocusExisting field removed | Per "never keep dead code"; browser built-in dedup handles it |
| 80 | IDefaultBrowserRegistrar | Async (`Task<RegistrationResult>`); `lsregister` slowness on Mac justifies async |
| 81 | Register/Unregister idempotency | Register checks IsRegistered first; Unregister returns success if absent |
| 82 | Post-install UX | Try deep-link (try/catch), print instructions as fallback |
| 83 | Test strategy | D + unit-testable bits; ~6 unit tests; no CI integration smoke tests for OS impls |
| 84 | DI container | `Microsoft.Extensions.DependencyInjection` adopted; supersedes #12 (hand-rolled root) |
| 85 | NewWindow launch option | Removed (engineer ruling; browser-built-in dedup supersedes manual flag) |

## Phase 3 review feedback (added 2026-06-30)

## 72. `IIconProvider` stays as a cross-OS surface

**Rationale**: Resolved by keeping it. Folding icon resolution into `IBrowserInventory` or `Browser` would force every `Browser` record to carry a potentially large byte array eagerly, on platforms (Linux/macOS) where the picker still has to handle the "no icon" case. Per-platform implementations (`WindowsIconProvider`, future `LinuxIconProvider`/`MacIconProvider`) plus `NullIconProvider` for stubs keeps the picker code path-agnostic.

## 73. `SQLitePCLRaw.bundle_e_sqlite3` kept as an explicit `PackageReference`

**Rationale**: Microsoft.Data.Sqlite 10.x resolves to the SourceGear native by default. `SQLitePCLRaw.bundle_e_sqlite3` overrides that with the bundled `e_sqlite3` native so the Core library ships one consistent SQLite implementation regardless of the host OS's installed libsqlite. Without the explicit reference the Core library would dynamically link against whatever the consumer provides via `SQLitePCLRaw.provider.*` registration — fine for apps, fragile for a redistributable library distributed as NativeAOT.

## 74. `SkiaSharp` retained in the Windows platform project

**Rationale**: `WindowsIconProvider` extracts an `HICON` via Win32 then PNG-encodes via `SKImage.Encode(SKEncodedImageFormat.Png, 100)`. Avalonia's rendering layer uses Skia internally but does not expose `SKImage`/`SKBitmap`/`SKEncodedImageFormat` publicly, so referencing `SkiaSharp` directly in the platform project is the minimum path to PNG output. Not used by Avalonia; not used by picker rendering.

## 75. `Rule.Origin` field added to the config schema

**Rationale**: Distinguishes user-authored rules (`"user"`, the default) from picker-generated remember rules (`"remember"`). Forwards-compatible — existing configs without the field round-trip fine since `Origin` defaults to `"user"`. The Phase 7 management UI will filter / sort / bulk-delete by origin; Phase 3 picker writes `Origin = "remember"` on every persisted rule.

---

## Phase 4 decisions (added 2026-07-01)

## 76. macOS `.app` bundle via MSBuild target

**Rationale**: Native AOT produces a Mach-O binary, not a `.app` bundle. macOS won't accept the binary as a URL handler until wrapped with `Info.plist` declaring `CFBundleURLTypes`. Solution: `src/AskMeFirst/Properties/PublishProfiles/MacOsBundle.targets` exposes a `<Target Name="CreateMacBundle" AfterTargets="Publish">` that wraps `dotnet publish` output into `AskMeFirst.app/Contents/{MacOS,Resources,Info.plist}`. Same command produces the bundle across the CI matrix.

**Rejected**: hand-rolled script (`scripts/build-mac-bundle.sh`, splits publish + bundle into two steps, less integrated); defer Mac to Phase 9 (skips an OS entirely, blocks Mac users); README-only instructions (defeats the `install` command's purpose).

## 77. Linux `.desktop` `Exec=` = absolute path of running binary

**Rationale**: `install` reads its own location via `Environment.ProcessPath` and writes it verbatim into `Exec=<absolute path> %u`. Matches freedesktop convention; works regardless of `$PATH` setup. If the user moves the binary, the `.desktop` file goes stale until they re-run `install` — acceptable for v1.

**Re-evaluate**: when Flatpak/Snap packaging begins (Phase 9). Canonical-location-with-symlink becomes the right shape then.

## 78. `ISourceAppWindowLocator` + `NullSourceAppWindowLocator` + `ScreenBounds` moved to `Core/Abstractions/`

**Rationale**: Phase 4 adds real per-platform implementations in `AskMeFirst.Platforms.*` (Windows: Win32 `GetWindowRect`; macOS: `CGWindowListCopyWindowInfo`). Platforms.\* → Picker would be a reverse dep (Platforms.\* projects are meant to be leaves that implement Core abstractions). Moving the interface to Core matches the existing pattern (`IBrowserInventory`, `IUrlLauncher`, `INormalizer`, `IIconProvider`, `INotifier`, etc. all live in Core). `ScreenBounds` moved too because it's used by both `IScreenProvider` (Picker, Avalonia-coupled) and `ISourceAppWindowLocator` (now Core); Core can't depend on Picker. `IScreenProvider` + `ScreenInfo` + `IWindowPositionProvider` stay in Picker (Avalonia-coupled).

**Test stub** `FixedSourceAppWindowLocator` moves to `tests/AskMeFirst.Picker.Tests/Services/` (was in `src/AskMeFirst.Picker/Services/`, never used in production).

## 79. `FocusExisting: bool` field removed from `RuleThen` + `RoutingDecision`

**Rationale**: Per "never keep dead code." The field was plumbing with no implementation — no `IRunningBrowserDetector`, no wiring into the launch path. Browser-built-in dedup handles the daily case: Chrome reuses the running instance when launched with a URL, Firefox's `-new-tab` does the same. Removing the field (8-file cascade: 3 src + 1 test + 1 sample + 3 docs) is one logical commit.

**Rejected**: leave the field for "future Phase 4+ might want it" — YAGNI, no concrete plan.

## 80. `IDefaultBrowserRegistrar` = async interface

**Rationale**: `lsregister` on macOS is genuinely slow (1–3 s scanning the Launch Services DB). All three methods return `Task<T>` for uniformity: `Task<RegistrationResult> RegisterAsync(CancellationToken ct = default)`, `Task<RegistrationResult> UnregisterAsync(...)`, `Task<bool> IsRegisteredAsync(...)`. Pattern precedent: picker's Unshortener returns `Task<string?>` with `CancellationToken` (decision #61).

**Rejected**: sync (ignores the real perf concern); `IsDefault()` query method (YAGNI — defer until `askmefirst status` shows up; querying `UserChoice` on Windows is fragile).

## 81. `RegisterAsync` + `UnregisterAsync` are idempotent

**Rationale**: Install/uninstall commands should be safe to re-run. `RegisterAsync` checks `IsRegisteredAsync` first; if true, returns `RegistrationResult(Success: true, "Already registered.")` without writing. `UnregisterAsync` is best-effort: returns `RegistrationResult(Success: true, "Nothing to do.")` if not registered. Both methods never throw on "already/not" state — only on real OS errors.

## 82. Post-install UX = try deep-link + print fallback

**Rationale**: Deep-link gives one-click UX on both Win (`ms-settings:defaultapps`) and Mac (`x-apple.systempreferences:com.apple.preference.general?DefaultWebBrowser`). Print instructions are the reliable fallback across OS versions (especially macOS where Apple has been removing these URIs). Pattern: `TryOpenOsSettings()` wraps `Process.Start` in try/catch, logs to stderr, always prints instructions afterward. Linux auto-claims via `xdg-mime`, no UX step needed.

## 83. Test strategy = D + unit-testable bits

**Rationale**: No CI integration smoke tests for OS impls (`RegisterAsync`/`UnregisterAsync`/real `ISourceAppWindowLocator`) — manual verify via Phase 4 implementation checklist. ~6 unit tests for unit-testable logic, no new test project: `NewWindow=true` → `--new-window` (Chromium) and `-new-window <url>` (Firefox); `NewWindow` default = `false`; `install`/`uninstall` orchestration with mocked `IDefaultBrowserRegistrar`; `TryOpenOsSettings` deep-link fallback on `Process.Start` exception.

**Rejected**: full CI integration per OS (high flakiness, maintenance burden); mock-heavy unit tests only (doesn't catch impl bugs, which is where the bugs will be); no tests at all (violates "non-trivial logic leaves one runnable check behind").

## 84. Microsoft.Extensions.DependencyInjection container adopted

**Rationale**: Supersedes decision #12 (hand-rolled composition root). The composition graph grew past the ~10-service "reconsider" trigger — Phase 4 adds per-platform `IDefaultBrowserRegistrar` and `ISourceAppWindowLocator` impls + a stable `ICommand` registry, and per-platform `Bootstrap` classes were heading toward nested-constructor sprawl. `Microsoft.Extensions.DependencyInjection` (`ServiceCollection` / `IServiceProvider`) covers the need at the surface we use; pulls no transitive logging/hosting dep; AOT-clean (no reflection on hot path, `IServiceCollection` is composed at startup). Cold-start impact measured negligible on the CLI hot path (the ~46 ms CLI budget is preserved). Reference: `<PackageReference Include="Microsoft.Extensions.DependencyInjection" Version="10.0.9" />` in `src/AskMeFirst/AskMeFirst.csproj`.

**Rejected**: keep the hand-rolled root (composition classes sprawling, unmaintainable); pull a heavier container (Autofac/Lamar — unnecessary at this surface); wire DI only on UI surfaces — the "hot-path CLI ≠ UI surface" principle from decision #59 still holds, but DI doesn't violate it since the CLI resolves a `CommandContext` and dispatches without taking on UI dependencies.

## 85. `NewWindow` launch option removed

**Rationale**: `NewWindow: bool` was added to `Browser` / `RoutingIntent` during Phase 4 (commit `b962952`) then reverted in commit `661be93` `refactor(core): drop NewWindow launch option`. Engineer ruling: browser-built-in dedup supersedes a manual flag — Chrome reuses the running instance when launched with a URL; Firefox's `-new-tab` does the same. The daily-driver UX is already covered by the browser. Decision #79 (FocusExisting removal) primed the cleanup via the same "never keep dead code" principle. Net: `NewWindow` plumbing removed from `Browser`, `RoutingIntent`, both launch strategies, and the dedicated test file (`tests/AskMeFirst.Core.Tests/NewWindowLaunchTests.cs` is gone from the repo).

**Rejected**: keep `NewWindow` for "future Phase 4+ might want it" (YAGNI per #79); gate it behind a config flag (adds maintenance surface, no concrete ask).

---

## Phase 7 decisions (added 2026-07-10)

Pre-grill fold-in from prototype session. See [`docs/phase-7-design.md`](./phase-7-design.md).

## 86. Management UI layout = sidebar + cards + inline drill-in (variant D)

**Rationale**: Three HTML prototypes were rendered and compared: A (tab strip), B (sidebar tree + master/detail), C (card grid dashboard). Variant D mixes B's persistent left navigation (always know where you are, deep links survive screen resize) with C's at-a-glance scannable card view, then drills inline within the active card — so navigating between areas doesn't reset the scroll position. Flipping between A/B/C/D in the browser was the deciding exercise; the prototype files live at `prototypes/phase-7-mgmt-ui/variant-{a,b,c,d}*.html`. Areas inventory: Browsers, Profiles, Rules, Suggestions, Usage, Unshortener, Tracking, Cache.

**Rejected**: A as-is (only one section visible at a time, no spatial sense); B as-is (rules list dominates the right pane, ignores the at-a-glance need); C as-is (no persistent navigation, easy to lose context); separate modal-per-area (workflow friction). Card-grid-only D matches "scannable first, drill second" — what 90% of config tools in 2026 actually do well.

## 87. Both Avalonia surfaces follow OS Light/Dark via `ThemeVariant.Default`

**Rationale**: Avalonia 11 has built-in system-theme support via `RequestedThemeVariant = ThemeVariant.Default` (the default if unset; resolves against `IPlatformThemeService`). User wants the tool to feel native on whatever OS theme they're using. Phase 7 introduces a `DesignTokens.axaml` resource dictionary with both Light and Dark palettes; all custom XAML uses `{DynamicResource Token.Brush.*}` so theme switching is a one-resource resolution at runtime, no control-level reactivity code needed. No user-visible theme toggle in v1 — "follow system" covers the common case; a manual toggle is a 4-line dropdown if it ever becomes a complaint.

**Rejected**: explicit user toggle (adds a setting row to a config that already has plenty); two separate binaries per OS theme (distribution + maintenance burden, useless binary size impact); honor the system theme but use only Fluent tokens (works for built-in controls but our custom cards/buttons/sidebar need our own palette to stay consistent).

## 88. Picker theme cleanup — replace hardcoded Light-only colors with DynamicResource tokens

**Rationale**: `src/AskMeFirst.Picker/Views/PickerWindow.axaml` has 8 hardcoded `#…` colors (`#F3F3F3`, `#E5F1FB`, `#0F6CBD`, `#CCE4F7`, `Foreground="Gray"`) that assume Light mode. `AvaloniaPickerLauncher.cs:68` pins `ThemeVariant.Light`. To get picker on Dark too (decision #87), both need swapping: replace hardcoded colors with `{DynamicResource Token.*}` lookups sharing the same `DesignTokens.axaml` the MgmtUi will introduce, drop the `RequestedThemeVariant = ThemeVariant.Light` line. Existing render tests stay pinned to Light for visual regression — they pass unchanged because the token names resolve identically under Light.

**Rejected**: leave picker Light-only and ship MgmtUi Dark-capable (inconsistent UX across surfaces); fork `DesignTokens.axaml` per project (token-name drift between picker and MgmtUi is a real risk for future maintenance); make picker "best-effort dark" by inverting hex codes (looks wrong; doesn't follow Fluent conventions).

## 89. MgmtUi as a separate project (`AskMeFirst.MgmtUi`)

**Rationale**: MgmtUi is a second Avalonia app entry point — parallel to `AskMeFirst.Picker` which is its own project (decision from Phase 3 architecture: `MgmtUi` and `Picker` are leaf UI projects, no project deps between them; both consume `Core`). Keeping them as siblings matches the existing pattern, lets each project ship its own AXAML/csproj surface, and avoids a future split headache if Phase 9 starts shipping per-feature installers. MgmtUi references Core only — same direction as Picker → Core.

**Rejected**: fold into `AskMeFirst.Picker` (UI sharing via a common control library is the next move only if they actually share controls; they don't yet — overlap is just `AvaloniaApp` + `FluentTheme` which is 10 LOC each); keep MgmtUi inside `AskMeFirst` (the CLI binary pulls Avalonia, blowing cold-start budget from decision #59 — MgmtUi only runs when `askmefirst config` is invoked, never on the URL hot path).

## 90. `askmefirst config` as parallel entry point to `askmefirst pick`

**Rationale**: Phase 3 wired two entry points — `askmefirst <url>` for the CLI hot path and `askmefirst pick` for the picker. Phase 7 adds the third: `askmefirst config` for the management UI. Same dispatch shape (`Program.cs` switches on `args[0]`), same Avalonia `AppBuilder.Configure<>().UsePlatformDetect().UseSkia()` pattern, same single-binary distribution. Cold-start budget for MgmtUi is unconstrained (user opens it deliberately) — ~150 ms is fine.

**Rejected**: subcommands (`askmefirst config browser list`, etc.) — user's whole point in shipping a GUI is "no more typing the JSON file"; nested CLI undercuts that; subcommand of `pick` (`askmefirst pick --config`) — confuses routing semantics; auto-launch on first run after `install` — violates the "I want control" principle (decision #11).

## 91. Apply model = Hybrid with per-form Save/Discard, no global Apply button

**Rationale**: User rule from the Q&A grill: "Form needs apply/save. States are auto applied." Boundary is "can the value land in a broken state?" — yes → Save gate (regex, URL pattern, browser path, unshortener domain, tracking param). No → write immediately (pin toggle, enabled toggle, row order, profile visibility). Per-form granularity means each editable row in a drilled detail view carries its own Save + Discard buttons; the bottom action bar carries **only** the Test URL field, no Apply / Save All / Discard All. Drafts are isolated per row — editing rule 3 doesn't entangle rule 5's draft state. Discard rolls the row's text fields back to the on-disk value; Save writes the row's draft through `JsonConfigWriter`.

**Rejected**: per-area drafts (one shared draft per drilled card — abandoned when the user picked per-form in Q8); autosave on every keystroke (violates the user's explicit "Form needs Apply" rule); hybrid with per-field blur-save (granularity too fine, drift between fields hard to reconcile); explicit Apply required for *all* edits (every pin toggle then needs a click — friction).

## 92. Drill replaces the grid; tree leaves drill to deeper sub-areas (2 drill depths)

**Rationale**: User clarification during the Q&A grill — cards are top-level drill surfaces only; tree nodes are not parallel navigation but *deeper* sub-area targets. Final model: **Level 1** = click a card on the dashboard → grid disappears, that area's detail view (table editor) fills the main pane. **Level 2** = within a drilled area, the sidebar tree shows the area's children (e.g. `Browsers > Firefox 132`, `Browsers > Chrome 130`); clicking a leaf drills again to that single entity's detail view (Firefox's profile editor). Tree section headers (`Inventory`, `Rules`, `Advanced`) are expand/collapse only — they don't drill because their sub-areas are the actual cards. The HTML prototype D's "inline expand" pattern was abandoned in favor of full-pane drill, which is cleaner for a 1024×720 desktop window.

**Rejected**: prototype D's inline-expand (cards shrink and stay in the grid — sacrifices vertical space and creates two visualizations of "current area"); card-only drill, tree as scratchpad (Option D — users complained that the tree looked clickable but wasn't); nested modal drill (modals inside modals gets hostile fast).

## 93. Keyboard navigation = Alt+letter mnemonics + Esc + Alt+←/→

**Rationale**: User picked Option A — Alt+letter matches cross-platform desktop convention (Firefox, VS Code, every native Windows / Mac app uses it). One letter per area card: Alt+B = Browsers, Alt+R = Rules, Alt+S = Suggestions, Alt+U = Unshortener, Alt+T = Tracking, Alt+P = Profiles, Alt+C = Cache, Alt+G = Usage (last-used). Underlines on hover advertise the mnemonic. **Esc** = exit current drill (level 2 → level 1 → dashboard). **Alt+←** / **Alt+→** = prev / next drilled area (cycling through the 8 cards linearly). Total: ~25 LOC of key-binding wiring in `MgmtUiWindow.axaml.cs`. The picker already uses 1–9 hotkeys (decision #67b); keeping MgmtUi keyboard-first preserves the project's "muscle-memory wins" feel.

**Rejected**: vim-style chord prefixes (G S, G U — user said no, not discoverable); Cmd+K command palette (overkill for occasional management visits); mouse-only (loses fast-edit feel).

## 94. Hot-reload = FileSystemWatcher + auto-reload OR conflict prompt

**Rationale**: User picked Option A from the Q&A grill. `MgmtUiEntryPoint` subscribes a debounced `FileSystemWatcher` (~200 ms; coalesces editor-save bursts) on the resolved `config.json` path. On change: if no draft is in flight, re-read silently via `ConfigLoader`, swap the in-memory config, re-render — `apply-from-state` (pin / order) is already on disk so the swap lands consistently. If a draft exists in some form, show a modal prompt: "Config changed on disk. Keep your unsaved edits, or discard them and load the new file?" Two buttons (Keep / Discard). Discard = drafts dropped, new config loaded. Keep = current draft wins, the watcher event is swallowed. No third "Cancel" button — that would leave the model in a half-consistent state. The conflict-prompt VM is shared between the two surfaces (picker could be wired to the same prompt later — not in v1).

**Rejected**: silent overwrite (loses drafts); Reload button only (no live-edit convenience); no reload at all (misses the `$EDITOR + config + MgmtUi` power-user flow).

## 95. Close-with-drafts → Save / Discard / Cancel prompt

**Rationale**: User picked Option A. The window's `Closing` handler intercepts close-with-drafts. Three-button modal: Save applies all per-form drafts in one batched write then closes; Discard drops drafts without writing then closes; Cancel keeps the window open with drafts intact. If no drafts are in flight, close happens silently — no prompt (state autosaves mean the model is already consistent). Symmetric with editor UX across every IDE in existence; matches the user's "ask me first, then remember forever" tagline (per `AGENTS.md`).

**Rejected**: auto-apply on close (violates the "Form needs Apply" rule from #91 for one specific code path); force-explicit-resolution-block-close (annoying in practice, treats close as an error); discard-on-close (loss of work — cardinal sin for a config management tool).

## 96. First-run with no `config.json` → auto-init silently

**Rationale**: User picked Option B (over the recommendation of Option A "one-click init"). The implementation runs `InitCommand`-equivalent logic inside `MgmtUiEntryPoint` before showing the window when `!File.Exists(configPath)`. Sample is pre-vetted schema (Phase 6 polish decision); auto-init cannot write a corrupt config. Reversible (user can `rm` the file and start over, or `git revert` if version-controlled). The user already opted into the sample as the default config source — re-prompting them to opt-in is friction; the file is going to land there in their first 60 seconds either way.

**Rejected**: one-click-init button in the empty pane (recommendation; user overrode — wants zero-friction first run); manual instruction "run `askmefirst init` from terminal" (kicks user out of the GUI they just opened); read-only banner without init (same downside).
## 97. First management window removed

**Rationale**: It edited settings the router never read, such as the `browsers` section, and could not be closed with unsaved edits. Supersedes #86 and #89 to #96. The replacement has four pages: Rules, Browsers, History, Settings.

## 98. Remembered rules store the profile

**Rationale**: A pick is a browser profile, not just a browser. The writer declares the profile and references it from the rule.

## 99. Config window: four pages, saved right away

**Rationale**: Rules, Browsers, History and Settings, from the mockup the user chose. Edits apply immediately and deletions can be undone, so there are no drafts and no save prompts. Only the rule editor has a Save button.

## 100. `picker` section replaces `ProfileSpec.Pinned`

**Rationale**: Order, names and visibility belong to the picker, not to the profiles rules refer to. Supersedes #69.

## 101. The app opens the config window without arguments

**Rationale**: Double-clicking the app used to print help to a console nobody saw. `--help` still prints it.

## 102. The picker opens under the mouse pointer

**Rationale**: The pointer is where the link was clicked, and reading it needs no knowledge of the source app. The "Open with" heading lands under the pointer, so the first browser is one short move away and a stray second click opens nothing. The window stays fully on the pointer's screen. Wayland hides the pointer from apps, so the picker is centered there. Supersedes #64.

## 103. Ctrl opens a private window

**Rationale**: Ctrl with a number, `Enter` or a click. A remembered private pick writes a private rule. Private picks are left out of the history. A browser with no known private option ignores Ctrl picks instead of opening a normal window.

## 104. Source-app rules: Windows only, optional

**Rationale**: `fromApp` limits a rule to the app a link was clicked in. Windows usually shows which process started AskMeFirst; the active window fills in when that process has closed or is a Windows component. An unknown app never blocks a link, its rules are skipped. New app rules go ahead of rules for any app, because they are more specific. macOS needs the open-URL event first. Linux launchers often hide the caller, and Wayland has no common way to read the active window. Supersedes #9 and the URL-only part of #8.

## 105. macOS: links and source apps come from the open-URL event

**Rationale**: macOS sends links as Apple events that carry the sender's process id, so the source app is known without extra permissions. The first link is read before any window code starts, which keeps rule-matched links fast. macOS sends later links to the running copy, so that copy starts a new process for each one, and stays for one second after its last link because links sent to a closing app are lost. Bundle names identify apps because executables are often generic, such as `Electron`. `LSUIElement` keeps matched links from showing a Dock icon. Extends #104 to macOS.
