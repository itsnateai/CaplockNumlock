using System.Drawing;
using System.Globalization;

namespace CapsNumTray;

/// <summary>
/// The colour of the ON tray icons. Stored in the INI as "Green" (default),
/// "Monochrome", "Accent" or a custom "#RRGGBB".
/// </summary>
internal static class ActiveIconColor
{
    public const string Green = "Green";
    public const string Monochrome = "Monochrome";
    public const string Accent = "Accent";

    /// <summary>The one green used by the shipped ON icons.</summary>
    public static readonly Color BrandGreen = Color.FromArgb(0x42, 0xCA, 0x00);

    private static readonly Color MonoOnDark = Color.FromArgb(0xFE, 0xFE, 0xFE);
    private static readonly Color MonoOnLight = Color.FromArgb(0x30, 0x30, 0x30);

    /// <summary>Returns the canonical spelling, or null when the value is not recognised.</summary>
    public static string? Normalize(string? value)
    {
        foreach (string mode in new[] { Green, Monochrome, Accent })
            if (string.Equals(value, mode, StringComparison.OrdinalIgnoreCase))
                return mode;
        return TryParseHex(value, out Color c) ? ToHex(c) : null;
    }

    public static bool TryParseHex(string? value, out Color color)
    {
        color = default;
        if (value is not { Length: 7 } || value[0] != '#' ||
            !int.TryParse(value.AsSpan(1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out int rgb))
            return false;
        color = Color.FromArgb((rgb >> 16) & 0xFF, (rgb >> 8) & 0xFF, rgb & 0xFF);
        return true;
    }

    public static string ToHex(Color c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";

    /// <summary>
    /// Turns the saved value into a concrete colour. <paramref name="accent"/> is null
    /// when Windows has no usable accent colour (see <see cref="ReadSystemAccent"/>).
    /// </summary>
    public static Color Resolve(string? value, bool lightTaskbar, Color? accent)
    {
        Color mono = lightTaskbar ? MonoOnLight : MonoOnDark;
        return Normalize(value) switch
        {
            Monochrome => mono,
            Accent => accent ?? mono,
            null or Green => BrandGreen,
            string hex => TryParseHex(hex, out Color c) ? c : BrandGreen,
        };
    }

    /// <summary>
    /// The Windows accent colour, or null if it can't be read or the taskbar itself is
    /// painted with it (the icon would blend into its background).
    /// </summary>
    public static Color? ReadSystemAccent()
    {
        try
        {
            using var personalize = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            if (personalize?.GetValue("ColorPrevalence") is 1)
                return null;

            using var dwm = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\DWM");
            // Stored as 0xAABBGGRR.
            if (dwm?.GetValue("AccentColor") is int abgr)
                return Color.FromArgb(abgr & 0xFF, (abgr >> 8) & 0xFF, (abgr >> 16) & 0xFF);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.WriteLine(
                $"CapsNumTray: accent colour read failed ({ex.GetType().Name}: {ex.Message}) — using monochrome");
        }
        return null;
    }

    /// <summary>
    /// Repaints the green in a 32-bit ON .ico, in place, keeping each pixel's alpha so
    /// the soft edges survive. The Scroll Lock arrow is black rather than a cut-out like the
    /// other two glyphs, so it is made transparent to stay readable on dark colours.
    /// Green is a no-op: the default icons are exactly the shipped artwork.
    /// </summary>
    public static void Recolor(byte[] ico, Color target)
    {
        if (target.ToArgb() == BrandGreen.ToArgb()) return;

        int count = BitConverter.ToUInt16(ico, 4);
        for (int i = 0; i < count; i++)
        {
            int header = BitConverter.ToInt32(ico, 6 + i * 16 + 12);
            int headerSize = BitConverter.ToInt32(ico, header);
            // Skip PNG frames and other depths; the shipped icons are all 32-bit bitmaps.
            if (headerSize != 40 || BitConverter.ToUInt16(ico, header + 14) != 32) continue;

            int width = BitConverter.ToInt32(ico, header + 4);
            int height = BitConverter.ToInt32(ico, header + 8) / 2; // image + mask
            int start = header + headerSize;
            for (int p = start; p < start + width * height * 4; p += 4)
            {
                if (ico[p + 3] == 0) continue;
                if (ico[p] == 0 && ico[p + 1] == 0 && ico[p + 2] == 0)
                {
                    ico[p + 3] = 0;
                    continue;
                }
                // Not an exact match on BrandGreen: some 24px edge pixels are #43CC00.
                ico[p] = target.B;
                ico[p + 1] = target.G;
                ico[p + 2] = target.R;
            }
        }
    }
}
