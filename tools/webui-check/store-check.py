"""Microsoft Store edition page check (store.html), Arabic and English, with a mocked app bridge.

Every screen is opened in both languages at 1280x720: no page errors, no console errors, no raw i18n keys on screen,
Arabic is right to left, nothing scrolls sideways, the Store page never asks the app for a command outside the Store
edition's allow list (YajesForm.StoreEdition.cs StoreAllows) and never mentions bulk / spam / unlimited, QR codes,
WhatsApp Web, "unofficial", Google Maps or a "full version". "Website & support" on Home, Help and Settings asks the
app to open https://plus.yaajes.com/ (store.open-link) and "Email us" the support address.
Usage: python tools/webui-check/store-check.py [out-dir] [--shots]
"""
import json
import os
import re
import sys
import threading
import http.server
import functools

from playwright.sync_api import sync_playwright

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
WEBUI = os.path.join(ROOT, "YajesPlus", "WebUI")
OUT = next((a for a in sys.argv[1:] if not a.startswith("--")), os.path.join(ROOT, "store-check-out"))
SHOTS = "--shots" in sys.argv
os.makedirs(OUT, exist_ok=True)

# The commands the Store edition bridge answers besides "store.*" (keep in step with StoreAllowedCommands).
cs = open(os.path.join(ROOT, "YajesPlus", "YajesForm.StoreEdition.cs"), encoding="utf-8").read()
allowed_block = re.search(r"StoreAllowedCommands = new HashSet<string>\(StringComparer\.Ordinal\)\s*\{(.*?)\};", cs, re.S).group(1)
ALLOWED = set(re.findall(r'"([^"]+)"', allowed_block)) | {"ready"}

