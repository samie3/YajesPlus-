// Opens all 21 tool cards and verifies each one lands on a working in-frame page.
// Start the app first with:
//   $env:WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS = '--remote-debugging-port=9333'
// Usage: node tools-open-test.mjs [port]
const port = process.argv[2] || '9333';
const sleep = (ms) => new Promise((resolve) => setTimeout(resolve, ms));
const results = [];
function check(name, ok, detail = '') {
  results.push({ name, ok: !!ok, detail });
  console.log(`${ok ? 'PASS' : 'FAIL'} ${name}${detail ? ` (${detail})` : ''}`);
}

async function findShell() {
  for (let attempt = 0; attempt < 60; attempt++) {
    try {
      const list = await (await fetch(`http://127.0.0.1:${port}/json/list`)).json();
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
async function waitFor(expression, label, timeout = 30000) {
  const start = Date.now();
  let last;
  while (Date.now() - start < timeout) {
    try { last = await evaluate(expression); if (last) return last; } catch (error) { last = error.message; }
    await sleep(400);
  }
  throw new Error(`timeout waiting for ${label} (last: ${JSON.stringify(last)})`);
}

await send('Runtime.enable');
await evaluate(`document.querySelector("[data-lang='en']").click()`);
await sleep(600);

const tools = await evaluate(`(() => {
  location.hash = 'tools';
  return true;
})()`);
await sleep(700);
await evaluate(`document.querySelector("[data-category='all']")?.click()`);
await sleep(600);
const toolCards = await evaluate(`Array.from(document.querySelectorAll('.tool-grid [data-tool-id]')).map((el) => ({ id: el.getAttribute('data-tool-id'), title: (el.querySelector('h3') || el).textContent.trim().slice(0, 40) }))`);
const ids = Array.isArray(toolCards) ? toolCards : [];
console.log('TOOLS ' + ids.length);
for (const tool of ids) {
  await evaluate(`location.hash = 'tools'`);
  await sleep(250);
  await evaluate(`document.querySelector("[data-category='all']")?.click()`);
  await sleep(200);
  const clicked = await evaluate(`(() => { const el = document.querySelector(".tool-grid [data-tool-id='${tool.id}']"); if (!el) return false; el.click(); return true; })()`);
  try {
    await waitFor(`location.hash !== '#tools' && !!document.querySelector('#content .page') && (document.querySelector('#content .page-header h1')?.textContent || '').trim().length > 0`, tool.id, 30000);
    check(`${tool.id} opens a web page`, clicked, await evaluate(`location.hash + ' ' + (document.querySelector('#content .page-header h1')?.textContent || '')`));
  } catch (error) {
    check(`${tool.id} opens a web page`, false, error.message);
  }
}
await evaluate(`location.hash = 'tools'`);
check('No console or runtime errors', problems.length === 0, problems.slice(0, 3).join(' | '));
const failed = results.filter((item) => !item.ok);
console.log(`SUMMARY ${results.length - failed.length}/${results.length} passed`);
socket.close();
process.exit(failed.length ? 1 : 0);
