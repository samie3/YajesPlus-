# Yajes Plus Branding Notes

Scope: owned files only (HelloWhats\CustomFormConfig.cs, HelloWhats\About.cs, HelloWhats\Program.cs, Properties\AssemblyInfo.cs, HelloWhats.csproj identity properties). Build was not run (owned by another agent).

## Edits

| File | Old | New |
|---|---|---|
| Properties\AssemblyInfo.cs | `[assembly: AssemblyCopyright("Copyright © HelloWhats 2026")]` | `[assembly: AssemblyCopyright("Copyright © Yajes Plus 2026")]` |
| Properties\AssemblyInfo.cs | (none) | added `[assembly: AssemblyInformationalVersion("1.0.0")]` after AssemblyVersion |
| HelloWhats.csproj | (none) | added `<Product>Yajes Plus</Product>`, `<Company>Yajes Plus</Company>`, `<Version>1.0.0</Version>`, `<FileVersion>1.0.0.0</FileVersion>`, `<InformationalVersion>1.0.0</InformationalVersion>` |
| HelloWhats\About.cs | `using System.Drawing;` followed by `using System.Windows.Forms;` | added `using System.Reflection;` |
| HelloWhats\About.cs | fallback `Strings.AppName` (English resource value is "WA Sender") in constructor and initLanguages | `DefaultAppName` constant = "Yajes Plus" |
| HelloWhats\About.cs | `materialLabel2.Text = Strings.SoftwareVersion;` (hardcoded "5.0.7" in Strings.cs) | `materialLabel2.Text = GetAppVersion();` which reads AssemblyInformationalVersion, falling back to Application.ProductVersion |
| HelloWhats\About.cs | (new members) | `private const string DefaultAppName`, `private static string GetAppVersion()` |

No support line was added: no support contact exists in the repo, so none was invented. About.cs has no vendor names left.

No changes needed in HelloWhats\Program.cs (captions and MessageBox titles already "Yajes Plus") or HelloWhats\CustomFormConfig.cs (AppName default already "Yajes Plus").

## Checks
- Company: no real company name is in the repo, so Company stays "Yajes Plus".
- Duplicate attributes: csproj has `GenerateAssemblyInfo` = False, and no `obj` AssemblyInfo file exists. AssemblyInfo.cs is the only source of assembly attributes, so there are no duplicates. Do not set GenerateAssemblyInfo to True without removing AssemblyInfo.cs, or the duplicates will break the build.
- AssemblyName is already `YajesPlus`.
- Namespaces, `HelloWhats.Properties.Resources`, and the EmbeddedResource LogicalName rules in the csproj were not changed.
- C# syntax was checked by reading only. `GetCustomAttribute<T>()` on an Assembly is available on net48 via System.Reflection.CustomAttributeExtensions.

## Remaining user-visible hits outside owned files (not edited)
- languages\English.json line 4: AppName value is "WA Sender". Feeds Strings.AppName. Should be "Yajes Plus".
- HelloWhats\FrmCustomization.cs line 574: `labelPreview.Text = "WA Sender";`
- HelloWhats\RunGroup.cs line 1364 and HelloWhats\RunSingle.cs line 2052: label text "3) WaSender tends to submit messages to your phone, is not responsible for delivery of the message".
- HelloWhats\Strings.cs line 1343: `SoftwareVersion = "5.0.7"`. No longer used by About.cs, but other callers may still show it.
- languages\*.json: values for keys WaSendertendstosubmit... and ImportInWaSender were not inspected. Check the value lines (English line 295 and 761 keys).
- Non-visible identifiers left as-is (renaming would break behavior or the license): HelloWhats\LicenseConstants.cs lines 15 and 19 (`WASenderOriginalLic`, `.lic` file name); WaSenderBrowser.cs line 303 and WaSenderForm.cs line 7510 (`base.Name`); Strings.cs resource keys (lines 217, 447); Properties\Resources.resx line 14078 comment and lines 16030-16037 (JS `window._HelloWhatsTemp`).
- Properties\Resources.Designer.cs line 27: ResourceManager name "HelloWhats.Properties.Resources" (must not change).
- HelloWhats\About.cs initLanguages keeps the Portuguese fallback "Sobre a licença" when Strings.AboutLicence is empty. Not a brand name; left unchanged.
