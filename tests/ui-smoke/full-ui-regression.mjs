// Exercises every primary route and its safe controls in English and Arabic,
// failing on any uncaught page exception or console error.
// Start the app first with:
//   $env:WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS = '--remote-debugging-port=9333'
// Usage: node full-ui-regression.mjs [port]
const port = process.argv[2] || '9333';
const sleep = (ms) => new Promise((resolve) => setTimeout(resolve, ms));
const problems = [];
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
      // The endpoint is not up yet.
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
    return;
  }
  if (message.method === 'Runtime.exceptionThrown') {
    const details = (message.params && message.params.exceptionDetails) || {};
    const text = details.exception ? details.exception.description : details.text;
    problems.push(`exception: ${text}`);
  }
  if (message.method === 'Runtime.consoleAPICalled' && message.params && message.params.type === 'error') {
    const text = (message.params.args || []).map((arg) => arg.value || arg.description || '').join(' ');
    problems.push(`console.error: ${text}`);
  }
  if (message.method === 'Log.entryAdded' && message.params && message.params.entry && message.params.entry.level === 'error') {
    problems.push(`log error: ${message.params.entry.text}`);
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
    problems.push(`evaluate failed: ${description} :: ${expression.slice(0, 120)}`);
    return undefined;
  }
  return outcome.result ? outcome.result.value : undefined;
}

async function waitFor(expression, label, limit = 30000) {
  const started = Date.now();
  while (Date.now() - started < limit) {
    if (await evaluate(expression)) return true;
    await sleep(350);
  }
  throw new Error(`Timed out waiting for ${label}`);
}

const click = (selector) => evaluate(`(() => { const el = document.querySelector(${JSON.stringify(selector)}); if (!el) return false; el.click(); return true; })()`);
const clickNth = (selector, index) => evaluate(`(() => { const el = document.querySelectorAll(${JSON.stringify(selector)})[${index}]; if (!el) return false; el.click(); return true; })()`);
const typeInto = (selector, value) => evaluate(`(() => { const el = document.querySelector(${JSON.stringify(selector)}); if (!el) return false; el.value = ${JSON.stringify(value)}; el.dispatchEvent(new Event('input', { bubbles: true })); return true; })()`);

const ROUTES = [
  { id: 'home', label: 'Overview' },
  { id: 'composer', label: 'Compose', exercise: async () => { await click("[data-variant='1']"); await click("[data-variant='0']"); await click("[data-audience='groups']"); await click("[data-audience='contacts']"); } },
  { id: 'contacts', label: 'Contacts', exercise: async () => { await click("[data-audience='groups']"); await click("[data-audience='contacts']"); await clickNth('[data-sort]', 0); await clickNth('[data-sort]', 1); } },
  { id: 'campaigns', label: 'Campaigns', exercise: async () => { await click("[data-audience='groups']"); await click("[data-audience='contacts']"); } },
  { id: 'leads', label: 'Leads' },
  { id: 'tools', label: 'Tools', exercise: async () => { await clickNth('[data-category]', 1); await clickNth('[data-category]', 0); await typeInto('#tool-search', 'group'); await typeInto('#tool-search', ''); await clickNth('[data-favorite]', 0); await clickNth('[data-favorite]', 0); } },
  { id: 'accounts', label: 'Accounts' },
  { id: 'activity', label: 'Activity' },
  { id: 'settings', label: 'Settings', exercise: async () => { const count = await evaluate("document.querySelectorAll('[data-settings-tab]').length"); for (let index = 0; index < count; index++) { await clickNth('[data-settings-tab]', index); await sleep(250); } } }
];

async function runPass(language) {
  const heading = language === 'ar' ? /[\u0600-\u06FF]/ : /^[A-Za-z]/;
  for (const route of ROUTES) {
    await click(`[data-route='${route.id}']`);
    try {
      await waitFor(`!!document.querySelector('#content .page')`, `${route.id} page`);
    } catch (error) {
      check(`${language} ${route.id} renders`, false, error.message);
      continue;
    }
    await sleep(400);
    const title = await evaluate(`document.querySelector('#content .page-header h1') ? document.querySelector('#content .page-header h1').textContent.trim() : ''`);
    check(`${language} ${route.id} renders`, heading.test(title || ''), title);
    if (route.exercise) {
      await route.exercise();
      await sleep(400);
      const stillThere = await evaluate(`!!document.querySelector('#content .page')`);
      check(`${language} ${route.id} controls respond`, stillThere);
    }
  }
}

try {
  await send('Runtime.enable');
  await send('Log.enable');
  await send('Page.enable');

  await click("[data-lang='en']");
  await sleep(800);
  await runPass('en');

  await click("[data-lang='ar']");
  await waitFor(`document.documentElement.dir === 'rtl' || document.body.dir === 'rtl'`, 'RTL layout', 15000);
  check('Arabic switches layout to RTL', true);
  await runPass('ar');

  await click("[data-lang='en']");
  await waitFor(`document.documentElement.dir !== 'rtl' && document.body.dir !== 'rtl'`, 'LTR layout restored', 15000);
  check('English switches back to LTR', true);
}
finally {
  await sleep(500);
  check('No JavaScript exceptions', problems.filter((item) => item.startsWith('exception') || item.startsWith('evaluate')).length === 0, problems.filter((item) => item.startsWith('exception') || item.startsWith('evaluate')).slice(0, 5).join(' | '));
  check('No console or log errors', problems.filter((item) => item.startsWith('console.error') || item.startsWith('log error')).length === 0, problems.filter((item) => item.startsWith('console.error') || item.startsWith('log error')).slice(0, 5).join(' | '));
  const failed = results.filter((item) => !item.ok).length;
  console.log(`SUMMARY passed=${results.length - failed} failed=${failed} total=${results.length}`);
  if (problems.length) {
    console.log('PROBLEMS');
    for (const problem of problems) console.log('  ' + problem.slice(0, 300));
  }
  socket.close();
  if (failed > 0) process.exitCode = 1;
}
