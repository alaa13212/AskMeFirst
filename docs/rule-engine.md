# Rule Engine

The rule engine is the heart of AskMeFirst. It takes a URL plus config and returns a routing decision.

## Config file

A single JSON file at the OS-standard config location:

- Windows: `%APPDATA%\AskMeFirst\config.json`
- macOS: `~/Library/Application Support/AskMeFirst/config.json`
- Linux: `~/.config/AskMeFirst/config.json`

Comments (`//` and `/* */`) are accepted by the parser. The file extension stays `.json` for tooling compatibility.

## Schema

```jsonc
{
  "settings": {
    "stripTracking": true,
    "unshorten": true,
    "inventoryCacheTtl": "1.00:00:00"
  },

  "trackingParamsExtra": ["si", "igshid"],
  "trackingParamsOverride": false,

  "unshortenDomainsExtra": ["go.example.com"],
  "unshortenDomainsOverride": false,

  // Only needed for apps that are not detected, or to override a detected one.
  "browsers": [
    { "id": "nightly", "displayName": "Nightly", "executable": "/opt/nightly/firefox" }
  ],

  // Profiles that rules refer to. "directory" is the name shown by `askmefirst --list`.
  "profiles": [
    { "id": "chrome-work", "browserId": "chrome", "directory": "Profile 1" }
  ],

  // Order, names and visibility in the picker. Anything not listed comes after, visible.
  "picker": [
    { "browser": "chrome", "profile": "Profile 1", "name": "Work" },
    { "browser": "edge", "profile": "Default", "hidden": true }
  ],

  "rules": [
    {
      "name": "Pull requests",
      "priority": 90,
      "when": { "urlRegex": "^https://github\\.com/[^/]+/[^/]+/pull/\\d+" },
      "then": { "browser": "chrome", "profileId": "chrome-work" }
    },
    {
      "name": "youtube.com",
      "priority": 80,
      "when": { "urlMatchesAny": ["*.youtube.com"] },
      "then": { "browser": "firefox", "private": true, "stripTracking": false }
    },
    {
      "name": "Links from Slack",
      "priority": 70,
      "when": { "fromApp": "slack" },
      "then": { "browser": "chrome", "profileId": "chrome-work" }
    }
  ],

  // Sites the window no longer suggests a rule for.
  "dismissedSuggestions": ["example.com"]
}
```

Entries left out keep their defaults. Reordering rules in the window sets every priority to 0 and stores them in evaluation order.

## Rule evaluation

1. Sort rules by `priority` descending. Ties are broken by array order.
2. For each rule in order, evaluate all `when` predicates as logical AND.
3. First rule with all predicates matching wins.
4. Apply the rule's `then`. Missing fields fall back to `settings` defaults.
5. If no rule matched, the implicit catchall shows the picker.

## Predicates

All predicates are optional. Omitted = match anything.

| Predicate | Matches when... | Example |
|---|---|---|
| `UrlMatchesAny: [globs]` | URL host+path matches any glob | `["*.github.com", "github.com"]` |
| `UrlMatchesAll: [globs]` | URL host+path matches every glob | `["https://*", "*.amazon.com/*"]` |
| `UrlRegex: "..."` | URL matches a regex | `"^https://github\\.com/[^/]+/[^/]+/issues/\\d+"` |
| `SchemeIn: [list]` | URL scheme is in the list | `["https"]` |
| `fromApp: "..."` | the link was clicked in this app (Windows and macOS) | `"slack"` |

`fromApp` is the program's file name on Windows and the app bundle's name on macOS, ignoring case, `.exe` and `.app`. On Windows, AskMeFirst takes the app that started it, or the active window's app when that app has closed or a Windows component started it. On macOS it takes the app that sent the link, or the active app when the sender has closed or is not an app. The same app can have different names: VS Code is `Code` on Windows and `Visual Studio Code` on macOS. When the app is unknown, and always on Linux, rules with `fromApp` are skipped.

**Globs** use `*` for one segment and `**` across dots or path separators. A leading `*.` matches the site itself and any subdomain. Patterns match against the URL's host + path.

## Actions

All actions are optional. Omitted = use sensible default.

| Action | Effect | Default |
|---|---|---|
| `browser: <id>` | which browser to use | required |
| `profileId: <id>` | which browser profile | browser's default profile |
| `private: bool` | open in private/incognito | `false` |
| `StripTracking: bool` | override `settings.StripTracking` | inherited |

## Built-in tracking parameter list

These are always stripped when `StripTracking: true`. User config can extend or replace the list.

```
utm_source, utm_medium, utm_campaign, utm_term, utm_content,
utm_id, utm_name, utm_brand, utm_social, utm_creative_format,
fbclid, gclid, gbraid, wbraid, msclkid, dclid,
_ga, _gl, mc_eid, mc_cid, yclid, ref, ref_src
```

## Built-in shortener domain list

Triggers the Unshortener when picker would show and the URL matches. User config can extend or replace the list. See [link-processing.md](./link-processing.md#Unshortener-triggering-rules).

```
t.co, bit.ly, tinyurl.com, goo.gl, ow.ly, is.gd, buff.ly,
lnkd.in, rebrand.ly, shorturl.at, cutt.ly, rb.gy, ift.tt,
fb.me, t.me, dlvr.it, snip.ly, po.st, mcaf.ee, tr.im,
v.gd, adf.ly, sh.st, tcrn.ch, bl.ink, clck.ru, short.io
```

## Rule generation from picker "remember"

When the user picks a browser in the picker with a non-default remember option, the picker writes a URL-based rule:

| Remember choice | Generated rule shape |
|---|---|
| `Just this once` | no rule |
| `Always company.atlassian.net` | `UrlMatchesAny: ["company.atlassian.net"]` |
| `Always atlassian.net and its subdomains` | `UrlMatchesAny: ["*.atlassian.net"]` |
| `Always from Slack` (when the app is known) | `fromApp: "slack"` |

Rules for one app are added ahead of rules for any app.

Generated rules get `priority: 50` and `origin: "remember"`. The chosen profile is declared under `profiles` and referenced by `profileId`. Remembering the same site again replaces the earlier rule.

```jsonc
{
  "name": "*.atlassian.net",
  "priority": 50,
  "origin": "remember",
  "when": { "UrlMatchesAny": ["*.atlassian.net"] },
  "then": { "browser": "firefox-work" }
}
```

`origin` defaults to `"user"` when omitted.

## Selector tips

- **Globs** are matched against host + path. `*.amazon.com` matches `amazon.com`, `www.amazon.com`, `smile.amazon.com`.
- **Regexes** are matched against the full URL with no anchors added.
- **Order matters within the same priority.** Earlier in the array wins.

## Validation

Config is validated at load.

- Unreadable JSON: a message names the file and the error, and links use the picker until it is fixed.
- Duplicate or undeclared profile ids: the embedded default config is used and the errors are logged.
- Invalid `UrlRegex`: only that rule is skipped, with a warning.
- A rule whose browser is no longer installed: the picker opens instead.

## Re-evaluation

v1: config is re-read on every CLI invocation. mtime check is <1 ms.

The config window reads the file again whenever it is activated.