MOCK = r"""
(() => {
  const listeners = [];
  const sent = [];
  const payloads = [];
  window.__sent = sent;
  window.__payloads = payloads;
  const state = {
    edition: "store", version: "1.0.26", language: window.__lang, packaged: true, unlocked: false, noDailyCap: !window.__trialEnded, locked: !!window.__trialEnded, freeLimit: 0, usedToday: 3, remaining: window.__trialEnded ? 0 : -1,
    trial: window.__trialEnded ? { active: false, ended: true, days: 3, daysLeft: 0, hoursLeft: 0, activated: false } : { active: true, ended: false, days: 3, daysLeft: 2, hoursLeft: 47, activated: false },
    settings: { mode: "assisted", openIn: "app", addOptOutLine: true, optOutLine: "", defaultOptOutAr: "لإيقاف هذه الرسائل أرسل: إيقاف", defaultOptOutEn: "Reply STOP to stop these messages." },
    cloud: { configured: false, phoneNumberId: "", businessAccountId: "", apiVersion: "v21.0", hasToken: false, verifiedName: "", displayNumber: "" },
    counts: { contacts: 1240, optedIn: 830, optedOut: 12, noConsent: 398 },
    lists: [{ id: "a", name: "عملاء الرياض", count: 120, smart: false }, { id: "b", name: "VIP", count: -1, smart: true }],
    session: { id: "s1", mode: "assisted", title: "عرض الجمعة", status: "running", problem: "", index: 1, total: 3, sent: 1, skipped: 0, failed: 0, optedOut: 0, pending: 2,
      current: { phone: "966501234567", name: "أحمد", status: "pending", message: "أهلًا أحمد،\nعرض خاص لك هذا الأسبوع.\n\nلإيقاف هذه الرسائل أرسل: إيقاف" },
      items: [{ i: 0, phone: "966500000001", name: "سارة", status: "sent", detail: "", at: "" }, { i: 1, phone: "966501234567", name: "أحمد", status: "pending", detail: "", at: "" }, { i: 2, phone: "966500000003", name: "Omar", status: "pending", detail: "", at: "" }] },
    history: [{ id: "h", mode: "cloud", title: "تذكير المواعيد", status: "finished", created: "2026-12-20T10:00:00Z", total: 40, sent: 38, failed: 2, skipped: 0, optedOut: 0 }],
    reminders: [{ id: "r1", title: "عرض العيد", at: "2026-12-30T10:00", autoStart: false, status: "waiting", mode: "assisted" }],
    links: { site: "https://yaajes.com", help: "mailto:help@yaajes.com", helpEmail: "help@yaajes.com", termsAr: "https://plus.yaajes.com/terms/", termsEn: "https://plus.yaajes.com/en/terms/" },
    support: { site: "https://plus.yaajes.com/", email: "help@yaajes.com" },
    privacyAr: "https://plus.yaajes.com/privacy/", privacyEn: "https://plus.yaajes.com/en/privacy/"
  };
  const answers = {
    "ready": () => ({ state }),
    "store.state": () => state,
    "store.contacts": () => ({ rows: [
      { phone: "966501234567", name: "أحمد", city: "الرياض", optIn: true, optOut: false, source: "نموذج الحجز", at: "" },
      { phone: "966500000002", name: "Mona", city: "Jeddah", optIn: false, optOut: false, source: "", at: "" },
      { phone: "966500000003", name: "خالد", city: "", optIn: false, optOut: true, source: "", at: "" },
      { phone: "966500000004", name: "Laila <b>x</b>", city: "", optIn: true, optOut: false, source: "confirmed-at-send", at: "" }], total: 4, offset: 0, limit: 200 }),
    "store.optout.list": () => ({ phones: ["966500000003", "966555555555"] }),
    "store.preview": () => ({ send: 830, optedOut: 12, noConsent: 398, invalid: 2, duplicates: 5, withConfirmation: 1228, preview: "أهلًا أحمد\n\nلإيقاف هذه الرسائل أرسل: إيقاف", firstName: "أحمد", firstPhone: "966501234567", remaining: 22 }),
    "templates.state": () => ({ builtins: [{ id: "b1", name: "تحية سريعة", text: "[التحية] [الاسم الأول]" }], customs: [] })
  };
  window.chrome = window.chrome || {};
  window.chrome.webview = {
    addEventListener(type, fn) { if (type === "message") listeners.push(fn); },
    postMessage(message) {
      sent.push(message.type);
      payloads.push({ type: message.type, payload: message.payload || {} });
      const make = answers[message.type];
      setTimeout(() => {
        const data = make ? make(message.payload) : { ok: true };
        listeners.forEach((fn) => fn({ data: { type: "bridgeResponse", id: message.id, ok: true, data } }));
      }, 5);
    }
  };
})();
"""

ROUTES = ["home", "send", "run", "contacts", "optout", "history", "help", "settings"]
RAW_KEY = re.compile(r"\b(?:nav|home|send|run|contacts|optout|history|settings|allow|common|mode|app|support|help)\.[a-zA-Z][\w.-]*\b")
BANNED = re.compile(r"\b(bulk|spam|unlimited)\b|جماعي|سبام|غير محدود", re.I)
# Microsoft Store policy: nothing on a Store screen about QR codes, WhatsApp Web, unofficial clients, Google Maps or
# getting more features outside the Store.
FORBIDDEN = re.compile(r"\bQR\b|WhatsApp\s*Web|واتساب\s*ويب|unofficial|غير\s*رسمي|Google\s*Maps|\bMaps\b|خرائط|scrap|full\s*version|النسخة\s*الكاملة|more\s*features", re.I)
SUPPORT_SITE = "https://plus.yaajes.com/"
SUPPORT_EMAIL = "help@yaajes.com"
# Where the "Website & support" entry must be on each screen.
SUPPORT_ON = {"home": "#st-home-support", "help": "#st-help-support [data-do='open-site']", "settings": "#st-settings-support [data-do='open-site']"}


def serve():
    class Quiet(http.server.SimpleHTTPRequestHandler):
        def log_message(self, *args):
            pass

    handler = functools.partial(Quiet, directory=WEBUI)
    server = http.server.ThreadingHTTPServer(("127.0.0.1", 0), handler)
    threading.Thread(target=server.serve_forever, daemon=True).start()
    return server


