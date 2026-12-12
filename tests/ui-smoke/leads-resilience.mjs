// One step of the Leads resilience test. Driven by leads-resilience-test.ps1, which
// restarts the app between steps. The app must run with:
//   WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS=--remote-debugging-port=<port>
// Usage: node leads-resilience.mjs <port> <mode>
// Modes: create | start | check-paused | resume | check-persist | invalid
const port = process.argv[2] || '9333';
const mode = process.argv[3] || 'create';
const JOB_NAME = process.argv[4] || 'Resilience test';
const sleep = (ms) => new Promise((resolve) => setTimeout(resolve, ms));
const results = [];

function check(name, ok, detail = '') {
  results.push({ name, ok: !!ok, detail });
  console.log(`${ok ? 'PASS' : 'FAIL'} ${name}${detail ? ` (${detail})` : ''}`);
}

async function findTarget() {
  for (let attempt = 0; attempt < 60; attempt++) {
    try {
      const list = await (await fetch(`http://127.0.0.1:${port}/json/list`)).json();
      const page = list.find((item) => item.type === 'page' && /index\.html|yajes/i.test(`${item.url} ${item.title}`)) || list.find((item) => item.type === 'page');
      if (page) return page;
    } catch (error) {
      // Endpoint not up yet.
    }
    await sleep(1000);
  }
  throw new Error(`DevTools endpoint did not appear on port ${port}`);
}

const target = await findTarget();
const socket = await new Promise((resolve, reject) => {
  const ws = new WebSocket(target.webSocketDebuggerUrl);
  ws.onopen = () => resolve(ws);
  ws.onerror = () => reject(new Error('Could not connect to the DevTools WebSocket'));
});
let sequence = 0;
const pending = new Map();
socket.onmessage = (event) => {
  const message = JSON.parse(event.data);
  if (message.id && pending.has(message.id)) {
    pending.get(message.id)(message);
    pending.delete(message.id);
  }
};
function send(method, params = {}) {
  return new Promise((resolve) => {
    const id = ++sequence;
    pending.set(id, resolve);
    socket.send(JSON.stringify({ id, method, params }));
  });
}
async function evaluate(expression) {
  const reply = await send('Runtime.evaluate', { expression, awaitPromise: true, returnByValue: true });
  const outcome = reply.result || {};
  if (outcome.exceptionDetails) {
    const description = outcome.exceptionDetails.exception ? outcome.exceptionDetails.exception.description : outcome.exceptionDetails.text;
    throw new Error(`Page error: ${description}`);
  }
  return outcome.result ? outcome.result.value : undefined;
}
async function waitFor(expression, label, limit = 300000) {
  const started = Date.now();
  let last;
  while (Date.now() - started < limit) {
    last = await evaluate(expression);
    if (last) return last;
    await sleep(500);
  }
  throw new Error(`Timed out waiting for ${label} (last: ${JSON.stringify(last)})`);
}
const click = (selector) => evaluate(`(() => { const el = document.querySelector(${JSON.stringify(selector)}); if (!el) return false; el.click(); return true; })()`);
const card = `[...document.querySelectorAll('.job-card')].find((item) => item.textContent.includes(${JSON.stringify(JOB_NAME)}))`;

async function openLeads() {
  await click("[data-lang='en']");
  await sleep(600);
  await click("[data-route='leads']");
  await waitFor(`!!document.querySelector('#content .page-header h1')`, 'Leads page');
  await sleep(800);
}

