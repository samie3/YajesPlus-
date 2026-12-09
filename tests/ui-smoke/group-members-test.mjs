import { join } from 'node:path';
import { tmpdir } from 'node:os';

const port = process.argv[2] || '9333';
const exportPath = process.argv[3] || join(tmpdir(), 'yajes-group-members.xlsx');
const sleep = (ms) => new Promise((resolve) => setTimeout(resolve, ms));
const results = [];
function check(name, ok, detail = '') {
  results.push({ name, ok: !!ok, detail });
  console.log(`${ok ? 'PASS' : 'FAIL'} ${name}${detail ? ` (${detail})` : ''}`);
}
async function findShell() {
  for (let attempt = 0; attempt < 40; attempt++) {
    try {
      const list = await (await fetch(`http://127.0.0.1:${port}/json/list`)).json();
      const page = list.find((item) => item.type === 'page' && /yajes\.local\/index\.html/i.test(item.url));
      if (page) return page;
    } catch (_) { }
    await sleep(500);
  }
  throw new Error('shell not found');
}
const page = await findShell();
const socket = await new Promise((resolve, reject) => {
  const ws = new WebSocket(page.webSocketDebuggerUrl);
  ws.onopen = () => resolve(ws);
  ws.onerror = () => reject(new Error('ws failed'));
});
let sequence = 0;
const pending = new Map();
const problems = [];
socket.onmessage = (event) => {
  const message = JSON.parse(event.data);
  if (message.id && pending.has(message.id)) { pending.get(message.id)(message); pending.delete(message.id); return; }
  if (message.method === 'Runtime.exceptionThrown') problems.push(message.params.exceptionDetails.text);
  if (message.method === 'Runtime.consoleAPICalled' && message.params.type === 'error') problems.push(message.params.args.map((a) => a.value || a.description || '').join(' '));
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
  if (reply.result?.exceptionDetails) throw new Error(reply.result.exceptionDetails.exception?.description || reply.result.exceptionDetails.text);
  return reply.result?.result?.value;
}
async function bridge(type, payload = {}, timeoutMs = 45000) {
  return evaluate(`new Promise((resolve, reject) => {
    const id = 'gm-' + Math.random().toString(36).slice(2);
    const timer = setTimeout(() => { window.chrome.webview.removeEventListener('message', handler); reject(new Error('bridge timeout: ${type}')); }, ${timeoutMs});
    function handler(event) {
      const message = event.data;
      if (message && message.type === 'bridgeResponse' && message.id === id) {
        clearTimeout(timer);
        window.chrome.webview.removeEventListener('message', handler);
        if (message.ok) resolve(message.data || {}); else reject(new Error(message.error || 'bridge error'));
      }
    }
    window.chrome.webview.addEventListener('message', handler);
    window.chrome.webview.postMessage({ id, type: ${JSON.stringify(type)}, payload: ${JSON.stringify(payload)} });
  })`);
}
async function waitFor(expression, label, timeout = 90000) {
  const start = Date.now();
  let last;
  while (Date.now() - start < timeout) {
    try { last = await evaluate(expression); if (last) return last; } catch (error) { last = error.message; }
    await sleep(500);
  }
  throw new Error(`timeout waiting for ${label} (last: ${JSON.stringify(last)})`);
}

await send('Runtime.enable');
await evaluate(`document.querySelector("[data-lang='en']").click()`);
await sleep(500);
await evaluate(`location.hash = 'group-members'`);
await waitFor(`(document.querySelector('.page-header h1')?.textContent || '').trim() === 'Get Group Members'`, 'group members page');
check('Group Members page renders', true);
check('Open WhatsApp button exists', !!(await evaluate(`!!document.querySelector('[data-action="group-members-open"]')`)));
check('Load buttons exist', (await evaluate(`document.querySelectorAll('[data-action="group-members-load"]').length`)) === 2);
check('No legacy form is used', !(await evaluate(`!!document.querySelector('#materialCard2')`)));

await bridge('open-whatsapp', {});
await waitFor(`(document.getElementById('connection-card')?.className || '').indexOf('connection-card connected') === 0`, 'whatsapp connected', 180000);
check('WhatsApp connects from the page', true);
await evaluate(`location.hash = 'group-members'`);
await waitFor(`document.querySelector('[data-actio' + 'n="group-members-load"]') && !document.querySelector('[data-actio' + 'n="group-members-load"]').disabled`, 'load buttons enabled', 20000);

await evaluate(`document.querySelector('[data-actio' + 'n="group-members-load"][data-mode="group"]').click()`);
await waitFor(`document.querySelectorAll('input[data-group-id]').length > 0`, 'groups loaded', 180000);
const groupCount = await evaluate(`document.querySelectorAll('input[data-group-id]').length`);
check('Groups load from the connected account', groupCount > 0, String(groupCount));

await evaluate(`document.querySelector('input[data-group-id]').click()`);
await waitFor(`(document.getElementById('gm-selected-count')?.textContent || '').indexOf('1') >= 0`, 'one selected');
check('Selecting a group enables extraction', !(await evaluate(`document.querySelector('[data-actio' + 'n="group-members-extract"]').disabled`)));

await evaluate(`document.querySelector('[data-actio' + 'n="group-members-extract"]').click()`);
await waitFor(`document.querySelectorAll('.stat-value').length === 3`, 'extraction result', 900000);
const stats = await evaluate(`Array.from(document.querySelectorAll('.stat-value')).map((el) => el.textContent)`);
const memberCount = Number(stats[1]) || 0;
check('Extraction returns members', memberCount > 0, JSON.stringify(stats));

const saved = await bridge('group-members-save', { path: exportPath }, 120000);
check('Save Excel returns the export path', saved && saved.path === exportPath, JSON.stringify(saved));
check('Saved member count matches the result', saved && Number(saved.exported) === memberCount, JSON.stringify(saved));

await evaluate(`document.querySelector("[data-lang='ar']").click()`);
await waitFor(`document.documentElement.dir === 'rtl'`, 'arabic rtl');
const arabicTitle = await evaluate(`document.querySelector('.page-header h1')?.textContent || ''`);
check('Arabic page title is localized', /[\u0600-\u06FF]/.test(arabicTitle), arabicTitle);
await evaluate(`document.querySelector("[data-lang='en']").click()`);
await sleep(500);

check('No console or runtime errors', problems.length === 0, problems.slice(0, 3).join(' | '));
const failed = results.filter((item) => !item.ok);
console.log(`SUMMARY ${results.length - failed.length}/${results.length} passed`);
console.log('EXPORT ' + exportPath);
socket.close();
process.exit(failed.length ? 1 : 0);
