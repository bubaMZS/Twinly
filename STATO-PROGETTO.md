# Twinly: stato del progetto (11 dicembre 2026)

Documento per ripartire da dove ci si è fermati. Chi lavora sul progetto parte da qui.

## Dove siamo
- Ultima versione pubblicata: **1.2.5** (github.com/bubaMZS/Twinly/releases). Compila ed è online.
- Fatto e **verificato da Achille sul suo PC**: mirroring con audio, finestra ridimensionabile senza bande nere, tasto tenuto 1 secondo, volume musica, icona A, rilevamento connessione iPhone (IPv6), controlli sopra l'iPhone.
- Fatto ma **mai provato su un PC vero**:
  - **Aggiornamento dentro l'app** (Impostazioni → Check for updates). Fino alla 1.2.2 non ha mai funzionato (nome del repository non inserito dalla build); corretto nella 1.2.3. La prima prova vera sarà un aggiornamento da 1.2.3+ a una versione successiva.
  - **Registrazione MP4** (FFmpeg + audio solo di UxPlay). Achille ha scritto "tutto funzionante" dopo la 1.2.0, ma non ha detto di aver registrato un video. Da controllare in *Video › Twinly*.
  - **Ripiego automatico sul decoder standard** (1.2.5): se l'iPhone è connesso ma non si apre la finestra del video, Twinly riparte senza decodifica GPU e se lo ricorda (`%LOCALAPPDATA%\Twinly\nohw.flag`).

## Problema aperto
Un amico di Achille (Windows 10) vede l'iPhone "connesso" nell'app, ma **UxPlay non apre la finestra del video**. Ipotesi: decoder GPU non compatibile (corretto in 1.2.5, da confermare). Se persiste, servono i suoi `%LOCALAPPDATA%\Twinly\uxplay-log.txt` e `log.txt`. La diagnostica "No network" sullo stesso PC è stata resa tollerante nella 1.2.4 e ora funziona.

## Prossimi passi sensati
1. Chiedere all'amico se con la 1.2.5 il video compare. Se no, leggere i due log.
2. Verificare una registrazione vera (video + audio) e che l'audio non contenga i suoni del PC.
3. Provare l'aggiornamento in-app con la prossima versione.
4. Test su altre configurazioni (NVIDIA, Intel, Windows 10) prima di diffondere l'app.

## Come funziona il progetto (per chi lo riprende)
- App C# WinForms (net48) + WebView2. Interfaccia in `ui/` (Preact/htm), motore UxPlay 1.72.1-3 incluso.
- **Release automatica**: si alza `VERSION` e si fa push su `main`; la build (GitHub Actions) pubblica la release `v$VERSION`. Con la versione, vanno aggiornati anche `<Version>` in `src/Twinly.csproj` e `#define AppVersion` in `installer/Twinly.iss`.
- **Note di rilascio**: la sezione di `CHANGELOG.md` con il numero della versione diventa il testo della release. Scriverla prima del push.
- Push con `git -c push.negotiate=true push`. I tag da sessione sono bloccati: per questo esiste il meccanismo sopra.
- Log sul PC dell'utente: `%LOCALAPPDATA%\Twinly\log.txt` (errori di Twinly) e `uxplay-log.txt` (uscita di UxPlay).
- Installer: prima di installare controlla se il programma c'è già e lo aggiorna (regola di Achille).

## File principali
- `src/Receiver.cs`: avvio UxPlay, rilevamento connessione, ripiego decoder.
- `src/Recorder.cs`, `src/LoopbackAudio.cs`: registrazione.
- `src/Overlay.cs`: controlli sopra l'iPhone.
- `src/Api.cs`, `src/MainForm.cs`: diagnostica, aggiornamenti, API per l'interfaccia.
- `ui/app.js`, `ui/i18n.js`: interfaccia e traduzioni (6 lingue).
- `.github/workflows/build.yml`: build, FFmpeg, installer, release.