try {
  await send('Page.enable');
  if (mode === 'create') {
    await openLeads();
    await click("[data-leads-action='new']");
    await waitFor(`!!document.getElementById('leads-job-queries')`, 'job modal');
    await evaluate(`(() => {
      document.getElementById('leads-job-name').value = ${JSON.stringify(JOB_NAME)};
      document.getElementById('leads-job-queries').value = 'Software companies in texas';
      document.getElementById('leads-job-depth').value = '1';
      document.getElementById('leads-job-daily').checked = false;
      return true;
    })()`);
    await click("[data-modal-index='1']");
    const id = await waitFor(`(() => { const c = ${card}; if (!c) return ''; const b = c.querySelector('[data-leads-action="start"], [data-leads-action="pause"]'); return b ? b.getAttribute('data-job') : ''; })()`, 'saved job');
    check('Search saved', id.length > 0, id);
  } else if (mode === 'start') {
    await openLeads();
    await evaluate(`(() => { const c = ${card}; const b = c && c.querySelector('[data-leads-action="start"]'); if (!b) return false; b.click(); return true; })()`);
    await waitFor(`(() => { const c = ${card}; return !!c && !!c.querySelector('[data-leads-action="pause"]'); })()`, 'running state', 90000);
    check('Run started', true);
  } else if (mode === 'check-paused') {
    await openLeads();
    await waitFor(`!!(${card})`, 'job card after restart');
    const info = await evaluate(`(() => { const c = ${card}; const badge = c.querySelector('.job-title .badge'); return { badge: badge ? badge.textContent.trim() : '', resume: !!c.querySelector('[data-leads-action="start"]'), running: !!c.querySelector('[data-leads-action="pause"]'), error: c.querySelector('.job-error') ? c.querySelector('.job-error').textContent.trim() : '' }; })()`);
    check('Interrupted job is not left running', info.running === false, JSON.stringify(info).slice(0, 220));
    check('Interrupted job offers resume', info.resume === true);
    check('Interrupted job explains recovery', /unexpected|stopped/i.test(info.error || '') || /Paused|Failed|متوقف|فشل/i.test(info.badge || ''), `${info.badge} ${info.error}`.slice(0, 160));
  } else if (mode === 'resume') {
    await openLeads();
    await evaluate(`(() => { const c = ${card}; const b = c && c.querySelector('[data-leads-action="start"]'); if (!b) return false; b.click(); return true; })()`);
    await waitFor(`(() => { const c = ${card}; return !!c && !!c.querySelector('[data-leads-action="pause"]'); })()`, 'resumed run', 90000);
    await waitFor(`(() => { const c = ${card}; return !!c && !c.querySelector('[data-leads-action="pause"]') && !!c.querySelector('[data-leads-action="start"]'); })()`, 'resumed run finished', 300000);
    const progress = await evaluate(`(() => { const c = ${card}; const n = c && c.querySelector('.job-progress'); return n ? n.textContent.replace(/\\s+/g, ' ').trim() : ''; })()`);
    check('Resumed run finished', true, progress.slice(0, 160));
  } else if (mode === 'check-persist') {
    await openLeads();
    await waitFor(`!!(${card})`, 'job after restart');
    const persisted = await evaluate(`new Promise((resolve) => {
      const id = 'persist-check';
      const handler = (event) => {
        const message = event.data;
        if (message && message.type === 'bridgeResponse' && message.id === id) {
          window.chrome.webview.removeEventListener('message', handler);
          resolve(message.ok ? ((message.data && message.data.state) || {}) : { error: message.error });
        }
      };
      window.chrome.webview.addEventListener('message', handler);
      window.chrome.webview.postMessage({ id: id, type: 'maps-state', payload: {} });
      setTimeout(() => resolve({ error: 'timeout' }), 10000);
    })`);
    const jobs = Array.isArray(persisted.jobs) ? persisted.jobs : [];
    const job = jobs.find((item) => item.name === JOB_NAME);
    const dom = await evaluate(`(() => { const c = ${card}; if (!c) return null; const b = c.querySelector('[data-leads-action="start"], [data-leads-action="pause"]'); const badge = c.querySelector('.job-title .badge'); return { id: b ? b.getAttribute('data-job') : '', status: badge ? badge.textContent.trim() : '' }; })()`);
    check('Job id survives restart', !!job && !!dom && job.id.length > 0 && job.id === dom.id, `${job ? job.id : 'missing'} :: ${dom ? dom.id : 'missing'}`);
    check('Job keeps its search settings after restart', !!job && job.name === JOB_NAME && /Software companies in texas/i.test(job.queries) && Number(job.depth) === 1, job ? `status=${job.status} depth=${job.depth}` : String(persisted.error || 'missing'));
    check('Restarted job is not left running', !!job && job.status !== 'running', job ? `status=${job.status}` : 'missing');
    const state = await evaluate(`(() => { const values = [...document.querySelectorAll('#leads-stats .stat-value')].map((el) => Number(el.textContent.replace(/[^0-9]/g, ''))); return { places: values[0] || 0, jobs: values[1] || 0 }; })()`);
    check('Collected places survive restart', state.places > 0, `places=${state.places} jobs=${state.jobs}`);
  } else if (mode === 'outage') {
    await openLeads();
    const notice = await waitFor(`!!document.querySelector('#leads-engine .notice')`, 'engine notice', 30000).then(() => true).catch(() => false);
    check('Missing engine is announced', notice);
    const clicked = await evaluate(`(() => { const card = document.querySelector('.job-card'); const b = card && card.querySelector('[data-leads-action="start"]'); if (!b) return 'no-start-button'; b.click(); return 'clicked'; })()`);
    await sleep(3000);
    const toastText = await evaluate(`[...document.querySelectorAll('.toast')].map((t) => t.textContent.trim()).join(' | ')`);
    check('Starting without the engine shows an actionable error', /engine|reinstall/i.test(toastText), `${clicked} :: ${toastText}`.slice(0, 200));
  } else if (mode === 'invalid') {
    await openLeads();
    await click("[data-leads-action='new']");
    await waitFor(`!!document.getElementById('leads-job-queries')`, 'job modal');
    await click("[data-modal-index='1']");
    await sleep(800);
    const emptyState = await evaluate(`({ modalOpen: !!document.getElementById('leads-job-queries'), toast: [...document.querySelectorAll('.toast')].map((t) => t.textContent.trim()).join(' | ') })`);
    check('Empty search is rejected', emptyState.modalOpen === true && emptyState.toast.length > 0, emptyState.toast.slice(0, 120));
    await evaluate(`(() => { document.getElementById('leads-job-queries').value = 'Software companies in texas'; document.getElementById('leads-job-depth').value = '0'; return true; })()`);
    await click("[data-modal-index='1']");
    await sleep(1500);
    const depthToast = await evaluate(`[...document.querySelectorAll('.toast')].map((t) => t.textContent.trim()).join(' | ')`);
    check('Out-of-range depth shows the backend error', /depth|1|200/i.test(depthToast), depthToast.slice(0, 140));
    const depthReply = await evaluate(`new Promise((resolve) => {
      const id = 'invalid-depth-check';
      const handler = (event) => {
        const message = event.data;
        if (message && message.type === 'bridgeResponse' && message.id === id) {
          window.chrome.webview.removeEventListener('message', handler);
          resolve(message.ok ? 'accepted' : ('rejected: ' + message.error));
        }
      };
      window.chrome.webview.addEventListener('message', handler);
      window.chrome.webview.postMessage({ id: id, type: 'maps-save-job', payload: { name: 'invalid depth', queries: 'Software companies in texas', depth: 0 } });
      setTimeout(() => resolve('timeout'), 10000);
    })`);
    check('Out-of-range depth is rejected by the backend', String(depthReply).startsWith('rejected'), String(depthReply).slice(0, 140));
    const scheduleError = await evaluate(`new Promise((resolve) => {
      const id = 'invalid-schedule-check';
      const handler = (event) => {
        const message = event.data;
        if (message && message.type === 'bridgeResponse' && message.id === id) {
          window.chrome.webview.removeEventListener('message', handler);
          resolve(message.ok ? 'accepted' : ('rejected: ' + message.error));
        }
      };
      window.chrome.webview.addEventListener('message', handler);
      window.chrome.webview.postMessage({ id: id, type: 'maps-schedule-set', payload: { enabled: true, time: 'not-a-time' } });
      setTimeout(() => resolve('timeout'), 10000);
    })`);
    check('Invalid schedule time is rejected', String(scheduleError).startsWith('rejected'), String(scheduleError).slice(0, 120));
  }
} finally {
  const failed = results.filter((item) => !item.ok).length;
  console.log(`SUMMARY ${mode} passed=${results.length - failed} failed=${failed}`);
  socket.close();
  if (failed > 0) process.exitCode = 1;
}
