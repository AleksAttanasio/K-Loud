namespace KLoud.Flasher.Core;

/// <summary>Scheda da programmare: le due varianti del firmware K-Loud.</summary>
public enum Board
{
    /// <summary>Arduino Nano (ATmega328P) con HC-05: firmware/K-Loud.</summary>
    Nano,

    /// <summary>ESP32-C3 SuperMini con BLE: firmware/K-Loud-ESP32C3.</summary>
    Esp32C3,
}

/// <summary>Lingua dei testi sui display (KLOUD_LANG del firmware).</summary>
public enum FirmwareLanguage
{
    English,
    Italian,
}

public static class BoardNames
{
    /// <summary>Identificativo usato nei nomi dei file e nell'autotest (<c>T:FW:…:nano|c3</c>).</summary>
    public static string Id(this Board board) => board == Board.Nano ? "nano" : "c3";

    public static string Id(this FirmwareLanguage language) => language == FirmwareLanguage.Italian ? "it" : "en";
}

/// <summary>Avanzamento di una programmazione: fase e frazione 0..1 della fase.</summary>
public readonly record struct FlashProgress(FlashPhase Phase, double Fraction);

public enum FlashPhase
{
    Connecting,
    Erasing,
    Writing,
    Verifying,
    Done,
}

public enum FlashErrorKind
{
    /// <summary>La porta non si apre (occupata da un'altra app o scheda scollegata).</summary>
    PortUnavailable,

    /// <summary>Il bootloader non risponde (né a 115200 né a 57600 baud).</summary>
    NoResponse,

    /// <summary>Il microcontrollore non è quello atteso.</summary>
    WrongChip,

    /// <summary>La rilettura non coincide con quanto scritto.</summary>
    VerifyFailed,

    /// <summary>Errore di esptool (ESP32-C3), dettagli nel log.</summary>
    ToolFailed,

    /// <summary>esptool non trovato nel pacchetto.</summary>
    ToolMissing,

    /// <summary>Risposta inattesa del bootloader durante la scrittura.</summary>
    Protocol,
}

public sealed class FlashException(FlashErrorKind kind, string message, Exception? inner = null)
    : Exception(message, inner)
{
    public FlashErrorKind Kind { get; } = kind;
}
