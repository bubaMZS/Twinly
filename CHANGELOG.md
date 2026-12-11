# What's new in Twinly

## 1.2.5

### 🐞 Fixed
- On some PCs the iPhone connected but no picture appeared. If Twinly sees a connection without a video window, it now switches by itself to the standard video decoder and remembers it. Reconnect the iPhone once and the picture shows.

## 1.2.4

### 🐞 Fixed
- The diagnostic no longer says "No network" on some Windows 10 PCs (USB tethering, hotspots, unusual network adapters). Twinly now checks every connected network, and if it can't tell, it says so instead of showing an error.

## 1.2.3

### 🐞 Fixed
- **Updates inside the app now work.** Earlier versions never actually asked GitHub for new versions, so they always said you had the latest one. From this version on, *Check for updates* in Settings finds and installs new versions by itself.
- If Twinly can't reach GitHub, it now says so instead of claiming you're up to date.

## 1.2.2

### 🐞 Fixed
- A dark band appeared at the bottom of the window when it was maximized or made taller. Twinly now fills the whole window at any size.

## 1.2.1

### ✨ New
- **New app icon.** Two iPhones side by side: your phone and its twin on the PC.
- **Check for updates** button in Settings, with the version you have installed.

### 🛠 Improved
- Twinly looks for new versions every 30 minutes, not only when it starts.

## 1.2.0

**Recording is here, and Twinly now always knows when your iPhone is connected.**

### ✨ New
- **Screen recording.** Save your iPhone sessions as MP4 videos, with sound, in *Videos › Twinly*. Turn on *Record sessions* to record every session, or press the new record button on the on-screen controls to record just this one. Only the iPhone's sound is recorded: no Twinly music, no Windows notifications.
- **Record button on the on-screen controls**, next to Screenshot.
- **Release notes** like these, for every update.

### 🛠 Improved
- **The window fills any size.** Maximize Twinly or stretch its window: no more black bars at the sides.
- **Faster start.** Hold the button for 1 second instead of 1.5.
- **Finer music volume.** The music slider follows how loud it sounds, so the low end stays usable even with headphone *Loudness* turned on.
- The *Devices* page shows the connected iPhone's network address.

### 🐞 Fixed
- Twinly said "Waiting for the iPhone" while the iPhone was already mirroring. Connections over IPv6, which iPhones use often, are now recognized. This also brings back the on-screen controls and the *Devices* list.

## 1.1.0

### ✨ New
- **On-screen controls** over the iPhone window: volume, mute, screenshot, keep on top, full screen and disconnect. Move the mouse over the iPhone to show them.
- **One-click updates.** Press *Update* in Settings: Twinly downloads the new version, installs it and reopens.

### 🛠 Improved
- **Low latency mode**, on by default: less delay between the iPhone and the PC.
- **Graphics card decoding** for smoother video, with an automatic fallback if your PC doesn't support it.

## 1.0.1

### 🐞 Fixed
- No sound from the iPhone on some PCs: Twinly now chooses the Windows audio output itself.

## 1.0.0

The first release of Twinly: mirror your iPhone or iPad screen to your Windows PC, with sound, for free.
