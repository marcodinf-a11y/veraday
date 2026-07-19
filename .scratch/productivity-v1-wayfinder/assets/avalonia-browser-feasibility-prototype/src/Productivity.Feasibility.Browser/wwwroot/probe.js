const databaseName = 'productivity-avalonia-feasibility';
const storeName = 'state';

function openDatabase() {
  return new Promise((resolve, reject) => {
    const request = indexedDB.open(databaseName, 2);
    request.onupgradeneeded = event => {
      const database = request.result;
      if (!database.objectStoreNames.contains(storeName)) {
        database.createObjectStore(storeName);
      }
      const transaction = request.transaction;
      if (transaction && event.oldVersion < 2) {
        transaction.objectStore(storeName).put({ migratedAt: new Date().toISOString() }, 'schema-v2');
      }
    };
    request.onsuccess = () => resolve(request.result);
    request.onerror = () => reject(request.error);
  });
}

export async function loadSnapshot() {
  const database = await openDatabase();
  return await new Promise((resolve, reject) => {
    const request = database.transaction(storeName, 'readonly').objectStore(storeName).get('snapshot');
    request.onsuccess = () => resolve(request.result ?? null);
    request.onerror = () => reject(request.error);
  });
}

export async function saveSnapshot(json) {
  const started = performance.now();
  const database = await openDatabase();
  await new Promise((resolve, reject) => {
    const transaction = database.transaction(storeName, 'readwrite', { durability: 'strict' });
    transaction.objectStore(storeName).put(json, 'snapshot');
    transaction.oncomplete = resolve;
    transaction.onerror = () => reject(transaction.error);
    transaction.onabort = () => reject(transaction.error);
  });
  const roundTrip = await loadSnapshot();
  if (roundTrip !== json) throw new Error('IndexedDB read-after-write verification failed');
  return performance.now() - started;
}

export async function markUsable() {
  globalThis.__probeUsableAt = performance.now();
  return globalThis.__probeUsableAt;
}

export async function inspectCapabilities() {
  const registration = await navigator.serviceWorker?.getRegistration();
  const roleCount = document.querySelectorAll('[role]').length;
  const ariaCount = document.querySelectorAll('[aria-label], [aria-labelledby], [aria-describedby]').length;
  let userAgentData = null;
  if (navigator.userAgentData) {
    try {
      userAgentData = await navigator.userAgentData.getHighEntropyValues([
        'architecture',
        'bitness',
        'fullVersionList',
        'model',
        'platformVersion',
        'wow64'
      ]);
    } catch (error) {
      userAgentData = { error: error.message };
    }
  }
  const capabilities = {
    userAgent: navigator.userAgent,
    userAgentData,
    viewport: `${innerWidth}x${innerHeight}@${devicePixelRatio}x`,
    screen: `${screen.width}x${screen.height}x${screen.colorDepth}`,
    orientation: screen.orientation?.type ?? 'unavailable',
    logicalProcessors: navigator.hardwareConcurrency ?? 'unavailable',
    approximateDeviceMemoryGiB: navigator.deviceMemory ?? 'unavailable',
    connection: navigator.connection ? {
      effectiveType: navigator.connection.effectiveType,
      downlinkMbps: navigator.connection.downlink,
      rttMs: navigator.connection.rtt,
      saveData: navigator.connection.saveData
    } : 'unavailable',
    secureContext: globalThis.isSecureContext,
    crossOriginIsolated: globalThis.crossOriginIsolated,
    online: navigator.onLine,
    installedDisplayMode: matchMedia('(display-mode: standalone)').matches,
    serviceWorker: Boolean(registration),
    serviceWorkerState: registration?.active?.state ?? 'none',
    cacheStorage: 'caches' in globalThis,
    indexedDB: 'indexedDB' in globalThis,
    notifications: 'Notification' in globalThis,
    notificationPermission: globalThis.Notification?.permission ?? 'unsupported',
    scheduledClosedAppLocalNotification: typeof globalThis.TimestampTrigger !== 'undefined',
    periodicBackgroundSync: Boolean(registration && 'periodicSync' in registration),
    accessibilityRoleNodes: roleCount,
    accessibilityNamedNodes: ariaCount,
    prefersReducedMotion: matchMedia('(prefers-reduced-motion: reduce)').matches,
    forcedColors: matchMedia('(forced-colors: active)').matches,
    prefersMoreContrast: matchMedia('(prefers-contrast: more)').matches,
    updateState: globalThis.__probeUpdateState ?? (registration?.waiting ? 'waiting' : 'none')
  };
  return `CAPABILITIES · ${JSON.stringify(capabilities)}`;
}

export async function measureFrames() {
  const samples = [];
  const started = performance.now();
  let previous = started;
  await new Promise(resolve => {
    function frame(now) {
      samples.push(now - previous);
      previous = now;
      if (now - started < 1500) requestAnimationFrame(frame);
      else resolve();
    }
    requestAnimationFrame(frame);
  });
  samples.sort((a, b) => a - b);
  const elapsed = previous - started;
  const fps = samples.length / (elapsed / 1000);
  const p95 = samples[Math.floor(samples.length * .95)] ?? 0;
  const pass = fps >= 58 && p95 <= 20;
  return `${pass ? 'PASS' : 'FAIL'} · ${fps.toFixed(1)} fps; p95 frame ${p95.toFixed(1)} ms; ${samples.length} frames.`;
}

