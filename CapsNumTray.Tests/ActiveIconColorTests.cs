using System.Drawing;

namespace CapsNumTray.Tests;

[TestClass]
public class ActiveIconColorTests
{
    private static byte[] LoadIco(string name)
    {
        using var s = typeof(ActiveIconColor).Assembly.GetManifestResourceStream(name + ".ico")!;
        using var ms = new MemoryStream();
        s.CopyTo(ms);
        return ms.ToArray();
    }

    /// <summary>Every BGRA pixel of every frame.</summary>
    private static List<Color> Pixels(byte[] ico)
    {
        var result = new List<Color>();
        for (int i = 0; i < BitConverter.ToUInt16(ico, 4); i++)
        {
            int h = BitConverter.ToInt32(ico, 6 + i * 16 + 12);
            Assert.AreEqual(32, BitConverter.ToUInt16(ico, h + 14), "shipped icons must stay 32-bit bitmaps");
            int n = BitConverter.ToInt32(ico, h + 4) * BitConverter.ToInt32(ico, h + 8) / 2;
            for (int p = h + 40; p < h + 40 + n * 4; p += 4)
                result.Add(Color.FromArgb(ico[p + 3], ico[p + 2], ico[p + 1], ico[p]));
        }
        return result;
    }

    [TestMethod]
    [DataRow("CapsLockOn")]
    [DataRow("NumLockOn")]
    [DataRow("ScrollLockOn")]
    public void Recolor_ReplacesAllGreen_KeepsGreenPixelsAlpha(string name)
    {
        byte[] ico = LoadIco(name);
        var before = Pixels(ico);
        ActiveIconColor.Recolor(ico, Color.FromArgb(0x12, 0x34, 0x56));
        var after = Pixels(ico);

        for (int i = 0; i < before.Count; i++)
        {
            bool wasGreen = before[i].A > 0 && before[i].G >= 0xCA;
            Assert.AreEqual(wasGreen ? before[i].A : 0, after[i].A);
            if (wasGreen) Assert.AreEqual("#123456", ActiveIconColor.ToHex(after[i]));
        }
    }

    [TestMethod]
    public void Recolor_Green_LeavesArtworkUntouched()
    {
        byte[] ico = LoadIco("ScrollLockOn");
        ActiveIconColor.Recolor(ico, ActiveIconColor.BrandGreen);
        CollectionAssert.AreEqual(LoadIco("ScrollLockOn"), ico);
    }

    [TestMethod]
    public void ScrollOff_HasDistinctLightVariant()
        => CollectionAssert.AreNotEqual(LoadIco("ScrollLockOff"), LoadIco("ScrollLockOff_Light"));

    [TestMethod]
    [DataRow("Green", false, "#42CA00")]
    [DataRow("Monochrome", false, "#FEFEFE")]
    [DataRow("Monochrome", true, "#303030")]
    [DataRow("Accent", true, "#005A9E")]
    [DataRow("#200000", false, "#200000")] // custom is used exactly as picked
    [DataRow("#ff8800", true, "#FF8800")]
    [DataRow("Mauve", false, "#42CA00")]
    [DataRow(null, false, "#42CA00")]
    public void Resolve_MapsSavedValue(string? value, bool light, string expected)
        => Assert.AreEqual(expected, ActiveIconColor.ToHex(
            ActiveIconColor.Resolve(value, light, Color.FromArgb(0x00, 0x5A, 0x9E))));

    [TestMethod]
    [DataRow(0x68, 0x00, 0x81)] // the dark purple reported during the trial
    [DataRow(0x60, 0x00, 0x00)]
    [DataRow(0x00, 0x00, 0x00)]
    [DataRow(0xFF, 0xFF, 0xFF)]
    [DataRow(0xFF, 0xB9, 0x00)]
    public void Resolve_Accent_IsReadableOnBothTaskbars(int r, int g, int b)
    {
        foreach (var (light, taskbar) in new[] { (false, Color.FromArgb(0x20, 0x20, 0x20)), (true, Color.FromArgb(0xEE, 0xEE, 0xEE)) })
        {
            Color c = ActiveIconColor.Resolve("Accent", light, Color.FromArgb(r, g, b));
            double contrast = ActiveIconColor.Contrast(ActiveIconColor.Luminance(c), ActiveIconColor.Luminance(taskbar));
            Assert.IsTrue(contrast >= 4.5, $"{ActiveIconColor.ToHex(c)} on light={light}: {contrast:F2}");
        }
    }

    [TestMethod]
    public void Resolve_AccentUnavailable_UsesMonochrome()
        => Assert.AreEqual("#FEFEFE", ActiveIconColor.ToHex(ActiveIconColor.Resolve("Accent", false, null)));

    [TestMethod]
    [DataRow("monochrome", "Monochrome")]
    [DataRow("#a1b2c3", "#A1B2C3")]
    [DataRow("#12345", "Green")]
    [DataRow("#12345G", "Green")]
    [DataRow("Mauve", "Green")]
    public void Config_LoadsAndRoundTrips(string stored, string expected)
    {
        string path = Path.Combine(Path.GetTempPath(), $"CapsNumTray_Test_{Guid.NewGuid():N}.ini");
        try
        {
            File.WriteAllText(path, $"[Appearance]\r\nActiveIconColor={stored}\r\n");
            var cfg = new ConfigManager(path);
            Assert.AreEqual(expected, cfg.ActiveIconColor);
            cfg.Save();
            Assert.AreEqual(expected, new ConfigManager(path).ActiveIconColor);
        }
        finally { File.Delete(path); }
    }
}
