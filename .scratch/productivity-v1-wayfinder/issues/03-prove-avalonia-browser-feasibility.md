# Prove the Avalonia browser and PWA feasibility gate

Type: `prototype`
Status: `resolved`
Blocked by: 01

## Question

Can a published Avalonia Browser prototype satisfy the representative v1 journeys, offline installation and safe updates, IndexedDB durability, SignalR reconnect and catch-up, locally generated on-device notifications, phone and desktop interaction, text and accessibility behavior, and every performance budget in ADR 0006?

## Comments

### Owner Chrome/Chromium evidence · 2026-07-19

- Installed PWA and Inbox Entry durability worked on Chromium 150.0.7871.124/CachyOS and Chrome 150.0.7871.126/Pixel 10 Pro/Android 17; the Owner reported all manual tests successful.
- Animated Avalonia workload passed at 61.0 fps/16.7 ms p95 on the laptop and 61.3 fps/16.8 ms p95 on the phone.
- Memory measured 92.6 MiB laptop and 123.1 MiB phone. Transfers were service-worker cached, so actual cold-online transfer remains unmeasured.
- Reported launch values conflict: 3289 ms desktop and 1682 ms phone; approximately 3 s laptop and 4 s phone; captured usable times 3938.8 ms laptop and 1682.1 ms phone. The laptop fails the 2 s cold-offline budget under every supplied value.
- Immediate notifications worked; scheduled closed-app local delivery was unavailable on both devices.
- Both `v2` SignalR runs timed out after the forced disconnect. The failure was reproduced and diagnosed: the server abort enters terminal `Closed`, not automatic reconnect. `v3` adds explicit `Closed`-event recovery and passes the exact headless-browser reconnect/catch-up regression; Owner retest pending.
- `v3` is staged for the waiting-worker safe-update test. Warm-launch, saved-change timing, and uncached transfer evidence remain outstanding.

### Owner `v2` → `v3` update evidence · 2026-07-19

- SignalR recovery and cursor catch-up passed on both the CachyOS laptop and Android phone.
- The laptop retained its Inbox Entry through explicit waiting-worker activation.
- The Android phone lost its Inbox Entry during the same safe-update journey.

## Answer

No. The published Avalonia Browser prototype does not satisfy the v1 PWA feasibility gate.

The prototype proved installed/offline operation, ordinary IndexedDB reload durability, responsive phone and desktop interaction, the manual text/accessibility checks, sustained 60 fps under the animated Avalonia workload, and SignalR recovery, idempotency, and cursor catch-up on both Owner devices. It nevertheless fails mandatory acceptance criteria:

- the explicit service-worker update lost the authoritative local Inbox Entry on Android;
- neither tested browser could deliver a locally scheduled notification while the installed PWA was closed and offline; and
- every supplied laptop cold-launch value exceeded ADR 0006's two-second budget.

The pass rule requires every criterion on both devices, so any one of these is decisive. Per ADR 0002, retain the platform-neutral C# domain and synchronization modules but use Blazor WebAssembly for the first PWA. The closed-app offline reminder requirement is a browser-platform risk rather than an Avalonia-only problem and must be reconciled when defining v1 Time Block Calendar reminder behavior.
