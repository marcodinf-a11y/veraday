# Avalonia Browser feasibility prototype

> THROWAWAY PROTOTYPE — retain the verdict, then delete this code.

## Question

Can a published Avalonia Browser/PWA slice satisfy the v1 journey, offline/update, IndexedDB, SignalR, notification, responsive interaction, text/accessibility, and ADR 0006 performance gates?

The prototype intentionally exposes measurements and browser capability state. It is not production architecture or UI implementation.

## Run

From this directory:

```bash
bash run-prototype.sh
```

Open <http://localhost:5099>. The command release-publishes the browser app, serves the exact published assets, exposes a real SignalR hub, and generates the service worker's complete asset manifest at runtime.

For the Android pass, expose the running server over HTTPS to a phone on the same tailnet:

```bash
tailscale serve --bg 5099
tailscale serve status
```

Use the HTTPS URL printed by `tailscale serve status`. Remove the temporary exposure afterward with `tailscale serve reset`.

## Automated preflight · 2026-07-19

- The browser release publish and server release build complete without warnings.
- The published app shell, complete service-worker asset manifest, and SignalR negotiation endpoint respond correctly; unknown client routes fall back to the app shell.
- Published ICU runtime assets are served as `application/octet-stream`; the fetched EFIGS asset matched the published SHA-256 exactly.
- A fresh-profile headless Chromium pass of the `v2` diagnostics rendered the complete Avalonia surface without application console errors and reported usable at 749 ms from navigation. This cold-online, software-WebGL measurement is evidence only, not the ADR 0006 device verdict.
- A coordinate-driven headless Chromium regression reproduced the Owner's `Arg_TimeoutException`, proved that the forced server abort enters `Closed` rather than `Reconnecting`, and passes on `v3` after adding explicit `Closed`-event recovery and cursor catch-up.
- The Owner evidence pass below remains mandatory before recording a pass/fail answer.

## Owner evidence · Firefox · 2026-07-19

The Owner tested Firefox on a Google Pixel 10 Android phone and the CachyOS laptop; exact Firefox/Android versions and per-device attribution were not recorded.

- IndexedDB data survived reload, installation, force-close, offline launch, and relaunch.
- One recorded idle-loop frame pass reported 60.7 fps with a 16.7 ms p95 frame across 92 frames; `v2` now runs the measurement while an Avalonia visual updates continuously.
- The SignalR probe failed with `JsonSerializerIsReflectionDisabled`; `v2` adds source-generated payload metadata and requires a Chrome retest.
- Immediate local notification delivery worked, but closed-app scheduled local delivery and periodic background sync were unavailable.
- The capability result reported zero accessibility role nodes and one named node; keyboard and assistive-technology behavior were not tested.
- Safe update, per-device launch/save timings, transfer size, and memory were not recorded.
- The Owner elected to repeat the evidence pass in Chrome/Chromium with the expanded `v2` diagnostics.

## Owner evidence · Chrome/Chromium · 2026-07-19

The Owner tested installed PWAs on the CachyOS laptop with Chromium 150.0.7871.124 and a Pixel 10 Pro with Android 17 and Chrome 150.0.7871.126.

- Both devices reported a secure, cross-origin-isolated, service-worker-controlled installed display mode with IndexedDB, Cache Storage, notifications, and periodic background sync available. Neither reported scheduled closed-app local notification support.
- The Owner reported all manual interaction/accessibility checks successful and confirmed Inbox Entry durability.
- Laptop animation workload: 61.0 fps, 16.7 ms p95, 92 frames. Phone: 61.3 fps, 16.8 ms p95, 92 frames.
- Cached resource measurements reported zero transferred resources. The laptop reported 16.38 MiB encoded/decoded bodies and 92.6 MiB browser-specific memory; the phone reported 16.36 MiB and 123.1 MiB. A cleared-site-data cold-online transfer measurement remains outstanding.
- Launch evidence is inconsistent and is retained verbatim: the Owner reported cold launch as 3289 ms desktop and 1682 ms phone, separately estimated about 3 s laptop and about 4 s phone, while the captured performance results reported usable at 3938.8 ms laptop and 1682.1 ms phone. The laptop exceeds the 2 s cold-offline budget under every reported value; the phone result needs clarification if it affects the verdict.
- Both `v2` SignalR runs reached the forced transport loss and then failed with `Arg_TimeoutException`. Diagnosis showed that the deliberate server abort raises terminal `Closed` rather than automatic reconnect. `v3` adds documented `Closed`-event retry; the exact headless browser regression and both Owner devices now pass recovery and cursor catch-up.
- Immediate local notifications worked on both devices; scheduled closed-app local delivery was unavailable on both.
- During the explicit `v2` → `v3` waiting-worker activation, the laptop retained its Inbox Entry but the Android phone lost its Inbox Entry.
- Per-device warm-launch and saved-change timing values were not supplied.

## Evidence pass

Use an ordinary Linux laptop and a representative mid-range Android phone. Phone installation and service workers require a trustworthy HTTPS origin; deploy the server to a temporary HTTPS host for that pass. Record browser/OS/device and every displayed result.

1. Run every button in **Browser feasibility lab**.
   - **Inspect PWA + accessibility capabilities** now includes browser/device, viewport, connection, display-mode, accessibility-node, and media-preference details.
   - **Measure transfer + memory** reports Resource Timing transfer/cache totals and the best memory estimate Chrome exposes, including its limitation.
   - The result field is selectable: focus it, press `Ctrl+A`, then `Ctrl+C` to copy the current result.
   - **Show manual test checklist** prints exact keyboard, screen-reader, IME, phone, and installed-PWA instructions.
2. Save an Inbox Entry, complete the Current Action, confirm the Daily Plan, return the unfinished Action during Daily Review, reload, and confirm all four states return from IndexedDB.
3. Install the PWA, disable the network, force-close it after another save, cold-launch it, and confirm the Inbox Entry and journey states remain.
4. Exercise phone and desktop widths, touch scrolling, keyboard-only focus order, 200% text, high contrast/forced colors, reduced motion, screen reader output, clipboard, dead keys, and at least one IME composition sequence.
5. Record warm and cold-offline launch, saved-change timing, frame result, compressed transfer size, and memory from browser developer tools.
6. For update safety, keep an installed `v2` session open while `v3` is deployed, confirm the running old version is not replaced mid-session, activate the waiting update in-app, and confirm IndexedDB state survives.
7. Close the installed PWA and attempt a scheduled reminder with no network. The capability report distinguishes immediate notifications from genuinely scheduled, closed-app local delivery.

## Pass rule

All representative journeys and all ADR 0006 budgets must pass on both devices. Browser accessibility and text behavior must meet the agreed WCAG/IME acceptance behavior in actual assistive technology—not merely expose ARIA nodes. Closed-app reminders must be generated from on-device data and arrive without a server or network. Any one unmet requirement fails the Avalonia v1 PWA gate.

## Verdict

**FAIL.** The Avalonia Browser prototype cannot satisfy the v1 PWA gate as written. Android safe update lost authoritative local data, neither browser supports a closed-app offline scheduled reminder, and the laptop missed the cold-offline launch budget. SignalR, frame pacing, ordinary offline durability, responsive interaction, and the manual text/accessibility checks passed, but the gate requires every criterion on both devices.

The prototype is now frozen as disposable evidence. Per ADR 0002, keep the platform-neutral C# domain and synchronization modules and use Blazor WebAssembly for the first PWA. Closed-app offline reminder delivery remains a browser-platform constraint to resolve separately.
