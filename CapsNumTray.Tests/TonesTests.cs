namespace CapsNumTray.Tests;

[TestClass]
public class TonesTests
{
    private static int Peak(byte[] wav)
    {
        int peak = 0;
        for (int i = 44; i + 1 < wav.Length; i += 2)
            peak = Math.Max(peak, Math.Abs((int)BitConverter.ToInt16(wav, i)));
        return peak;
    }

    [TestMethod]
    public void LowerVolumeIsQuieter()
    {
        int full = Peak(Tones.BuildTone(1000, 80, 100));
        int half = Peak(Tones.BuildTone(1000, 80, 50));
        Assert.IsTrue(full > 15000, "full volume should be audible, was " + full);
        Assert.AreEqual(full / 4.0, half, 10);
    }

    [TestMethod]
    public void HeaderSizesMatchTheBuffer()
    {
        // PlaySound trusts these when playing from memory.
        byte[] wav = Tones.BuildTone(500, 80, 100);
        Assert.AreEqual(wav.Length - 8, BitConverter.ToInt32(wav, 4));
        Assert.AreEqual(wav.Length - 44, BitConverter.ToInt32(wav, 40));
    }
}
