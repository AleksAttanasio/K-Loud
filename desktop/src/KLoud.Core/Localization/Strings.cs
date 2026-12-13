namespace KLoud.Core.Localization;

/// <summary>Lingua dell'interfaccia dell'app (e dei nomi generici inviati ai display).</summary>
public enum AppLanguage
{
    English,
    Italian,
}

/// <summary>
/// Testi dell'interfaccia, condivisi dall'app Windows e da quella macOS.
/// Chiavi senza punti (le usano anche i binding XAML: <c>[ChiaveTesto]</c>).
/// Le varianti di piattaforma finiscono in <c>Windows</c> / <c>Mac</c>.
/// </summary>
public static class Strings
{
    public static readonly IReadOnlyDictionary<string, string> English = new Dictionary<string, string>
    {
        // Lingue (sempre nel loro nome nativo)
        ["LanguageEnglish"] = "English",
        ["LanguageItalian"] = "Italiano",

        // Encoder
        ["Remove"] = "Remove",
        ["ChannelTitle"] = "Encoder {0}",
        ["ChannelControls"] = "Controls",
        ["ChannelApplications"] = "Applications",
        ["ChannelDropHint"] = "Drag an app here",
        ["ChannelDropHintLong"] = "Drag an app here to control it",
        ["ChannelOptions"] = "Options",
        ["ChannelDisplayName"] = "Name on the display (optional)",
        ["ChannelSensitivity"] = "Sensitivity: ",
        ["ChannelStep"] = "{0:0.#}% per step",
        ["ChannelAcceleration"] = "Acceleration",
        ["ChannelAccelerationTip"] = "Turning faster makes the step bigger",
        ["ChannelInvert"] = "Invert direction",
        ["ChannelLongPress"] = "Long press",
        ["ChannelShortPress"] = "Short press: mute / unmute",
        ["AppNotRunning"] = "not running",
        ["PreviewInactive"] = "inactive",

        // Sidebar e salvataggio
        ["SidebarSubtitle"] = "Volume mixer",
        ["SidebarCollapse"] = "Collapse",
        ["SidebarExpand"] = "Expand",
        ["Save"] = "Save",
        ["SaveTip"] = "Save configuration",
        ["Revert"] = "Revert changes",
        ["NavMixer"] = "Mixer",
        ["NavEncoders"] = "Encoders",
        ["NavSystem"] = "System",
        ["NavSettings"] = "Settings",
        ["PageEncodersSubtitle"] = "Choose what each knob controls, or drag an app from the pool",
        ["PageSettingsSubtitle"] = "Connection, startup and device power saving",
        ["NavFirmware"] = "Firmware",
        ["PageFirmwareSubtitle"] = "Install or update the device firmware over USB",

        // Pool delle app
        ["PoolTitle"] = "Apps with audio",
        ["PoolHint"] = "Drag an icon onto an encoder",
        ["PoolRefresh"] = "Refresh the list",
        ["PoolEmpty"] = "No app is playing audio. Start playback and the app will show up here.",

        // Impostazioni
        ["SettingsBluetooth"] = "Bluetooth connection",
        ["SettingsTransport"] = "Transport",
        ["SettingsSerialHelpWindows"] = "Pair the HC-05 (named K-Loud) in Windows Settings → Bluetooth, then pick its outgoing COM port or leave 'auto' to find it automatically.",
        ["SettingsSerialHelpMac"] = "Pair the HC-05 (named K-Loud) in System Settings → Bluetooth, then pick its serial port (/dev/cu.K-Loud…) or leave 'auto' to find it automatically.",
        ["SettingsSerialPort"] = "Serial port",
        ["SettingsRefreshList"] = "Refresh list",
        ["SettingsReconnect"] = "Reconnect",
        ["SettingsBleHelpWindows"] = "No pairing and no COM port: with the PC's Bluetooth on, the app finds the nearby K-Loud device by itself. If the device is in deep sleep, turn an encoder to wake it up.",
        ["SettingsBleHelpMac"] = "No pairing and no serial port: with the Mac's Bluetooth on, the app finds the nearby K-Loud device by itself. If the device is in deep sleep, turn an encoder to wake it up.",
        ["SettingsStartup"] = "Startup",
        ["SettingsStartWithOsWindows"] = "Start K-Loud when Windows starts",
        ["SettingsStartWithOsMac"] = "Start K-Loud when you log in to macOS",
        ["SettingsStartMinimizedWindows"] = "When started automatically, stay in the notification area only",
        ["SettingsStartMinimizedMac"] = "When started automatically, stay in the menu bar only",
        ["SettingsCloseHintWindows"] = "Closing the window keeps K-Loud running in the background: click the icon next to the clock to reopen it, or use its menu to quit.",
        ["SettingsCloseHintMac"] = "Closing the window keeps K-Loud running in the background: click its icon in the menu bar to reopen it, or use its menu to quit.",
        ["SettingsDisplay"] = "Displays and power saving",
        ["SettingsDisplayHint"] = "Settings stored on the device. A value of 0 disables that timeout.",
        ["SettingsDimAfter"] = "Dim the displays after (seconds)",
        ["SettingsOffAfter"] = "Turn the displays off after (seconds)",
        ["SettingsSleepAfter"] = "Deep sleep when disconnected after (minutes)",
        ["SettingsBrightness"] = "Brightness (contrast): ",
        ["SettingsSaverOnUsb"] = "Apply power saving even with USB connected",
        ["SettingsLanguage"] = "Language",
        ["SettingsLanguageHint"] = "Language of the app. The default names sent to the displays (Microphone, System…) follow it after saving.",
        ["SettingsAbout"] = "About",
        ["SettingsConfigFile"] = "Configuration file: ",

        // Voci delle ComboBox
        ["TransportSerialWindows"] = "Serial / COM port (Arduino Nano + HC-05)",
        ["TransportSerialMac"] = "Serial (Arduino Nano + HC-05)",
        ["TransportBle"] = "Bluetooth LE (ESP32-C3)",
        ["TargetMaster"] = "Master volume",
        ["TargetActiveApp"] = "Active application",
        ["TargetApps"] = "Specific apps",
        ["TargetMicrophone"] = "Microphone",
        ["TargetSystemSounds"] = "System sounds",
        ["LongPressNone"] = "None",
        ["LongPressPlayPause"] = "Play / Pause",
        ["LongPressNext"] = "Next track",
        ["LongPressPrevious"] = "Previous track",

        // Stato
        ["StatusConnected"] = "Connected ({0})",
        ["StatusConnecting"] = "Searching for the device...",
        ["StatusDisconnected"] = "Not connected",
        ["StatusBattery"] = "Battery {0}%",
        ["StatusBatteryCharging"] = "Battery {0}% · charging",
        ["StatusAutoStartError"] = "Couldn't update automatic startup: {0}",
        ["StatusSaved"] = "Configuration saved at {0:HH:mm:ss}",
        ["StatusReverted"] = "Changes discarded",
        ["StatusSaveError"] = "Error while saving: {0}",
        ["StatusUnsaved"] = "Unsaved changes",
        ["StatusHint"] = "Changes take effect after saving",

        // Menu (tray / barra dei menu)
        ["MenuOpen"] = "Open K-Loud",
        ["MenuReconnect"] = "Reconnect device",
        ["MenuExit"] = "Quit",
        ["MenuHide"] = "Hide K-Loud",
        ["MenuCloseWindow"] = "Close Window",
        ["MenuQuitApp"] = "Quit K-Loud",

        // Nomi generici mostrati sui display (ASCII, max 16 caratteri)
        ["DeviceMaster"] = "Master",
        ["DeviceMicrophone"] = "Microphone",
        ["DeviceSystem"] = "System",
        ["DeviceActiveApp"] = "Active app",
    };

