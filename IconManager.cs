using System.Reflection;

namespace CapsNumTray;

/// <summary>
/// Loads and caches icon handles. Tracks ownership for cleanup.
/// 3-stage fallback: embedded resource → .ico file on disk → system icon.
/// </summary>
internal sealed class IconManager : IDisposable
{
    private readonly int _iconSize;
    private readonly HashSet<nint> _ownedHandles = new();
    private bool _disposed;

    private bool _lightTheme;
    private System.Drawing.Color _activeColor;

    public nint CapsOn { get; private set; }
    public nint CapsOff { get; private set; }
    public nint NumOn { get; private set; }
    public nint NumOff { get; private set; }
    public nint ScrollOn { get; private set; }
    public nint ScrollOff { get; private set; }

    public IconManager(nint windowHandle, bool lightTheme, System.Drawing.Color activeColor)
    {
        _iconSize = GetDpiAwareIconSize(windowHandle);
        _lightTheme = lightTheme;
        _activeColor = activeColor;
        LoadOnIcons();
        LoadOffIcons();
    }

    /// <summary>
    /// Reloads whatever the taskbar theme or active colour changed. Cheap no-op when
    /// neither did — Windows broadcasts many unrelated preference changes.
    /// </summary>
    public void Update(bool lightTheme, System.Drawing.Color activeColor)
    {
        if (activeColor.ToArgb() != _activeColor.ToArgb())
        {
            _activeColor = activeColor;
            DisposeIfOwned(CapsOn);
            DisposeIfOwned(NumOn);
            DisposeIfOwned(ScrollOn);
            LoadOnIcons();
        }
        if (lightTheme != _lightTheme)
        {
            _lightTheme = lightTheme;
            DisposeIfOwned(CapsOff);
            DisposeIfOwned(NumOff);
            DisposeIfOwned(ScrollOff);
            LoadOffIcons();
        }
    }

    private void LoadOnIcons()
    {
        CapsOn = LoadIcon("CapsLockOn", 32516);
        NumOn = LoadIcon("NumLockOn", 32516);
        ScrollOn = LoadIcon("ScrollLockOn", 32516);
    }

    private void LoadOffIcons()
    {
        string suffix = _lightTheme ? "_Light" : "";
        CapsOff = LoadIcon("CapsLockOff" + suffix, 32515);
        NumOff = LoadIcon("NumLockOff" + suffix, 32515);
        ScrollOff = LoadIcon("ScrollLockOff" + suffix, 32515);
    }

    private void DisposeIfOwned(nint h)
    {
        if (_ownedHandles.Remove(h))
            NativeMethods.DestroyIcon(h);
    }

    private static int GetDpiAwareIconSize(nint windowHandle)
    {
        uint dpi = NativeMethods.GetDpiForWindow(windowHandle);
        if (dpi == 0)
            dpi = NativeMethods.GetDpiForSystem();
        if (dpi == 0)
            dpi = 96;
        return (int)Math.Round(16.0 * dpi / 96.0);
    }

    /// <summary>
    /// 3-stage icon loading:
    /// 1. Embedded resource (works in published exe)
    /// 2. .ico file on disk (dev/source mode)
    /// 3. System fallback icon
    /// </summary>
    private nint LoadIcon(string name, int fallbackOrdinal)
    {
        // Stage 1: Embedded resource
        nint h = LoadFromEmbeddedResource(name);
        if (h != 0) return h;

        // Stage 2: File on disk
        h = LoadFromFile(name);
        if (h != 0) return h;

        // Stage 3: System icon (shared handle — do NOT track for destruction)
        return NativeMethods.LoadIcon(0, (nint)fallbackOrdinal);
    }

    private nint LoadFromEmbeddedResource(string name)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name + ".ico");
        if (stream == null) return 0;
        using var ms = new MemoryStream();
        stream.CopyTo(ms);
        return LoadFromBytes(name, ms.ToArray());
    }

    private nint LoadFromFile(string name)
    {
        string? exeDir = Path.GetDirectoryName(Environment.ProcessPath);
        if (exeDir == null) return 0;
        try
        {
            return LoadFromBytes(name, File.ReadAllBytes(Path.Combine(exeDir, "icons", name + ".ico")));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return 0;
        }
    }

    private nint LoadFromBytes(string name, byte[] ico)
    {
        // Write to a temp file, then LoadImage for correct sizing.
        // Use random filename to prevent TOCTOU race (predictable path = plantable).
        string tempPath = Path.Combine(Path.GetTempPath(), $"CapsNumTray_{Guid.NewGuid():N}.ico");
        try
        {
            if (name.EndsWith("On", StringComparison.Ordinal))
                ActiveIconColor.Recolor(ico, _activeColor);
            File.WriteAllBytes(tempPath, ico);

            nint h = NativeMethods.LoadImage(0, tempPath, NativeMethods.IMAGE_ICON,
                _iconSize, _iconSize, NativeMethods.LR_LOADFROMFILE);
            if (h != 0)
                _ownedHandles.Add(h);
            return h;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.WriteLine(
                $"CapsNumTray: icon {name} failed to load ({ex.GetType().Name}: {ex.Message})");
            return 0;
        }
        finally
        {
            try { File.Delete(tempPath); } catch { }
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        foreach (nint h in _ownedHandles)
        {
            if (h != 0)
                NativeMethods.DestroyIcon(h);
        }
        _ownedHandles.Clear();
    }
}
