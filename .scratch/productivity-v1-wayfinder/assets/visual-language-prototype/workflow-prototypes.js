const workflows = [
  { key: 'capture', name: 'Capture' },
  { key: 'process', name: 'Inbox Processing' },
  { key: 'plan', name: 'Planning' },
  { key: 'execute', name: 'Execute & Replan' },
  { key: 'daily-review', name: 'Daily Review' },
  { key: 'weekly-review', name: 'Weekly Review' },
  { key: 'calendar', name: 'Time Block Calendar' }
];

const params = new URLSearchParams(location.search);
let current = params.get('workflow') || workflows[0].key;
if (!workflows.some(item => item.key === current)) current = workflows[0].key;

function applyTheme(theme, replace = true) {
  document.documentElement.dataset.theme = theme;
  document.getElementById('theme').textContent = theme === 'dark' ? 'Light theme' : 'Dark theme';
  if (replace) updateUrl();
}

function updateUrl() {
  const url = new URL(location.href);
  url.searchParams.set('workflow', current);
  url.searchParams.set('theme', document.documentElement.dataset.theme || 'light');
  history.replaceState({}, '', url);
}

function show(key, replace = true) {
  current = key;
  document.querySelectorAll('[data-workflow]').forEach(element => {
    element.hidden = element.dataset.workflow !== key;
  });
  const item = workflows.find(workflow => workflow.key === key);
  document.getElementById('workflow-label').textContent = item.name;
  document.title = `${item.name} — Workflow visual prototype`;
  window.scrollTo({ top: 0, behavior: 'instant' });
  if (replace) updateUrl();
}

function move(delta) {
  const index = workflows.findIndex(item => item.key === current);
  show(workflows[(index + delta + workflows.length) % workflows.length].key);
}

document.getElementById('previous').addEventListener('click', () => move(-1));
document.getElementById('next').addEventListener('click', () => move(1));
document.getElementById('theme').addEventListener('click', () => {
  applyTheme(document.documentElement.dataset.theme === 'dark' ? 'light' : 'dark');
});
addEventListener('keydown', event => {
  if (!['ArrowLeft', 'ArrowRight'].includes(event.key)) return;
  if (event.target.matches('input, textarea, select, [contenteditable]')) return;
  move(event.key === 'ArrowLeft' ? -1 : 1);
});
addEventListener('popstate', () => {
  const nextParams = new URLSearchParams(location.search);
  applyTheme(nextParams.get('theme') === 'dark' ? 'dark' : 'light', false);
  show(nextParams.get('workflow') || workflows[0].key, false);
});

applyTheme(params.get('theme') === 'dark' ? 'dark' : 'light', false);
show(current);
