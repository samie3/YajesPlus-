import { mkdirSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';

const port = process.argv[2] || '9333';
const outDir = process.argv[3] || 'D:\\autos\\bot\\rebrand\\Release\\screenshots-1.0.1';
const fixture = process.argv[4] || 'D:\\autos\\bot\\rebrand\\YajesPlus\\tests\\ui-smoke\\fixtures\\contacts-test.xlsx';
const sleep = (ms) => new Promise((resolve) => setTimeout(resolve, ms));
mkdirSync(outDir, { recursive: true });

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
socket.onmessage = (event) => {
  const message = JSON.parse(event.data);
  if (message.id && pending.has(message.id)) { pending.get(message.id)(message); pending.delete(message.id); }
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
async function bridge(type, payload = {}) {
  return evaluate(`new Promise((resolve, reject) => {
    const id = 'shot-' + Math.random().toString(36).slice(2);
    const timer = setTimeout(() => { window.chrome.webview.removeEventListener('message', handler); reject(new Error('bridge timeout: ${type}')); }, 60000);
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
async function waitFor(expression, label, timeout = 30000) {
  const start = Date.now();
  while (Date.now() - start < timeout) {
    try { if (await evaluate(expression)) return true; } catch (_) { }
    await sleep(300);
  }
  throw new Error('timeout: ' + label);
}
async function setLang(lang) {
  await evaluate(`document.querySelector("[data-lang='${lang}']").click()`);
  await waitFor(`document.documentElement.lang === '${lang}'`, 'lang ' + lang);
  await sleep(450);
}
async function shot(name) {
  const reply = await send('Page.captureScreenshot', { format: 'png', captureBeyondViewport: false });
  if (!reply.result?.data) throw new Error('no screenshot data for ' + name);
  const path = join(outDir, name);
  writeFileSync(path, Buffer.from(reply.result.data, 'base64'));
  console.log('SHOT ' + path);
}
async function route(name) {
  await evaluate(`location.hash = '${name}'`);
  await waitFor(`!!document.querySelector('#content .page')`, name + ' page');
  await sleep(600);
}

await send('Runtime.enable');
await setLang('en');

await route('group-members');
await shot('en-tool-group-members.png');
await setLang('ar');
await shot('ar-tool-group-members.png');
await setLang('en');

await bridge('contacts-file-clear', {});
await bridge('contacts-file-load', { path: fixture });
await bridge('contacts-file-generate', { prefix: 'TEMP Contact', increment: 1, suffix: '' });
await send('Page.reload', { ignoreCache: true });
await waitFor(`!!document.querySelector('.lang-button')`, 'app reload');
await setLang('en');
await route('contact-csv');
await waitFor(`document.querySelectorAll('#contact-csv-results tbody tr').length === 4`, 'filled contact csv');
await shot('en-tool-contact-csv.png');
await setLang('ar');
await shot('ar-tool-contact-csv.png');
await setLang('en');

const routes = ['home', 'composer', 'contacts', 'campaigns', 'leads', 'tools', 'accounts', 'activity', 'settings'];
await setLang('en');
for (const name of routes) {
  await route(name);
  await shot(`en-${name}.png`);
}
await setLang('ar');
for (const name of routes) {
  await route(name);
  await shot(`ar-${name}.png`);
}
await setLang('en');
await bridge('contacts-file-clear', {});
await evaluate(`location.hash = 'tools'`);
console.log('DONE');
socket.close();
