import { dotnet } from './_framework/dotnet.js';

globalThis.__probeNavigationStarted = performance.timeOrigin;

if ('serviceWorker' in navigator) {
  navigator.serviceWorker.register('./service-worker.js', { updateViaCache: 'none' })
    .then(registration => {
      globalThis.__probeServiceWorker = registration;
      registration.addEventListener('updatefound', () => {
        globalThis.__probeUpdateState = 'update found; waiting for activation';
      });
    })
    .catch(error => globalThis.__probeUpdateState = `registration failed: ${error.message}`);
}

const runtime = await dotnet
  .withDiagnosticTracing(false)
  .withApplicationArgumentsFromQuery()
  .create();

const config = runtime.getConfig();
document.querySelector('#out .splash')?.remove();
await runtime.runMain(config.mainAssemblyName, [globalThis.location.href]);
