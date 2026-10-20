using System.Diagnostics;
using KLoud.Core.Config;

namespace KLoud.Core.Platform;

public interface IForegroundTracker
{
    /// <summary>Nome processo normalizzato della finestra in primo piano, o null.</summary>
    string? GetForegroundProcessName();
}

public sealed class ForegroundTracker : IForegroundTracker
{
    public string? GetForegroundProcessName()
    {
        var hwnd = NativeMethods.GetForegroundWindow();
        if (hwnd == IntPtr.Zero) return null;

        NativeMethods.GetWindowThreadProcessId(hwnd, out var pid);
        var name = ProcessName(pid);

        // Le app UWP/Store sono ospitate da ApplicationFrameHost: il processo
        // reale è quello di una finestra figlia.
        if (name == "applicationframehost")
        {
            uint childPid = 0;
            NativeMethods.EnumChildWindows(hwnd, (child, _) =>
            {
                NativeMethods.GetWindowThreadProcessId(child, out var p);
                if (p != pid)
                {
                    childPid = p;
                    return false;
                }
                return true;
            }, IntPtr.Zero);
            if (childPid != 0) name = ProcessName(childPid);
        }

        return string.IsNullOrEmpty(name) ? null : name;
    }

    private static string? ProcessName(uint pid)
    {
        try
        {
            using var p = Process.GetProcessById((int)pid);
            return AppConfig.NormalizeProcessName(p.ProcessName);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return null;
        }
    }
}
