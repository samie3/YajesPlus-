# Yajes Plus

Windows desktop app for WhatsApp campaigns and lead collection. One window, English and Arabic, built on .NET Framework 4.8 with a WebView2 UI.

## Start here
- [docs/START-HERE.md](docs/START-HERE.md): what it is, how to run, build, test, what is done, and the rules not to break.
- [AGENTS.md](AGENTS.md): architecture, verified commands, known issues and decisions for anyone (human or AI) working on the code.
- [docs/RELEASE-STATUS.md](docs/RELEASE-STATUS.md): release verification log.
- [tests/ui-smoke/README.md](tests/ui-smoke/README.md): the automated UI and functional tests.

## Quick start
Run the installed app from the Start menu, or the portable build at `..\Out\YajesPlus\YajesPlus.exe`.

## Build
```powershell
$env:DOTNET_ROOT = 'C:\Users\2ww\.dotnet-sdk'
$env:PATH = "C:\Users\2ww\.dotnet-sdk;$env:PATH"
dotnet build HelloWhats.csproj -c Release
```

## License and third-party components
The bundled Google Maps engine (`gosom/google-maps-scraper`, MIT) and its browser components are documented in `gosom\THIRD-PARTY-NOTICES.txt` inside the installation folder.
