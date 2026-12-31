# Flyby11 Classic

**A small Windows 10 → Windows 11 upgrade helper for PCs that Microsoft's setup turns away.**

No TPM 2.0, no Secure Boot, or an "unsupported" processor? Flyby11 starts the normal Windows 11 in-place upgrade in a way that skips those hardware checks, so you keep your files, settings and apps.

**[⬇️ Download Flyby11 Classic](https://github.com/pupontech/Flyoobe/releases/latest)**

---

## What it does

- **In-place upgrade on unsupported hardware.** Drag and drop a Windows 11 ISO onto Flyby11 (or click *Select from computer*). It mounts the ISO and starts setup with the Windows Server variant of the installer, which skips most hardware checks. The installation is still regular Windows 11, not Windows Server.
- **Advanced mode (optional).** Also tells setup to ignore compatibility warnings and migrate all drivers. Only use it if the normal upgrade fails.
- **CPU compatibility check.** On startup, Flyby11 checks that your processor supports POPCNT and SSE4.2, which Windows 11 24H2 and later need to boot at all. It shows how likely the upgrade is to work.
- **"Can I upgrade?" helper.** Explains the requirements, links to Windows Update and WhyNotWin11, and can apply a registry patch so the upgrade is offered through Windows Update.
- **Compatibility patch for USB (clean install).** Adds settings to a Windows 11 USB stick so a clean install skips the hardware checks and the "must be online" requirement.
- **ISO download built in.** Get the Windows 11 ISO from Microsoft's website, the Media Creation Tool, or the Fido downloader. See below.
- **Translations** for Arabic, Chinese (Simplified), Czech, Dutch, French, German, Hebrew, Hungarian, Italian, Japanese, Korean, Polish, Portuguese (Brazil), Swedish and Turkish.

## Downloading the right ISO (language matters)

For an in-place upgrade that keeps your files and apps, the ISO has to be in **the same language Windows was originally installed in**. Language packs added later don't count. If the language doesn't match, setup only offers to keep nothing.

When you choose **Download via Fido (Recommended)**, Flyby11:

1. Reads the base language Windows was installed with, ignoring any added language packs.
2. Tells you what it found, for example *"Detected Windows install language: Hebrew (he-IL)"*.
3. Has Fido download the Windows 11 ISO in exactly that language to your **Downloads** folder. A PowerShell window shows the progress.

So a PC installed in Hebrew gets the Hebrew ISO, and a PC installed in English with Hebrew added gets the English ISO.

To check a PC's base language yourself, run this in PowerShell:

```powershell
(Get-CimInstance Win32_OperatingSystem).OSLanguage   # 1037 = Hebrew, 1033 = English (US)
```

> If Fido shows `Error: Sentinel marked this request as rejected.`, that's Microsoft's download server temporarily blocking requests, not Flyby11 or your antivirus. Wait a while or try another internet connection.

## Downloading through a Lancache

If your network has a [Lancache](https://lancache.net) server, the Fido download can go through it, so the ISO is fetched from the internet once and served from your LAN after that.

Set it up in the app: open the download dropdown, choose **Lancache server...** and enter its IP address. From then on, **Download via Fido** does this:

1. Checks that the Lancache answers DNS queries. If it doesn't, your DNS is left alone and the ISO downloads directly.
2. Asks for administrator permission (one UAC prompt) and points your active network adapters' DNS at the Lancache.
3. Downloads the ISO.
4. Puts your DNS settings back the way they were as soon as the download ends, fails or is cancelled, or Flyby11 is closed. If the PC lost power or was restarted mid-download, Flyby11 offers to restore them the next time you start it.

The ISO is only cached if both of these are true:

- `software.download.prss.microsoft.com` is in your Lancache's cache domains. It isn't in the stock list, so you have to add it.
- The download uses plain HTTP, because Lancache passes HTTPS through without caching it. Flyby11 handles this part for you.

Plain HTTP also means nothing on your LAN is checked against tampering, so only use this on a network you trust.

The PowerShell window says whether the download went through the Lancache. The Microsoft website and Media Creation Tool options never use it.

## How to use

1. Download the zip from [Releases](https://github.com/pupontech/Flyoobe/releases/latest) and **extract the whole thing** to a folder. Keep all the files together.
2. Run **Flyby11.exe**.
3. Get a Windows 11 ISO (from the dropdown in the app, or one you already have).
4. Drag the ISO onto the Flyby11 window.
5. Setup starts and says *Windows Server*. Ignore that; it installs normal Windows 11. Follow the steps and choose to keep your files and apps.

## Building from source

The source is in [`legacy/Flyby11`](legacy/Flyby11).

You need Visual Studio 2022 (or the Build Tools) with the **.NET desktop** and **C++ desktop** workloads. Then:

```powershell
msbuild legacy\Flyby11\Flyby11.sln /p:Configuration=Release /p:Platform=x64
```

The ready-to-run app (exe, `CpuCheckNative.dll`, translations and Clippy images) ends up in `legacy\Flyby11\Flyby11\bin\Release`.

To bake a default Lancache server into your build, copy `legacy\Flyby11\Lancache.local.props.example` to `legacy\Flyby11\Lancache.local.props`, set your IP and rebuild. That file is gitignored. You can also pass it on the command line with `/p:LancacheDefaultIp=192.168.1.50`. A server set in the app overrides the built-in one.

## Please read

Getting around the hardware checks doesn't make unsupported hardware supported. Microsoft may change how setup works, or stop delivering some updates to unsupported PCs. Back up your important files before upgrading.

## Credits

Flyby11 was created by [Belim (builtbybel)](https://github.com/builtbybel). The ISO downloader is [Fido](https://github.com/pbatard/Fido) by Pete Batard. This fork keeps the classic Flyby11 and adds base-language detection for the Fido download.

Licensed under the [MIT License](LICENSE).
