# Handoff: Avalonia browser feasibility wayfinder ticket

## Objective

Continue resolving [Prove the Avalonia browser and PWA feasibility gate](/home/marco/repos/productivity/.scratch/productivity-v1-wayfinder/issues/03-prove-avalonia-browser-feasibility.md) under the existing wayfinder map. Resolve no other ticket in this session.

## Current state

- The ticket is correctly `Status: claimed`; it is not resolved.
- The disposable [Avalonia browser feasibility prototype](/home/marco/repos/productivity/.scratch/productivity-v1-wayfinder/assets/avalonia-browser-feasibility-prototype/README.md) `v2` release-publishes and its server builds without warnings.
- The one-command runner is working. Its server correctly serves the app shell, generated service-worker asset manifest, static runtime assets including ICU `.dat` files, SignalR negotiation, and client-route fallback.
- A fresh-profile headless Chromium `v2` preflight rendered the complete readable Avalonia surface without application console errors. It reported usable at 749 ms on a cold-online software-WebGL run; this is evidence, not a representative-device verdict.
- The Owner's Firefox evidence is recorded in the README: persistence/offline relaunch and one 60.7 fps run passed; immediate notification was partial; closed-app offline scheduling was unavailable; SignalR failed on reflection-disabled JSON; accessibility, safe update, and full performance evidence remained incomplete.
- `v2` fixed SignalR payload metadata for trimmed WASM and added browser/device details, transfer/cache totals, best-available Chrome memory data, a selectable result field, and an on-screen manual checklist.
- The Owner's Chrome/Chromium pass is recorded in the README. Manual checks, installed-PWA/IndexedDB behavior, frame pacing, and immediate notifications worked; laptop launch exceeded the ADR budget, actual cold transfer remained cached, and both devices lacked scheduled closed-app local notification support.
- The repeated SignalR timeout was reproduced in headless Chromium. `Context.Abort()` produces a terminal `Closed` transition, so `v3` now handles both automatic reconnect and documented explicit retry from `Closed`; the browser regression passes and Owner confirmation remains.
- `v3` is deployed so the Owner can complete the waiting-worker safe-update test from the installed `v2` clients.
- Capture, Current Action completion, Daily Plan confirmation, and Daily Review choice now all persist and restore from IndexedDB (including migration of the Firefox run's older snapshot shape). The frame probe now samples while an Avalonia visual changes continuously instead of measuring an idle browser loop.
- IndexedDB schema upgrade handling, trimmed JSON metadata, explicit light theming, splash removal, PWA raster icons, route ordering, and runtime asset MIME handling were corrected.
- The published `wwwroot` is about 29 MB including raw and compressed variants; representative transfer size, memory, and device launch timings remain to be recorded.
- The runner may currently be serving <http://localhost:5099>; start it again with the README command if needed.
- No map resolution, ticket answer, or Decisions-so-far entry has been written.

## Prototype intent

Read the prototype's [README](/home/marco/repos/productivity/.scratch/productivity-v1-wayfinder/assets/avalonia-browser-feasibility-prototype/README.md) and source rather than duplicating it here. It is intended to provide:

- representative phone/desktop capture, planning, completion, and review interactions;
- strict IndexedDB transaction/read-back and reload durability;
- actual .NET SignalR initial retry, reconnect, cursor catch-up, and duplicate-operation handling against the included ASP.NET Core hub;
- full-cache, version-isolated service-worker installation and explicit safe-update activation;
- immediate notification and closed-app scheduling capability checks;
- international text/IME and accessibility test surfaces;
- visible startup, saved-change, and animation-frame measurements.

## Important evidence already found

- Avalonia's current official accessibility documentation classifies Browser/WASM ARIA support as **partial**: <https://docs.avaloniaui.net/docs/app-development/accessibility>.
- Avalonia's current text-input documentation classifies WebAssembly IME support as **partial**: <https://docs.avaloniaui.net/docs/input-interaction/text-input>.
- Avalonia Browser is current and publishable as static WebAssembly, using Skia/CanvasKit/WebGL: <https://docs.avaloniaui.net/docs/deployment/webassembly> and <https://docs.avaloniaui.net/docs/supported-platforms>.
- Browser interop uses standard `[JSImport]`/`[JSExport]`: <https://docs.avaloniaui.net/docs/platform-specific-guides/webassembly>.
- Periodic Background Sync is experimental/not Baseline and user-agent scheduled, not an exact local reminder facility: <https://developer.mozilla.org/en-US/docs/Web/API/Web_Periodic_Background_Synchronization_API>.
- Web Push can wake a closed PWA but depends on a server/browser push service and connectivity; it is not a purely on-device scheduled reminder: <https://developer.mozilla.org/en-US/docs/Web/Progressive_web_apps/Guides/Offline_and_background_operation> and <https://webkit.org/blog/13878/web-push-for-web-apps-on-ios-and-ipados/>.

These are serious gate-failure risks, but the prototype ticket is HITL: do not substitute an agent verdict for the Owner's hands-on device/accessibility evidence.

## Immediate next steps

1. Keep this as the only resolved ticket in the session and leave it claimed until the Owner verdict.
2. Run the prototype if it is not already serving:

   ```bash
   bash .scratch/productivity-v1-wayfinder/assets/avalonia-browser-feasibility-prototype/run-prototype.sh
   ```

3. Have the Owner complete every Linux and Android check in the README using Chrome/Chromium. For Android HTTPS within the same tailnet, run `tailscale serve --bg 5099`, use the URL from `tailscale serve status`, then clean up with `tailscale serve reset`.
4. Record the Owner's browser/OS/device, every displayed probe result, launch/save/frame/transfer/memory measurements, offline install/relaunch result, safe-update result, screen-reader/keyboard/IME result, and closed-app no-network reminder result.
5. Only after the Owner's pass/fail verdict, append the ticket `## Answer`, set it to `resolved`, link the prototype, update the map's Decisions-so-far, and revisit fog/frontier. Do not resolve it merely because automated preflight passed.

## Remaining risk checks

- Confirm the in-app SignalR probe drives the .NET client through `Reconnecting`/`Reconnected` rather than directly to Closed.
- Confirm service-worker installation atomically caches every published uncompressed asset and a cold offline relaunch succeeds.
- Confirm the installed Android PWA accepts the 192×192 and 512×512 raster icons and survives an explicit waiting-worker update without losing IndexedDB state.
- Treat the Owner's real screen-reader, keyboard, touch, IME, notification, memory, and timing observations as authoritative; headless Chromium cannot substitute for them.
- The prototype is explicitly throwaway. Do not turn its shortcuts into production architecture.

## Suggested skills

- `wayfinder` — required to continue the claimed map ticket and record its eventual resolution correctly.
- `prototype` — required because this is a HITL feasibility prototype; preserve the human verdict checkpoint.
- `diagnosing-bugs` — useful only if build/runtime failures require a structured diagnosis loop.
- `research` — use only if a new external platform fact needs a durable primary-source summary; existing architecture research is already at `docs/research/all-csharp-avalonia-local-first-client.md`.

## Canonical context

- Map: `/home/marco/repos/productivity/.scratch/productivity-v1-wayfinder/map.md`
- Ticket: `/home/marco/repos/productivity/.scratch/productivity-v1-wayfinder/issues/03-prove-avalonia-browser-feasibility.md`
- Journeys: `/home/marco/repos/productivity/.scratch/productivity-v1-wayfinder/issues/01-define-the-v1-vertical-slice.md`
- Visual language: `/home/marco/repos/productivity/.scratch/productivity-v1-wayfinder/issues/02-establish-the-visual-language.md`
- Gate ADR: `/home/marco/repos/productivity/docs/adr/0002-use-avalonia-after-browser-feasibility-gate.md`
- Performance ADR: `/home/marco/repos/productivity/docs/adr/0006-enforce-local-first-performance-budgets.md`
- Domain language: `/home/marco/repos/productivity/CONTEXT.md` and `/home/marco/repos/productivity/calendar/CONTEXT.md`
