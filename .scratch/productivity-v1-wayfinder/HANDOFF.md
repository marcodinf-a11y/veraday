# Handoff: Avalonia browser feasibility wayfinder ticket

## Objective

The [Prove the Avalonia browser and PWA feasibility gate](/home/marco/repos/productivity/.scratch/productivity-v1-wayfinder/issues/03-prove-avalonia-browser-feasibility.md) investigation is complete. Continue the existing wayfinder map from its next frontier ticket; do not resume or evolve the frozen prototype unless a new investigation explicitly calls for it.

## Current state

- The ticket is `Status: resolved` with a **FAIL** answer, and the map indexes the decision.
- The disposable [Avalonia browser feasibility prototype](/home/marco/repos/productivity/.scratch/productivity-v1-wayfinder/assets/avalonia-browser-feasibility-prototype/README.md) is frozen at `v3`; it release-publishes and its server builds without warnings.
- The one-command runner is working. Its server correctly serves the app shell, generated service-worker asset manifest, static runtime assets including ICU `.dat` files, SignalR negotiation, and client-route fallback.
- A fresh-profile headless Chromium `v2` preflight rendered the complete readable Avalonia surface without application console errors. It reported usable at 749 ms on a cold-online software-WebGL run; this is evidence, not a representative-device verdict.
- The Owner's Firefox evidence is recorded in the README: persistence/offline relaunch and one 60.7 fps run passed; immediate notification was partial; closed-app offline scheduling was unavailable; SignalR failed on reflection-disabled JSON; accessibility, safe update, and full performance evidence remained incomplete.
- `v2` fixed SignalR payload metadata for trimmed WASM and added browser/device details, transfer/cache totals, best-available Chrome memory data, a selectable result field, and an on-screen manual checklist.
- The Owner's Chrome/Chromium pass is recorded in the README. Manual checks, installed-PWA/IndexedDB behavior, frame pacing, and immediate notifications worked; laptop launch exceeded the ADR budget, actual cold transfer remained cached, and both devices lacked scheduled closed-app local notification support.
- The repeated SignalR timeout was reproduced in headless Chromium. `Context.Abort()` produces a terminal `Closed` transition, so `v3` handles both automatic reconnect and documented explicit retry from `Closed`; the browser regression and both Owner devices pass.
- SignalR `v3` recovery and cursor catch-up passed on both Owner devices.
- The explicit `v2` → `v3` update retained the laptop Inbox Entry but lost the Android Inbox Entry. Together with the failed laptop launch budget and unavailable closed-app offline reminders, this conclusively fails the strict gate.
- Capture, Current Action completion, Daily Plan confirmation, and Daily Review choice now all persist and restore from IndexedDB (including migration of the Firefox run's older snapshot shape). The frame probe now samples while an Avalonia visual changes continuously instead of measuring an idle browser loop.
- IndexedDB schema upgrade handling, trimmed JSON metadata, explicit light theming, splash removal, PWA raster icons, route ordering, and runtime asset MIME handling were corrected.
- The published `wwwroot` is about 29 MB including raw and compressed variants. Some secondary timing/transfer evidence remained incomplete, but the three independent mandatory failures already decide the gate.
- The runner may currently be serving <http://localhost:5099>; start it again with the README command if needed.
- Per ADR 0002, the first PWA should use Blazor WebAssembly while retaining platform-neutral C# domain and synchronization modules. The reminder limitation remains a browser-platform risk for the Time Block Calendar decision.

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

The Owner's hands-on evidence confirmed the gate failures; these references remain context for later browser-platform decisions.

## Immediate next steps

1. Do not repair or productionize the throwaway Avalonia prototype; its answer has been captured durably.
2. The next frontier ticket by tracker order is [Prototype the deterministic planner contract](/home/marco/repos/productivity/.scratch/productivity-v1-wayfinder/issues/04-prototype-the-planner-contract.md). Claim it only in a new wayfinder session.
3. When [Define the v1 Time Block Calendar](/home/marco/repos/productivity/.scratch/productivity-v1-wayfinder/issues/07-define-the-time-block-calendar.md) is worked, carry forward the evidence that browsers could not provide closed-app offline local scheduling.

## Suggested skills

- `wayfinder` — use in a new session to claim and resolve the next frontier ticket.
- `prototype` — required for the next frontier question, [Prototype the deterministic planner contract](/home/marco/repos/productivity/.scratch/productivity-v1-wayfinder/issues/04-prototype-the-planner-contract.md).
- `research` — use only if a new external platform fact needs a durable primary-source summary; existing architecture research is already at `docs/research/all-csharp-avalonia-local-first-client.md`.

## Canonical context

- Map: `/home/marco/repos/productivity/.scratch/productivity-v1-wayfinder/map.md`
- Ticket: `/home/marco/repos/productivity/.scratch/productivity-v1-wayfinder/issues/03-prove-avalonia-browser-feasibility.md`
- Journeys: `/home/marco/repos/productivity/.scratch/productivity-v1-wayfinder/issues/01-define-the-v1-vertical-slice.md`
- Visual language: `/home/marco/repos/productivity/.scratch/productivity-v1-wayfinder/issues/02-establish-the-visual-language.md`
- Gate ADR: `/home/marco/repos/productivity/docs/adr/0002-use-avalonia-after-browser-feasibility-gate.md`
- Performance ADR: `/home/marco/repos/productivity/docs/adr/0006-enforce-local-first-performance-budgets.md`
- Domain language: `/home/marco/repos/productivity/CONTEXT.md` and `/home/marco/repos/productivity/calendar/CONTEXT.md`
