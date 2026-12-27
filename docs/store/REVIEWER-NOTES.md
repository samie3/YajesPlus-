# Yajes Plus (Store edition): notes for the Microsoft Store reviewer

Paste the two quoted blocks into Partner Center › the submission › **Submission options**: the first into **Notes for certification**, the second into **Restricted capabilities** (`runFullTrust`).

## Notes for certification (paste in Submission options)

> Yajes Plus (Store edition) is a Win32 desktop app (.NET Framework 4.8 + WebView2) packaged as MSIX. **No activation key is needed**: every device gets a free 3-day trial automatically (no key, no sign-up), so during review every feature is available with no daily cap. After the 3 days the app continues in a free mode that allows 25 messages a day; this free mode has no time limit. Nothing is sold in the app and it links to no shop or payment page; Settings › Activation only lets a person who already has an activation key type it to remove the daily limit. The days left are shown in the side panel, on Help and in Settings.
>
> How to test without any account: open **Contacts & consent** › Add contacts › paste a phone number (for example your own) › tick "These people agreed to receive my messages" and type a source (e.g. "test") › Save. Open **New message** › keep "Assisted" and "People who agreed" › type a message › Check recipients › Start sending. On **Current send**, "Open in WhatsApp" opens WhatsApp's own click-to-chat link (WhatsApp for Windows if installed, otherwise choose "WhatsApp in the browser" in Settings, which opens wa.me); the user presses Send in WhatsApp and then "Sent, next" in the app. The app never sends, clicks or types anything in WhatsApp by itself and does not automate any WhatsApp client.
>
> The optional WhatsApp Business Cloud API mode (Settings) uses Meta's official Graph API with the user's own Phone number ID and access token; it needs the user's own Meta developer account, so it may not be testable.
>
> The app downloads no executable code, collects no data (no server; contacts stay in the package's local folder) and gets updates only from the Store.
>
> **Website & support** (a small button on Home, the **Help** page, and **Settings** › About) opens our support website https://plus.yaajes.com/ in the default browser (guides, frequently asked questions, contact), and "Email us" opens a mail to help@yaajes.com. It is a help link only: nothing is downloaded or unlocked through it.

## Restricted capabilities justification

> **runFullTrust:** Yajes Plus is an existing Win32 desktop application (Windows Forms + WebView2, .NET Framework 4.8) packaged with the Desktop Bridge. It needs full trust to run as a desktop process. It writes only to its own package data folder and declares no other restricted capability.
