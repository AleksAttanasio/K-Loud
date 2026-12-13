using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;

namespace KLoud.Flasher.Core.Wizard;

/// <summary>
/// Testi dell'installer in inglese e italiano. Le viste si legano all'indicizzatore
/// (<c>{Binding S[Chiave]}</c>); cambiando <see cref="Italian"/> si aggiornano tutti.
/// </summary>
public sealed class WizardStrings : INotifyPropertyChanged
{
    private static readonly Dictionary<string, (string En, string It)> Table = new()
    {
        ["Title"] = ("K-Loud Firmware Installer", "Installer del firmware K-Loud"),
        ["FromInstaller"] = ("Last step of the installation", "Ultimo passo dell'installazione"),
        ["Abort"] = ("Abort", "Interrompi"),
        ["Close"] = ("Close", "Chiudi"),
        ["Next"] = ("Next", "Avanti"),
        ["Back"] = ("Back", "Indietro"),
        ["Retry"] = ("Retry", "Riprova"),
        ["Yes"] = ("Yes", "Sì"),
        ["No"] = ("No", "No"),
        ["Skip"] = ("Skip", "Salta"),
        ["CopyLog"] = ("Copy log", "Copia log"),
        ["ShowLog"] = ("Details", "Dettagli"),

        ["StepBoard"] = ("Board", "Scheda"),
        ["StepConnect"] = ("Connect", "Collega"),
        ["StepFlash"] = ("Install", "Installa"),
        ["StepTest"] = ("Test", "Test"),
        ["StepDone"] = ("Done", "Fine"),

        ["WelcomeTitle"] = ("Install the firmware on your K-Loud", "Installa il firmware sul K-Loud"),
        ["WelcomeText"] = ("Choose the board inside your K-Loud and the language of the texts on the displays.",
            "Scegli la scheda del tuo K-Loud e la lingua dei testi sui display."),
        ["BoardLabel"] = ("Board", "Scheda"),
        ["BoardNano"] = ("Arduino Nano", "Arduino Nano"),
        ["BoardNanoDesc"] = ("PCB and hand-wired variants, HC-05 Bluetooth module", "Varianti PCB e cablata, modulo Bluetooth HC-05"),
        ["BoardC3"] = ("ESP32-C3 SuperMini", "ESP32-C3 SuperMini"),
        ["BoardC3Desc"] = ("Built-in Bluetooth LE, MCP23017 expander", "Bluetooth LE integrato, expander MCP23017"),
        ["LanguageLabel"] = ("Display language", "Lingua dei display"),
        ["LangEnglish"] = ("English", "Inglese"),
        ["LangItalian"] = ("Italian", "Italiano"),
        ["FirmwareVersion"] = ("Firmware version {0}", "Versione del firmware {0}"),
        ["NoFirmware"] = ("This build contains no firmware: run firmware/build-firmware.sh first.",
            "Questa build non contiene firmware: esegui prima firmware/build-firmware.sh."),

        ["UnplugTitle"] = ("Unplug the K-Loud", "Scollega il K-Loud"),
        ["UnplugText"] = ("If the K-Loud is connected to this computer with the USB cable, unplug it now. The installer continues by itself once it is unplugged.",
            "Se il K-Loud è collegato al computer con il cavo USB, scollegalo ora. L'installer prosegue da solo appena è scollegato."),
        ["UnplugDone"] = ("It's unplugged", "È scollegato"),

        ["PlugTitle"] = ("Plug in the K-Loud", "Collega il K-Loud"),
        ["PlugTextNano"] = ("Connect the Arduino Nano to the computer with its USB cable (the Nano's own port, not the charging USB-C).",
            "Collega l'Arduino Nano al computer con il cavo USB (la porta del Nano, non la USB-C di ricarica)."),
        ["PlugTextC3"] = ("Connect the ESP32-C3 to the computer with a USB-C data cable.",
            "Collega l'ESP32-C3 al computer con un cavo USB-C dati."),
        ["PlugWaiting"] = ("Waiting for a new serial port…", "In attesa di una nuova porta seriale…"),
        ["PlugFound"] = ("Found on {0}", "Trovato su {0}"),
        ["PlugTimeout"] = ("No new serial port appeared.", "Non è comparsa nessuna nuova porta seriale."),
        ["PlugHintCable"] = ("Use a data cable: some USB cables only carry power.", "Usa un cavo dati: alcuni cavi USB portano solo l'alimentazione."),
        ["PlugHintCh340"] = ("Clone Nanos use the CH340 chip: if Windows doesn't recognise it, install the CH340 driver and try again.",
            "I Nano compatibili usano il chip CH340: se Windows non lo riconosce installa il driver CH340 e riprova."),
        ["PlugHintC3Boot"] = ("ESP32-C3: hold BOOT, press and release RESET, then release BOOT.",
            "ESP32-C3: tieni premuto BOOT, premi e rilascia RESET, poi rilascia BOOT."),
        ["PlugHintSleep"] = ("If the device is in deep sleep, turn a knob to wake it up.", "Se il device è in deep sleep, gira una manopola per risvegliarlo."),
        ["ManualPort"] = ("Or choose the port yourself", "Oppure scegli tu la porta"),
        ["UsePort"] = ("Use this port", "Usa questa porta"),
        ["RefreshPorts"] = ("Refresh", "Aggiorna"),

        ["FlashTitle"] = ("Installing the firmware", "Installazione del firmware"),
        ["FlashOnPort"] = ("{0} on {1}", "{0} su {1}"),
        ["PhaseConnecting"] = ("Connecting to the bootloader…", "Connessione al bootloader…"),
        ["PhaseErasing"] = ("Erasing…", "Cancellazione…"),
        ["PhaseWriting"] = ("Writing… {0:0}%", "Scrittura… {0:0}%"),
        ["PhaseVerifying"] = ("Verifying… {0:0}%", "Verifica… {0:0}%"),
        ["PhaseDone"] = ("Firmware installed", "Firmware installato"),
        ["FlashDoNotUnplug"] = ("Don't unplug the cable until it's finished.", "Non scollegare il cavo finché non ha finito."),
        ["FlashFailed"] = ("Installation failed", "Installazione non riuscita"),
        ["ErrPortUnavailable"] = ("The port can't be opened: close other programs that use it (Arduino IDE, serial monitors) and try again.",
            "Non riesco ad aprire la porta: chiudi gli altri programmi che la usano (Arduino IDE, monitor seriali) e riprova."),
        ["ErrNoResponse"] = ("The board doesn't answer. Check that you chose the right board and port, then try again.",
            "La scheda non risponde. Controlla di aver scelto la scheda e la porta giuste, poi riprova."),
        ["ErrWrongChip"] = ("This board is not an Arduino Nano (ATmega328P).", "Questa scheda non è un Arduino Nano (ATmega328P)."),
        ["ErrVerifyFailed"] = ("The written data doesn't match: try again, possibly with another cable.",
            "I dati scritti non coincidono: riprova, magari con un altro cavo."),
        ["ErrToolFailed"] = ("esptool couldn't program the ESP32-C3. Put it in download mode (BOOT + RESET) and try again.",
            "esptool non è riuscito a programmare l'ESP32-C3. Mettilo in modalità download (BOOT + RESET) e riprova."),
        ["ErrToolMissing"] = ("esptool is missing from this installer.", "In questo installer manca esptool."),
        ["ErrProtocol"] = ("Communication with the bootloader was interrupted: try again.", "La comunicazione con il bootloader si è interrotta: riprova."),
        ["ErrUnexpected"] = ("Unexpected error: {0}", "Errore imprevisto: {0}"),
        ["StartOver"] = ("Start over", "Ricomincia"),

        ["TestTitle"] = ("Component test", "Test dei componenti"),
        ["TestText"] = ("The installer checks that displays, multiplexer and the other parts answer. Keep the K-Loud connected and switched on.",
            "L'installer controlla che display, multiplexer e gli altri componenti rispondano. Lascia il K-Loud collegato e acceso."),
        ["SkipTest"] = ("Skip test", "Salta test"),
        ["TestStarting"] = ("Starting the test…", "Avvio del test…"),
        ["TestNoAnswer"] = ("The firmware doesn't answer the test command.", "Il firmware non risponde al comando di test."),
        ["TestAutomatic"] = ("Automatic checks", "Controlli automatici"),
        ["TestInteractive"] = ("Checks you do", "Controlli da fare a mano"),
        ["CheckFW"] = ("Firmware", "Firmware"),
        ["CheckMUX"] = ("I2C multiplexer (TCA9548A)", "Multiplexer I2C (TCA9548A)"),
        ["CheckOLED"] = ("Display {0}", "Display {0}"),
        ["CheckMCP"] = ("Button expander (MCP23017)", "Expander dei pulsanti (MCP23017)"),
        ["CheckBLE"] = ("Bluetooth LE", "Bluetooth LE"),
        ["CheckBT"] = ("HC-05 Bluetooth module", "Modulo Bluetooth HC-05"),
        ["CheckPWR"] = ("Power", "Alimentazione"),
        ["DetailFwExpected"] = ("expected {0}, found {1}", "atteso {0}, trovato {1}"),
        ["DetailNoAnswer"] = ("no answer", "nessuna risposta"),
        ["DetailOk"] = ("answers", "risponde"),
        ["DetailNotFound"] = ("not found on the I2C bus", "non trovato sul bus I2C"),
        ["DetailBtOn"] = ("powered; pairing is checked from the app", "alimentato; l'abbinamento si verifica dall'app"),
        ["DetailBtOff"] = ("power is off (D13)", "alimentazione spenta (D13)"),
        ["DetailBattery"] = ("battery {0:0.00} V", "batteria {0:0.00} V"),
        ["DetailNoBattery"] = ("battery not detected", "batteria non rilevata"),
        ["DetailUsbCharge"] = ("charging USB connected", "USB di ricarica collegata"),
        ["HintDisplays"] = ("If all displays fail: check the power switch (on the PCB the displays are powered by the boost converter) and the I2C cable.",
            "Se falliscono tutti i display: controlla l'interruttore (sul PCB i display sono alimentati dal boost) e il cavo I2C."),
        ["HintOneDisplay"] = ("If only one display fails: check its JST cable and that its address is 0x3C.",
            "Se fallisce un solo display: controlla il suo cavo JST e che l'indirizzo sia 0x3C."),
        ["DisplayQuestion"] = ("Do the 4 displays show \"TEST CH1\" … \"TEST CH4\" with a frame around the edge?",
            "I 4 display mostrano \"TEST CH1\" … \"TEST CH4\" con una cornice lungo il bordo?"),
        ["KnobsQuestion"] = ("Turn each knob both ways and press it.", "Gira ogni manopola nei due sensi e premila."),
        ["Knob"] = ("Knob {0}", "Manopola {0}"),
        ["KnobCw"] = ("right", "destra"),
        ["KnobCcw"] = ("left", "sinistra"),
        ["KnobPress"] = ("press", "pressione"),
        ["Skipped"] = ("skipped", "saltato"),
        ["TestRetry"] = ("Repeat test", "Ripeti test"),
        ["IgnoreAndFinish"] = ("Ignore errors and finish", "Ignora errori e concludi"),
        ["Finish"] = ("Finish", "Concludi"),
        ["TestPassed"] = ("All checks passed.", "Tutti i controlli superati."),
        ["TestHasFailures"] = ("Some checks failed.", "Alcuni controlli non sono riusciti."),

        ["DoneTitle"] = ("Firmware installed", "Firmware installato"),
        ["DoneSummary"] = ("{0} firmware {1} ({2}) installed on {3}.", "Firmware {0} {1} ({2}) installato su {3}."),
        ["DoneTestPassed"] = ("Component test: all passed.", "Test dei componenti: tutto superato."),
        ["DoneTestIgnored"] = ("Component test: {0} error(s) ignored.", "Test dei componenti: {0} errori ignorati."),
        ["DoneTestSkipped"] = ("Component test: skipped.", "Test dei componenti: saltato."),
        ["DoneNextNano"] = ("Now pair \"K-Loud\" in the Bluetooth settings (PIN 1234) and choose Serial in the app. The HC-05 can stay connected while flashing.",
            "Ora abbina \"K-Loud\" dalle impostazioni Bluetooth (PIN 1234) e scegli Seriale nell'app. L'HC-05 può restare collegato durante la scrittura."),
        ["DoneNextC3"] = ("No pairing needed: choose Bluetooth LE in the K-Loud app.", "Nessun abbinamento: scegli Bluetooth LE nell'app K-Loud."),
        ["DoneUnplug"] = ("You can unplug the USB cable.", "Puoi scollegare il cavo USB."),

        ["ConfirmAbortTitle"] = ("Abort the firmware installation?", "Interrompere l'installazione del firmware?"),
        ["ConfirmAbortText"] = ("You can run the installer again at any time.", "Puoi rilanciare l'installer quando vuoi."),
        ["ConfirmAbortFlashing"] = ("The firmware is being written: if you stop now the board stays without a working firmware until you run the installer again (the bootloader is not touched).",
            "Il firmware è in scrittura: se interrompi ora la scheda resta senza un firmware funzionante finché non rilanci l'installer (il bootloader non viene toccato)."),
        ["ConfirmAbortYes"] = ("Abort", "Interrompi"),
        ["ConfirmAbortNo"] = ("Continue", "Continua"),
        ["InstallAgain"] = ("Install on another device", "Installa su un altro device"),
        ["ConfirmAbortEmbedded"] = ("You can start again from the first step.", "Puoi ricominciare dal primo passo."),
    };

