# Google verification: how to remove the "unverified app" warning

For the owner. Plain steps, in order. Arabic version below ([العربية](#ar)).

## Why the warning shows

When someone presses **Connect Google**, Google shows "Google hasn't verified this app" (Arabic: "لم يخضع هذا التطبيق لمراجعة Google") whenever an app asks for a *sensitive* permission and Google has not reviewed the app yet. Contacts and Calendar are sensitive permissions. Only Google can remove the warning, after it reviews the app in Google Cloud Console. No code change can hide it.

What 1.0.18 already does in the app:

- **Connect Google** now asks only for the email address and "files this app creates" (for Google Sheets). Both are non-sensitive, so connecting by itself should no longer show the warning or the long list of 6 services.
- Contacts and Calendar are asked **only the first time** someone uses Save to Google Contacts, Import from Google Contacts, Remind me to follow up, or Add to Google Calendar. Until Google verifies the app, the warning appears at that moment.
- The Google card in Settings › Integrations, and the dialog shown while Google asks for Contacts or Calendar, say in Arabic and English that the warning is expected and how to continue: **Advanced** → **Go to Yajes Plus (unsafe)** (Arabic: «إعدادات متقدمة» ← «الانتقال إلى Yajes Plus (غير آمن)»).
- While unverified, Google limits sensitive permissions to **100 users** in total for the app. Verification removes the limit.

## What you need before you start (about 1 hour)

1. Access to Google Cloud Console with the account that owns the project: **i3bdsami@gmail.com**, project **yajes-plus**.
2. The privacy policy live at **https://plus.yaajes.com/privacy/** (Arabic) and **https://plus.yaajes.com/en/privacy/** (English). A pull request that adds these two pages is open on `samie3/yajes-plus-site`; merge it first, then open both links to check they load. (The same text is in this repository: `docs/privacy.md`.)
3. Proof that you own **yaajes.com** in Google Search Console (https://search.google.com/search-console): add the domain property `yaajes.com` and verify it with the DNS TXT record Search Console gives you, at your domain registrar. Use the same Google account as the Cloud project (or add it as an owner in Search Console).
4. The logo file: `docs/brand/google-oauth-logo-120.png` in this repository (120 × 120 PNG, as Google requires).
5. A short demo video on YouTube (can be "Unlisted"). Script below.

## Step 1: Branding (Google Auth Platform › Branding)

Open https://console.cloud.google.com/auth/branding?project=yajes-plus and fill in:

| Field | Value |
| --- | --- |
| App name | `Yajes Plus` (exactly as on the website and in the app) |
| User support email | `i3bdsami@gmail.com` |
| App logo | `docs/brand/google-oauth-logo-120.png` |
| Application home page | `https://plus.yaajes.com/` |
| Application privacy policy link | `https://plus.yaajes.com/en/privacy/` |
| Application terms of service link | `https://plus.yaajes.com/en/terms/` |
| Authorized domains | `yaajes.com` |
| Developer contact email | `i3bdsami@gmail.com` |

The home page must describe what the app does and link to the privacy policy (the site PR adds the link in the footer). Save.

## Step 2: Audience (Google Auth Platform › Audience)

- **User type:** External.
- **Publishing status:** must be **In production**. If it says "Testing", press **Publish app**. (In "Testing" only listed test users can connect, and Google ends every connection after 7 days; this is the "expired after 7 days" message users saw.)

## Step 3: Data access (Google Auth Platform › Data access)

Press **Add or remove scopes** and make the list exactly these six (remove anything else, including `userinfo.profile` if it is there):

| Scope | Type | Justification to paste (English) |
| --- | --- | --- |
| `openid` | Non-sensitive | Signs the user in with Google so the app can show which Google account is connected. |
| `https://www.googleapis.com/auth/userinfo.email` | Non-sensitive | Shows the connected Google account's email address in Settings › Integrations so the user knows which account is linked. |
| `https://www.googleapis.com/auth/drive.file` | Non-sensitive | When the user presses "Export to Google Sheets", the app creates a new spreadsheet with the user's contact list, Google Maps leads or campaign report, and opens it. The app only touches files it created itself; it never lists or reads other Drive files. |
| `https://www.googleapis.com/auth/contacts.readonly` | Sensitive | Used only when the user presses "Import from Google Contacts": the app reads the names and phone numbers of the user's own contacts once, and adds the numbers the user does not have yet to the contact list on the user's PC. Requested at that moment (incremental authorization), not at sign-in. Nothing is sent to any server of ours; the data stays on the user's computer. |
| `https://www.googleapis.com/auth/contacts` | Sensitive | Used only when the user presses "Save to Google Contacts": the app creates new contacts for the phone numbers the user chose (customers from the user's own list or Google Maps search results) under a "Yajes Plus" contact label, so they appear on the user's phone. It reads existing contacts' phone numbers first only to avoid creating duplicates. The narrower contacts.readonly scope cannot create contacts or labels. Requested at that moment (incremental authorization). |
| `https://www.googleapis.com/auth/calendar.events` | Sensitive | Used only when the user presses "Remind me to follow up" on a contact, or turns on "Add to Google Calendar" for a scheduled campaign: the app creates (and later updates or deletes) that one event on the user's primary calendar with a reminder. It does not read or change other events. Requested at that moment (incremental authorization). |

Also fill **"How will the scopes be used?"** with:

> Yajes Plus is a Windows desktop app for small businesses that send WhatsApp messages to their own customers. The Google connection is optional. Sign-in asks only for openid, email and drive.file. Each sensitive scope is requested only when the user starts the feature that needs it: contacts.readonly for "Import from Google Contacts", contacts for "Save to Google Contacts", calendar.events for "Remind me to follow up" and "Add to Google Calendar". All Google data is used only for the action the user starts, stays on the user's own PC, and is never sent to our servers (the app has none), sold, used for ads, or used to train AI models. Tokens are stored on the user's PC encrypted with Windows DPAPI. Our use complies with the Google API Services User Data Policy, including the Limited Use requirements.

Paste the YouTube link of the demo video in the **Demo video** field.

## Step 4: Demo video (3 to 5 minutes, English interface, screen recording)

Google rejects videos that skip any of these points. Set Yajes Plus to English (top bar: EN) before recording.

1. **Show the app.** Open Yajes Plus and say: "This is Yajes Plus, a Windows desktop app. Google is optional and connected in Settings › Integrations."
2. **Show the OAuth client.** Press **Connect Google**. When Google's page opens in the browser, click the address bar so the full URL is visible and **pause 3 seconds on `client_id=...`** (Google checks it matches the project).
3. **Show the consent screen** with the app name "Yajes Plus" and the permissions (email and "files this app creates"). Press Allow. The browser says "Done — return to Yajes Plus", the app comes back showing "Connected as ...".
4. **drive.file:** open Contacts, press the Google button › **Export to Google Sheets**. Show the new sheet opening with the list.
5. **contacts.readonly:** press the Google button › **Import from Google Contacts**. Google asks for "See and download your contacts"; allow it. Show the toast "N numbers added from Google" and the numbers in the list.
6. **contacts:** press the Google button › **Save to Google Contacts**. Google asks for "See, edit, download, and permanently delete your contacts"; allow it. Show the summary, then open contacts.google.com and show the new contacts under the label "Yajes Plus".
7. **calendar.events:** on a contact row press the clock icon **Remind me to follow up**, pick a date, press Add reminder. Google asks for Calendar; allow it. Open calendar.google.com and show the event. Then in Campaigns schedule a campaign with **Add to Google Calendar** on and show its event.
8. **Disconnect:** Settings › Integrations › Disconnect, and show myaccount.google.com/permissions without Yajes Plus.
9. Say: "All data stays on the user's PC. Yajes Plus has no server."

## Step 5: Submit

Go to **Google Auth Platform › Verification Center** (https://console.cloud.google.com/auth/verification?project=yajes-plus) and press **Prepare for verification** / **Submit for verification**. Check the box confirming compliance with the User Data Policy.

What happens next:

- **Brand verification** (name, logo, domain): usually 2 to 3 business days.
- **Sensitive scope verification** (Contacts, Calendar): usually 1 to 4 weeks. Google's Trust & Safety team writes to **i3bdsami@gmail.com**, often asking for a clearer video or a sentence added to the privacy policy. Reply in the same email thread; do not open a new request.
- No security assessment (CASA) is needed: none of these scopes is "restricted".
- When it is approved the warning disappears for everyone, the 100-user limit is lifted, and nothing changes in the app.

## If Google asks for changes

- "Privacy policy must mention Google user data": it already does (section "Connecting Google" and the Limited Use sentence). Point them to it.
- "Home page must be accessible without login and explain the app": https://plus.yaajes.com/ already does.
- "Request the narrowest scope": the app already uses `drive.file` (not full Drive), `calendar.events` (not full Calendar) and asks `contacts.readonly` for import. If they still refuse `contacts`, the "Save to Google Contacts" feature can be switched to export a Google Contacts CSV file instead (already in the app: Google Contacts Sync tool), and `contacts` removed.

---

<div dir="rtl" lang="ar" id="ar">

## بالعربية: خطوات إزالة تحذير «لم يخضع هذا التطبيق لمراجعة Google»

**لماذا يظهر التحذير؟** تعرضه Google لأي تطبيق يطلب أذونات حساسة (جهات الاتصال والتقويم) قبل أن تراجعه. لا يمكن إخفاؤه بالبرمجة؛ يختفي فقط بعد أن توافق Google على التطبيق من Google Cloud Console.

**ما الذي غيّره الإصدار 1.0.18؟** زر «ربط Google» يطلب الآن البريد الإلكتروني و«الملفات التي ينشئها التطبيق» فقط (غير حساسة)، فلا يظهر التحذير عند الربط. جهات الاتصال والتقويم تُطلب أول مرة تستخدم فيها الميزة فقط، وعندها قد يظهر التحذير، والبرنامج يشرح للمستخدم أنه متوقع: «إعدادات متقدمة» ← «الانتقال إلى Yajes Plus».

**ما تحتاجه قبل البدء:**
1. الدخول إلى Google Cloud Console بحساب i3bdsami@gmail.com، المشروع yajes-plus.
2. دمج طلب الدمج (PR) في مستودع `samie3/yajes-plus-site` الذي يضيف صفحة الخصوصية، ثم التأكد أن https://plus.yaajes.com/privacy/ و https://plus.yaajes.com/en/privacy/ تعملان.
3. إثبات ملكية النطاق yaajes.com في Google Search Console بإضافة سجل TXT في إعدادات النطاق.
4. ملف الشعار: `docs/brand/google-oauth-logo-120.png`.
5. فيديو توضيحي قصير على يوتيوب (يمكن جعله «غير مدرج»).

**الخطوات:**
1. **Branding (العلامة التجارية):** اسم التطبيق `Yajes Plus`، بريد الدعم i3bdsami@gmail.com، الشعار، الصفحة الرئيسية `https://plus.yaajes.com/`، سياسة الخصوصية `https://plus.yaajes.com/en/privacy/`، الشروط `https://plus.yaajes.com/en/terms/`، النطاق المعتمد `yaajes.com`.
2. **Audience (الجمهور):** خارجي (External)، وحالة النشر **In production**. إن كانت «Testing» اضغط **Publish app** (في وضع الاختبار تنتهي الروابط بعد 7 أيام).
3. **Data access (الأذونات):** اجعل القائمة هذه الستة فقط: `openid`، `userinfo.email`، `drive.file`، `contacts.readonly`، `contacts`، `calendar.events`، والصق نص التبرير الإنجليزي لكل إذن من الجدول أعلاه، ثم نص «How will the scopes be used?».
4. **الفيديو:** اتبع السيناريو أعلاه (الواجهة بالإنجليزية، إظهار client_id في شريط العنوان، شاشة الموافقة، ثم كل ميزة: التصدير إلى الجداول، الاستيراد من جهات الاتصال، الحفظ في جهات الاتصال، تذكير التقويم، ثم إلغاء الربط).
5. **الإرسال:** من Verification Center اضغط Submit for verification.

**بعد الإرسال:** مراجعة العلامة التجارية 2–3 أيام عمل، ومراجعة الأذونات الحساسة من أسبوع إلى 4 أسابيع. ترد Google على i3bdsami@gmail.com، فرد في نفس سلسلة الرسائل. لا يلزم تقييم أمني (CASA). بعد الموافقة يختفي التحذير للجميع دون أي تحديث للبرنامج.

</div>
