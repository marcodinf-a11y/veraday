---
status: proposed
---

# Use Avalonia after a browser feasibility gate

Use C# throughout the application and prefer Avalonia for shared browser, desktop, and mobile UI, because future native applications and Linux desktop support matter more than a browser-native DOM. Accept this choice only after a published feasibility prototype proves offline PWA installation and safe updates, durable IndexedDB storage, SignalR reconnect and catch-up, responsive phone and desktop interaction, text and accessibility behavior, and the performance budgets in ADR 0006; if the prototype fails, retain the platform-neutral C# domain and synchronization modules but use Blazor WebAssembly for the first PWA.
