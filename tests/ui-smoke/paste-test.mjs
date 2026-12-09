const port = process.argv[2] || '9333';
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
async function bridge(type, payload = {}) {
  return evaluate(`new Promise((resolve, reject) => {
    const id = 'paste-' + Math.random().toString(36).slice(2);
    const timer = setTimeout(() => { window.chrome.webview.removeEventListener('message', handler); reject(new Error('bridge timeout: ${type}')); }, 30000);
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
async function waitFor(expression, label, timeout = 20000) {
  const start = Date.now();
  while (Date.now() - start < timeout) {
    try { if (await evaluate(expression)) return true; } catch (_) { }
    await sleep(250);
  }
  throw new Error('timeout: ' + label);
}
const sample = '+966 50 123 4567, Ahmed\n966501234568\n00966501234569\n+966501234567, Duplicate\nhello world\n966501234568, Dup2';

await send('Runtime.enable');
await evaluate(`document.querySelector("[data-lang='en']").click()`);
await sleep(500);

// Contact CSV paste through the real UI.
await bridge('contacts-file-clear', {});
await evaluate(`location.hash = 'contact-csv'`);
await waitFor(`!!document.querySelector('[data-action="contact-csv-paste"]')`, 'csv paste button');
await evaluate(`document.querySelector('[data-action="contact-csv-paste"]').click()`);
await waitFor(`!!document.getElementById('csv-paste-text')`, 'csv paste modal');
await evaluate(`(() => { const area = document.getElementById('csv-paste-text'); area.value = ${JSON.stringify(sample)}; document.querySelector('.modal-actions [data-modal-index="1"]').click(); })()`);
await waitFor(`document.querySelectorAll('#contact-csv-results tbody tr').length === 3`, 'csv pasted rows');
const csvStats = await evaluate(`Array.from(document.querySelectorAll('.stat-value')).map((el) => el.textContent)`);
check('CSV paste adds 3 unique numbers', JSON.stringify(csvStats) === JSON.stringify(['3', '1', '2']), JSON.stringify(csvStats));
check('CSV paste shows the pasted source', (await evaluate(`document.querySelector('.csv-file-name')?.textContent || ''`)) === 'Pasted numbers');
const csvNumbers = await evaluate(`Array.from(document.querySelectorAll('#contact-csv-results tbody tr')).map((tr) => tr.children[1].textContent.trim())`);
check('CSV paste normalizes 00 prefix and keeps plus', csvNumbers.includes('+966501234567') && csvNumbers.includes('966501234568') && csvNumbers.includes('966501234569'), JSON.stringify(csvNumbers));
await bridge('contacts-file-clear', {});

// Main contacts paste through the real UI, only when the grid is empty.
const state = await bridge('get-state');
const initialContacts = Number(state.state?.counts?.contacts) || 0;
check('Contacts grid starts empty for the paste test', initialContacts === 0, String(initialContacts));
if (initialContacts === 0) {
  await evaluate(`location.hash = 'contacts'`);
  await waitFor(`!!document.querySelector('[data-action="paste-contacts"]')`, 'contacts paste button');
  await evaluate(`document.querySelector('[data-action="paste-contacts"]').click()`);
  await waitFor(`!!document.getElementById('paste-contacts-text')`, 'contacts paste modal');
  await evaluate(`(() => { const area = document.getElementById('paste-contacts-text'); area.value = ${JSON.stringify(sample)}; document.querySelector('.modal-actions [data-modal-index="1"]').click(); })()`);
  await waitFor(`document.querySelectorAll('#contacts-rows tr').length >= 3`, 'contacts pasted rows');
  const count = await evaluate(`document.querySelectorAll('#contacts-rows tr').length`);
  check('Contacts paste adds the same 3 unique numbers', count === 3, String(count));
  const numbers = await evaluate(`Array.from(document.querySelectorAll('#contacts-rows tr')).map((tr) => tr.children[1].textContent.trim())`);
  check('Contacts page shows the pasted numbers', numbers.some((value) => value.includes('966501234567')), JSON.stringify(numbers));
  await bridge('clear-contacts', {});
  const afterClear = await bridge('get-state');
  check('Contacts grid restored to zero after the test', (Number(afterClear.state?.counts?.contacts) || 0) === 0);
}

check('No console or runtime errors', problems.length === 0, problems.slice(0, 3).join(' | '));
const failed = results.filter((item) => !item.ok);
console.log(`SUMMARY ${results.length - failed.length}/${results.length} passed`);
socket.close();
process.exit(failed.length ? 1 : 0);
