<div align="center">

<img src="docs/images/icon.png" width="96" alt="Twinly icon">

# Twinly

**Your iPhone or Android screen on your Windows PC, to record, present or show in OBS.**

Free, with no account, no watermark and no time limits.

### [⬇ Download Twinly 1.0.0 for Windows](https://github.com/bubaMZS/Twinly/releases/download/v1.0.0/Twinly-Setup-1.0.0.exe)

Windows 10 / 11, 64-bit · 128 MB · [Release notes](https://github.com/bubaMZS/Twinly/releases/latest) · [Italiano](README.it.md)

<img src="docs/images/mirroring.jpg" width="820" alt="Twinly main window with an iPhone connected and a recording in progress">

</div>

> [!NOTE]
> **1.0.0 is the first public release and has had limited testing on real hardware.** Android over Wi-Fi, Studio and HEVC/4K are the newest parts. Try it with your own phone and PC before relying on it for a live event, and [report anything that doesn't work](https://github.com/bubaMZS/Twinly/issues).

## What it does

Twinly shows your phone's screen in a window on your PC, with sound. From there you can record it, take screenshots, present it full screen or capture it in OBS.

| | iPhone / iPad | Android |
|---|---|---|
| Connection | Wi-Fi | USB cable or Wi-Fi |
| App needed on the phone | None: uses the built-in Screen Mirroring | None: uses USB or wireless debugging |
| Control the phone from the PC | No, view only | Yes, with mouse and keyboard |
| Maximum frame rate setting | 60 fps | 120 fps, if the phone supports it |
| Resolution setting | 720p, 1080p, 1440p (4K experimental) | 720p, 1080p, 1440p |
| Phone camera as a video source for OBS | No | Yes, Android 12 or later |

**Typical uses:** app demos and tutorials, vertical videos for Reels, Shorts and TikTok, presentations and calls, QA and bug reports, live streams with OBS.

## Install

1. [Download the installer](https://github.com/bubaMZS/Twinly/releases/download/v1.0.0/Twinly-Setup-1.0.0.exe) and run it. It needs administrator rights to add the firewall rules.
2. Windows may say *"Windows protected your PC"*, because the installer is not digitally signed. Choose **More info → Run anyway**. You can [check the file](#check-the-download) first.
3. Open Twinly. A short guide helps you connect your phone.

### Connect an iPhone or iPad

1. Put the PC and the iPhone on the same network, not a guest Wi-Fi, with VPNs off.
2. In Twinly, hold **Start receiver** for one second.
3. On the iPhone, open **Control Center → Screen Mirroring** and choose your PC.

### Connect an Android phone

1. Turn on **USB debugging** in the phone's developer options. The *Devices* page shows how.
2. Plug in the cable and tap **Allow** on the phone.
3. To go wireless, switch to Wi-Fi from *Devices*, or pair with a QR code (Android 11 or later).

## Features

<table>
<tr>
<td width="50%"><img src="docs/images/studio.jpg" alt="Studio page: format, background, frame and live preview"></td>
<td width="50%"><img src="docs/images/recordings.jpg" alt="Recordings page: recording options and saved files"></td>
</tr>
<tr>
<td><b>Studio (Pro).</b> The phone in a device frame on a background, with your title, logo and webcam, in 16:9, 9:16 or 1:1.</td>
<td><b>Recordings.</b> MP4 with sound, a replay of the last 30 seconds and a built-in trim tool.</td>
</tr>
<tr>
<td><img src="docs/images/android.jpg" alt="Main window with an Android phone connected"></td>
<td><img src="docs/images/diagnostics.jpg" alt="Diagnostics page with five passed checks"></td>
</tr>
<tr>
<td><b>Android control.</b> Use the phone with the PC's mouse and keyboard, and drag files onto it.</td>
<td><b>Diagnostics.</b> Five checks on engine, network, firewall and graphics card, plus a support file in one click.</td>
</tr>
</table>

<sub>Screenshots show the 1.0.0 interface with sample data.</sub>

### Free and Pro

| | Free | Pro |
|---|:---:|:---:|
| iPhone and Android mirroring with sound | ✓ | ✓ |
| MP4 recording and screenshots, no watermark | ✓ | ✓ |
| 30-second replay and trimming | ✓ | ✓ |
| Presentation mode | ✓ | ✓ |
| PIN and allowed-devices list for iPhone | ✓ | ✓ |
| Studio: frames, backgrounds, title, logo, webcam, scenes | | ✓ |
| Vertical 9:16 and square 1:1 videos | | ✓ |
| Highlighted clicks, zoom and drawing on screen | | ✓ |
| Microphone on a separate audio track | | ✓ |
| Custom recording file names | | ✓ |

Every install includes a **7-day Pro trial**, with no card or account. After that the Pro tools turn off and everything else stays free. **Pro is not on sale yet**; the planned price is a one-time €24, with no subscription.

### Keyboard shortcuts

| Shortcut | Action |
|---|---|
| `Ctrl` `Alt` `R` | Start or stop recording |
| `Ctrl` `Alt` `S` | Screenshot |
| `Ctrl` `Alt` `P` | Save the last 30 seconds (when replay is on) |
| `Ctrl` `Alt` `D` | Draw on screen (Pro) |
| `Ctrl` `Alt` `Z` | Zoom (Pro) |

## Requirements

- **PC:** Windows 10 or 11, 64-bit.
- **iPhone / iPad:** any model with Screen Mirroring in Control Center, on the same local network.
- **Android:** Android 11 or later recommended. Older versions need the cable for the first connection.
- **Network:** set to *Private* in Windows. For the least delay, use Ethernet for the PC and 5 GHz Wi-Fi for the phone.

**Interface languages:** English, Italian, Spanish, French, German, Portuguese.

## Known limits

- An iPhone can't be controlled from the PC.
- Apps that protect their video, such as many streaming services, may show a black picture.
- Highlighted clicks follow the PC's mouse. Twinly can't see where a finger touches an iPhone.
- Drawings appear in Twinly's recordings, but not in an OBS window capture.
- The installer is not digitally signed.

## For IT and security reviewers

| | |
|---|---|
| **Data** | No account, statistics or usage data. The phone's picture and sound stay on your local network or USB cable. |
| **Internet access** | The app contacts GitHub to check for updates and, only with a Pro key, Gumroad to verify it (at most once a week). *Local network only* in Settings stops both automatic checks. |
| **Installer downloads** | Microsoft Edge WebView2 and Apple Bonjour, only if they are missing. |
| **Privileges** | The installer needs administrator rights. The app runs as a normal user. |
| **Firewall** | Two inbound rules (TCP and UDP) for the iPhone engine, on private and domain networks only. Uninstalling removes them. |
| **Access control** | Optional 4-digit PIN and a list of allowed iPhones. |
| **Files** | Recordings in `Videos\Twinly`, screenshots in `Pictures\Twinly`, settings in `%APPDATA%\Twinly`, logs in `%LOCALAPPDATA%\Twinly`. |

### How it's built

Twinly is a .NET Framework 4.8 app with a WebView2 interface. The heavy work is done by open source programs that run as separate processes: [UxPlay](https://github.com/FDH2/UxPlay) for iPhone, [scrcpy](https://github.com/Genymobile/scrcpy) for Android and [FFmpeg](https://github.com/FFmpeg/FFmpeg) for recording.

### Check the download

In PowerShell, from the folder with the installer:

```powershell
Get-FileHash .\Twinly-Setup-1.0.0.exe -Algorithm SHA256
```

The result for 1.0.0 must be:

```
ecb304238125207868c108fc4bdf416e845cd62a62d2384baca2390d93d5f912
```

## Help

If your phone doesn't find the PC, open **Diagnostics → Run checks** in Twinly. The usual causes are a network set to *Public*, a guest Wi-Fi or a VPN.

Still stuck? [Open an issue](https://github.com/bubaMZS/Twinly/issues) with your Windows version, phone model and what happened. Issues are public, so look through the support file before attaching it: its logs can contain device names.

## License

Twinly is proprietary software, free to use for personal and commercial purposes: see [LICENSE.txt](LICENSE.txt). This repository hosts the installers and documentation, not the source code. The open source components keep their own licenses, listed with links to their sources in [THIRD-PARTY.txt](https://github.com/bubaMZS/Twinly/releases/download/v1.0.0/THIRD-PARTY.txt).

Twinly is an independent app, not affiliated with Apple or Google. iPhone and iPad are trademarks of Apple Inc. Android is a trademark of Google LLC.