export async function measureTransferAndMemory() {
  const navigation = performance.getEntriesByType('navigation')[0];
  const resources = performance.getEntriesByType('resource');
  const entries = navigation ? [navigation, ...resources] : resources;
  const sum = property => entries.reduce((total, entry) => total + (entry[property] || 0), 0);
  const cachedResources = resources.filter(entry => entry.transferSize === 0 && entry.decodedBodySize > 0).length;
  const transferredResources = resources.filter(entry => entry.transferSize > 0).length;

  let memory;
  if (typeof performance.measureUserAgentSpecificMemory === 'function') {
    try {
      const measurement = await performance.measureUserAgentSpecificMemory();
      memory = {
        source: 'measureUserAgentSpecificMemory',
        bytes: measurement.bytes,
        mebibytes: +(measurement.bytes / 1048576).toFixed(1),
        caveat: 'Browser-specific estimate; compare only on the same browser/version.'
      };
    } catch (error) {
      memory = performance.memory
        ? {
            source: 'performance.memory fallback',
            usedJsHeapMiB: +(performance.memory.usedJSHeapSize / 1048576).toFixed(1),
            totalJsHeapMiB: +(performance.memory.totalJSHeapSize / 1048576).toFixed(1),
            jsHeapLimitMiB: +(performance.memory.jsHeapSizeLimit / 1048576).toFixed(1),
            primaryError: error.message,
            caveat: 'Chromium JS heap only; it does not represent total browser-process memory.'
          }
        : { source: 'measureUserAgentSpecificMemory', error: error.message };
    }
  } else if (performance.memory) {
    memory = {
      source: 'performance.memory',
      usedJsHeapMiB: +(performance.memory.usedJSHeapSize / 1048576).toFixed(1),
      totalJsHeapMiB: +(performance.memory.totalJSHeapSize / 1048576).toFixed(1),
      jsHeapLimitMiB: +(performance.memory.jsHeapSizeLimit / 1048576).toFixed(1),
      caveat: 'Chromium JS heap only; it does not represent total browser-process memory.'
    };
  } else {
    memory = {
      source: 'unavailable',
      instructions: 'Use the browser task manager or memory profiler and record the process/tab memory.'
    };
  }

  const result = {
    usableFromNavigationMs: globalThis.__probeUsableAt ?? 'not recorded',
    navigationType: navigation?.type ?? 'unavailable',
    online: navigator.onLine,
    serviceWorkerControlled: Boolean(navigator.serviceWorker?.controller),
    entryCount: entries.length,
    transferredResources,
    cachedResources,
    transferMiBIncludingHeaders: +(sum('transferSize') / 1048576).toFixed(2),
    encodedBodyMiB: +(sum('encodedBodySize') / 1048576).toFixed(2),
    decodedBodyMiB: +(sum('decodedBodySize') / 1048576).toFixed(2),
    memory,
    transferCaveat: 'Reload after clearing site data for cold-online transfer; cached resources report zero transfer bytes.'
  };

  return `PERFORMANCE + MEMORY · ${JSON.stringify(result)}`;
}

export async function showManualChecklist() {
  return [
    'MANUAL CHECKS',
    'Laptop keyboard: press Tab through every control; focus must stay visible and ordered. Use Shift+Tab backward and Enter/Space on buttons.',
    'Laptop text: select text, then use Ctrl+A, Ctrl+C and Ctrl+V. Enter dead-key text and at least one real IME composition.',
    'Laptop accessibility: zoom to 200%; test reduced motion, forced colors/high contrast, and ChromeVox or the Linux screen reader.',
    'Phone accessibility: enable TalkBack; swipe through headings, fields, buttons and live status; activate each without sight.',
    'Phone interaction: rotate, touch-scroll, use the on-screen keyboard, select/copy/paste, and enter multilingual composed text.',
    'Installed PWA: launch from its home-screen icon and confirm installedDisplayMode=true. Save, force-close, go offline, relaunch, and recheck the Entry.',
    'Record PASS/FAIL and the visible failure for every line. This field is selectable for copying.'
  ].join('\n');
}

export async function showTestNotification() {
  if (!('Notification' in globalThis)) return 'FAIL · Notifications API unavailable.';
  const permission = await Notification.requestPermission();
  if (permission !== 'granted') return `FAIL · notification permission is ${permission}.`;
  const registration = await navigator.serviceWorker.ready;
  await registration.showNotification('Productivity reminder probe', {
    body: 'Generated locally from on-device probe state.',
    tag: 'productivity-local-probe',
    icon: './probe-icon.svg'
  });
  const scheduled = typeof globalThis.TimestampTrigger !== 'undefined';
  return `${scheduled ? 'PASS' : 'PARTIAL'} · immediate local notification shown; closed-app scheduled local delivery ${scheduled ? 'is available' : 'is unavailable in this browser'}.`;
}

export async function activateUpdate() {
  const registration = await navigator.serviceWorker.getRegistration();
  if (!registration?.waiting) return 'No waiting update. Deploy a build with a changed CACHE_VERSION first.';
  const changed = new Promise(resolve => navigator.serviceWorker.addEventListener('controllerchange', resolve, { once: true }));
  registration.waiting.postMessage({ type: 'SKIP_WAITING' });
  await changed;
  location.reload();
  return 'Update activated; reloading.';
}

export function getOrigin() {
  return location.origin;
}
