namespace KLoud.Core.Platform;

public interface IForegroundTracker
{
    /// <summary>Nome processo normalizzato della finestra in primo piano, o null.</summary>
    string? GetForegroundProcessName();
}
