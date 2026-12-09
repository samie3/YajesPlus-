// Drives the Yajes Plus Leads page over the WebView2 DevTools protocol.
// Start the app first with:
//   $env:WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS = '--remote-debugging-port=9333'
// Usage: node leads-ui-test.mjs [port] [screenshotDir]
import { mkdirSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';

const port = process.argv[2] || '9333';
const screenshotDir = process.argv[3] || '';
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

async function waitFor(expression, label, limit = 180000) {
  const started = Date.now();
  let last;
  while (Date.now() - started < limit) {
    last = await evaluate(expression);
    if (last) return last;
    await sleep(500);
  }
  throw new Error(`Timed out waiting for ${label} (last value: ${JSON.stringify(last)})`);
}

async function screenshot(name) {
  if (!screenshotDir) return;
  const reply = await send('Page.captureScreenshot', { format: 'png' });
  const data = reply.result && reply.result.data;
  if (!data) return;
  mkdirSync(screenshotDir, { recursive: true });
  writeFileSync(join(screenshotDir, name), Buffer.from(data, 'base64'));
}

const clickSelector = (selector) => evaluate(`(() => { const el = document.querySelector(${JSON.stringify(selector)}); if (!el) return false; el.click(); return true; })()`);
const jobCardExpression = `[...document.querySelectorAll('.job-card')].find((item) => item.textContent.includes('CDP automated test'))`;

try {
  await send('Page.enable');
  await clickSelector('[data-lang="en"]');
  await sleep(1000);

  // 1. The Leads route renders inside the main shell.
  await clickSelector('[data-route="leads"]');
  await waitFor(`!!document.querySelector('#content .page-header h1')`, 'Leads page');
  const heading = await evaluate(`document.querySelector('#content .page-header h1').textContent.trim()`);
  check('Leads route opens', heading.length > 0, heading);
  let englishReady = false;
  try {
    englishReady = await waitFor(`document.querySelector('#content .page-header h1').textContent.trim() === 'Google Maps Leads'`, 'English heading', 30000);
  } catch (error) {
    englishReady = false;
  }
  check('Interface is in English', englishReady, heading);
  let engineReady = false;
  try {
    engineReady = await waitFor(`!document.querySelector('#leads-engine .notice')`, 'engine notice cleared', 30000);
  } catch (error) {
    engineReady = false;
  }
  check('Maps engine present', engineReady);
  check('Daily schedule card renders', await evaluate(`!!document.getElementById('leads-schedule-enabled')`));
  await screenshot('leads-en.png');

  // 2. Create a search through the modal.
  await clickSelector('[data-leads-action="new"]');
  await waitFor(`!!document.getElementById('leads-job-queries')`, 'job modal');
  await evaluate(`(() => {
    document.getElementById('leads-job-name').value = 'CDP automated test';
    document.getElementById('leads-job-queries').value = 'Software companies in texas';
    document.getElementById('leads-job-depth').value = '1';
    document.getElementById('leads-job-daily').checked = true;
    return true;
  })()`);
  await clickSelector('[data-modal-index="1"]');
  const jobId = await waitFor(`(() => { const card = ${jobCardExpression}; if (!card) return ''; const start = card.querySelector('[data-leads-action="start"], [data-leads-action="pause"]'); return start ? start.getAttribute('data-job') : ''; })()`, 'saved job card');
  check('Search saved from modal', jobId.length > 0, jobId);

  // 3. Run it and wait for the engine to finish.
  await evaluate(`(() => { const card = ${jobCardExpression}; const button = card && card.querySelector('[data-leads-action="start"]'); if (!button) return false; button.click(); return true; })()`);
  await waitFor(`(() => { const card = ${jobCardExpression}; return !!card && !!card.querySelector('[data-leads-action="pause"]'); })()`, 'running status', 60000);
  await waitFor(`(() => { const card = ${jobCardExpression}; return !!card && !card.querySelector('[data-leads-action="pause"]') && card.querySelector('[data-leads-action="start"]'); })()`, 'finished status', 300000);
  const progress = await evaluate(`(() => { const card = ${jobCardExpression}; const node = card && card.querySelector('.job-progress'); return node ? node.textContent.replace(/\\s+/g, ' ').trim() : ''; })()`);
  const numbers = (progress.match(/\d+/g) || []).map(Number);
  const [found = 0, added = 0, updated = 0, unchanged = 0] = numbers;
  check('Run reports places', found > 0, `found=${found} new=${added} updated=${updated} unchanged=${unchanged}`);
  const placesFirst = await evaluate(`(() => { const value = document.querySelectorAll('#leads-stats .stat-value')[0]; return value ? Number(value.textContent.replace(/[^0-9]/g, '')) : -1; })()`);

  // 3b. A second run must add nothing and keep the saved place count stable.
  await evaluate(`(() => { const card = ${jobCardExpression}; const button = card && card.querySelector('[data-leads-action="start"]'); if (!button) return false; button.click(); return true; })()`);
  await waitFor(`(() => { const card = ${jobCardExpression}; return !!card && !!card.querySelector('[data-leads-action="pause"]'); })()`, 'second run started', 60000);
  await waitFor(`(() => { const card = ${jobCardExpression}; return !!card && !card.querySelector('[data-leads-action="pause"]') && card.querySelector('[data-leads-action="start"]'); })()`, 'second run finished', 300000);
  const progressSecond = await evaluate(`(() => { const card = ${jobCardExpression}; const node = card && card.querySelector('.job-progress'); return node ? node.textContent.replace(/\\s+/g, ' ').trim() : ''; })()`);
  const [secondFound = 0, secondAdded = 0, , secondUnchanged = 0] = (progressSecond.match(/\d+/g) || []).map(Number);
  check('Second run reuses existing places', secondUnchanged > 0, `found=${secondFound} unchanged=${secondUnchanged}`);
  const placesSecond = await evaluate(`(() => { const value = document.querySelectorAll('#leads-stats .stat-value')[0]; return value ? Number(value.textContent.replace(/[^0-9]/g, '')) : -1; })()`);
  check('Only unseen places are added', placesFirst > 0 && placesSecond - placesFirst === secondAdded, `${placesFirst} -> ${placesSecond}, new=${secondAdded}, found=${secondFound}`);
  const resultRows = await evaluate(`document.querySelectorAll('#leads-results tbody tr').length`);
  check('Results table lists collected leads', resultRows > 0, `${resultRows} rows`);

  // 4. The Maps tool cards open the in-frame Leads page, not a detached browser window.
  await clickSelector('[data-route="tools"]');
  await waitFor(`!!document.querySelector('[data-tool-id="GoogleMagDataExtractor"]')`, 'tools page', 30000);
  await clickSelector('[data-tool-id="GoogleMagDataExtractor"]');
  let redirected = false;
  try {
    redirected = await waitFor(`document.querySelector('#content .page-header h1') && document.querySelector('#content .page-header h1').textContent.trim() === 'Google Maps Leads'`, 'redirect to Leads', 30000);
  } catch (error) {
    redirected = false;
  }
  check('Maps tool card opens the Leads page in frame', redirected);

  // 5. Transfer to contacts adds each number only once.
  await waitFor(`!!document.querySelector('[data-leads-action="to-contacts"]')`, 'transfer button', 30000);
  const contactCount = () => evaluate(`Number((document.getElementById('nav-contact-count').textContent || '0').replace(/[^0-9]/g, ''))`);
  const contactsBefore = await contactCount();
  await clickSelector('[data-leads-action="to-contacts"]');
  let contactsAfter = contactsBefore;
  try {
    await waitFor(`Number((document.getElementById('nav-contact-count').textContent || '0').replace(/[^0-9]/g, '')) > ${contactsBefore}`, 'contacts added', 30000);
    contactsAfter = await contactCount();
  } catch (error) {
    contactsAfter = await contactCount();
  }
  await clickSelector('[data-leads-action="to-contacts"]');
  await sleep(3000);
  const contactsAgain = await contactCount();
  check('Transfer to contacts adds once', contactsAfter > contactsBefore && contactsAgain === contactsAfter, `${contactsBefore} -> ${contactsAfter} -> ${contactsAgain}`);

  // 6. Toggle the daily schedule on (the caller verifies the Windows task and turns it off).
  await clickSelector('#leads-schedule-enabled');
  await waitFor(`document.getElementById('leads-schedule-enabled').checked === true`, 'schedule enabled');

  // 7. Arabic rendering and back to English.
  await clickSelector('[data-lang="ar"]');
  await waitFor(`/[\u0600-\u06FF]/.test(document.querySelector('#content .page-header h1').textContent)`, 'Arabic heading');
  check('Arabic heading renders', true, await evaluate(`document.querySelector('#content .page-header h1').textContent.trim()`));
  const arabicNav = await evaluate(`(() => { const item = document.querySelector('[data-route="leads"] span:not(.icon)'); return item ? item.textContent.trim() : ''; })()`);
  check('Arabic navigation label renders', /[\u0600-\u06FF]/.test(arabicNav), arabicNav);
  await screenshot('leads-ar.png');
  await clickSelector('[data-lang="en"]');
  await waitFor(`document.querySelector('#content .page-header h1').textContent.trim() === 'Google Maps Leads'`, 'English heading restored');
}
finally {
  const failed = results.filter((item) => !item.ok).length;
  console.log(`SUMMARY passed=${results.length - failed} failed=${failed} total=${results.length}`);
  socket.close();
  if (failed > 0) process.exitCode = 1;
}
