using System.Collections.Generic;

namespace Riflesso
{
    /// <summary>Texts shown by the native part (tray menu, notifications). The web UI has its own i18n.js.</summary>
    static class Strings
    {
        public static string Lang = "en";

        static readonly Dictionary<string, Dictionary<string, string>> D = new Dictionary<string, Dictionary<string, string>>
        {
            ["open"] = new Dictionary<string, string> { ["en"] = "Open Riflesso", ["it"] = "Apri Riflesso", ["es"] = "Abrir Riflesso", ["fr"] = "Ouvrir Riflesso", ["de"] = "Riflesso öffnen", ["pt"] = "Abrir o Riflesso" },
            ["start"] = new Dictionary<string, string> { ["en"] = "Start receiver", ["it"] = "Avvia ricevitore", ["es"] = "Iniciar receptor", ["fr"] = "Démarrer le récepteur", ["de"] = "Empfänger starten", ["pt"] = "Iniciar recetor" },
            ["stop"] = new Dictionary<string, string> { ["en"] = "Stop receiver", ["it"] = "Ferma ricevitore", ["es"] = "Detener receptor", ["fr"] = "Arrêter le récepteur", ["de"] = "Empfänger stoppen", ["pt"] = "Parar recetor" },
            ["quit"] = new Dictionary<string, string> { ["en"] = "Quit Riflesso", ["it"] = "Esci da Riflesso", ["es"] = "Salir de Riflesso", ["fr"] = "Quitter Riflesso", ["de"] = "Riflesso beenden", ["pt"] = "Sair do Riflesso" },
            ["live"] = new Dictionary<string, string> { ["en"] = "iPhone connected", ["it"] = "iPhone collegato", ["es"] = "iPhone conectado", ["fr"] = "iPhone connecté", ["de"] = "iPhone verbunden", ["pt"] = "iPhone ligado" },
            ["listening"] = new Dictionary<string, string> { ["en"] = "listening", ["it"] = "in ascolto", ["es"] = "escuchando", ["fr"] = "en écoute", ["de"] = "bereit", ["pt"] = "à escuta" },
            ["starting"] = new Dictionary<string, string> { ["en"] = "starting…", ["it"] = "avvio…", ["es"] = "iniciando…", ["fr"] = "démarrage…", ["de"] = "startet…", ["pt"] = "a iniciar…" },
            ["off"] = new Dictionary<string, string> { ["en"] = "off", ["it"] = "spento", ["es"] = "apagado", ["fr"] = "éteint", ["de"] = "aus", ["pt"] = "desligado" },
            ["tray"] = new Dictionary<string, string> { ["en"] = "Still running here in the tray. Double-click to reopen.", ["it"] = "Resto acceso qui nella tray. Doppio clic per riaprire.", ["es"] = "Sigo funcionando aquí en la bandeja. Doble clic para abrir.", ["fr"] = "Toujours actif ici. Double-cliquez pour rouvrir.", ["de"] = "Läuft weiter im Infobereich. Doppelklick zum Öffnen.", ["pt"] = "Continuo aqui na bandeja. Duplo clique para reabrir." },
            ["webview"] = new Dictionary<string, string> { ["en"] = "Riflesso needs Microsoft Edge WebView2 Runtime. Please reinstall Riflesso.", ["it"] = "Riflesso ha bisogno di Microsoft Edge WebView2 Runtime. Reinstalla Riflesso.", ["es"] = "Riflesso necesita Microsoft Edge WebView2 Runtime. Reinstala Riflesso.", ["fr"] = "Riflesso a besoin de Microsoft Edge WebView2 Runtime. Réinstallez Riflesso.", ["de"] = "Riflesso benötigt Microsoft Edge WebView2 Runtime. Bitte Riflesso neu installieren.", ["pt"] = "O Riflesso precisa do Microsoft Edge WebView2 Runtime. Reinstala o Riflesso." },
            ["UxPlay non trovato: reinstalla Riflesso"] = new Dictionary<string, string> { ["en"] = "UxPlay not found: reinstall Riflesso", ["it"] = "UxPlay non trovato: reinstalla Riflesso", ["es"] = "UxPlay no encontrado: reinstala Riflesso", ["fr"] = "UxPlay introuvable : réinstallez Riflesso", ["de"] = "UxPlay nicht gefunden: Riflesso neu installieren", ["pt"] = "UxPlay não encontrado: reinstala o Riflesso" },
            ["C'è già un altro UxPlay acceso: chiudilo e riprova"] = new Dictionary<string, string> { ["en"] = "Another UxPlay is already running: close it and try again", ["it"] = "C'è già un altro UxPlay acceso: chiudilo e riprova", ["es"] = "Ya hay otro UxPlay abierto: ciérralo e inténtalo de nuevo", ["fr"] = "Un autre UxPlay est déjà lancé : fermez-le et réessayez", ["de"] = "Ein anderes UxPlay läuft bereits: schließe es und versuche es erneut", ["pt"] = "Já há outro UxPlay aberto: fecha-o e tenta de novo" },
            ["Avvio di UxPlay non riuscito"] = new Dictionary<string, string> { ["en"] = "UxPlay failed to start", ["it"] = "Avvio di UxPlay non riuscito", ["es"] = "UxPlay no pudo iniciarse", ["fr"] = "Échec du démarrage d'UxPlay", ["de"] = "Start von UxPlay fehlgeschlagen", ["pt"] = "O UxPlay não arrancou" },
        };

        public static string T(string key)
        {
            if (!D.TryGetValue(key, out var e)) return key;
            if (e.TryGetValue(Lang ?? "en", out var s)) return s;
            return e["en"];
        }
    }
}
