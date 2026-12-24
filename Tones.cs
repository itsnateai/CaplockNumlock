using System.Runtime.InteropServices;

namespace CapsNumTray;

/// <summary>
/// Beep tones with a volume. Windows' Beep() has no volume of its own, so the
/// samples are built at the wanted loudness and played from memory.
/// Same approach as MicMute's Tones.cs. Call from the UI thread only.
/// </summary>
internal static class Tones
{
    private const int SampleRate = 44100;

    // PlaySound reads the buffer while it plays, so it stays pinned until replaced.
    private static GCHandle _playing;

    public static void PlayTone(uint frequency, int durationMs, int volumePercent)
    {
        byte[] wav = BuildTone(frequency, durationMs, volumePercent);
        NativeMethods.PlaySound(0, 0, 0); // stop the current sound before freeing its buffer
        if (_playing.IsAllocated) _playing.Free();
        _playing = GCHandle.Alloc(wav, GCHandleType.Pinned);
        if (!NativeMethods.PlaySound(_playing.AddrOfPinnedObject(), 0,
                NativeMethods.SND_MEMORY | NativeMethods.SND_ASYNC | NativeMethods.SND_NODEFAULT))
            System.Diagnostics.Trace.WriteLine("CapsNumTray: PlaySound failed — no beep");
    }

    // Hearing is roughly logarithmic; squaring makes 50% sound about half as loud.
    internal static double Gain(int volumePercent)
    {
        double v = Math.Clamp(volumePercent, 0, 100) / 100.0;
        return v * v;
    }

    internal static byte[] BuildTone(uint frequency, int durationMs, int volumePercent)
    {
        int count = SampleRate * durationMs / 1000;
        int fade = SampleRate * 5 / 1000; // 5 ms ramps, so it doesn't click
        double peak = 0.5 * short.MaxValue * Gain(volumePercent);

        using var ms = new MemoryStream(44 + count * 2);
        using var w = new BinaryWriter(ms);
        w.Write("RIFF"u8); w.Write(36 + count * 2); w.Write("WAVE"u8);
        w.Write("fmt "u8); w.Write(16);
        w.Write((short)1); w.Write((short)1);           // PCM, mono
        w.Write(SampleRate); w.Write(SampleRate * 2);
        w.Write((short)2); w.Write((short)16);
        w.Write("data"u8); w.Write(count * 2);
        for (int i = 0; i < count; i++)
        {
            double envelope = Math.Min(1.0, Math.Min(i, count - 1 - i) / (double)fade);
            w.Write((short)(peak * envelope * Math.Sin(2 * Math.PI * frequency * i / SampleRate)));
        }
        w.Flush();
        return ms.ToArray();
    }
}
