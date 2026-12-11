# Riflesso

Free AirPlay receiver for Windows: mirror your iPhone or iPad screen to your PC, with no subscription and no watermark.

## Install

1. Go to **[Releases](../../releases/latest)** and download `Riflesso-Setup-x.y.z.exe`.
2. Run it. Windows may say *"Windows protected your PC"* because the app isn't digitally signed: click **More info → Run anyway**.
3. Open Riflesso and **hold "Start receiver" for 1.5 seconds**.
4. On your iPhone: **Control Center → Screen Mirroring →** pick your PC.

The installer only adds what's missing: Microsoft Edge WebView2 and Apple Bonjour are installed only if they aren't already there, and the firewall is opened for private networks only.

## Tips

- PC and iPhone must be on the same network (no guest Wi-Fi, no VPN).
- The Windows network must be set to **Private**, not Public. The *Diagnostics* page checks this for you.
- For the least lag: PC on Ethernet, iPhone on 5 GHz Wi-Fi.

## Features

- Screen and audio mirroring through [UxPlay](https://github.com/FDH2/UxPlay), 720p / 1080p / 1440p, 30 / 60 fps
- Screenshots of the iPhone window, optional PIN, Windows notifications
- Dark and light themes, color accents and a Christmas theme with music
- English, Italiano, Español, Français, Deutsch, Português

## License

GPL-3.0. Third-party components and their licenses: [THIRD-PARTY.txt](THIRD-PARTY.txt).
