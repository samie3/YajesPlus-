import { writeFileSync, existsSync, unlinkSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';

const port = process.argv[2] || '9333';
const marker = process.argv[3] || join(tmpdir(), 'yajes-browser-back.marker');
const shotDir = process.argv[4] || tmpdir();
const sleep = (ms) => new Promise((resolve) => setTimeout(resolve, ms));
const results = [];
function check(name, ok, detail = '') {
  results.push({ name, ok: !!ok, detail });
  console.log(`${ok ? 'PASS' : 'FAIL'} ${name}${detail ? ` (${detail})` : ''}`);
}

async function targets() {
  return (await (await fetch(`http://127.0.0.1:${port}/json/list`)).json());
}
async function findShell() {
  for (let attempt = 0; attempt < 40; attempt++) {
    try {
      const list = await targets();
      const page = list.find((item) => item.type === 'page' && /yajes\.local\/index\.html/i.test(item.url));
      if (page) return page;
    } catch (_) { }
    await sleep(500);
  }
  throw new Error('WebShell target not found');
}

const shell = await findShell();
const socket = await new Promise((resolve, reject) => {
  const ws = new WebSocket(shell.webSocketDebuggerUrl);
  ws.onopen = () => resolve(ws);
  ws.onerror = () => reject(new Error('ws failed'));
});
let sequence = 0;
const pending = new Map();
const SEND_TIMEOUT = 15000;
function failPending(reason) {
  for (const item of pending.values()) {
    clearTimeout(item.timer);
    item.reject(new Error(reason));
  }
  pending.clear();
}
socket.onmessage = (event) => {
  const message = JSON.parse(event.data);
  if (message.id && pending.has(message.id)) {
    const item = pending.get(message.id);
    clearTimeout(item.timer);
    pending.delete(message.id);
    item.resolve(message);
  }
};
socket.onerror = () => failPending('DevTools socket error');
socket.onclose = () => failPending('DevTools socket closed');
function send(method, params = {}) {
  return new Promise((resolve, reject) => {
    if (socket.readyState !== WebSocket.OPEN) {
      reject(new Error(`Cannot send ${method}: DevTools socket is not open`));
      return;
    }
    const id = ++sequence;
    const timer = setTimeout(() => {
      pending.delete(id);
      reject(new Error(`No reply to ${method} within ${SEND_TIMEOUT} ms`));
    }, SEND_TIMEOUT);
    pending.set(id, { resolve, reject, timer });
    socket.send(JSON.stringify({ id, method, params }));
  });
}
async function evaluate(expression) {
  const reply = await send('Runtime.evaluate', { expression, awaitPromise: true, returnByValue: true });
  const outcome = reply.result || {};
  if (outcome.exceptionDetails) throw new Error(outcome.exceptionDetails.exception?.description || outcome.exceptionDetails.text || 'evaluate failed');
  return outcome.result ? outcome.result.value : undefined;
}
async function bridge(type, payload = {}) {
  return evaluate(`new Promise((resolve, reject) => {
    const id = 'life-' + Math.random().toString(36).slice(2);
    const timer = setTimeout(() => { window.chrome.webview.removeEventListener('message', handler); reject(new Error('bridge timeout: ${type}')); }, 90000);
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
}
async function waitFor(expression, label, timeout = 90000) {
  const start = Date.now();
  let last;
  while (Date.now() - start < timeout) {
    try {
      last = await evaluate(expression);
      if (last) return last;
    } catch (error) { last = error.message; }
    await sleep(500);
  }
  throw new Error(`timeout waiting for ${label} (last: ${JSON.stringify(last)})`);
}
const connectionClass = `(document.getElementById('connection-card')?.className || '')`;
const isConnected = `(${connectionClass}).indexOf('connection-card connected') === 0`;
async function whatsappTargetId() {
  const list = await targets();
  const target = list.find((item) => /web\.whatsapp\.com/i.test(item.url));
  return target ? target.id : '';
}

await send('Runtime.enable');
const originalHash = await evaluate(`location.hash || '#home'`);
console.log('LANG ' + (await evaluate(`document.documentElement.lang`)));
console.log('HASH ' + originalHash);
console.log('BEFORE ' + (await evaluate(connectionClass)));

const opened = await bridge('open-whatsapp', {});
check('Open WhatsApp command accepted', opened && opened.ok === true);
await sleep(1500);
console.log('AFTER_OPEN ' + (await evaluate(connectionClass)));
const firstTarget = await whatsappTargetId();
console.log('TARGET1 ' + firstTarget);

const connected = await waitFor(isConnected, 'connected state', 150000);
console.log('CONNECTED true');
const targetWhileConnected = await whatsappTargetId();
check('WhatsApp WebView target exists', !!targetWhileConnected, targetWhileConnected);

if (existsSync(marker)) unlinkSync(marker);
writeFileSync(marker, 'ready');

let dropped = false;
const samples = [];
for (let i = 0; i < 24; i++) {
  await sleep(500);
  const cls = await evaluate(connectionClass);
  samples.push(cls);
  if (!/connection-card connected/.test(cls)) dropped = true;
}
console.log('SAMPLES ' + JSON.stringify(samples));

const afterBackBrowserTarget = await whatsappTargetId();
check('Browser target still alive after leaving the page', afterBackBrowserTarget === targetWhileConnected, `${targetWhileConnected} -> ${afterBackBrowserTarget}`);
check('Dashboard stays connected after leaving the page', !dropped, dropped ? samples.slice(-4).join(' | ') : 'all samples connected');

const reopened = await bridge('open-whatsapp', {});
check('Reopen WhatsApp command accepted', reopened && reopened.ok === true);
await sleep(2000);
const afterReopenTarget = await whatsappTargetId();
const afterReopenClass = await evaluate(connectionClass);
check('Browser instance is reused on reopen', afterReopenTarget === targetWhileConnected, `${targetWhileConnected} -> ${afterReopenTarget} class=${afterReopenClass}`);

const shot = await send('Page.captureScreenshot', { format: 'png' });
if (shot.result?.data) {
  const path = join(shotDir, 'browser-lifecycle-final.png');
  writeFileSync(path, Buffer.from(shot.result.data, 'base64'));
  console.log('SHOT ' + path);
}

await evaluate(`location.hash = '${originalHash.replace('#', '')}'`);
const failed = results.filter((item) => !item.ok);
console.log(`SUMMARY ${results.length - failed.length}/${results.length} passed`);
socket.close();
process.exit(failed.length ? 1 : 0);
