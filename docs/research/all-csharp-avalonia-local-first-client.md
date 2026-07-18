# All-C# client architecture: Avalonia, Blazor, and a local-first PWA

_Researched 2026-07-18 against current first-party documentation._

## Question

Is an all-C# architecture based on Avalonia UI a sound choice for a productivity app whose first client is an installable, responsive, fully offline web application, with native desktop and mobile clients later?

## Bottom line

Yes. The preference is technically sound, and Avalonia has a real advantage if the intended destination is a shared XAML UI running as packaged desktop, Android, and iOS applications. Avalonia 12 supports Windows, macOS, Linux, iOS, Android, and browser WebAssembly; its cross-platform template puts views, view models, and business logic in one core project referenced by thin platform entry projects. [Avalonia supported platforms](https://docs.avaloniaui.net/docs/supported-platforms) and [cross-platform solution structure](https://docs.avaloniaui.net/docs/app-development/cross-platform-solution-setup)

The qualification is that **Avalonia Browser is a WebAssembly target, not a documented turnkey PWA stack**. Its official browser documentation covers static Wasm publishing and C#/JavaScript interop. For this product we should expect to add and maintain the web manifest, service worker/update behavior, IndexedDB adapter, and browser lifecycle integration ourselves. By contrast, Blazor WebAssembly has an official PWA template and detailed service-worker/update guidance. [Avalonia WebAssembly deployment](https://docs.avaloniaui.net/docs/deployment/webassembly), [Avalonia browser interop](https://docs.avaloniaui.net/docs/platform-specific-guides/webassembly), and [Blazor PWA guidance](https://learn.microsoft.com/en-us/aspnet/core/blazor/progressive-web-app/?view=aspnetcore-10.0)

Therefore the recommended direction is **Avalonia-first, conditionally**: keep the entire domain, planning, operation log, conflict handling, and sync protocol in platform-neutral C#; use Avalonia's cross-platform UI; and require a short browser feasibility spike before committing the UI ADR. The spike must prove published offline startup, installability, IndexedDB persistence across reloads, SignalR reconnect/sync, responsive phone interaction, text input, and acceptable startup/runtime performance on the actual target browsers. If that spike fails, retain the C# core and use Blazor WebAssembly for the v1 PWA rather than introducing TypeScript.

## What Avalonia gives this product

Avalonia's `avalonia.xplat` structure is aligned with the desired transition. Its core project is intended to contain reusable views, view models, and business logic, while desktop, Android, iOS, and browser projects provide platform entry points. This is stronger UI reuse than writing a browser UI now and replacing it with Avalonia later. [Avalonia cross-platform solution setup](https://docs.avaloniaui.net/docs/app-development/cross-platform-solution-setup)

The native roadmap is current rather than speculative. Avalonia's support table lists current Windows and macOS releases, Android and iOS, and WebAssembly. In Avalonia 12, mobile requires .NET 10 and follows the .NET MAUI mobile workload lifecycle; browser requires .NET 8 or later. The exact support tier varies by OS version, so the app should define its own supported-version matrix rather than promise every OS Avalonia can technically run on. [Avalonia supported platforms](https://docs.avaloniaui.net/docs/supported-platforms)

Browser deployment is also viable in a basic sense: an Avalonia Browser release publishes as static `index.html`, Wasm runtime/application files, and assets, requiring no server-side runtime. Avalonia renders browser UI through Skia/CanvasKit over WebGL. [Avalonia WebAssembly deployment](https://docs.avaloniaui.net/docs/deployment/webassembly) and [browser rendering support](https://docs.avaloniaui.net/docs/supported-platforms)

That rendering architecture is an important product tradeoff. It maximizes visual and UI-code consistency with later Avalonia clients, but this is a forms-, lists-, text-input-, and accessibility-heavy application rather than a graphics application. Because Avalonia draws through CanvasKit instead of producing ordinary HTML controls, browser behavior must be validated rather than assumed. The current Avalonia troubleshooting guide also calls out larger Wasm downloads, lower GUI performance on older/low-powered devices, browser-sandbox restrictions, and the need for JavaScript interop for browser-native file selection. [Avalonia WebAssembly limitations](https://docs.avaloniaui.net/troubleshooting/platform-specific-issues/webassembly)

## “All C#” does not mean literally zero JavaScript

The application and protocol can be C#, but the browser boundary still uses web-platform artifacts:

- Avalonia officially exposes browser APIs through .NET's `[JSImport]`/`[JSExport]` mechanism, which imports a JavaScript module. [Avalonia browser JavaScript interop](https://docs.avaloniaui.net/docs/platform-specific-guides/webassembly)
- A PWA's installability and offline application shell depend on a web app manifest and service worker. Microsoft's Blazor PWA template itself ships `manifest.webmanifest`, `service-worker.js`, and a published service worker, and registers the worker from the page. [Blazor PWA project and conversion guidance](https://learn.microsoft.com/en-us/aspnet/core/blazor/progressive-web-app/?view=aspnetcore-10.0)
- Durable browser data is not automatic in either UI framework. Microsoft explicitly states that WebAssembly state held in memory is lost on reload and that the application must implement persistence. Its offline-PWA guidance identifies IndexedDB/local browser storage plus an application-defined change queue and synchronization system as the relevant pattern. [Blazor WebAssembly state persistence](https://learn.microsoft.com/en-us/aspnet/core/blazor/state-management/webassembly?view=aspnetcore-10.0) and [offline PWA caveats](https://learn.microsoft.com/en-us/aspnet/core/blazor/progressive-web-app/?view=aspnetcore-10.0#caveats-for-offline-pwas)

A small, isolated JavaScript module for IndexedDB and lifecycle calls is materially different from adopting a TypeScript frontend stack. It should sit behind a C# `ILocalStore`/platform adapter, with no domain or sync rules in JavaScript. Native targets can implement the same port using an appropriate native local database.

## SignalR implications

SignalR does not force a mixed-language client. Microsoft ships a .NET client package with reconnect, streaming, WebSockets, server-sent events, long polling, JSON, and MessagePack support; SignalR clients are versioned and supported with .NET. [SignalR client features](https://learn.microsoft.com/en-us/aspnet/core/signalr/client-features?view=aspnetcore-10.0) and [.NET client guidance](https://learn.microsoft.com/en-us/aspnet/core/signalr/dotnet-client?view=aspnetcore-10.0)

The durable guarantees still belong to the application's protocol: operation IDs, cursors, acknowledgements, retries, idempotent application, and conflict preservation. SignalR reconnection alone is not enough: Microsoft's .NET client documentation notes that automatic reconnect is opt-in and does not retry initial connection failures. [.NET SignalR reconnect behavior](https://learn.microsoft.com/en-us/aspnet/core/signalr/dotnet-client?view=aspnetcore-10.0#automatically-reconnect)

Use one C# synchronization state machine and put the SignalR connection behind a transport port. The browser spike should validate `Microsoft.AspNetCore.SignalR.Client` with Avalonia's browser target, trimming, authentication, and the intended hosting topology; the official SignalR docs demonstrate the .NET client generally and Blazor client scenarios, but do not specifically certify an Avalonia Browser combination.

## Comparison of the two credible all-C# routes

| Concern | Avalonia Browser now, Avalonia native later | Blazor WebAssembly PWA now, MAUI Blazor Hybrid later |
|---|---|---|
| Language | C#/XAML, plus a thin JS/service-worker boundary | C#/Razor/HTML/CSS, plus JS where browser APIs require it |
| V1 PWA | Wasm/static hosting is first-party; PWA plumbing must be assembled and owned | First-party PWA template, manifest, offline asset cache, installation, and update guidance |
| Browser UI | Skia/CanvasKit/WebGL rendered | HTML DOM rendered |
| Local data | Custom IndexedDB adapter through JS interop | Custom/third-party IndexedDB adapter through JS interop; persistence is not automatic |
| Later app UI reuse | Shared Avalonia views/view models across browser, desktop, Android, and iOS | Razor components can be shared between web and MAUI Blazor Hybrid |
| Meaning of later “native” | Native packaged .NET apps using Avalonia's renderer and platform backends | Native packaged .NET process, but UI remains HTML/CSS inside an embedded WebView |
| Desktop reach | Windows, macOS, and Linux | .NET MAUI's first-party targets are Android, iOS, macOS, and Windows; not Linux |
| Main risk here | Browser/PWA maturity, canvas-based UX, startup size/performance, web integration work | A web-rendered UI remains the long-term UI; MAUI target/packaging complexity |

Microsoft provides a current `maui-blazor-web` template that shares Razor components through a Razor class library between a Blazor web app and native MAUI targets. Blazor Hybrid executes C# natively and renders HTML/CSS into an embedded WebView; it is not a native-control rewrite. [MAUI Blazor Hybrid and Web template](https://learn.microsoft.com/en-us/aspnet/core/blazor/hybrid/tutorials/maui-blazor-web-app?view=aspnetcore-10.0) and [Blazor hosting models](https://learn.microsoft.com/en-us/aspnet/core/blazor/hosting-models?view=aspnetcore-10.0)

Blazor WebAssembly is the lower-risk v1 web/PWA option: its official docs explicitly support offline installed PWAs, service-worker asset versioning, and static deployment. It does not, however, eliminate local-first application work, and its later MAUI route retains a web UI in a native shell. [Blazor hosting model comparison](https://learn.microsoft.com/en-us/aspnet/core/blazor/hosting-models?view=aspnetcore-10.0) and [Blazor PWA guidance](https://learn.microsoft.com/en-us/aspnet/core/blazor/progressive-web-app/?view=aspnetcore-10.0)

## Recommended architectural boundary

Whichever UI wins the spike, structure the solution so that no product rule depends on Avalonia, Blazor, IndexedDB, SignalR, or ASP.NET Core:

1. **Domain/Application (C#):** commitments, planning, routines, reviews, operation creation, merge/conflict rules.
2. **Sync protocol (C#):** versioned contracts and a deterministic state machine; SignalR is an adapter.
3. **Client storage port (C#):** transactional local operation log, projections, cursors, and attachments metadata.
4. **Avalonia UI (C#/XAML):** adaptive views and presentation state only.
5. **Browser adapters:** IndexedDB, service-worker/version lifecycle, browser notifications/file access; a small auditable JS boundary.
6. **Native adapters:** native database, secure credential storage, notifications, and platform lifecycle.
7. **ASP.NET Core backend (C#):** authentication, authoritative account log, calendar integration, SignalR endpoint, backup/export.

This architecture captures Avalonia's reuse advantage without making the local-first engine dependent on its browser target. It also leaves a clean Blazor fallback if the browser spike exposes unacceptable risk.

## Decision gate for the prototype

Do not decide from a hello-world demo. The go/no-go prototype should publish a release build and prove:

- installation and cold start offline after the first online visit;
- safe application updates without losing local operations;
- IndexedDB transactions, schema migration, and recovery after a forced tab/process close;
- SignalR initial-connect retry, reconnect, cursor catch-up, and duplicate-operation handling;
- phone-sized capture and current-Action flows plus desktop planning layouts from the same views;
- keyboard navigation, focus, screen-reader behavior, IME/text editing, clipboard, and touch scrolling;
- acceptable compressed download, warm/cold startup, memory, and list/drag interaction on a representative phone.

Passing that gate makes Avalonia the better fit for the stated long-term preference. Failing it is evidence to use Blazor WebAssembly for the first client while keeping the same C# domain and synchronization modules.
