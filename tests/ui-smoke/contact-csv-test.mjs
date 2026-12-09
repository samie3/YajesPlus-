import { writeFileSync, readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { tmpdir } from 'node:os';
import { join } from 'node:path';

const port = process.argv[2] || '9333';
const xlsx = process.argv[3] || fileURLToPath(new URL('./fixtures/contacts-test.xlsx', import.meta.url));
const exportPath = process.argv[4] || join(tmpdir(), 'yajes-contacts-export.csv');
const shotDir = process.argv[5] || tmpdir();
const sleep = (ms) => new Promise((resolve) => setTimeout(resolve, ms));
const results = [];

function check(name, ok, detail = '') {
  results.push({ name, ok: !!ok, detail });
  console.log(`${ok ? 'PASS' : 'FAIL'} ${name}${detail ? ` (${detail})` : ''}`);
}

async function targets() {
  return (await (await fetch(`http://127.0.0.1:${port}/json/list`)).json());
}

async function findPage() {
  for (let attempt = 0; attempt < 40; attempt++) {
    try {
      const list = await targets();
      const page = list.find((item) => item.type === 'page' && /yajes|index\.html/i.test(`${item.url} ${item.title}`));
      if (page) return page;
    } catch (_) { }
    await sleep(500);
  }
  throw new Error('WebShell target not found');
}

const page = await findPage();
const socket = await new Promise((resolve, reject) => {
  const ws = new WebSocket(page.webSocketDebuggerUrl);
  ws.onopen = () => resolve(ws);
  ws.onerror = () => reject(new Error('WebSocket failed'));
});
let sequence = 0;
const pending = new Map();
const consoleErrors = [];
socket.onmessage = (event) => {
  const message = JSON.parse(event.data);
  if (message.id && pending.has(message.id)) {
    pending.get(message.id)(message);
    pending.delete(message.id);
    return;
  }
  if (message.method === 'Runtime.exceptionThrown') {
    consoleErrors.push(message.params.exceptionDetails.text + ' ' + (message.params.exceptionDetails.exception?.description || ''));
  }
  if (message.method === 'Runtime.consoleAPICalled' && message.params.type === 'error') {
    consoleErrors.push(message.params.args.map((arg) => arg.value || arg.description || '').join(' '));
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
    throw new Error(outcome.exceptionDetails.exception?.description || outcome.exceptionDetails.text || 'evaluate failed');
  }
  return outcome.result ? outcome.result.value : undefined;
}
async function bridge(type, payload = {}) {
  const result = await evaluate(`new Promise((resolve, reject) => {
    const id = 'test-' + Math.random().toString(36).slice(2);
    const timer = setTimeout(() => { window.chrome.webview.removeEventListener('message', handler); reject(new Error('bridge timeout: ${type}')); }, 60000);
    function handler(event) {
      const message = event.data;
      if (message && message.type === 'bridgeResponse' && message.id === id) {
        clearTimeout(timer);
        window.chrome.webview.removeEventListener('message', handler);
        if (message.ok) resolve(message.data || {});
        else reject(new Error(message.error || 'bridge error'));
      }
    }
    window.chrome.webview.addEventListener('message', handler);
    window.chrome.webview.postMessage({ id, type: ${JSON.stringify(type)}, payload: ${JSON.stringify(payload)} });
  })`);
  return result;
}
async function waitFor(expression, label, timeout = 20000) {
  const start = Date.now();
  let last;
  while (Date.now() - start < timeout) {
    try {
      last = await evaluate(expression);
      if (last) return last;
    } catch (error) { last = error.message; }
    await sleep(300);
  }
  throw new Error(`timeout waiting for ${label} (last: ${JSON.stringify(last)})`);
}
async function screenshot(name) {
  const reply = await send('Page.captureScreenshot', { format: 'png' });
  if (reply.result?.data) {
    const path = join(shotDir, name);
    writeFileSync(path, Buffer.from(reply.result.data, 'base64'));
    console.log('SHOT ' + path);
  }
}

await send('Page.enable');
await send('Runtime.enable');

await send('Page.reload', { ignoreCache: true });
await waitFor(`!!document.querySelector('.lang-button')`, 'app ready', 30000);
await evaluate(`document.querySelector("[data-lang='en']").click()`);
await sleep(500);
await bridge('contacts-file-clear', {});
await send('Page.reload', { ignoreCache: true });
await waitFor(`!!document.querySelector('.lang-button')`, 'app ready after reset', 30000);
await evaluate(`document.querySelector("[data-lang='en']").click()`);
await sleep(600);
await evaluate(`localStorage.removeItem('yajes.recent.v1'); location.hash = 'tools';`);
await waitFor(`document.querySelectorAll('.tool-card').length > 5`, 'tools page');
await sleep(500);

const toolClicked = await evaluate(`(() => {
  const card = document.querySelector("[data-tool-id='GoogleContactCSVGenerator']");
  if (!card) return false;
  card.click();
  return true;
})()`);
check('Google Contacts tool card exists', toolClicked);
await waitFor(`location.hash === '#contact-csv' && !!document.getElementById('contact-csv-results')`, 'contact-csv route');
await waitFor(`(document.querySelector('.page-header h1')?.textContent || '').trim() === 'Google Contacts File'`, 'english title');
check('Route title is Google Contacts File', true);
check('Empty state shown before upload', (await evaluate(`document.querySelector('.empty-state h3')?.textContent || ''`)).length > 0);
await screenshot('csv-01-empty.png');

const loaded = await bridge('contacts-file-load', { path: xlsx });
check('Backend loads workbook rows', loaded && loaded.rows && loaded.rows.length === 4, JSON.stringify({ rows: loaded.rows?.length, skipped: loaded.skipped, file: loaded.fileName }));
check('Header row is skipped', loaded.rows && loaded.rows[0].number === '966501234567');
check('Blank-number row is skipped', loaded.skipped === 1);
check('Comma and quote name is preserved', loaded.rows && loaded.rows[3].name === 'Omer, "Test"');
check('Phone numbers are not scientific notation', loaded.rows.every((row) => !/[eE]\+/.test(row.number)));

await send('Page.reload', { ignoreCache: true });
await waitFor(`document.querySelectorAll('#contact-csv-results tbody tr').length === 4`, 'rows after reload', 30000);
const stats = await evaluate(`Array.from(document.querySelectorAll('.stat-value')).map((el) => el.textContent)`);
check('Stats show 4 numbers, 2 named, 2 missing', JSON.stringify(stats) === JSON.stringify(['4', '2', '2']), JSON.stringify(stats));
check('Source file name is shown', (await evaluate(`document.querySelector('.csv-file-name').textContent`)).includes('contacts-test.xlsx'));

await evaluate(`document.querySelector("[data-action='contact-csv-generate']").click()`);
await waitFor(`!!document.getElementById('csv-prefix')`, 'generate modal');
await evaluate(`(() => {
  document.getElementById('csv-prefix').value = 'Guest ';
  document.getElementById('csv-increment').value = '2';
  document.getElementById('csv-suffix').value = ' KSA';
  document.querySelector('.modal-actions [data-modal-index="1"]').click();
})()`);
await waitFor(`!document.querySelector('.modal-layer.open') && document.querySelectorAll('#contact-csv-results tbody tr').length === 4`, 'generated rows');
const names = await evaluate(`Array.from(document.querySelectorAll('#contact-csv-results tbody tr')).map((tr) => tr.children[2].textContent.trim())`);
check('Names generated with prefix, step and suffix', names.includes('Guest 1 KSA') && names.includes('Guest 3 KSA'), JSON.stringify(names));
check('Existing name is kept', names.includes('Sara Ali'));
const statsAfter = await evaluate(`Array.from(document.querySelectorAll('.stat-value')).map((el) => el.textContent)`);
check('Stats update after generate', JSON.stringify(statsAfter) === JSON.stringify(['4', '4', '0']), JSON.stringify(statsAfter));

await evaluate(`(() => { const input = document.getElementById('contact-csv-search'); input.value = 'Sara'; input.dispatchEvent(new Event('input', { bubbles: true })); })()`);
await waitFor(`document.querySelectorAll('#contact-csv-results tbody tr').length === 1`, 'search filter');
check('Search filters to one row', (await evaluate(`document.querySelector('#contact-csv-results tbody tr').textContent`)).includes('Sara Ali'));
await evaluate(`(() => { const input = document.getElementById('contact-csv-search'); input.value = ''; input.dispatchEvent(new Event('input', { bubbles: true })); })()`);

await evaluate(`document.querySelector("[data-action='contact-csv-rename']").click()`);
await waitFor(`!!document.querySelector('#modal-body input')`, 'rename modal');
await evaluate(`(() => {
  const input = document.querySelector('#modal-body input');
  input.value = 'Renamed Contact';
  document.querySelector('.modal-actions [data-modal-index="1"]').click();
})()`);
await waitFor(`document.querySelector('#contact-csv-results tbody tr').textContent.includes('Renamed Contact')`, 'renamed row');
check('Rename updates the first row', true);

const exported = await bridge('contacts-file-export', { path: exportPath });
check('Backend exports all named contacts', exported && exported.exported === 4 && exported.skipped === 0, JSON.stringify(exported));
check('Export path is returned', exported && exported.path === exportPath);
const csvBody = readFileSync(exportPath, 'utf8').replace(/^\uFEFF/, '');
const csvLines = csvBody.split(/\r?\n/).filter((line) => line.length > 0);
check('Exported CSV has 31 columns', csvLines[0].split(',').length === 31, String(csvLines[0].split(',').length));
check('Exported CSV has 4 contacts', csvLines.length === 5, String(csvLines.length - 1));
check('Exported CSV keeps quoted names', csvBody.includes('"Omer, ""Test"""'));

await screenshot('csv-02-filled-en.png');

await evaluate(`document.querySelector("[data-lang='ar']").click()`);
await sleep(700);
const rtl = await evaluate(`document.documentElement.dir`);
check('Arabic switches to RTL', rtl === 'rtl', rtl);
const arabicTitle = await evaluate(`document.querySelector('.page-header h1').textContent`);
check('Arabic title is localized', /[\u0600-\u06FF]/.test(arabicTitle), arabicTitle);
const arabicRows = await evaluate(`document.querySelectorAll('#contact-csv-results tbody tr').length`);
check('Arabic keeps the loaded rows', arabicRows === 4, String(arabicRows));
await screenshot('csv-03-filled-ar.png');
await evaluate(`document.querySelector("[data-lang='en']").click()`);
await sleep(500);

check('No console or runtime errors', consoleErrors.length === 0, consoleErrors.slice(0, 3).join(' | '));
await bridge('contacts-file-clear', {});
const failed = results.filter((item) => !item.ok);
console.log(`SUMMARY ${results.length - failed.length}/${results.length} passed`);
socket.close();
process.exit(failed.length ? 1 : 0);
