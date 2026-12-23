namespace CapsNumTray.Tests;

[TestClass]
public class PollIntervalTests
{
    [TestMethod]
    [DataRow(0, 1000)]      // automatic, and what older versions saved as "disabled"
    [DataRow(-1, 1000)]
    [DataRow(1, 1000)]
    [DataRow(30, 30_000)]
    [DataRow(300, 300_000)]
    public void BackupCheckIsNeverDisabled(int seconds, int expectedMs) =>
        Assert.AreEqual(expectedMs, TrayApplication.PollIntervalMs(seconds));
}
