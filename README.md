# AskMeFirst

A cross-platform **browser router** — install once as the OS default browser, and AskMeFirst picks the right browser for every link based on your rules. Optional unshortening keeps t.co / bit.ly / etc. transparent. Tracking query params get stripped at the door.

> *Ask me first, then remember forever.* The picker is the learning mechanism — when you pick, AskMeFirst writes a "remember" rule so the same choice is automatic next time.

## Quick start

1. Run `askmefirst` without arguments. The window opens.
2. Choose **Open Default apps** (Windows) or **Use AskMeFirst** (Linux) to make it the default browser.
3. Click links as usual. When AskMeFirst asks, pick a browser, and choose "Always" to turn the pick into a rule.

## The window

`askmefirst config`, or starting the app without arguments, opens it.

- **Rules**: where links open, checked from top to bottom. Paste a link to see which rule catches it.
- **Browsers**: which browsers and profiles are offered when AskMeFirst asks, their order and names. Apps that were not detected can be added here.
- **History**: links you were asked about. Any of them can become a rule.
- **Settings**: default browser, tracking removal, short links and the config file.

Changes are saved right away. Saving rewrites the config file, so comments in it are lost.

## What it does

- **Routes URLs to browsers** by a JSON config of rules (glob, regex, scheme).
- **Asks first** via a picker window for URLs no rule covers, then **remembers forever** by writing a new rule.
- **Unshortens** links (t.co, bit.ly, etc.) inside the picker so you see the destination before committing.
- **Strips tracking** query params (`utm_*`, `fbclid`, `gclid`, …) on the way through.
- **Installs once** per OS; uninstalls cleanly.
- **No runtime to install**: native build per platform via .NET 10 Native AOT.

## Platform status

| Platform | Status |
|---|---|
| Windows | Supported |
| Linux | Built and tested in CI; not yet checked on a desktop |
| macOS | Command line only for now. macOS hands links to apps through an event the app does not handle yet, so it cannot act as the default browser. |

## Commands

```
askmefirst <url> [--browser <id>] [--profile <profileId>] [--verbose]
    Route a URL to the chosen browser. (default — anything without a flag is a URL)

askmefirst config
    Open the window for rules, browsers and settings. Also opens without arguments.

askmefirst init
    Write a starter config to the OS-standard path. Skips if one already exists.

askmefirst refresh
    Re-scan installed browsers and rewrite the discovery cache.

askmefirst --list
    List discovered browsers and their profiles.

askmefirst pick <url>
    Open the picker for a URL, bypassing routing rules.

askmefirst install
    Register as the OS default browser candidate. Idempotent.

askmefirst uninstall
    Remove the default-browser registration. Idempotent.

askmefirst --bench
    Run a routing workload and check against per-phase budgets. Exits non-zero on breach.

askmefirst --help
askmefirst --version
```

## Configuration

A single JSON file at the OS-standard location, with `//` and `/* */` comments allowed:

- Windows: `%APPDATA%\AskMeFirst\config.json`
- macOS: `~/Library/Application Support/AskMeFirst/config.json`
- Linux: `~/.config/AskMeFirst/config.json`

Full schema and walkthrough: [`docs/rule-engine.md`](./docs/rule-engine.md).

Minimal schema tour — copy-paste starting point:

```jsonc
{
  "settings": { "stripTracking": true },
  "rules": [
    {
      "name": "GitHub PRs go to Chrome",
      "priority": 100,
      "when": { "urlRegex": "^https://github\\.com/[^/]+/[^/]+/pull/\\d+" },
      "then":  { "browser": "chrome" }
    }
  ]
}
```

Installed browsers are found automatically and need no entry in the file.

## How does the picker work?

When no rule matches, the picker window opens under the mouse pointer with three sections:

1. **Browser buttons**, one per browser profile, as arranged on the Browsers page. Press `1` to `9` to open, or `Ctrl` with the number for a private window. `Ctrl` works with a click and `Enter` too.
2. **Remember options**: just this once, always this host, always this site and its subdomains, or always from the app you clicked in (Windows only). The rule remembers the exact profile you picked.
3. **Live URL** — the original URL, plus the resolved URL if it's a known shortener (t.co etc.) and the request completes within 1 s.

`Esc` or `X` cancels without launching. `Enter` commits the highlighted browser. Links opened in a private window are left out of the history.

On Linux with Wayland, apps can't read the pointer position, so the picker opens in the middle of the main screen.

## Build & test (developers)

Requires .NET 10 LTS SDK (we pin the version in `global.json`).

```bash
dotnet build                  # build everything
dotnet test

# Publish a self-contained native build per platform.
# Windows needs the Visual Studio "Desktop development with C++" workload.
dotnet publish src/AskMeFirst -c Release -r win-x64   --self-contained -p:PublishAot=true
dotnet publish src/AskMeFirst -c Release -r osx-arm64 --self-contained -p:PublishAot=true
dotnet publish src/AskMeFirst -c Release -r linux-x64 --self-contained -p:PublishAot=true

# Try the local binary
./publish/<RID>/askmefirst --version
./publish/<RID>/askmefirst --bench       # self-enforces per-phase budgets
```

## Layout

```
docs/                 ← planning + handoff (read first)
samples/              ← example configs
src/AskMeFirst/       ← CLI binary
src/AskMeFirst.Core/  ← domain logic (no UI deps, AOT-safe)
src/AskMeFirst.Picker/← Avalonia picker window
src/AskMeFirst.ConfigUi/ ← config window
src/AskMeFirst.Platforms.*/
                      ← per-OS inventory / launcher / registrar
tests/                ← xUnit
.github/workflows/    ← CI: build, test, publish, --bench gate
```

## Constraints

| Constraint | Target |
|---|---|
| Cold-start latency | < 1.5 s wall-clock (well under the 3 s ceiling) |
| Warm routing (cache hit) | < 50 ms internal |
| Platforms | Windows, macOS, Linux |
| Runtime | C# / .NET 10 LTS / Native AOT |
| Distribution | Self-contained native build per platform |
| Telemetry | None — local-only tool |
| License | MIT |

## License

MIT — see [LICENSE](./LICENSE).