    private bool _italian;

    public WizardStrings(bool italian) => _italian = italian;

    public event PropertyChangedEventHandler? PropertyChanged;

    public bool Italian
    {
        get => _italian;
        set
        {
            if (_italian == value) return;
            _italian = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Italian)));
        }
    }

    public string this[string key] =>
        Table.TryGetValue(key, out var t) ? (_italian ? t.It : t.En) : key;

    public string Format(string key, params object[] args) =>
        string.Format(_italian ? ItalianCulture : CultureInfo.InvariantCulture, this[key], args);

    private static readonly CultureInfo ItalianCulture = CultureInfo.GetCultureInfo("it-IT");

    internal static IEnumerable<string> Keys => Table.Keys;

    /// <summary>
    /// Lingua del sistema. Su macOS le app avviate dal Finder spesso non hanno LANG:
    /// si legge la preferenza AppleLanguages.
    /// </summary>
    public static bool SystemIsItalian()
    {
        if (CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "it") return true;
        if (!OperatingSystem.IsMacOS()) return false;
        try
        {
            using var p = Process.Start(new ProcessStartInfo("defaults", "read -g AppleLanguages")
            {
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            });
            if (p == null) return false;
            var output = p.StandardOutput.ReadToEnd();
            p.WaitForExit(2000);
            // Primo elemento dell'elenco, es. ( "it-IT", "en-IT" ).
            var first = output.Split('"', StringSplitOptions.RemoveEmptyEntries).Skip(1).FirstOrDefault();
            return first?.StartsWith("it", StringComparison.OrdinalIgnoreCase) == true;
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or IOException or InvalidOperationException)
        {
            return false;
        }
    }
}