    public static readonly IReadOnlyDictionary<string, string> Italian = new Dictionary<string, string>
    {
        ["LanguageEnglish"] = "English",
        ["LanguageItalian"] = "Italiano",

        ["Remove"] = "Rimuovi",
        ["ChannelTitle"] = "Encoder {0}",
        ["ChannelControls"] = "Controlla",
        ["ChannelApplications"] = "Applicazioni",
        ["ChannelDropHint"] = "Trascina qui un'app",
        ["ChannelDropHintLong"] = "Trascina qui un'app per controllarla",
        ["ChannelOptions"] = "Opzioni",
        ["ChannelDisplayName"] = "Nome sul display (opzionale)",
        ["ChannelSensitivity"] = "Sensibilità: ",
        ["ChannelStep"] = "{0:0.#}% per scatto",
        ["ChannelAcceleration"] = "Accelerazione",
        ["ChannelAccelerationTip"] = "Ruotando velocemente il passo aumenta",
        ["ChannelInvert"] = "Inverti direzione",
        ["ChannelLongPress"] = "Pressione lunga",
        ["ChannelShortPress"] = "Pressione breve: mute / unmute",
        ["AppNotRunning"] = "non in esecuzione",
        ["PreviewInactive"] = "non attivo",

        ["SidebarSubtitle"] = "Volume mixer",
        ["SidebarCollapse"] = "Comprimi",
        ["SidebarExpand"] = "Espandi",
        ["Save"] = "Salva",
        ["SaveTip"] = "Salva configurazione",
        ["Revert"] = "Annulla modifiche",
        ["NavMixer"] = "Mixer",
        ["NavEncoders"] = "Encoder",
        ["NavSystem"] = "Sistema",
        ["NavSettings"] = "Impostazioni",
        ["PageEncodersSubtitle"] = "Scegli cosa controlla ogni manopola o trascina un'app dal pool",
        ["PageSettingsSubtitle"] = "Connessione, avvio e risparmio energetico del dispositivo",
        ["NavFirmware"] = "Firmware",
        ["PageFirmwareSubtitle"] = "Installa o aggiorna il firmware del dispositivo via USB",

        ["PoolTitle"] = "App con audio",
        ["PoolHint"] = "Trascina un'icona su un encoder",
        ["PoolRefresh"] = "Aggiorna l'elenco",
        ["PoolEmpty"] = "Nessuna app sta riproducendo audio. Avvia la riproduzione e l'app comparirà qui.",

        ["SettingsBluetooth"] = "Connessione Bluetooth",
        ["SettingsTransport"] = "Trasporto",
        ["SettingsSerialHelpWindows"] = "Associa l'HC-05 (nome K-Loud) da Impostazioni di Windows → Bluetooth, poi scegli la sua porta COM in uscita oppure lascia 'auto' per cercarla automaticamente.",
        ["SettingsSerialHelpMac"] = "Associa l'HC-05 (nome K-Loud) da Impostazioni di Sistema → Bluetooth, poi scegli la sua porta seriale (/dev/cu.K-Loud…) oppure lascia 'auto' per cercarla automaticamente.",
        ["SettingsSerialPort"] = "Porta seriale",
        ["SettingsRefreshList"] = "Aggiorna elenco",
        ["SettingsReconnect"] = "Riconnetti",
        ["SettingsBleHelpWindows"] = "Nessun accoppiamento e nessuna porta COM: con il Bluetooth del PC acceso l'app cerca da sola il dispositivo K-Loud nelle vicinanze. Se il device è in deep sleep, ruota un encoder per risvegliarlo.",
        ["SettingsBleHelpMac"] = "Nessun accoppiamento e nessuna porta seriale: con il Bluetooth del Mac acceso l'app cerca da sola il dispositivo K-Loud nelle vicinanze. Se il device è in deep sleep, ruota un encoder per risvegliarlo.",
        ["SettingsStartup"] = "Avvio",
        ["SettingsStartWithOsWindows"] = "Avvia K-Loud all'avvio di Windows",
        ["SettingsStartWithOsMac"] = "Avvia K-Loud all'accesso a macOS",
        ["SettingsStartMinimizedWindows"] = "All'avvio automatico resta solo nell'area di notifica",
        ["SettingsStartMinimizedMac"] = "All'avvio automatico resta solo nella barra dei menu",
        ["SettingsCloseHintWindows"] = "Chiudendo la finestra K-Loud continua a funzionare in background: clicca l'icona vicino all'orologio per riaprirla, o usa il suo menu per uscire.",
        ["SettingsCloseHintMac"] = "Chiudendo la finestra K-Loud continua a funzionare in background: clicca l'icona nella barra dei menu per riaprirla, o usa il suo menu per uscire.",
        ["SettingsDisplay"] = "Display e risparmio energetico",
        ["SettingsDisplayHint"] = "Impostazioni salvate sul dispositivo. Il valore 0 disattiva il singolo timeout.",
        ["SettingsDimAfter"] = "Attenua i display dopo (secondi)",
        ["SettingsOffAfter"] = "Spegni i display dopo (secondi)",
        ["SettingsSleepAfter"] = "Deep sleep se scollegato dopo (minuti)",
        ["SettingsBrightness"] = "Luminosità (contrasto): ",
        ["SettingsSaverOnUsb"] = "Applica il risparmio energetico anche con l'USB collegato",
        ["SettingsLanguage"] = "Lingua",
        ["SettingsLanguageHint"] = "Lingua dell'app. I nomi generici inviati ai display (Microfono, Sistema…) la seguono dopo il salvataggio.",
        ["SettingsAbout"] = "Informazioni",
        ["SettingsConfigFile"] = "File di configurazione: ",

        ["TransportSerialWindows"] = "Seriale / porta COM (Arduino Nano + HC-05)",
        ["TransportSerialMac"] = "Seriale (Arduino Nano + HC-05)",
        ["TransportBle"] = "Bluetooth LE (ESP32-C3)",
        ["TargetMaster"] = "Volume generale",
        ["TargetActiveApp"] = "Applicazione attiva",
        ["TargetApps"] = "App specifiche",
        ["TargetMicrophone"] = "Microfono",
        ["TargetSystemSounds"] = "Suoni di sistema",
        ["LongPressNone"] = "Nessuna",
        ["LongPressPlayPause"] = "Play / Pausa",
        ["LongPressNext"] = "Traccia successiva",
        ["LongPressPrevious"] = "Traccia precedente",

        ["StatusConnected"] = "Connesso ({0})",
        ["StatusConnecting"] = "Ricerca del dispositivo...",
        ["StatusDisconnected"] = "Non connesso",
        ["StatusBattery"] = "Batteria {0}%",
        ["StatusBatteryCharging"] = "Batteria {0}% · in carica",
        ["StatusAutoStartError"] = "Impossibile aggiornare l'avvio automatico: {0}",
        ["StatusSaved"] = "Configurazione salvata alle {0:HH:mm:ss}",
        ["StatusReverted"] = "Modifiche annullate",
        ["StatusSaveError"] = "Errore nel salvataggio: {0}",
        ["StatusUnsaved"] = "Modifiche non salvate",
        ["StatusHint"] = "Le modifiche diventano effettive dopo il salvataggio",

        ["MenuOpen"] = "Apri K-Loud",
        ["MenuReconnect"] = "Riconnetti dispositivo",
        ["MenuExit"] = "Esci",
        ["MenuHide"] = "Nascondi K-Loud",
        ["MenuCloseWindow"] = "Chiudi finestra",
        ["MenuQuitApp"] = "Esci da K-Loud",

        ["DeviceMaster"] = "Master",
        ["DeviceMicrophone"] = "Microfono",
        ["DeviceSystem"] = "Sistema",
        ["DeviceActiveApp"] = "App attiva",
    };

    public static IReadOnlyDictionary<string, string> For(AppLanguage language) =>
        language == AppLanguage.Italian ? Italian : English;

    /// <summary>Testo di una chiave; se manca nella lingua scelta usa l'inglese, poi la chiave stessa.</summary>
    public static string Get(AppLanguage language, string key) =>
        For(language).TryGetValue(key, out var text) || English.TryGetValue(key, out text) ? text : key;
}
