# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project

WiFiSwapper is a Windows Forms desktop app (C#, .NET Framework 4.8, classic non-SDK `.csproj`) that keeps two lists of Wi-Fi profiles. The **Active** list holds profiles registered in Windows. The **Inactive** ("alternate") list holds profiles the app has stored and removed from Windows. **Swap** exchanges the two lists, and an optional password lock can protect it. The app must run as Administrator because it changes Windows WLAN profiles. `index.html` at the repo root is a standalone landing/SEO page and is not part of the app.

## Build

There is no lint configuration. Build with MSBuild from Visual Studio (`dotnet build` does not handle this legacy project format):

```powershell
& "C:\Program Files\Microsoft Visual Studio\18\Insiders\MSBuild\Current\Bin\MSBuild.exe" WiFiSwapper.sln -restore -p:Configuration=Debug
```

If the build fails with MSB3231 because it cannot delete `bin\Debug\app.publish\`, the folder is usually locked by OneDrive or another process. Adding `-p:GenerateManifests=false` skips the ClickOnce step and works around it.

### Tests

`WiFiSwapper.Tests` is an SDK-style MSTest project (net48) that references the app project. It covers `Core/Password`, the `Core/Extensions` methods and `Models/WLANProfile` XML serialization. Code in `FrmMain` calls `netsh` and the registry directly, so it has no tests. Build the solution first, then run the tests:

```powershell
$vstest = "C:\Program Files\Microsoft Visual Studio\18\Insiders\Common7\IDE\Extensions\TestPlatform\vstest.console.exe"
& $vstest WiFiSwapper.Tests\bin\Debug\net48\WiFiSwapper.Tests.dll
# single test:
& $vstest WiFiSwapper.Tests\bin\Debug\net48\WiFiSwapper.Tests.dll /Tests:Deserialize_ReadsNetshExport
```

- The output is `WiFiSwapper\bin\<Config>\WiFi Swapper.exe`. The assembly name contains a space.
- The assembly is strong-name signed with `WiFiSwapper\WiFiSwapper.pfx`. That file is gitignored (`*.pfx`), so a fresh clone needs the key, or `SignAssembly` must be disabled locally.
- Debug builds run code analysis (`RunCodeAnalysis=true`, `AllRules.ruleset`), so expect many warnings.
- Publishing uses ClickOnce (`PublishUrl` is `C:\Temp\Publish\WiFiSwapper\`). The version comes from `Properties/AssemblyInfo.cs` and `ApplicationRevision` in the csproj.
- `packages/MaterialSkin.*` exists on disk but the project does not reference it.

### Release (MSI / winget)

The app is published to winget as `APPIT.WiFiSwapper` using the MSI built by `Installer/` (WiX 5 SDK project, kept out of the solution). The exe needs administrator rights, and that is embedded through `WiFiSwapper/app.manifest` only when `GenerateManifests=false`. ClickOnce fails with MSB3190 when given `requireAdministrator`. For the same reason `app.manifest` must not be added as a `None` item, because ClickOnce picks that item up as its base manifest.

1. Bump `AssemblyVersion` in `Properties/AssemblyInfo.cs` and `ProductVersion` in `Installer/WiFiSwapper.Installer.wixproj` to the same value. MSI only compares the first three fields, and `AllowSameVersionUpgrades` covers revision-only bumps.
2. `MSBuild WiFiSwapper\WiFiSwapper.csproj -p:Configuration=Release -p:GenerateManifests=false`
3. `dotnet build Installer -c Release`, which writes `Installer\bin\x64\Release\WiFiSwapper-<version>-Setup.msi`.
4. `gh release create <version>` (tags have no `v` prefix) with that MSI. Publishing the release triggers `.github/workflows/winget-release.yml`, which opens the winget-pkgs update PR. This needs the `WINGET_TOKEN` secret.

Each MSI build gets a new ProductCode, so the MSI attached to the release must be the exact file whose hash goes into the manifest.

## Architecture

Almost all logic lives in `FrmMain.cs`. There is no service layer.

**Active profiles = Windows itself.** All work goes through `netsh.exe` subprocesses:
- To list profiles, `wlan show profiles` is run and its output parsed by splitting each line on the first `:`. The parser does not depend on label text, so it works on localized Windows.
- To read a profile, `wlan export profile ... key=clear` writes `Wi-Fi-<name>.xml` to `%TEMP%`, which is then deserialized into `Models/WLANProfile`.
- To add a profile, `WLANProfile` is serialized to `Wi-Fi-<md5(name)>.xml` in `Environment.CurrentDirectory`, imported with `wlan add profile filename=...`, and the file is deleted.
- To delete a profile, `wlan delete profile name="..." i=*` is run.

**Inactive profiles = the registry.** Each profile's full WLAN XML is stored as a binary value under `HKCU\SOFTWARE\Appit\WiFiSwapper\Profiles\`. The value name is the profile name. The stored bytes are the ASCII text of the Base64-encoded XML, produced and read back by the `Base64()` extension pair in `StringExt.cs`. Registry paths are defined in `Constants.cs`.

**`Models/WLANProfile`** maps the Microsoft WLAN profile XML schema (namespace `http://www.microsoft.com/networking/WLAN/profile/v1`, with `MacRandomization` in v3) for `XmlSerializer`. The constructor that takes `(name, kind, password)` builds a new profile. The supported kinds are `OPEN`, `WEP` and WPA2-PSK/AES. Any field missing from this model is lost when a profile goes through a swap.

**Swap (`SwapProfiels`, spelled that way in the code)** first moves every inactive profile into Windows, then moves every active profile into the registry. It uses the ListView contents captured before the swap, and the lists are reloaded afterwards.

**Lock.** `FrmLock` saves an AES-encrypted password and its random seed as the values `Value` and `Encryption` under `...\WiFiSwapper\Lock\`. `Core/Password.cs` derives the key from SHA-256 of the seed and uses a zero IV. The lock is active when that key exists (`FrmMain.IsLockActive`). `FrmUnlock` has two modes: `Verify` gates a swap, and `Remove` deletes the `Lock` subkey through `WinReg.RemovePath(REGISTRY_PATH_ROOT)`. `RemovePath` always deletes the `Lock` subtree under the path it is given.

## Conventions and gotchas

- `*.Designer.cs` and `.resx` files are generated by the WinForms designer. Change UI layout in the designer rather than editing these files by hand.
- The extension methods in `Core/Extensions` use two namespaces: `StringExt.cs` declares `WiFiSwapper.Code.Extensions`, and the others declare `WiFiSwapper.Core.Extensions`. Files often import both.
- Each `netsh` call blocks the UI thread with `WaitForExit()`. When stdout is redirected, read it before waiting, or the process can deadlock.
- Dispose `RegistryKey` handles with `using`, and treat a missing key (`null`) as a normal case. Recent commits fixed bugs in both areas.
