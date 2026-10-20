using KLoud.Core.Config;

namespace KLoud.Core.Platform;

public interface IMediaKeys
{
    void Send(LongPressAction action);
}

/// <summary>Simula i tasti multimediali della tastiera.</summary>
public sealed class MediaKeys : IMediaKeys
{
    public void Send(LongPressAction action)
    {
        byte? vk = action switch
        {
            LongPressAction.MediaPlayPause => NativeMethods.VK_MEDIA_PLAY_PAUSE,
            LongPressAction.MediaNextTrack => NativeMethods.VK_MEDIA_NEXT_TRACK,
            LongPressAction.MediaPreviousTrack => NativeMethods.VK_MEDIA_PREV_TRACK,
            _ => null,
        };
        if (vk is not { } key) return;

        NativeMethods.keybd_event(key, 0, 0, UIntPtr.Zero);
        NativeMethods.keybd_event(key, 0, NativeMethods.KEYEVENTF_KEYUP, UIntPtr.Zero);
    }
}
