using System.Collections.Generic;

namespace Twinly
{
    /// <summary>Texts shown by the native part (tray menu, notifications). The web UI has its own i18n.js.</summary>
    static class Strings
    {
        public static string Lang = "en";

        static readonly Dictionary<string, Dictionary<string, string>> D = new Dictionary<string, Dictionary<string, string>>
        {
            ["open"] = new Dictionary<string, string> { ["en"] = "Open Twinly", ["it"] = "Apri Twinly", ["es"] = "Abrir Twinly", ["fr"] = "Ouvrir Twinly", ["de"] = "Twinly öffnen", ["pt"] = "Abrir o Twinly" },
            ["start"] = new Dictionary<string, string> { ["en"] = "Start receiver", ["it"] = "Avvia ricevitore", ["es"] = "Iniciar receptor", ["fr"] = "Démarrer le récepteur", ["de"] = "Empfänger starten", ["pt"] = "Iniciar recetor" },
            ["stop"] = new Dictionary<string, string> { ["en"] = "Stop receiver", ["it"] = "Ferma ricevitore", ["es"] = "Detener receptor", ["fr"] = "Arrêter le récepteur", ["de"] = "Empfänger stoppen", ["pt"] = "Parar recetor" },
            ["quit"] = new Dictionary<string, string> { ["en"] = "Quit Twinly", ["it"] = "Esci da Twinly", ["es"] = "Salir de Twinly", ["fr"] = "Quitter Twinly", ["de"] = "Twinly beenden", ["pt"] = "Sair do Twinly" },
            ["live"] = new Dictionary<string, string> { ["en"] = "iPhone connected", ["it"] = "iPhone collegato", ["es"] = "iPhone conectado", ["fr"] = "iPhone connecté", ["de"] = "iPhone verbunden", ["pt"] = "iPhone ligado" },
            ["listening"] = new Dictionary<string, string> { ["en"] = "listening", ["it"] = "in ascolto", ["es"] = "escuchando", ["fr"] = "en écoute", ["de"] = "bereit", ["pt"] = "à escuta" },
            ["starting"] = new Dictionary<string, string> { ["en"] = "starting…", ["it"] = "avvio…", ["es"] = "iniciando…", ["fr"] = "démarrage…", ["de"] = "startet…", ["pt"] = "a iniciar…" },
            ["off"] = new Dictionary<string, string> { ["en"] = "off", ["it"] = "spento", ["es"] = "apagado", ["fr"] = "éteint", ["de"] = "aus", ["pt"] = "desligado" },
            ["tray"] = new Dictionary<string, string> { ["en"] = "Still running here in the tray. Double-click to reopen.", ["it"] = "Resto acceso qui nella tray. Doppio clic per riaprire.", ["es"] = "Sigo funcionando aquí en la bandeja. Doble clic para abrir.", ["fr"] = "Toujours actif ici. Double-cliquez pour rouvrir.", ["de"] = "Läuft weiter im Infobereich. Doppelklick zum Öffnen.", ["pt"] = "Continuo aqui na bandeja. Duplo clique para reabrir." },
            ["update"] = new Dictionary<string, string> { ["en"] = "Twinly update available:", ["it"] = "Aggiornamento di Twinly disponibile:", ["es"] = "Actualización de Twinly disponible:", ["fr"] = "Mise à jour de Twinly disponible :", ["de"] = "Twinly-Update verfügbar:", ["pt"] = "Atualização do Twinly disponível:" },
            ["ov_volume"] = new Dictionary<string, string> { ["en"] = "Volume", ["it"] = "Volume", ["es"] = "Volumen", ["fr"] = "Volume", ["de"] = "Lautstärke", ["pt"] = "Volume" },
            ["ov_noaudio"] = new Dictionary<string, string> { ["en"] = "no sound yet", ["it"] = "ancora nessun suono", ["es"] = "aún sin sonido", ["fr"] = "pas encore de son", ["de"] = "noch kein Ton", ["pt"] = "ainda sem som" },
            ["ov_mute"] = new Dictionary<string, string> { ["en"] = "Mute", ["it"] = "Silenzia", ["es"] = "Silenciar", ["fr"] = "Couper le son", ["de"] = "Stummschalten", ["pt"] = "Silenciar" },
            ["ov_unmute"] = new Dictionary<string, string> { ["en"] = "Unmute", ["it"] = "Riattiva audio", ["es"] = "Activar sonido", ["fr"] = "Rétablir le son", ["de"] = "Ton an", ["pt"] = "Ativar som" },
            ["ov_shot"] = new Dictionary<string, string> { ["en"] = "Screenshot", ["it"] = "Screenshot", ["es"] = "Captura", ["fr"] = "Capture d'écran", ["de"] = "Bildschirmfoto", ["pt"] = "Captura de ecrã" },
            ["ov_saved"] = new Dictionary<string, string> { ["en"] = "Saved in Pictures › Twinly", ["it"] = "Salvato in Immagini › Twinly", ["es"] = "Guardada en Imágenes › Twinly", ["fr"] = "Enregistrée dans Images › Twinly", ["de"] = "Gespeichert in Bilder › Twinly", ["pt"] = "Guardada em Imagens › Twinly" },
            ["ov_pin"] = new Dictionary<string, string> { ["en"] = "Keep on top", ["it"] = "Tieni sopra le altre finestre", ["es"] = "Mantener encima", ["fr"] = "Garder au premier plan", ["de"] = "Immer im Vordergrund", ["pt"] = "Manter por cima" },
            ["ov_unpin"] = new Dictionary<string, string> { ["en"] = "Stop keeping on top", ["it"] = "Non tenere più sopra", ["es"] = "Dejar de mantener encima", ["fr"] = "Ne plus garder au premier plan", ["de"] = "Nicht mehr im Vordergrund", ["pt"] = "Deixar de manter por cima" },
            ["ov_full"] = new Dictionary<string, string> { ["en"] = "Full screen", ["it"] = "Schermo intero", ["es"] = "Pantalla completa", ["fr"] = "Plein écran", ["de"] = "Vollbild", ["pt"] = "Ecrã inteiro" },
            ["ov_exitfull"] = new Dictionary<string, string> { ["en"] = "Exit full screen", ["it"] = "Esci da schermo intero", ["es"] = "Salir de pantalla completa", ["fr"] = "Quitter le plein écran", ["de"] = "Vollbild beenden", ["pt"] = "Sair do ecrã inteiro" },
            ["ov_disc"] = new Dictionary<string, string> { ["en"] = "Disconnect iPhone", ["it"] = "Disconnetti iPhone", ["es"] = "Desconectar iPhone", ["fr"] = "Déconnecter l'iPhone", ["de"] = "iPhone trennen", ["pt"] = "Desligar iPhone" },
            ["ov_rec"] = new Dictionary<string, string> { ["en"] = "Record", ["it"] = "Registra", ["es"] = "Grabar", ["fr"] = "Enregistrer", ["de"] = "Aufnehmen", ["pt"] = "Gravar" },
            ["ov_recstop"] = new Dictionary<string, string> { ["en"] = "Stop recording", ["it"] = "Ferma registrazione", ["es"] = "Detener grabación", ["fr"] = "Arrêter l'enregistrement", ["de"] = "Aufnahme stoppen", ["pt"] = "Parar gravação" },
            ["webview"] = new Dictionary<string, string> { ["en"] = "Twinly needs Microsoft Edge WebView2 Runtime. Please reinstall Twinly.", ["it"] = "Twinly ha bisogno di Microsoft Edge WebView2 Runtime. Reinstalla Twinly.", ["es"] = "Twinly necesita Microsoft Edge WebView2 Runtime. Reinstala Twinly.", ["fr"] = "Twinly a besoin de Microsoft Edge WebView2 Runtime. Réinstallez Twinly.", ["de"] = "Twinly benötigt Microsoft Edge WebView2 Runtime. Bitte Twinly neu installieren.", ["pt"] = "O Twinly precisa do Microsoft Edge WebView2 Runtime. Reinstala o Twinly." },
            ["UxPlay non trovato: reinstalla Twinly"] = new Dictionary<string, string> { ["en"] = "UxPlay not found: reinstall Twinly", ["it"] = "UxPlay non trovato: reinstalla Twinly", ["es"] = "UxPlay no encontrado: reinstala Twinly", ["fr"] = "UxPlay introuvable : réinstallez Twinly", ["de"] = "UxPlay nicht gefunden: Twinly neu installieren", ["pt"] = "UxPlay não encontrado: reinstala o Twinly" },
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