def main():
    server = serve()
    base = "http://127.0.0.1:%d/store.html" % server.server_address[1]
    failures = []
    with sync_playwright() as p:
        browser = p.chromium.launch(args=["--no-sandbox"], executable_path=os.environ.get("STORE_CHECK_CHROME") or None)
        for lang in ("ar", "en"):
            for route in ROUTES:
                page = browser.new_page(viewport={"width": 1280, "height": 720})
                errors = []
                page.on("pageerror", lambda e: errors.append("pageerror: " + str(e)))
                page.on("console", lambda m: errors.append("console: " + m.text) if m.type == "error" else None)
                page.add_init_script("window.__lang = %s; window.__trialEnded = false;" % json.dumps(lang) + MOCK)
                page.goto(base + "#" + route)
                page.wait_for_selector(".st-page", timeout=10000)
                page.wait_for_timeout(300)
                text = page.inner_text("body")
                name = "%s-%s" % (lang, route)
                if errors:
                    failures.append(name + ": " + "; ".join(errors))
                raw = RAW_KEY.findall(text)
                if raw:
                    failures.append(name + ": raw keys on screen " + ", ".join(sorted(set(raw))))
                banned = BANNED.findall(text)
                if banned:
                    failures.append(name + ": banned wording " + str(banned))
                forbidden = FORBIDDEN.findall(text)
                if forbidden:
                    failures.append(name + ": wording the Store edition must not show " + str(forbidden))
                # 1.0.30: the free 3-day trial shows its days left in the side panel, and Help / Settings explain it.
                if page.query_selector("#st-allowance [data-trial='active']") is None:
                    failures.append(name + ": the trial days left are not shown")
                if route in ("help", "settings") and page.query_selector("[data-trial='help'], [data-trial='about']") is None:
                    failures.append(name + ": the free trial is not explained")
                if route in SUPPORT_ON:
                    selector = SUPPORT_ON[route]
                    if page.query_selector(selector) is None:
                        failures.append(name + ": no Website & support entry (" + selector + ")")
                    else:
                        page.click(selector)
                        page.wait_for_timeout(150)
                        opened = [p["payload"].get("url") for p in page.evaluate("window.__payloads") if p["type"] == "store.open-link"]
                        if opened[-1:] != [SUPPORT_SITE]:
                            failures.append(name + ": Website & support asked to open " + str(opened) + " instead of " + SUPPORT_SITE)
                    contact = page.query_selector("[data-do='contact']")
                    if route != "home":
                        if contact is None:
                            failures.append(name + ": no Email us entry")
                        else:
                            contact.click()
                            page.wait_for_timeout(150)
                            opened = [p["payload"].get("url") for p in page.evaluate("window.__payloads") if p["type"] == "store.open-link"]
                            if opened[-1:] != ["mailto:" + SUPPORT_EMAIL]:
                                failures.append(name + ": Email us asked to open " + str(opened))
                direction = page.evaluate("document.documentElement.dir")
                if (lang == "ar") != (direction == "rtl"):
                    failures.append(name + ": dir=" + direction)
                if page.evaluate("document.documentElement.lang") != lang:
                    failures.append(name + ": lang attribute is not " + lang)
                overflow = page.evaluate("document.getElementById('st-content').scrollWidth - document.getElementById('st-content').clientWidth")
                if overflow > 2:
                    failures.append(name + ": scrolls sideways by %dpx" % overflow)
                if route == "contacts" and page.evaluate("document.querySelectorAll('#st-content td b').length") > 0:
                    failures.append(name + ": a contact name was drawn as HTML")
                outside = sorted(set(c for c in page.evaluate("window.__sent") if not c.startswith("store.") and c not in ALLOWED))
                if outside:
                    failures.append(name + ": sent commands outside the Store allow list: " + ", ".join(outside))
                if SHOTS:
                    page.screenshot(path=os.path.join(OUT, name + ".png"))
                print(("FAIL " if any(f.startswith(name + ":") for f in failures) else "PASS ") + name)
                page.close()
        # After the trial (owner, 27 Dec 2026: nothing free after the trial): sending is locked. The side panel says so, Home, New message
        # and Current send show "Your free trial has ended" with the key field and the contact links (website + mail),
        # nothing links to a shop, and contacts / templates / history stay available.
        for lang in ("ar", "en"):
            for route in ROUTES:
                page = browser.new_page(viewport={"width": 1280, "height": 720})
                errors = []
                page.on("pageerror", lambda e: errors.append("pageerror: " + str(e)))
                page.add_init_script("window.__lang = %s; window.__trialEnded = true;" % json.dumps(lang) + MOCK)
                page.goto(base + "#" + route)
                page.wait_for_selector(".st-page", timeout=10000)
                page.wait_for_timeout(300)
                name = "%s-trial-ended-%s" % (lang, route)
                if errors:
                    failures.append(name + ": " + "; ".join(errors))
                if page.query_selector("#st-allowance [data-trial='ended']") is None or page.query_selector("#st-allowance [data-trial='active']") is not None:
                    failures.append(name + ": the side panel does not say the trial ended: " + page.inner_text("#st-allowance"))
                text = page.inner_text("#st-content")
                if BANNED.findall(text) or FORBIDDEN.findall(text):
                    failures.append(name + ": banned wording")
                if re.search(r"p106995588|yaajes\.com/-/|\bprice\b|\bSAR\b|ريال|سعر", page.content(), re.I):
                    failures.append(name + ": a shop link or price is on the page")
                lock = page.query_selector("[data-trial='locked']")
                if route in ("home", "send", "run"):
                    if lock is None:
                        failures.append(name + ": no 'Your free trial has ended' screen")
                    else:
                        lock_text = lock.inner_text()
                        title = "انتهت تجربتك المجانية" if lang == "ar" else "Your free trial has ended"
                        if title not in lock_text or SUPPORT_EMAIL not in lock_text or "plus.yaajes.com" not in lock_text:
                            failures.append(name + ": the trial-ended screen lacks its title or contact info: " + lock_text)
                        for do, expect in (("open-site", SUPPORT_SITE), ("contact", "mailto:" + SUPPORT_EMAIL)):
                            page.click("[data-trial='locked'] [data-do='%s']" % do)
                            page.wait_for_timeout(150)
                            opened = [x["payload"].get("url") for x in page.evaluate("window.__payloads") if x["type"] == "store.open-link"]
                            if opened[-1:] != [expect]:
                                failures.append(name + ": %s opened %s" % (do, opened))
                        page.click("[data-trial='locked'] [data-do='unlock']")
                        page.wait_for_timeout(150)
                        if "store.unlock" not in page.evaluate("window.__sent"):
                            failures.append(name + ": Enter activation key does not open the key field")
                    if route in ("send", "run") and page.query_selector("[data-do='start'], [data-do='preview']") is not None:
                        failures.append(name + ": sending controls are still shown")
                elif route in ("contacts", "history", "optout") and lock is not None:
                    failures.append(name + ": the data screens must stay available after the trial")
                if route == "settings" and ("انتهت التجربة المجانية" if lang == "ar" else "trial has ended") not in text:
                    failures.append(name + ": Settings does not say the trial ended")
                if SHOTS:
                    page.screenshot(path=os.path.join(OUT, name + ".png"))
                print(("FAIL " if any(f.startswith(name + ":") for f in failures) else "PASS ") + name)
                page.close()
        browser.close()
    server.shutdown()
    with open(os.path.join(OUT, "store-check.txt"), "w", encoding="utf-8") as f:
        f.write("\n".join(failures) if failures else "all passed")
    if failures:
        print("\n".join(failures))
        sys.exit(1)
    print("Store page check: %d screens x 2 languages passed" % len(ROUTES))


if __name__ == "__main__":
    main()
