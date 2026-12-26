<div align="center">

<img src="docs/images/icon.png" width="96" alt="Icona di Twinly">

# Twinly

**Lo schermo del tuo iPhone o Android sul PC Windows, per registrare, presentare o andare in OBS.**

Gratis, senza account, senza watermark e senza limiti di tempo.

### [⬇ Scarica Twinly 1.0.0 per Windows](https://github.com/bubaMZS/Twinly/releases/download/v1.0.0/Twinly-Setup-1.0.0.exe)

Windows 10 / 11, 64 bit · 128 MB · [Note di versione](https://github.com/bubaMZS/Twinly/releases/latest) · [English](README.md)

<img src="docs/images/mirroring.jpg" width="820" alt="Finestra principale di Twinly con un iPhone connesso e una registrazione in corso">

</div>

> [!NOTE]
> **La 1.0.0 è la prima versione pubblica ed è stata provata poco su dispositivi reali.** Android via Wi-Fi, Studio e HEVC/4K sono le parti più nuove. Provala con il tuo telefono e il tuo PC prima di usarla in un evento dal vivo, e [segnala quello che non funziona](https://github.com/bubaMZS/Twinly/issues).

## Cosa fa

Twinly mostra lo schermo del telefono in una finestra sul PC, con l'audio. Da lì puoi registrarlo, fare screenshot, presentarlo a schermo intero o catturarlo in OBS.

| | iPhone / iPad | Android |
|---|---|---|
| Collegamento | Wi-Fi | Cavo USB o Wi-Fi |
| App da installare sul telefono | Nessuna: usa Duplica schermo, già presente | Nessuna: usa il debug USB o wireless |
| Controllo del telefono dal PC | No, solo visione | Sì, con mouse e tastiera |
| Frame rate massimo impostabile | 60 fps | 120 fps, se il telefono li supporta |
| Risoluzione impostabile | 720p, 1080p, 1440p (4K sperimentale) | 720p, 1080p, 1440p |
| Fotocamera del telefono come sorgente per OBS | No | Sì, da Android 12 |

**A cosa serve:** demo di app e tutorial, video verticali per Reels, Shorts e TikTok, presentazioni e call, test e segnalazione di bug, dirette con OBS.

## Installazione

1. [Scarica l'installer](https://github.com/bubaMZS/Twinly/releases/download/v1.0.0/Twinly-Setup-1.0.0.exe) e avvialo. Chiede i permessi di amministratore per aggiungere le regole del firewall.
2. Windows può mostrare *"PC protetto da Windows"*, perché l'installer non ha una firma digitale. Scegli **Ulteriori informazioni → Esegui comunque**. Prima puoi [controllare il file](#controllare-il-file-scaricato).
3. Apri Twinly. Una breve guida ti aiuta a collegare il telefono.

### Collegare un iPhone o iPad

1. Metti PC e iPhone sulla stessa rete, non su un Wi-Fi ospiti, con le VPN spente.
2. In Twinly tieni premuto **Avvia ricevitore** per un secondo.
3. Sull'iPhone apri **Centro di Controllo → Duplica schermo** e scegli il tuo PC.

### Collegare un telefono Android

1. Attiva il **debug USB** nelle opzioni sviluppatore del telefono. La pagina *Dispositivi* mostra come.
2. Collega il cavo e tocca **Consenti** sul telefono.
3. Per togliere il cavo, passa al Wi-Fi da *Dispositivi* oppure abbina il telefono con un codice QR (da Android 11).

## Funzioni

<table>
<tr>
<td width="50%"><img src="docs/images/studio.jpg" alt="Pagina Studio: formato, sfondo, cornice e anteprima"></td>
<td width="50%"><img src="docs/images/recordings.jpg" alt="Pagina Registrazioni: opzioni e file salvati"></td>
</tr>
<tr>
<td><b>Studio (Pro).</b> Il telefono in una cornice su uno sfondo, con titolo, logo e webcam, in 16:9, 9:16 o 1:1.</td>
<td><b>Registrazioni.</b> MP4 con audio, replay degli ultimi 30 secondi e taglio dei video.</td>
</tr>
<tr>
<td><img src="docs/images/android.jpg" alt="Finestra principale con un telefono Android connesso"></td>
<td><img src="docs/images/diagnostics.jpg" alt="Pagina Diagnostica con cinque controlli superati"></td>
</tr>
<tr>
<td><b>Controllo di Android.</b> Usi il telefono con mouse e tastiera del PC e ci trascini sopra i file.</td>
<td><b>Diagnostica.</b> Cinque controlli su motore, rete, firewall e scheda grafica, più un file per l'assistenza in un clic.</td>
</tr>
</table>

<sub>Le schermate mostrano l'interfaccia della 1.0.0, in inglese e con dati di esempio.</sub>

### Gratis e Pro

| | Gratis | Pro |
|---|:---:|:---:|
| Mirroring di iPhone e Android con audio | ✓ | ✓ |
| Registrazione MP4 e screenshot, senza watermark | ✓ | ✓ |
| Replay di 30 secondi e taglio dei video | ✓ | ✓ |
| Modalità presentazione | ✓ | ✓ |
| PIN e lista degli iPhone consentiti | ✓ | ✓ |
| Studio: cornici, sfondi, titolo, logo, webcam, scene | | ✓ |
| Video verticali 9:16 e quadrati 1:1 | | ✓ |
| Clic evidenziati, zoom e disegno sullo schermo | | ✓ |
| Microfono su traccia audio separata | | ✓ |
| Nomi personalizzati per le registrazioni | | ✓ |

Ogni installazione include **7 giorni di prova Pro**, senza carta né account. Poi gli strumenti Pro si spengono e tutto il resto rimane gratis. **Pro non è ancora in vendita**: il prezzo previsto è di 24 € una tantum, senza abbonamento.

### Scorciatoie da tastiera

| Scorciatoia | Azione |
|---|---|
| `Ctrl` `Alt` `R` | Avvia o ferma la registrazione |
| `Ctrl` `Alt` `S` | Screenshot |
| `Ctrl` `Alt` `P` | Salva gli ultimi 30 secondi (con il replay attivo) |
| `Ctrl` `Alt` `D` | Disegna sullo schermo (Pro) |
| `Ctrl` `Alt` `Z` | Zoom (Pro) |

## Requisiti

- **PC:** Windows 10 o 11, 64 bit.
- **iPhone / iPad:** qualsiasi modello con Duplica schermo nel Centro di Controllo, sulla stessa rete locale.
- **Android:** consigliato Android 11 o successivo. Con versioni più vecchie serve il cavo per il primo collegamento.
- **Rete:** impostata come *Privata* in Windows. Per ridurre il ritardo, collega il PC via Ethernet e il telefono al Wi-Fi a 5 GHz.

**Lingue dell'interfaccia:** inglese, italiano, spagnolo, francese, tedesco, portoghese.

## Limiti noti

- L'iPhone non si può controllare dal PC.
- Le app che proteggono i video, come molti servizi di streaming, possono mostrare un'immagine nera.
- I clic evidenziati seguono il mouse del PC. Twinly non può vedere dove un dito tocca l'iPhone.
- I disegni compaiono nelle registrazioni di Twinly, ma non nella cattura finestra di OBS.
- L'installer non ha una firma digitale.

## Per chi si occupa di IT e sicurezza

| | |
|---|---|
| **Dati** | Nessun account, statistica o dato d'uso. Immagine e audio del telefono restano sulla rete locale o sul cavo USB. |
| **Accesso a Internet** | L'app contatta GitHub per cercare aggiornamenti e, solo con una chiave Pro, Gumroad per verificarla (al massimo una volta a settimana). *Solo rete locale*, nelle impostazioni, ferma entrambi i controlli automatici. |
| **Download dell'installer** | Microsoft Edge WebView2 e Apple Bonjour, solo se mancano. |
| **Privilegi** | L'installer richiede i permessi di amministratore. L'app gira come utente normale. |
| **Firewall** | Due regole in entrata (TCP e UDP) per il motore iPhone, solo su reti private e di dominio. La disinstallazione le rimuove. |
| **Controllo degli accessi** | PIN di 4 cifre e lista degli iPhone consentiti, entrambi facoltativi. |
| **File** | Registrazioni in `Video\Twinly`, screenshot in `Immagini\Twinly`, impostazioni in `%APPDATA%\Twinly`, log in `%LOCALAPPDATA%\Twinly`. |

### Com'è fatto

Twinly è un'app .NET Framework 4.8 con interfaccia WebView2. Il lavoro pesante lo fanno programmi open source che girano come processi separati: [UxPlay](https://github.com/FDH2/UxPlay) per iPhone, [scrcpy](https://github.com/Genymobile/scrcpy) per Android e [FFmpeg](https://github.com/FFmpeg/FFmpeg) per le registrazioni.

### Controllare il file scaricato

In PowerShell, dalla cartella con l'installer:

```powershell
Get-FileHash .\Twinly-Setup-1.0.0.exe -Algorithm SHA256
```

Per la 1.0.0 il risultato deve essere:

```
ecb304238125207868c108fc4bdf416e845cd62a62d2384baca2390d93d5f912
```

## Aiuto

Se il telefono non trova il PC, apri **Diagnostica** in Twinly e avvia i controlli. Le cause più comuni sono una rete impostata come *Pubblica*, un Wi-Fi ospiti o una VPN.

Non basta? [Apri una segnalazione](https://github.com/bubaMZS/Twinly/issues) con versione di Windows, modello del telefono e cosa è successo. Le segnalazioni sono pubbliche: guarda dentro il file per l'assistenza prima di allegarlo, perché i log possono contenere i nomi dei dispositivi.

## Licenza

Twinly è un software proprietario, gratuito per uso personale e commerciale: vedi [LICENSE.txt](LICENSE.txt). Questo repository contiene gli installer e la documentazione, non il codice sorgente. I componenti open source mantengono le loro licenze, elencate con i link ai sorgenti in [THIRD-PARTY.txt](https://github.com/bubaMZS/Twinly/releases/download/v1.0.0/THIRD-PARTY.txt).

Twinly è un'app indipendente, non affiliata ad Apple o Google. iPhone e iPad sono marchi di Apple Inc. Android è un marchio di Google LLC.
